# Tips & Tricks

## How to Configure a Scheduled Task?


If you encounter issues when setting up a scheduled task to start the application at logon, it may be due to the default task settings.

### Solution

You can resolve this issue by modifying the scheduled task settings:

1. Open the Start menu and type **"Task Scheduler"**, then select the corresponding option.

   ![Start Menu](../assets/images/usermanual/scheduled_task_start_menu.png)

2. Locate the task named **"Lanceur - Autorun at startup"**.
3. Right-click on it and select **Properties**.

    ![Scheduled Task](../assets/images/usermanual/scheduled_task.png)

1. Go to the **Conditions** tab.
2. Uncheck **"Start the task only if the computer is on AC power"**.
3. Click **OK** to save the changes.

This should ensure that the scheduled task runs correctly at logon.

## IDE AI Tools Launched from Lanceur Fail to Start ("cannot start the supervisor")

### Symptom

An application launched from Lanceur (for example Rider and its contextual AI assistant) fails with:

`air-session: cannot start the supervisor: the job of this process does not let the supervisor break away, and a supervisor in that job would end with it (process)`

The same application started normally (Start menu, Explorer) works.

### Cause

Lanceur is started at logon by a scheduled task. Processes started by the Task Scheduler run inside a Windows *job object*. Everything Lanceur launches inherits it, and this job does not let child processes break away from it (`CREATE_BREAKAWAY_FROM_JOB`).

Some tools, such as `air-session` (Rider's AI backend), need to start a process that outlives its parent. They therefore refuse to start inside this job. The problem appeared after an update of that tool, while the way Lanceur starts had not changed.

### Solution

Start Lanceur at logon through the registry (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) instead of a scheduled task: reinstall Lanceur and choose **Start the application via the registry** (see [Installation](pages/install/1.install.md)). Lanceur then no longer runs in the Task Scheduler's job, and neither do the applications it launches.

### How to Check

- Process chain: `svchost (Schedule) → Lanceur.Ui.WPF.exe → application`. If `svchost` (Schedule) is at the top of the chain, Lanceur was started by a scheduled task.
- `IsProcessInJob` returns `true` for Lanceur and for the applications it launched.
- Starting the application outside Lanceur makes the error go away.
