using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace StartupAndServices
{
    internal static class StartupManager
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Run32Key = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedRunKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        private const string ApprovedRun32Key = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32";
        private const string ApprovedFolderKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
        private const int TriggerBoot = 8;
        private const int TriggerLogon = 9;
        private const int ActionExec = 0;

        public static List<StartupItem> LoadAll()
        {
            var items = new List<StartupItem>();
            LoadRegistryRun(items, Registry.CurrentUser, RunKey, ApprovedRunKey, StartupSource.RegistryUser, "HKCU Run");
            LoadRegistryRun(items, Registry.LocalMachine, RunKey, ApprovedRunKey, StartupSource.RegistryMachine, "HKLM Run");
            LoadRegistryRun(items, Registry.LocalMachine, Run32Key, ApprovedRun32Key, StartupSource.RegistryMachine32, "HKLM Run32");
            LoadStartupFolder(items, Environment.SpecialFolder.Startup, Registry.CurrentUser, StartupSource.StartupFolderUser, "User Startup");
            LoadStartupFolder(items, Environment.SpecialFolder.CommonStartup, Registry.LocalMachine, StartupSource.StartupFolderCommon, "Common Startup");
            LoadScheduledTasks(items);
            items.Sort(delegate(StartupItem a, StartupItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return items;
        }

        public static string SetEnabled(StartupItem item, bool enable)
        {
            if (item == null) { throw new ArgumentNullException("item"); }
            if (item.Source == StartupSource.ScheduledTask)
            {
                SetTaskEnabled(item.Name, enable);
            }
            else
            {
                SetStartupApproved(item, enable);
            }
            return (enable ? "Enabled '" : "Disabled '") + item.Name + "'.";
        }

        private static void LoadRegistryRun(
            List<StartupItem> items,
            RegistryKey root,
            string runSubKey,
            string approvedSubKey,
            StartupSource source,
            string label)
        {
            using (RegistryKey key = root.OpenSubKey(runSubKey, false))
            {
                if (key == null) { return; }
                foreach (string name in key.GetValueNames())
                {
                    if (string.IsNullOrWhiteSpace(name)) { continue; }
                    object raw = key.GetValue(name);
                    string cmd = raw == null ? string.Empty : raw.ToString();
                    bool enabled = IsStartupApproved(root, approvedSubKey, name);
                    StartupMetadata meta = StartupInspector.Inspect(name, cmd, source, null, null, null);
                    items.Add(new StartupItem(name, cmd, source, label, "Registry", enabled, name, meta));
                }
            }
        }

        private static void LoadStartupFolder(
            List<StartupItem> items,
            Environment.SpecialFolder folderType,
            RegistryKey approvedRoot,
            StartupSource source,
            string label)
        {
            string dir = Environment.GetFolderPath(folderType);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) { return; }
            foreach (string filePath in Directory.GetFiles(dir))
            {
                string fileName = Path.GetFileName(filePath);
                if (string.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase)) { continue; }
                string displayName = fileName.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
                    ? Path.GetFileNameWithoutExtension(fileName)
                    : fileName;
                bool enabled = IsStartupApproved(approvedRoot, ApprovedFolderKey, fileName);
                StartupMetadata meta = StartupInspector.Inspect(displayName, filePath, source, null, null, null);
                items.Add(new StartupItem(displayName, filePath, source, label, "Startup Folder", enabled, fileName, meta));
            }
        }

        private static void LoadScheduledTasks(List<StartupItem> items)
        {
            dynamic service = CreateTaskService();
            if (service == null) { return; }
            dynamic folder = service.GetFolder(@"\");
            foreach (dynamic task in folder.GetTasks(1))
            {
                if (!HasStartupTrigger(task.Definition.Triggers)) { continue; }
                string name = (string)task.Name;
                string path = (string)task.Path;
                bool enabled = (bool)task.Enabled;
                string cmd = ExtractTaskCommand(task.Definition.Actions);
                string author = ReadTaskField(delegate { return (string)task.Definition.RegistrationInfo.Author; });
                string desc = ReadTaskField(delegate { return (string)task.Definition.RegistrationInfo.Description; });
                string userId = ReadTaskField(delegate { return (string)task.Definition.Principal.UserId; });
                StartupMetadata meta = StartupInspector.Inspect(name, cmd, StartupSource.ScheduledTask, author, desc, userId);
                items.Add(new StartupItem(name, cmd, StartupSource.ScheduledTask, "Task Scheduler", "Scheduled Task", enabled, path, meta));
            }
        }

        private static string ReadTaskField(Func<string> getter)
        {
            try
            {
                string value = getter();
                return value == null ? string.Empty : value.Trim();
            }
            catch (COMException) { return string.Empty; }
            catch (UnauthorizedAccessException) { return string.Empty; }
        }

        private static bool HasStartupTrigger(dynamic triggers)
        {
            foreach (dynamic trigger in triggers)
            {
                int type = (int)trigger.Type;
                if (type == TriggerLogon || type == TriggerBoot) { return true; }
            }
            return false;
        }

        private static string ExtractTaskCommand(dynamic actions)
        {
            foreach (dynamic action in actions)
            {
                if ((int)action.Type != ActionExec) { continue; }
                string exe = Convert.ToString(action.Path) ?? string.Empty;
                string args = Convert.ToString(action.Arguments) ?? string.Empty;
                return string.IsNullOrWhiteSpace(args) ? exe : (exe + " " + args).Trim();
            }
            return "(non-exec action)";
        }

        private static dynamic CreateTaskService()
        {
            Type comType = Type.GetTypeFromProgID("Schedule.Service");
            if (comType == null) { return null; }
            dynamic service = Activator.CreateInstance(comType);
            service.Connect();
            return service;
        }

        private static void SetTaskEnabled(string taskName, bool enable)
        {
            dynamic service = CreateTaskService();
            if (service == null) { throw new InvalidOperationException("Task Scheduler COM service unavailable."); }
            dynamic task = service.GetFolder(@"\").GetTask(taskName);
            task.Enabled = enable;
        }

        private static bool IsStartupApproved(RegistryKey root, string subKey, string valueName)
        {
            byte[] data = SystemInterop.GetRegBinary(root, subKey, valueName);
            if (data == null || data.Length == 0) { return true; }
            return (data[0] & 1) == 0;
        }

        private static void SetStartupApproved(StartupItem item, bool enable)
        {
            RegistryKey root;
            string subKey;
            ResolveApprovedTarget(item.Source, out root, out subKey);
            byte[] data = BuildApprovedBytes(enable);
            SystemInterop.SetRegBinary(root, subKey, item.LocationKey, data);
        }

        private static void ResolveApprovedTarget(StartupSource source, out RegistryKey root, out string subKey)
        {
            if (source == StartupSource.RegistryUser) { root = Registry.CurrentUser; subKey = ApprovedRunKey; return; }
            if (source == StartupSource.RegistryMachine) { root = Registry.LocalMachine; subKey = ApprovedRunKey; return; }
            if (source == StartupSource.RegistryMachine32) { root = Registry.LocalMachine; subKey = ApprovedRun32Key; return; }
            if (source == StartupSource.StartupFolderUser) { root = Registry.CurrentUser; subKey = ApprovedFolderKey; return; }
            root = Registry.LocalMachine;
            subKey = ApprovedFolderKey;
        }

        private static byte[] BuildApprovedBytes(bool enable)
        {
            var data = new byte[12];
            if (enable)
            {
                data[0] = 0x02;
                return data;
            }
            data[0] = 0x03;
            byte[] fileTime = BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc());
            Array.Copy(fileTime, 0, data, 4, 8);
            return data;
        }
    }
}
