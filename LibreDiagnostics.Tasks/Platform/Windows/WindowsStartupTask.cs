/*
* This Source Code Form is subject to the terms of the Mozilla Public
* License, v. 2.0. If a copy of the MPL was not distributed with this
* file, You can obtain one at https://mozilla.org/MPL/2.0/.
*
* Copyright (c) 2025 Florian K.
*
*/

#pragma warning disable CA1416 // Platform compatibility warning

using Microsoft.Win32.TaskScheduler;
using System.Diagnostics;
using ScheduledTask = Microsoft.Win32.TaskScheduler.Task;

namespace LibreDiagnostics.Tasks.Platform.Windows
{
    public class WindowsStartup
    {
        #region Fields

        const string StartupTaskPath = @"\" + Constants.TASKNAME_WINDOWSSTARTUP;

        static readonly string ProcessPath = Environment.ProcessPath;

        #endregion

        #region Public

        public static bool StartupTaskExists()
        {
            using (var taskService = new TaskService())
            using (var task = taskService.GetTask(StartupTaskPath))
            {
                return IsStartupTask(task, ProcessPath);
            }
        }

        public static void EnableStartupTask(string exePath = null, ProcessPriorityClass priority = ProcessPriorityClass.BelowNormal)
        {
            try
            {
                exePath ??= ProcessPath;

                using (var taskService = new TaskService())
                using (var task = taskService.GetTask(StartupTaskPath))
                {
                    if (IsStartupTask(task, exePath))
                    {
                        var settings = task.Definition.Settings;
                        if (settings.Priority != priority)
                        {
                            settings.Priority = priority;
                            task.RegisterChanges();
                        }

                        return;
                    }

                    using TaskDefinition def = taskService.NewTask();
                    def.Triggers.Add(new LogonTrigger() { Enabled = true });
                    def.Actions.Add(new ExecAction(exePath, null, Path.GetDirectoryName(exePath)));
                    def.Principal.RunLevel = TaskRunLevel.Highest;

                    def.Settings.DisallowStartIfOnBatteries = false;
                    def.Settings.StopIfGoingOnBatteries = false;
                    def.Settings.ExecutionTimeLimit = TimeSpan.Zero;
                    def.Settings.Priority = priority;

                    using var registeredTask = taskService.RootFolder.RegisterTaskDefinition(Constants.TASKNAME_WINDOWSSTARTUP, def);
                }
            }
            catch (Exception e)
            {
                using (var log = new EventLog("Application"))
                {
                    log.Source = ProcessPath;
                    log.WriteEntry(e.ToString(), EventLogEntryType.Error, 100, 1);
                }
            }
        }

        public static void DisableStartupTask()
        {
            using (var taskService = new TaskService())
            {
                taskService.RootFolder.DeleteTask(Constants.TASKNAME_WINDOWSSTARTUP, false);
            }
        }

        #endregion

        #region Private

        static bool IsStartupTask(ScheduledTask task, string exePath)
        {
            var action = task?.Definition.Actions.OfType<ExecAction>().FirstOrDefault();
            return action != null && string.Equals(action.Path, exePath, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}

#pragma warning restore CA1416 // Platform compatibility warning
