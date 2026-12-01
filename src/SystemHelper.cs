using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace ZenizApp
{
    public static class SystemHelper
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteFile(string name);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        public static void ApplyWindows11Frame(Window window)
        {
            try
            {
                var helper = new WindowInteropHelper(window);
                IntPtr hwnd = helper.Handle;
                if (hwnd == IntPtr.Zero) return;

                int darkMode = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                int cornerPref = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));
            }
            catch
            {
                // Ignored on older Windows versions
            }
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (var identity = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool RestartAsAdmin()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Application.Current.Shutdown();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void UnblockFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try
            {
                DeleteFile(filePath + ":Zone.Identifier");
            }
            catch { }
        }

        public static void UnblockDirectory(string dirPath)
        {
            if (string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath)) return;
            try
            {
                foreach (string file in Directory.GetFiles(dirPath, "*", SearchOption.AllDirectories))
                {
                    UnblockFile(file);
                }
            }
            catch { }
        }

        public static bool IsWingetAvailable()
        {
            try
            {
                string localPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Microsoft\WindowsApps\winget.exe");
                if (File.Exists(localPath)) return true;

                var psi = new ProcessStartInfo
                {
                    FileName = "where",
                    Arguments = "winget",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        p.WaitForExit(3000);
                        return p.ExitCode == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static SystemSummary CollectSystemSummary()
        {
            var info = new SystemSummary
            {
                IsAdmin = IsAdministrator(),
                HasWinget = IsWingetAvailable(),
                ComputerName = Environment.MachineName,
                OsName = "Windows",
                OsBuild = Environment.OSVersion.Version.ToString(),
                CpuName = "Не определено",
                RamText = "Не определено"
            };

            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        string product = key.GetValue("ProductName") as string ?? "Windows";
                        string buildStr = key.GetValue("CurrentBuildNumber") as string ?? "";
                        string displayVer = key.GetValue("DisplayVersion") as string ?? "";
                        int buildNum = 0;
                        int.TryParse(buildStr, out buildNum);
                        if (buildNum >= 22000 && product.Contains("Windows 10"))
                        {
                            product = product.Replace("Windows 10", "Windows 11");
                        }
                        info.OsName = string.IsNullOrEmpty(displayVer)
                            ? product
                            : string.Format("{0} ({1})", product, displayVer);
                        info.OsBuild = string.IsNullOrEmpty(buildStr) ? info.OsBuild : ("Build " + buildStr);
                    }
                }
            }
            catch { }

            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (key != null)
                    {
                        string cpu = key.GetValue("ProcessorNameString") as string;
                        if (!string.IsNullOrEmpty(cpu))
                        {
                            info.CpuName = cpu.Trim();
                        }
                    }
                }
            }
            catch { }

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        ulong bytes = Convert.ToUInt64(obj["TotalPhysicalMemory"]);
                        double gb = Math.Round(bytes / (1024.0 * 1024.0 * 1024.0), 1);
                        info.RamText = string.Format("{0:0.#} ГБ ОЗУ", gb);
                        break;
                    }
                }
            }
            catch { }

            return info;
        }

        public static void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch { }
        }

        public static void OpenFolder(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "\"" + path + "\"",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        public static void CreateDesktopShortcut(string shortcutName, string targetExePath, string workingDir, string description)
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string lnkPath = Path.Combine(desktop, shortcutName + ".lnk");
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(lnkPath);
                shortcut.TargetPath = targetExePath;
                shortcut.WorkingDirectory = string.IsNullOrEmpty(workingDir) ? Path.GetDirectoryName(targetExePath) : workingDir;
                shortcut.Description = description ?? shortcutName;
                shortcut.Save();
            }
            catch { }
        }

        public static void RestartExplorer()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("explorer"))
                {
                    try { p.Kill(); } catch { }
                }
                Process.Start("explorer.exe");
            }
            catch { }
        }

        public static string ExpandPath(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            return Environment.ExpandEnvironmentVariables(raw);
        }
    }
}
