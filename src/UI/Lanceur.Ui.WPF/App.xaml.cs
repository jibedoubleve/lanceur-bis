using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using Lanceur.Core.Configuration;
using Lanceur.Core.Configuration.Configurations;
using Lanceur.Core.Configuration.Sections.Application;
using Lanceur.Core.Constants;
using Lanceur.Core.Services;
using Lanceur.Core.Utils;
using Lanceur.Infra.Extensions;
using Lanceur.Infra.SQLite.Extensions;
using Lanceur.Infra.Win32.Extensions;
using Lanceur.Infra.Win32.Helpers;
using Lanceur.SharedKernel.Logging;
using Lanceur.SharedKernel.Utils;
using Lanceur.Ui.Core.Extensions;
using Lanceur.Ui.Core.Startup;
using Lanceur.Ui.WPF.Extensions;
using Lanceur.Ui.WPF.Services;
using Lanceur.Ui.WPF.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Toolkit.Uwp.Notifications;
using Serilog;

namespace Lanceur.Ui.WPF;

/// <summary>
///     Interaction logic for App.xaml
/// </summary>
public partial class App
{
    #region Fields

    private static readonly IHost Host
        = Microsoft.Extensions.Hosting.Host
                   .CreateDefaultBuilder()
                   .ConfigureServices((_, services) => {
                           services.AddInfraServices()
                                   .AddDatabaseServices()
                                   .AddWin32Services()
                                   .AddUiCoreServices()
                                   .AddWpfServices()
                                   .AddLoggers();
                       }
                   )
                   .ConfigureAppConfiguration((context, config) => {
                           if (context.HostingEnvironment.IsDevelopment()) { config.AddUserSecrets<App>(); }
                       }
                   )
                   .Build();

    #endregion

    #region Constructors

    public App() => DispatcherUnhandledException += OnDispatcherUnhandledException;

    #endregion

    #region Properties

    public static SynchronizationContext? UiContext { get; private set; }

    #endregion

    #region Methods

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logger = Host.Services.GetRequiredService<ILogger<App>>();
        var notify = Host.Services.GetRequiredService<IUserGlobalNotificationService>();

