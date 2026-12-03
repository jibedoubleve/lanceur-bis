using System.Data;
using System.Data.SQLite;
using System.Text.RegularExpressions;
using Dapper;
using Lanceur.Infra.SQLite;
using Lanceur.Infra.SQLite.ConnectionStrings;
using Lanceur.Scripts;
using Lanceur.Tests.Tools;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.Functional;

/// <summary>
///     Checks the migration of the database with Hirondelle: the embedded scripts, the creation of a new database,
///     and the baseline of a database created by the previous updater, which stored its version in
///     <c>settings.db_version</c>.
/// </summary>
public sealed partial class DatabaseMigrationTest : TestBase
{
    #region Fields

    private const string Prefix = @"Hirondelle\";

    #endregion

    #region Constructors

    public DatabaseMigrationTest(ITestOutputHelper outputHelper) : base(outputHelper) { }

    #endregion

    #region Methods

    [GeneratedRegex(@"^(?<version>\d+\.\d+\.\d+(\.\d+)?)([_-][^.\s]+)?\.sql$")]
    private static partial Regex ScriptNameRegex();

    /// <remarks>
    ///     A trigger body ('begin' ... 'end;') is not a transaction: there, 'begin' is not followed by ';'.
    /// </remarks>
    [GeneratedRegex(
        @"^\s*(begin(\s+(deferred|immediate|exclusive))?(\s+transaction)?\s*;|commit(\s+transaction)?\s*;|end\s+transaction\s*;|pragma\s+foreign_keys)",
        RegexOptions.IgnoreCase | RegexOptions.Multiline
    )]
    private static partial Regex TransactionOrForeignKeyRegex();

    private SQLiteUpdater CreateUpdater(IDbConnection db)
        => new(LoggerFactory,
            db,
            ScriptRepository.Asm,
            CreateMigrator());

    private static List<string> GetJournal(IDbConnection db)
        => db.Query<string>("select script from __migration_history order by script").ToList();

    /// <summary>
    ///     Gets the schema of the database, without the journal of Hirondelle, to compare two databases.
    /// </summary>
    private static List<string> GetSchema(IDbConnection db)
        => db.Query<string>(
                 """
                 select type || ' ' || name || ': ' || coalesce(sql, '')
                 from sqlite_master
                 where name not like 'sqlite_%'
                   and name <> '__migration_history'
                 order by type, name
                 """
             )
             .ToList();

    private static List<(string Name, Version Version)> GetScripts()
        => ScriptRepository.Asm
                           .GetManifestResourceNames()
                           .Where(name => name.StartsWith(Prefix))
                           .Select(name => name[Prefix.Length..])
                           .Select(name => (Name: name,
                               Version: new Version(ScriptNameRegex().Match(name).Groups["version"].Value)))
                           .OrderBy(script => script.Version)
                           .ToList();

