using Microsoft.Win32;

namespace StartupAndServices
{
    internal sealed class ToggleStatus
    {
        public bool IsEnabled { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsActive { get { return IsEnabled || IsRunning; } }
        public string Badge { get; private set; }
        public string Detail { get; private set; }

        public ToggleStatus(bool isEnabled, bool isRunning, string badge, string detail)
        {
            IsEnabled = isEnabled;
            IsRunning = isRunning;
            Badge = badge;
            Detail = detail;
        }
    }

    internal static class ServiceHelper
    {
        private const string PcMgrService = "PCManager Service Store";
        private const string PcMgrAppKey = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\Microsoft.MicrosoftPCManager_8wekyb3d8bbwe\WindowsMasterUI_Store";
        private const string MobilityKey = @"Software\Microsoft\Windows\CurrentVersion\Mobility";
        private const string YourPhoneStartKey = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\Microsoft.YourPhone_8wekyb3d8bbwe\YourPhone.Start";
        private const string BgAccessRoot = @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";
        private const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
        private const string HighPerfGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

        public static ToggleStatus GetPcManagerStatus()
        {
            int startType = SystemInterop.GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\" + PcMgrService, "Start", -1);
            bool enabled = startType != 4;
            bool running = SystemInterop.IsServiceRunning(PcMgrService);
            string badge = running ? "Running" : (enabled ? "Stopped" : "Disabled");
            return new ToggleStatus(enabled, running, badge, "Startup type: " + FormatStartType(startType));
        }

        public static string SetPcManagerEnabled(bool enable)
        {
            string mode = enable ? "auto" : "disabled";
            SystemInterop.RunSystemTool("sc.exe", "config \"" + PcMgrService + "\" start= " + mode);
            SystemInterop.SetRegDwordIfExists(Registry.CurrentUser, PcMgrAppKey, "State", enable ? 2 : 1);
            if (enable)
            {
                SystemInterop.ControlService(PcMgrService, true);
                return "Microsoft PC Manager enabled and started.";
            }
            SystemInterop.ControlService(PcMgrService, false);
            SystemInterop.KillProcesses("MSPCManagerService", "MSPCManager", "MSPCWndManager");
            return "Microsoft PC Manager stopped and disabled.";
        }

        public static ToggleStatus GetCrossDeviceStatus()
        {
            int cd = SystemInterop.GetRegDword(Registry.CurrentUser, MobilityKey, "CrossDeviceEnabled", 0);
            int pl = SystemInterop.GetRegDword(Registry.CurrentUser, MobilityKey, "PhoneLinkEnabled", 0);
            bool running = SystemInterop.HasAnyProcess("CrossDeviceService", "CrossDeviceResume", "PhoneExperienceHost");
            bool enabled = cd == 1 || pl == 1;
            string badge = running ? "Running" : (enabled ? "Enabled" : "Disabled");
            string detail = running
                ? (enabled ? "Background processes active" : "Running (startup disabled)")
                : (enabled ? "Ready (startup/sync enabled)" : "Disabled and stopped");
            return new ToggleStatus(enabled, running, badge, detail);
        }

        public static string SetCrossDeviceEnabled(bool enable)
        {
            int val = enable ? 1 : 0;
            SystemInterop.SetRegDword(Registry.CurrentUser, MobilityKey, "CrossDeviceEnabled", val);
            SystemInterop.SetRegDword(Registry.CurrentUser, MobilityKey, "PhoneLinkEnabled", val);
            SystemInterop.SetRegDwordIfExists(Registry.CurrentUser, YourPhoneStartKey, "State", enable ? 2 : 1);
            SetBackgroundApp(BgAccessRoot + @"\Microsoft.YourPhone_8wekyb3d8bbwe", enable);
            SetBackgroundApp(BgAccessRoot + @"\MicrosoftWindows.CrossDevice_cw5n1h2txyewy", enable);
            if (enable)
            {
                SystemInterop.TryRunSystemTool("sc.exe", "start PhoneSvc");
                return "Phone Link / CrossDevice enabled.";
            }
            SystemInterop.KillProcesses("CrossDeviceService", "CrossDeviceResume", "PhoneExperienceHost");
            return "Phone Link / CrossDevice disabled and stopped.";
        }

        public static ToggleStatus GetPowerPlanStatus()
        {
            string output = SystemInterop.RunSystemTool("powercfg.exe", "/getactivescheme").ToLowerInvariant();
            bool isBalanced = output.Contains(BalancedGuid);
            bool isHighPerf = output.Contains(HighPerfGuid);
            string badge = isBalanced ? "Balanced" : (isHighPerf ? "High Perf" : "Other");
            string detail = isBalanced ? "Balanced (recommended for Ryzen)" : (isHighPerf ? "High Performance (higher clock/fan)" : output.Trim());
            return new ToggleStatus(isBalanced, isBalanced, badge, detail);
        }

        public static string SetBalancedPowerPlan(bool balanced)
        {
            string guid = balanced ? BalancedGuid : HighPerfGuid;
            SystemInterop.RunSystemTool("powercfg.exe", "/setactive " + guid);
            return balanced ? "Power plan set to Balanced." : "Power plan set to High Performance.";
        }

        private static void SetBackgroundApp(string subKey, bool enable)
        {
            int disabled = enable ? 0 : 1;
            SystemInterop.SetRegDword(Registry.CurrentUser, subKey, "Disabled", disabled);
            SystemInterop.SetRegDword(Registry.CurrentUser, subKey, "DisabledByUser", disabled);
        }

        private static string FormatStartType(int startType)
        {
            if (startType == 2) return "Automatic";
            if (startType == 3) return "Manual";
            if (startType == 4) return "Disabled";
            return "Unknown";
        }
    }
}
