using System;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using Microsoft.Win32;

namespace StartupAndServices
{
    internal static class SystemInterop
    {
        public static string RunSystemTool(string exeName, string args)
        {
            string exePath = Path.Combine(Environment.SystemDirectory, exeName);
            var psi = new ProcessStartInfo(exePath, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                if (!proc.WaitForExit(10000)) { throw new System.TimeoutException(exeName + " timed out."); }
                if (proc.ExitCode != 0)
                {
                    string msg = string.IsNullOrEmpty(stderr) ? stdout : stderr;
                    throw new InvalidOperationException(exeName + " failed (" + proc.ExitCode + "): " + msg.Trim());
                }
                return stdout;
            }
        }

        public static void TryRunSystemTool(string exeName, string args)
        {
            try { RunSystemTool(exeName, args); } catch (InvalidOperationException) { }
        }

        public static bool IsServiceRunning(string serviceName)
        {
            using (var sc = new ServiceController(serviceName))
            {
                return sc.Status == ServiceControllerStatus.Running;
            }
        }

        public static void ControlService(string serviceName, bool start)
        {
            using (var sc = new ServiceController(serviceName))
            {
                if (start && sc.Status != ServiceControllerStatus.Running)
                {
                    sc.Start();
                    sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(8));
                }
                else if (!start && sc.Status != ServiceControllerStatus.Stopped && sc.CanStop)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(8));
                }
            }
        }

        public static int GetRegDword(RegistryKey root, string subKey, string name, int fallback)
        {
            using (RegistryKey key = root.OpenSubKey(subKey, false))
            {
                object val = key == null ? null : key.GetValue(name);
                return val is int ? (int)val : fallback;
            }
        }

        public static void SetRegDword(RegistryKey root, string subKey, string name, int value)
        {
            using (RegistryKey key = root.CreateSubKey(subKey))
            {
                if (key != null) { key.SetValue(name, value, RegistryValueKind.DWord); }
            }
        }

        public static void SetRegDwordIfExists(RegistryKey root, string subKey, string name, int value)
        {
            using (RegistryKey key = root.OpenSubKey(subKey, true))
            {
                if (key != null) { key.SetValue(name, value, RegistryValueKind.DWord); }
            }
        }

        public static byte[] GetRegBinary(RegistryKey root, string subKey, string name)
        {
            using (RegistryKey key = root.OpenSubKey(subKey, false))
            {
                object val = key == null ? null : key.GetValue(name);
                return val as byte[];
            }
        }

        public static void SetRegBinary(RegistryKey root, string subKey, string name, byte[] data)
        {
            using (RegistryKey key = root.CreateSubKey(subKey))
            {
                if (key != null) { key.SetValue(name, data, RegistryValueKind.Binary); }
            }
        }

        public static bool HasAnyProcess(params string[] names)
        {
            foreach (string name in names)
            {
                if (Process.GetProcessesByName(name).Length > 0) { return true; }
            }
            return false;
        }

        public static void KillProcesses(params string[] names)
        {
            foreach (string name in names)
            {
                foreach (Process p in Process.GetProcessesByName(name))
                {
                    try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { } finally { p.Dispose(); }
                }
            }
        }
    }
}
