using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace ZenizApp
{
    public static class CustomizationManager
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        // Cursor constants
        public const string DarkSchemeName = "Windows 11 Cursors Dark by Jepri Creations";
        public const string LightSchemeName = "Windows 11 Cursors Light by Jepri Creations";
        private const string CursorsResourceName = "ZenizApp.cursors.zip";

        // TranslucentTB constants
        public const string TranslucentTbRepo = "TranslucentTB/TranslucentTB";
        public const string TranslucentTbDir = @"C:\Tools\TranslucentTB";
        public const string TranslucentTbVerFile = @"C:\Tools\TranslucentTB\version.txt";
        private const string TtbRunValueName = "Optimizer_TranslucentTB";

        // Windhawk constants
        public const string WindhawkDir = @"C:\Program Files\Windhawk";

        // ==================== CURSORS ====================

        public static string GetCursorBaseDir()
        {
            string preferred = @"C:\Tools\Cursors";
            try
            {
                if (!Directory.Exists(preferred)) Directory.CreateDirectory(preferred);
                string probe = Path.Combine(preferred, ".write_test");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return preferred;
            }
            catch
            {
                string fallback = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OptimizerCursors");
                if (!Directory.Exists(fallback)) Directory.CreateDirectory(fallback);
                return fallback;
            }
        }

        public static string GetActiveCursorSchemeName()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (key == null) return "Стандартный Windows";
                    string name = key.GetValue("") as string;
                    if (string.IsNullOrWhiteSpace(name)) return "Стандартный Windows";
                    return name.Trim();
                }
            }
            catch
            {
                return "Стандартный Windows";
            }
        }

        public static bool ApplyCursorTheme(bool dark, Action<LogLevel, string> log)
        {
            try
            {
                string folderKey = dark ? "dark" : "light";
                string subFolder = dark ? "Windows_11_dark" : "Windows_11_light";
                string schemeName = dark ? DarkSchemeName : LightSchemeName;

                string targetDir = Path.Combine(GetCursorBaseDir(), subFolder);
                if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);

                ExtractCursorThemeFromResource(folderKey, targetDir);

                string pointer = Path.Combine(targetDir, "pointer.cur");
                string help = Path.Combine(targetDir, "help.cur");
                string working = Path.Combine(targetDir, "working.ani");
                string busy = Path.Combine(targetDir, "busy.ani");
                string precision = Path.Combine(targetDir, "precision.cur");
                string beam = Path.Combine(targetDir, "beam.cur");
                string hand = Path.Combine(targetDir, "handwriting.cur");
                string unavailable = Path.Combine(targetDir, "unavailable.cur");
                string vert = Path.Combine(targetDir, "vert.cur");
                string horz = Path.Combine(targetDir, "horz.cur");
                string dgn1 = Path.Combine(targetDir, "dgn1.cur");
                string dgn2 = Path.Combine(targetDir, "dgn2.cur");
                string move = Path.Combine(targetDir, "move.cur");
                string alternate = Path.Combine(targetDir, "alternate.cur");
                string link = Path.Combine(targetDir, "link.cur");
                string person = Path.Combine(targetDir, "person.cur");
                string pin = Path.Combine(targetDir, "pin.cur");

                if (!File.Exists(pointer))
                {
                    if (log != null) log(LogLevel.Error, "Не удалось распаковать файлы курсора (pointer.cur не найден).");
                    return false;
                }

                string schemeValue = string.Join(",", new[]
                {
                    pointer, help, working, busy, precision, beam, hand, unavailable,
                    vert, horz, dgn1, dgn2, move, alternate, link, person, pin
                });

                using (var schemesKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors\Schemes"))
                {
                    if (schemesKey != null)
                    {
                        schemesKey.SetValue(schemeName, schemeValue, RegistryValueKind.String);
                    }
                }

                using (var curKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
                {
                    if (curKey != null)
                    {
                        curKey.SetValue("", schemeName, RegistryValueKind.String);
                        curKey.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                        curKey.SetValue("Arrow", pointer, RegistryValueKind.ExpandString);
                        curKey.SetValue("Help", help, RegistryValueKind.ExpandString);
                        curKey.SetValue("AppStarting", working, RegistryValueKind.ExpandString);
                        curKey.SetValue("Wait", busy, RegistryValueKind.ExpandString);
                        curKey.SetValue("Crosshair", precision, RegistryValueKind.ExpandString);
                        curKey.SetValue("IBeam", beam, RegistryValueKind.ExpandString);
                        curKey.SetValue("NWPen", hand, RegistryValueKind.ExpandString);
                        curKey.SetValue("No", unavailable, RegistryValueKind.ExpandString);
                        curKey.SetValue("SizeNS", vert, RegistryValueKind.ExpandString);
                        curKey.SetValue("SizeWE", horz, RegistryValueKind.ExpandString);
                        curKey.SetValue("SizeNWSE", dgn1, RegistryValueKind.ExpandString);
                        curKey.SetValue("SizeNESW", dgn2, RegistryValueKind.ExpandString);
                        curKey.SetValue("SizeAll", move, RegistryValueKind.ExpandString);
                        curKey.SetValue("UpArrow", alternate, RegistryValueKind.ExpandString);
                        curKey.SetValue("Hand", link, RegistryValueKind.ExpandString);
                        curKey.SetValue("Person", person, RegistryValueKind.ExpandString);
                        curKey.SetValue("Pin", pin, RegistryValueKind.ExpandString);
                    }
                }

                SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);

                if (log != null)
                    log(LogLevel.Success, string.Format("Применён курсор: {0} ({1})", dark ? "Windows 11 Dark" : "Windows 11 Light", targetDir));
                return true;
            }
            catch (Exception ex)
            {
                if (log != null) log(LogLevel.Error, "Ошибка установки курсора: " + ex.Message);
                return false;
            }
        }

        public static bool RestoreDefaultCursors(Action<LogLevel, string> log)
        {
            try
            {
                string[] cursorKeys = new[]
                {
                    "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam",
                    "NWPen", "No", "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW",
                    "SizeAll", "UpArrow", "Hand", "Person", "Pin"
                };

                using (var curKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
                {
                    if (curKey != null)
                    {
                        curKey.SetValue("", "", RegistryValueKind.String);
                        curKey.SetValue("Scheme Source", 0, RegistryValueKind.DWord);
                        foreach (string k in cursorKeys)
                        {
                            curKey.SetValue(k, "", RegistryValueKind.ExpandString);
                        }
                    }
                }

                SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);

                if (log != null) log(LogLevel.Success, "Возвращён стандартный курсор Windows.");
                return true;
            }
            catch (Exception ex)
            {
                if (log != null) log(LogLevel.Error, "Ошибка сброса курсора: " + ex.Message);
                return false;
            }
        }

        public static void OpenMouseCursorSettings()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "control.exe",
                    Arguments = "main.cpl,,1",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        private static void ExtractCursorThemeFromResource(string themeFolder, string targetDir)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream(CursorsResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Встроенный ресурс курсоров не найден: " + CursorsResourceName);

                string prefix = themeFolder.TrimEnd('/') + "/";
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    foreach (var entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue;
                        string norm = entry.FullName.Replace('\\', '/');
                        if (!norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

                        string destPath = Path.Combine(targetDir, entry.Name);
                        using (var entryStream = entry.Open())
                        using (var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            entryStream.CopyTo(fs);
                        }
                        SystemHelper.UnblockFile(destPath);
                    }
                }
            }
        }

        // ==================== TRANSLUCENTTB ====================

        public static BypassState GetTranslucentTbState()
        {
            string exe = FindTranslucentTbExe();
            return new BypassState
            {
                InstallDir = TranslucentTbDir,
                MainFilePath = exe,
                IsInstalled = !string.IsNullOrEmpty(exe) && File.Exists(exe),
                LocalVersion = ReadLocalVersion(TranslucentTbVerFile),
                AutostartEnabled = IsTtbAutostartEnabled(),
                IsRunning = BypassManager.IsProcessRunning("TranslucentTB")
            };
        }

        private static string FindTranslucentTbExe()
        {
            string direct = Path.Combine(TranslucentTbDir, "TranslucentTB.exe");
            if (File.Exists(direct)) return direct;

            if (Directory.Exists(TranslucentTbDir))
            {
                try
                {
                    var found = Directory.GetFiles(TranslucentTbDir, "TranslucentTB.exe", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(found)) return found;
                }
                catch { }
            }
            return direct;
        }

        public static async Task<GithubReleaseInfo> FetchTranslucentTbLatestAsync()
        {
            bool isArm64 = string.Equals(
                Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE"),
                "ARM64",
                StringComparison.OrdinalIgnoreCase);

            var rel = await InstallerEngine.GetLatestGithubReleaseAsync(TranslucentTbRepo, delegate (string name)
            {
                string l = name.ToLowerInvariant();
                if (isArm64) return l.EndsWith(".zip") && l.Contains("portable") && l.Contains("arm64");
                return l.EndsWith(".zip") && l.Contains("portable") && l.Contains("x64");
            });

            if (rel != null && string.IsNullOrEmpty(rel.DownloadUrl))
            {
                rel = await InstallerEngine.GetLatestGithubReleaseAsync(TranslucentTbRepo, delegate (string name)
                {
                    string l = name.ToLowerInvariant();
                    return l.EndsWith(".zip") && l.Contains("portable");
                });
            }
            return rel;
        }

        public static async Task<bool> InstallOrUpdateTranslucentTbAsync(
            Action<LogLevel, string> log,
            Action<ProgressReport> progress)
        {
            try
            {
                if (progress != null) progress(new ProgressReport("Запрос последнего релиза TranslucentTB на GitHub...", -1, true));
                var rel = await FetchTranslucentTbLatestAsync();
                if (rel == null || string.IsNullOrEmpty(rel.DownloadUrl))
                {
                    log(LogLevel.Error, "Не удалось найти portable ZIP-архив в релизах " + TranslucentTbRepo);
                    return false;
                }

                log(LogLevel.Info, string.Format("Найден релиз TranslucentTB {0} ({1})", rel.TagName, rel.AssetName));

                string zipPath = Path.Combine(InstallerEngine.GetTempDownloadDir(), rel.AssetName);
                await InstallerEngine.DownloadFileAsync(rel.DownloadUrl, zipPath, "TranslucentTB " + rel.TagName, log, progress);

                if (progress != null) progress(new ProgressReport("Распаковка TranslucentTB в " + TranslucentTbDir + "...", -1, true));
                BypassManager.StopProcessByName("TranslucentTB", log);

                await Task.Run(delegate
                {
                    string staging = Path.Combine(InstallerEngine.GetTempDownloadDir(), "ttb_extract_" + Guid.NewGuid().ToString("N"));
                    if (Directory.Exists(staging)) Directory.Delete(staging, true);
                    ZipFile.ExtractToDirectory(zipPath, staging);

                    string sourceRoot = staging;
                    var subDirs = Directory.GetDirectories(staging);
                    var topFiles = Directory.GetFiles(staging);
                    if (topFiles.Length == 0 && subDirs.Length == 1)
                    {
                        sourceRoot = subDirs[0];
                    }

                    if (!Directory.Exists(TranslucentTbDir)) Directory.CreateDirectory(TranslucentTbDir);
                    CopyDirectoryOverwrite(sourceRoot, TranslucentTbDir);

                    try { Directory.Delete(staging, true); } catch { }
                    SystemHelper.UnblockDirectory(TranslucentTbDir);
                    File.WriteAllText(TranslucentTbVerFile, rel.TagName ?? "");
                });

                string exe = FindTranslucentTbExe();
                if (File.Exists(exe))
                {
                    SystemHelper.CreateDesktopShortcut("TranslucentTB", exe, Path.GetDirectoryName(exe), "Прозрачная панель задач Windows");
                }

                log(LogLevel.Success, string.Format("TranslucentTB {0} установлен в {1}.", rel.TagName, TranslucentTbDir));
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Ошибка установки TranslucentTB: " + ex.Message);
                return false;
            }
        }

        public static bool LaunchTranslucentTb(Action<LogLevel, string> log)
        {
            string exe = FindTranslucentTbExe();
            if (!File.Exists(exe))
            {
                log(LogLevel.Warning, "TranslucentTB ещё не установлен.");
                return false;
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    WorkingDirectory = Path.GetDirectoryName(exe),
                    UseShellExecute = true
                });
                log(LogLevel.Success, "Запущен TranslucentTB.exe");
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Не удалось запустить TranslucentTB: " + ex.Message);
                return false;
            }
        }

        public static bool IsTtbAutostartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(TtbRunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        public static void SetTtbAutostart(bool enable, Action<LogLevel, string> log)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exe = FindTranslucentTbExe();
                        key.SetValue(TtbRunValueName, "\"" + exe + "\"", RegistryValueKind.String);
                        if (log != null) log(LogLevel.Success, "TranslucentTB добавлен в автозагрузку Windows.");
                    }
                    else
                    {
                        if (key.GetValue(TtbRunValueName) != null)
                        {
                            key.DeleteValue(TtbRunValueName, false);
                        }
                        if (log != null) log(LogLevel.Info, "TranslucentTB удалён из автозагрузки Windows.");
                    }
                }
            }
            catch (Exception ex)
            {
                if (log != null) log(LogLevel.Error, "Ошибка настройки автозагрузки TranslucentTB: " + ex.Message);
            }
        }

        // ==================== WINDHAWK ====================

        public static BypassState GetWindhawkState()
        {
            string[] candidates = new[]
            {
                @"C:\Program Files\Windhawk\windhawk.exe",
                @"C:\Program Files (x86)\Windhawk\windhawk.exe"
            };
            string exe = candidates.FirstOrDefault(File.Exists) ?? candidates[0];
            bool installed = File.Exists(exe);
            string dir = Path.GetDirectoryName(exe);

            return new BypassState
            {
                InstallDir = dir,
                MainFilePath = exe,
                IsInstalled = installed,
                IsRunning = BypassManager.IsProcessRunning("windhawk")
            };
        }

        public static bool LaunchWindhawk(Action<LogLevel, string> log)
        {
            var st = GetWindhawkState();
            if (!st.IsInstalled || !File.Exists(st.MainFilePath))
            {
                log(LogLevel.Warning, "Windhawk ещё не установлен.");
                return false;
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = st.MainFilePath,
                    WorkingDirectory = st.InstallDir,
                    UseShellExecute = true
                });
                log(LogLevel.Success, "Запущен Windhawk.");
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Не удалось запустить Windhawk: " + ex.Message);
                return false;
            }
        }

        // ==================== HELPERS ====================

        private static string ReadLocalVersion(string filePath)
        {
            try
            {
                if (File.Exists(filePath)) return File.ReadAllText(filePath).Trim();
            }
            catch { }
            return "";
        }

        private static void CopyDirectoryOverwrite(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(targetDir, Path.GetFileName(file));
                File.Copy(file, destFile, true);
            }
            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string destSub = Path.Combine(targetDir, Path.GetFileName(subDir));
                CopyDirectoryOverwrite(subDir, destSub);
            }
        }
    }
}
