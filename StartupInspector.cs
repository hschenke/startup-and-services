using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace StartupAndServices
{
    internal static class StartupInspector
    {
        private static readonly string[] ScriptHosts =
        {
            "powershell.exe", "pwsh.exe", "cmd.exe", "wscript.exe",
            "cscript.exe", "python.exe", "pythonw.exe", "node.exe", "mshta.exe"
        };

        private static readonly KeyValuePair<string, string>[] KnownSummaries =
        {
            new KeyValuePair<string, string>("securityhealth", "Windows Security system tray icon and threat notifications."),
            new KeyValuePair<string, string>("onedrive", "Microsoft OneDrive cloud file sync client."),
            new KeyValuePair<string, string>("googledrivefs", "Google Drive for Desktop cloud file sync client."),
            new KeyValuePair<string, string>("everything", "Fast local filename search engine background service/tray."),
            new KeyValuePair<string, string>("logi download assistant", "Checks for Logitech device drivers and software updates."),
            new KeyValuePair<string, string>("wingetui", "UniGetUI package manager tray daemon for app updates."),
            new KeyValuePair<string, string>("unigetui", "UniGetUI package manager tray daemon for app updates."),
            new KeyValuePair<string, string>("startcn", "AMD Software Adrenalin Radeon control panel startup."),
            new KeyValuePair<string, string>("startdvr", "AMD Software DVR/Instant Replay capture helper."),
            new KeyValuePair<string, string>("discord", "Discord voice and chat client auto-start."),
            new KeyValuePair<string, string>("spotify", "Spotify desktop music client auto-start."),
            new KeyValuePair<string, string>("steam", "Steam gaming client and background updater."),
            new KeyValuePair<string, string>("teams", "Microsoft Teams chat and meeting client."),
            new KeyValuePair<string, string>("msedge", "Microsoft Edge background prelaunch and updater."),
            new KeyValuePair<string, string>("realtek", "Realtek audio driver tray and sound enhancement utility."),
            new KeyValuePair<string, string>("nvidia", "NVIDIA graphics control panel or GeForce helper.")
        };

        public static StartupMetadata Inspect(
            string name,
            string command,
            StartupSource source,
            string taskAuthor,
            string taskDescription,
            string taskUserId)
        {
            string exePath = ResolveExecutablePath(command);
            bool exists = !string.IsNullOrEmpty(exePath) && File.Exists(exePath);
            bool isScriptHost = IsScriptHost(exePath);
            FileVersionInfo info = exists ? TryReadVersionInfo(exePath) : null;
            string company = info == null ? string.Empty : (info.CompanyName ?? string.Empty).Trim();

            bool isMine;
            string ownerLabel;
            ClassifyOwner(name, exePath, source, company, isScriptHost, taskAuthor, taskUserId, out isMine, out ownerLabel);

            string summary = BuildSummary(name, exePath, info, taskDescription);
            string riskLevel;
            string riskReason;
            AssessRisk(command, exePath, exists, isMine, isScriptHost, company, out riskLevel, out riskReason);

            string ownerTag = isMine ? "Mine" : "Other";
            string tooltip = summary
                + "\nOwner: " + ownerLabel + " (" + ownerTag + ")"
                + "\nRisk: " + riskLevel + " - " + riskReason
                + "\nCommand: " + command;

            return new StartupMetadata(isMine, ownerLabel, summary, riskLevel, riskReason, tooltip);
        }

        private static void ClassifyOwner(
            string name,
            string exePath,
            StartupSource source,
            string company,
            bool isScriptHost,
            string taskAuthor,
            string taskUserId,
            out bool isMine,
            out string ownerLabel)
        {
            if (source == StartupSource.ScheduledTask)
            {
                if (!string.IsNullOrWhiteSpace(taskAuthor) && !MatchesCurrentUser(taskAuthor))
                {
                    isMine = false;
                    ownerLabel = ShortenVendor(taskAuthor);
                    return;
                }
                bool userScoped = MatchesCurrentUser(taskUserId) || string.IsNullOrWhiteSpace(taskAuthor) || MatchesCurrentUser(taskAuthor);
                if (userScoped && (isScriptHost || IsPersonalPath(exePath) || string.IsNullOrEmpty(company)))
                {
                    isMine = true;
                    ownerLabel = "Mine";
                    return;
                }
            }

            if (IsPersonalPath(exePath)) { isMine = true; ownerLabel = "Mine"; return; }
            if (!string.IsNullOrEmpty(company) && !isScriptHost)
            {
                isMine = false;
                ownerLabel = ShortenVendor(company);
                return;
            }
            if (IsSystemOrVendorPath(exePath))
            {
                isMine = false;
                ownerLabel = InferVendor(name, exePath);
                return;
            }
            if (source == StartupSource.StartupFolderUser || source == StartupSource.RegistryUser)
            {
                isMine = true;
                ownerLabel = "Mine";
                return;
            }
            isMine = false;
            ownerLabel = "Other";
        }

        private static string BuildSummary(string name, string exePath, FileVersionInfo info, string taskDescription)
        {
            string combined = ((name ?? string.Empty) + " " + (exePath ?? string.Empty)).ToLowerInvariant();
            foreach (KeyValuePair<string, string> pair in KnownSummaries)
            {
                if (combined.Contains(pair.Key)) { return pair.Value; }
            }
            if (!string.IsNullOrWhiteSpace(taskDescription))
            {
                return CleanAndTruncate(taskDescription, 150);
            }
            if (info != null)
            {
                if (!string.IsNullOrWhiteSpace(info.FileDescription)) { return CleanAndTruncate(info.FileDescription, 150); }
                if (!string.IsNullOrWhiteSpace(info.ProductName)) { return CleanAndTruncate(info.ProductName, 150); }
            }
            if (!string.IsNullOrEmpty(exePath)) { return "Starts " + Path.GetFileName(exePath) + " at startup."; }
            return "Runs a configured startup command.";
        }

        private static void AssessRisk(
            string command,
            string exePath,
            bool exists,
            bool isMine,
            bool isScriptHost,
            string company,
            out string riskLevel,
            out string riskReason)
        {
            string cmdLower = (command ?? string.Empty).ToLowerInvariant();
            string pathLower = (exePath ?? string.Empty).ToLowerInvariant();
            bool suspiciousFlag = cmdLower.Contains("-enc") || cmdLower.Contains("-encodedcommand")
                || cmdLower.Contains("http://") || cmdLower.Contains("https://") || cmdLower.Contains("downloadstring");

            if (!isMine && isScriptHost && suspiciousFlag)
            {
                riskLevel = "High";
                riskReason = "Non-user script host uses encoded or remote execution flags.";
                return;
            }
            if (!isMine && string.IsNullOrEmpty(company) && (pathLower.Contains(@"\temp\") || pathLower.Contains(@"\downloads\")))
            {
                riskLevel = "High";
                riskReason = "Unknown unsigned binary runs from Temp or Downloads.";
                return;
            }
            if (!string.IsNullOrEmpty(exePath) && !exists)
            {
                riskLevel = "Medium";
                riskReason = "Target executable was not found on disk (orphaned entry).";
                return;
            }
            if (!isMine && isScriptHost)
            {
                riskLevel = "Medium";
                riskReason = "Third-party entry runs through a script interpreter.";
                return;
            }
            if (!isMine && string.IsNullOrEmpty(company) && pathLower.Contains(@"\appdata\"))
            {
                riskLevel = "Medium";
                riskReason = "Executable in AppData has no publisher metadata.";
                return;
            }
            riskLevel = "Low";
            if (isMine) { riskReason = "Your own startup entry and target exists."; return; }
            if (IsSystemOrVendorPath(exePath)) { riskReason = "Known system or installed vendor software."; return; }
            riskReason = "No obvious risk indicators found.";
        }

        private static string ResolveExecutablePath(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) { return string.Empty; }
            string expanded = Environment.ExpandEnvironmentVariables(command.Trim());
            if (File.Exists(expanded))
            {
                return UnwrapShortcut(expanded);
            }
            string rawPath = ExtractFirstToken(expanded);
            if (string.IsNullOrEmpty(rawPath)) { return string.Empty; }
            rawPath = UnwrapShortcut(rawPath);
            if (!File.Exists(rawPath) && rawPath.IndexOf('\\') < 0 && rawPath.IndexOf('/') < 0)
            {
                string found = FindOnSystemPath(rawPath);
                if (!string.IsNullOrEmpty(found)) { return found; }
            }
            return rawPath;
        }

        private static string UnwrapShortcut(string path)
        {
            if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(path))
            {
                string target = ResolveShortcutTarget(path);
                if (!string.IsNullOrEmpty(target)) { return Environment.ExpandEnvironmentVariables(target); }
            }
            return path;
        }

        private static string FindOnSystemPath(string fileName)
        {
            string sysDir = Environment.SystemDirectory;
            string psDir = Path.Combine(sysDir, @"WindowsPowerShell\v1.0");
            string[] candidates =
            {
                Path.Combine(sysDir, fileName),
                Path.Combine(psDir, fileName)
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate)) { return candidate; }
            }
            string envPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (string dir in envPath.Split(';'))
            {
                string trimmed = dir.Trim();
                if (trimmed.Length == 0) { continue; }
                string full = Path.Combine(trimmed, fileName);
                if (File.Exists(full)) { return full; }
            }
            return string.Empty;
        }

        private static string ExtractFirstToken(string cmd)
        {
            if (cmd.StartsWith("\"", StringComparison.Ordinal))
            {
                int end = cmd.IndexOf('"', 1);
                return end > 1 ? cmd.Substring(1, end - 1) : cmd.Trim('"');
            }
            string lower = cmd.ToLowerInvariant();
            string[] exts = { ".lnk", ".exe", ".bat", ".cmd", ".ps1", ".vbs" };
            foreach (string ext in exts)
            {
                int idx = lower.IndexOf(ext, StringComparison.Ordinal);
                if (idx >= 0) { return cmd.Substring(0, idx + ext.Length).Trim(); }
            }
            int space = cmd.IndexOf(' ');
            return space > 0 ? cmd.Substring(0, space) : cmd;
        }

        private static string ResolveShortcutTarget(string lnkPath)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) { return string.Empty; }
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(lnkPath);
                return Convert.ToString(shortcut.TargetPath) ?? string.Empty;
            }
            catch (COMException) { return string.Empty; }
            catch (UnauthorizedAccessException) { return string.Empty; }
        }

        private static FileVersionInfo TryReadVersionInfo(string path)
        {
            try { return FileVersionInfo.GetVersionInfo(path); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static bool IsScriptHost(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) { return false; }
            string file = Path.GetFileName(exePath);
            foreach (string host in ScriptHosts)
            {
                if (string.Equals(file, host, StringComparison.OrdinalIgnoreCase)) { return true; }
            }
            return false;
        }

        private static bool MatchesCurrentUser(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) { return false; }
            string val = raw.Trim();
            string user = Environment.UserName;
            if (string.Equals(val, user, StringComparison.OrdinalIgnoreCase)) { return true; }
            int slash = val.LastIndexOf('\\');
            return slash >= 0 && string.Equals(val.Substring(slash + 1), user, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPersonalPath(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) { return false; }
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(profile)) { return false; }
            string lower = exePath.ToLowerInvariant();
            string p = profile.ToLowerInvariant();
            if (lower.Contains(@"\appdata\local\microsoft\") || lower.Contains(@"\appdata\local\programs\")) { return false; }
            return lower.StartsWith(p + @"\projects\", StringComparison.Ordinal)
                || lower.StartsWith(p + @"\scripts\", StringComparison.Ordinal)
                || lower.StartsWith(p + @"\documents\", StringComparison.Ordinal)
                || lower.StartsWith(p + @"\desktop\", StringComparison.Ordinal)
                || lower.StartsWith(p + @"\onedrive\", StringComparison.Ordinal);
        }

        private static bool IsSystemOrVendorPath(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) { return false; }
            string lower = exePath.ToLowerInvariant();
            return lower.Contains(@"\windows\")
                || lower.Contains(@"\program files\")
                || lower.Contains(@"\program files (x86)\")
                || lower.Contains(@"\appdata\local\programs\")
                || lower.Contains(@"\appdata\local\microsoft\");
        }

        private static string ShortenVendor(string raw)
        {
            string s = raw.Trim();
            string lower = s.ToLowerInvariant();
            if (lower.Contains("microsoft")) { return "Microsoft"; }
            if (lower.Contains("google")) { return "Google"; }
            if (lower.Contains("advanced micro devices") || lower == "amd") { return "AMD"; }
            if (lower.Contains("logitech") || lower.StartsWith("logi ")) { return "Logitech"; }
            if (lower.Contains("nvidia")) { return "NVIDIA"; }
            if (lower.Contains("intel")) { return "Intel"; }
            if (lower.Contains("voidtools")) { return "voidtools"; }
            if (lower.Contains("valve")) { return "Valve"; }
            string[] suffixes = { ", Inc.", " Inc.", " Corp.", " Corporation", " LLC", " GmbH", " Ltd." };
            foreach (string suffix in suffixes)
            {
                if (s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(0, s.Length - suffix.Length).Trim();
                }
            }
            return s.Length > 20 ? s.Substring(0, 20).Trim() : s;
        }

        private static string InferVendor(string name, string exePath)
        {
            string lower = ((name ?? string.Empty) + " " + (exePath ?? string.Empty)).ToLowerInvariant();
            if (lower.Contains("securityhealth") || lower.Contains("microsoft") || lower.Contains(@"\windows\")) { return "Microsoft"; }
            if (lower.Contains("everything")) { return "voidtools"; }
            if (lower.Contains("logi")) { return "Logitech"; }
            if (lower.Contains("google")) { return "Google"; }
            if (lower.Contains("amd") || lower.Contains("radeon")) { return "AMD"; }
            if (lower.Contains("nvidia")) { return "NVIDIA"; }
            if (lower.Contains("intel")) { return "Intel"; }
            return "Other";
        }

        private static string CleanAndTruncate(string text, int maxLen)
        {
            string single = text.Replace("\r", " ").Replace("\n", " ").Trim();
            while (single.Contains("  ")) { single = single.Replace("  ", " "); }
            return single.Length <= maxLen ? single : single.Substring(0, maxLen - 3).TrimEnd() + "...";
        }
    }
}