        logger.LogCritical(e.Exception, message: "Fatal error: {Message}", e.Exception.Message);
        notify.Error(e.Exception.Message, e.Exception);
        Log.CloseAndFlush();
    }

    private static (bool Success, HotKeySection Hotkey) RegisterHandler(
        ILogger<App> logger,
        IHotKeyService hotKeyService,
        MainView mainView
    )
    {
        var view = Ioc.Default.GetRequiredService<HotkeyBoxView>();
        var dialogResult = view.ShowDialog();
        var hotkey = new HotKeySection((int)view.ViewModel.ModifierKeys, view.ViewModel.Key);
        if (!dialogResult.HasValue || !dialogResult.Value)
        {
            Current.Shutdown();
            return (true, hotkey);
        }

        logger.LogInformation(
            message: "Registering new HotKey {Modifiers} + {Key}",
            view.ViewModel.ModifierKeys,
            view.ViewModel.Key
        );

        return (
            hotKeyService.RegisterHandler(mainView.OnShowWindow, hotkey),
            hotkey
        );
    }

    private static void RegisterToastNotifications() =>
        ToastNotificationManagerCompat.OnActivated += toastArgs => {
            var arguments = ToastArguments.Parse(toastArgs.Argument);
            if (arguments.Count == 0) { return; }

            Action action = arguments[key: "Type"] switch
            {
                // ---- Show logs on error ----
                ToastNotificationArguments.ClickShowError => () => {
                    var view = Host.Services.GetService<ExceptionView>()!;
                    view.ExceptionMessage.Text = arguments[key: "Message"];
                    view.ExceptionTrace.Text = arguments[key: "StackTrace"];
                    view.Show();
                },
                ToastNotificationArguments.ClickShowLogs => ()
                    => WindowsShell.StartExplorer(Paths.LogRepository),
                // ---- Restart application ----
                ToastNotificationArguments.ClickRestart => ()
                    => Host.Services.GetRequiredService<IAppRestartService>().Restart(),
                // ---- Visit Website ----
                ToastNotificationArguments.VisitWebsite => ()
                    => WindowsShell.StartExplorer(Paths.ReleasesUrl),
                // ---- Skip current version ----
                ToastNotificationArguments.SkipVersion => () => {
                    var settings = Host.Services.GetRequiredService<IWriteableSection<GithubSection>>();
                    settings.Value.SnoozeVersionCheck = true;
                    settings.Value.LastCheckedVersion = new Version(arguments[key: "Version"]);
                    settings.Save();
                },
                // ---- Navigate to Url ----
                ToastNotificationArguments.ClickNavigateIssue => ()
                    => WindowsShell.StartExplorer(arguments[key: "Url"]),
                // ---- Default  ----
                _ => () => Log.Warning(
                    messageTemplate:
                    "The argument {Argument} is not supported in the toast arguments. Are you using a button that has not been configured yet?",
                    toastArgs.Argument
                )
            };

            Current.Dispatcher.Invoke(
                action.Invoke
            );
        };

    protected override void OnExit(ExitEventArgs e)
    {
        // Remove all persisting notifications...
        ToastNotificationManagerCompat.Uninstall();

        // Release mutex to allow app to start again...
        ConditionalExecution.Execute(
            () => { },
            SingleInstance.ReleaseMutex
        );

        Host.Services.GetRequiredService<ILogger<App>>()!
            .LogInformation(message: "=============== SHUTDOWN ===============");
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        Ioc.Default.ConfigureServices(Host.Services);
        var logger = Host.Services.GetRequiredService<ILogger<App>>();

        logger.LogInformation(message: "=============== STARTUP ===============");

        using var measure = TimeMeter.Measure<App>(logger);

        Host.Start();
        RegisterToastNotifications();

        /* Only one instance allowed in prod...
         */
        logger.LogInformation(message: "Checking single instance constraint via semaphore...");
        ConditionalExecution.ExecuteOnRelease(() => {
                if (SingleInstance.WaitOne()) { return; }

                const string msg = "The application is already running.";
                MessageBox.Show(
                    msg,
                    caption: "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                Environment.Exit(exitCode: 0);
            }
        );

        /* Display application version in the logs
         */
        logger.LogVersion(Assembly.GetExecutingAssembly());

        var cs = Ioc.Default.GetService<IConnectionString>()!;

        /* If the database path is missing or invalid, propose to fall back on the default database
         */
        var step = new DatabasePathResolver(
            cs,
            logger,
            Host.Services.GetRequiredService<ISettingsProvider<InfrastructureSettings>>(),
            Host.Services.GetRequiredService<IUserDialogueService>()
        );

        // I don't catch errors, this is unexpected, I let it crash...
        var isValid = await step.ResolveAsync();

        if (isValid) { cs = Ioc.Default.GetService<IConnectionString>()!; }
        else { Environment.Exit(exitCode: 0); }

        /* Checks whether a database update is needed...
         */
        Ioc.Default.GetService<IDatabaseUpdater>()!
           .Update(cs.ToString());

        /* Register HotKey to the application
         */
        var mainView = Host.Services.GetRequiredService<MainView>();

        var hotKeyService = Ioc.Default.GetService<IHotKeyService>()!;

        var hk = new Conditional<HotKeySection>(
            new HotKeySection((int)(ModifierKeys.Windows | ModifierKeys.Alt), (int)Key.P),
            hotKeyService.HotKey
        );

        var success = hotKeyService.RegisterHandler(mainView.OnShowWindow, hk);
        while (!success)
        {
            (success, var hotkey) = RegisterHandler(logger, hotKeyService, mainView);
            if (success) { continue; }

            // Should be only useful in debug mode as Mutex should avoid this situation...
            var errorMessage = $"The shortcut '{hotkey.ToStringHotKey()}' is already registered.";
            MessageBox.Show(
                errorMessage,
                caption: "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }

        /* Now all preliminary stuff is done, let's start the application
         */
        if (mainView.ViewModel.ShowAtStartup) { mainView.ShowOnStartup(); }

        /* Check if new Version
         */
        logger.LogInformation(message: "Checking updates...");
        _ = Host.Services.GetRequiredService<IReleaseService>()
                .CheckAndNotifyAsync()
                .LogOnFaulted(logger, message: "En error occured while checking update.");

        base.OnStartup(e);
        UiContext = SynchronizationContext.Current!;
    }

    #endregion
}