    /// <remarks>
    ///     Line endings are normalised like Hirondelle does: SQLite stores the 'create' statements verbatim, so a
    ///     CRLF checkout would otherwise give the legacy database a different schema text.
    /// </remarks>
    private static string ReadScript(string name)
    {
        using var stream = ScriptRepository.Asm.GetManifestResourceStream(Prefix + name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    /// <summary>
    ///     Simulates a database created and updated by the previous updater: the scripts up to
    ///     <paramref name="version" /> are executed without Hirondelle, and the version is stored in
    ///     <c>settings.db_version</c>.
    /// </summary>
    private static void BuildLegacyDatabase(IDbConnection db, string version)
    {
        var target = new Version(version);

        db.Execute("pragma foreign_keys = off;");
        foreach (var script in GetScripts().Where(s => s.Version <= target))
        {
            db.Execute(ReadScript(script.Name));
        }

        db.Execute("pragma foreign_keys = on;");

        var exists = db.ExecuteScalar<int>("select count(*) from settings where lower(s_key) = 'db_version'") >= 1;
        db.Execute(
            exists
                ? "update settings set s_value = @version where lower(s_key) = 'db_version'"
                : "insert into settings (s_key, s_value) values ('db_version', @version)",
            new { version }
        );
    }

    /// <summary>
    ///     Runs <paramref name="action" /> against a database file opened with the production connection string,
    ///     then deletes the file.
    /// </summary>
    private static void WithDatabaseFile(Action<string, IDbConnection> action)
    {
        var file = Path.GetTempFileName();
        try
        {
            var connectionString = LightConnectionString.FromFile(file).ToString();
            using var db = new SQLiteConnection(connectionString);
            db.Open();
            action(connectionString, db);
        }
        finally
        {
            // System.Data.SQLite keeps the file locked until pooled connections and statements are finalised.
            SQLiteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            foreach (var path in new[] { file, $"{file}-wal", $"{file}-shm" })
            {
                try { File.Delete(path); }
                catch (IOException)
                {
                    /* Best effort: a leftover temp file must not fail the test */
                }
            }
        }
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Embedded scripts
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void When_listing_embedded_scripts_Then_all_of_them_are_found_by_hirondelle()
    {
        // ACT
        var scripts = GetScripts();

        // ASSERT
        scripts.ShouldSatisfyAllConditions(
            s => s.ShouldNotBeEmpty(),
            s => s.Select(x => x.Name).ShouldContain("0.1.0.sql"),
            s => s.Select(x => x.Name).ShouldContain("2.9.0.sql")
        );
    }

    [Fact]
    public void When_listing_embedded_scripts_Then_no_script_has_the_legacy_name()
    {
        // ACT
        var legacy = ScriptRepository.Asm
                                     .GetManifestResourceNames()
                                     .Where(name => name.Contains("script-", StringComparison.OrdinalIgnoreCase));

        // ASSERT
        legacy.ShouldBeEmpty();
    }

    [Fact]
    public void When_listing_embedded_scripts_Then_every_name_is_a_valid_hirondelle_name()
    {
        // ACT
        var invalid = ScriptRepository.Asm
                                      .GetManifestResourceNames()
                                      .Where(name => name.StartsWith(Prefix))
                                      .Select(name => name[Prefix.Length..])
                                      .Where(name => !ScriptNameRegex().IsMatch(name));

        // ASSERT
        invalid.ShouldBeEmpty();
    }

    [Fact]
    public void When_listing_embedded_scripts_Then_every_version_is_unique()
    {
        // ACT
        var duplicates = GetScripts().GroupBy(s => s.Version)
                                     .Where(g => g.Count() > 1)
                                     .Select(g => g.Key);

        // ASSERT
        duplicates.ShouldBeEmpty();
    }

    [Fact]
    public void When_reading_embedded_scripts_Then_none_manages_transactions_or_foreign_keys()
    {
        // Hirondelle runs each script in a transaction and manages the foreign keys itself.

        // ACT
        var offending = GetScripts().Where(s => TransactionOrForeignKeyRegex().IsMatch(ReadScript(s.Name)))
                                    .Select(s => s.Name);

        // ASSERT
        offending.ShouldBeEmpty();
    }

    // ---------------------------------------------------------------------------------------------------------------
    // New database
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void When_updating_a_new_database_Then_every_script_is_applied()
        => WithDatabaseFile((cs, db) => {
                // ACT
                CreateUpdater(db).Update(cs);

                // ASSERT
                GetJournal(db).ShouldBe(GetScripts().Select(s => s.Name), ignoreOrder: true);
            }
        );

    [Fact]
    public void When_updating_an_up_to_date_database_Then_nothing_happens()
        => WithDatabaseFile((cs, db) => {
                // ARRANGE
                // A new database still holds 'db_version' = '0.1', inserted by script 0.1.0:
                // the journal, not this setting, must decide that nothing is to be baselined.
                CreateUpdater(db).Update(cs);
                var journal = GetJournal(db);

                // ACT
                var action = () => CreateUpdater(db).Update(cs);

                // ASSERT
                action.ShouldNotThrow();
                GetJournal(db).ShouldBe(journal);
            }
        );

    // ---------------------------------------------------------------------------------------------------------------
    // Database created by the previous updater (baseline)
    // ---------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("2.9.0")] // Last version of the previous updater: nothing to run, everything to baseline
    [InlineData("2.5.0")]
    [InlineData("1.0.0")]
    [InlineData("0.4.3")]
    [InlineData("0.14.1")] // Patch number: the baseline must not replay 0.14.1, which is not idempotent
    public void When_updating_a_legacy_database_Then_it_has_the_schema_of_a_new_database(string version)
        => WithDatabaseFile((cs, db) => {
                // ARRANGE
                using var expected = BuildFreshDb();
                BuildLegacyDatabase(db, version);

                // ACT
                CreateUpdater(db).Update(cs);

                // ASSERT
                GetSchema(db).ShouldBe(GetSchema(expected));
            }
        );

    [Theory]
    [InlineData("2.9.0")]
    [InlineData("2.5.0")]
    [InlineData("1.0.0")]
    public void When_updating_a_legacy_database_Then_every_script_is_in_the_journal(string version)
        => WithDatabaseFile((cs, db) => {
                // ARRANGE
                BuildLegacyDatabase(db, version);

                // ACT
                CreateUpdater(db).Update(cs);

                // ASSERT
                GetJournal(db).ShouldBe(GetScripts().Select(s => s.Name), ignoreOrder: true);
            }
        );

    [Theory]
    [InlineData("0.4", "0.4.0")]
    [InlineData("2.2", "2.2.0")]
    public void When_legacy_version_has_two_numbers_Then_it_is_baselined_like_three_numbers(
        string legacyVersion, string expectedLast
    )
        => WithDatabaseFile((cs, db) => {
                // ARRANGE
                // The previous updater could store versions such as '0.4'
                BuildLegacyDatabase(db, legacyVersion);
                var expectedBaseline = new Version(expectedLast);

                // ACT
                var action = () => CreateUpdater(db).Update(cs);

                // ASSERT
                action.ShouldNotThrow();
                GetJournal(db).ShouldContain($"{expectedBaseline}.sql");
            }
        );

    [Fact]
    public void When_updating_a_legacy_database_Then_existing_data_is_kept()
        => WithDatabaseFile((cs, db) => {
                // ARRANGE
                BuildLegacyDatabase(db, "2.9.0");
                db.Execute("insert into alias (id, file_name) values (42, 'notepad.exe');");
                db.Execute("insert into alias_name (id_alias, name) values (42, 'np');");

                // ACT
                CreateUpdater(db).Update(cs);

                // ASSERT
                db.ShouldSatisfyAllConditions(
                    d => d.ExecuteScalar<string>("select file_name from alias where id = 42").ShouldBe("notepad.exe"),
                    d => d.ExecuteScalar<string>("select name from alias_name where id_alias = 42").ShouldBe("np")
                );
            }
        );

    [Fact]
    public void When_updating_a_baselined_database_again_Then_it_is_not_baselined_twice()
        => WithDatabaseFile((cs, db) => {
                // ARRANGE
                // Hirondelle refuses to baseline a database it already manages: the second update must
                // not try, even though 'settings.db_version' is still there.
                BuildLegacyDatabase(db, "2.5.0");
                CreateUpdater(db).Update(cs);
                var journal = GetJournal(db);

                // ACT
                var action = () => CreateUpdater(db).Update(cs);

                // ASSERT
                action.ShouldNotThrow();
                GetJournal(db).ShouldBe(journal);
            }
        );

    #endregion
}