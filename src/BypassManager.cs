using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace ZenizApp
{
    public static class BypassManager
    {
        public const string TgProxyRepo = "Flowseal/tg-ws-proxy";
        public const string TgProxyDir = @"C:\Tools\tg-ws-proxy";
        public const string TgProxyExe = @"C:\Tools\tg-ws-proxy\TgWsProxy.exe";
        public const string TgProxyVerFile = @"C:\Tools\tg-ws-proxy\version.txt";
        private const string TgRunValueName = "ZenizApp_TgWsProxy";

        public const string ZapretRepo = "Flowseal/zapret-discord-youtube";
        public const string ZapretDir = @"C:\zapret";
        public const string ZapretVerFile = @"C:\zapret\version.txt";

        public const string AgUnlockerRepo = "confeden/Antigravity";
        public static string AgUnlockerDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Programs\AI Unlocker");
            }
        }
        public static string AgUnlockerExe
        {
            get { return Path.Combine(AgUnlockerDir, "ag_unlocker.exe"); }
        }

        public static BypassState GetTgProxyState()
        {
            var st = new BypassState
            {
                InstallDir = TgProxyDir,
                MainFilePath = TgProxyExe,
                IsInstalled = File.Exists(TgProxyExe),
                LocalVersion = ReadLocalVersion(TgProxyVerFile),
                AutostartEnabled = IsTgAutostartEnabled(),
                IsRunning = IsProcessRunning("TgWsProxy")
            };
            return st;
        }

        public static BypassState GetZapretState()
        {
            var st = new BypassState
            {
                InstallDir = ZapretDir,
                MainFilePath = Path.Combine(ZapretDir, "service.bat"),
                LocalVersion = ReadLocalVersion(ZapretVerFile),
                IsRunning = IsProcessRunning("winws")
            };

            if (Directory.Exists(ZapretDir))
            {
                var bats = Directory.GetFiles(ZapretDir, "*.bat", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .Where(delegate (string n)
                    {
                        string low = n.ToLowerInvariant();
                        return low.StartsWith("general") || low.StartsWith("discord") || low.Contains("alt");
                    })
                    .OrderBy(n => n)
                    .ToList();

                st.AvailablePresets = bats;
                st.IsInstalled = bats.Count > 0 || File.Exists(Path.Combine(ZapretDir, "service.bat"));
            }

            return st;
        }

        public static BypassState GetAgUnlockerState()
        {
            string dir = AgUnlockerDir;
            string exe = AgUnlockerExe;
            string regVer = "";

            try
            {
                RegistryKey[] roots = new[] { Registry.CurrentUser, Registry.LocalMachine };
                string[] paths = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AI.Unlocker_is1",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\AI.Unlocker_is1"
                };

                foreach (var root in roots)
                {
                    foreach (string sub in paths)
                    {
                        using (var key = root.OpenSubKey(sub, false))
                        {
                            if (key == null) continue;
                            string loc = key.GetValue("InstallLocation") as string;
                            string dv = key.GetValue("DisplayVersion") as string;
                            if (!string.IsNullOrWhiteSpace(loc))
                            {
                                string candidate = Path.Combine(loc.Trim(), "ag_unlocker.exe");
                                if (File.Exists(candidate))
                                {
                                    dir = loc.Trim().TrimEnd('\\');
                                    exe = candidate;
                                }
                            }
                            if (!string.IsNullOrWhiteSpace(dv) && string.IsNullOrEmpty(regVer))
                            {
                                regVer = dv.Trim();
                            }
                        }
                    }
                }
            }
            catch { }

            bool installed = File.Exists(exe);
            string localVer = ReadLocalVersion(Path.Combine(dir, "version.txt"));
            if (string.IsNullOrEmpty(localVer) && !string.IsNullOrEmpty(regVer))
            {
                localVer = regVer.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? regVer : ("v" + regVer);
            }
            if (string.IsNullOrEmpty(localVer) && installed)
            {
                try
                {
                    var fvi = FileVersionInfo.GetVersionInfo(exe);
                    string fv = !string.IsNullOrWhiteSpace(fvi.ProductVersion) ? fvi.ProductVersion.Trim() : (fvi.FileVersion ?? "").Trim();
                    if (!string.IsNullOrEmpty(fv))
                        localVer = fv.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? fv : ("v" + fv);
                }
                catch { }
            }

            return new BypassState
            {
                InstallDir = dir,
                MainFilePath = exe,
                IsInstalled = installed,
                LocalVersion = localVer,
                IsRunning = IsProcessRunning("ag_unlocker")
            };
        }

        public static async Task<GithubReleaseInfo> FetchTgProxyLatestAsync()
        {
            bool isArm64 = string.Equals(
                Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE"),
                "ARM64",
                StringComparison.OrdinalIgnoreCase);

            var rel = await InstallerEngine.GetLatestGithubReleaseAsync(TgProxyRepo, delegate (string name)
            {
                if (isArm64 && name.Equals("TgWsProxy_windows_arm64.exe", StringComparison.OrdinalIgnoreCase))
                    return true;
                return name.Equals("TgWsProxy_windows.exe", StringComparison.OrdinalIgnoreCase);
            });

            if (rel != null && string.IsNullOrEmpty(rel.DownloadUrl))
            {
                // Broader fallback match if upstream ever renames asset
                rel = await InstallerEngine.GetLatestGithubReleaseAsync(TgProxyRepo, delegate (string name)
                {
                    string l = name.ToLowerInvariant();
                    return l.EndsWith(".exe") && l.Contains("windows") && !l.Contains("_7_");
                });
            }
            return rel;
        }

        public static async Task<GithubReleaseInfo> FetchZapretLatestAsync()
        {
            return await InstallerEngine.GetLatestGithubReleaseAsync(ZapretRepo, delegate (string name)
            {
                return name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            });
        }

        public static async Task<GithubReleaseInfo> FetchAgUnlockerLatestAsync()
        {
            var rel = await InstallerEngine.GetLatestGithubReleaseAsync(AgUnlockerRepo, delegate (string name)
            {
                string l = name.ToLowerInvariant();
                return l.EndsWith(".exe") && (l.Contains("ai_unlocker") || l.Contains("setup"));
            });

            if (rel != null && string.IsNullOrEmpty(rel.DownloadUrl))
            {
                rel = await InstallerEngine.GetLatestGithubReleaseAsync(AgUnlockerRepo, delegate (string name)
                {
                    return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
                });
            }
            return rel;
        }

        public static async Task<bool> InstallOrUpdateTgProxyAsync(
            Action<LogLevel, string> log,
            Action<ProgressReport> progress)
        {
            try
            {
                if (progress != null) progress(new ProgressReport("Запрос последнего релиза tg-ws-proxy на GitHub...", -1, true));
                var rel = await FetchTgProxyLatestAsync();
                if (rel == null || string.IsNullOrEmpty(rel.DownloadUrl))
                {
                    log(LogLevel.Error, "Не удалось найти Windows-сборку в релизах " + TgProxyRepo);
                    return false;
                }

                log(LogLevel.Info, string.Format("Найден релиз tg-ws-proxy {0} ({1})", rel.TagName, rel.AssetName));

                // Stop running instance before replacing exe
                StopProcessByName("TgWsProxy", log);

                if (!Directory.Exists(TgProxyDir)) Directory.CreateDirectory(TgProxyDir);
                await InstallerEngine.DownloadFileAsync(rel.DownloadUrl, TgProxyExe, "tg-ws-proxy " + rel.TagName, log, progress);

                File.WriteAllText(TgProxyVerFile, rel.TagName ?? "");
                SystemHelper.UnblockFile(TgProxyExe);
                SystemHelper.CreateDesktopShortcut("TG WS Proxy", TgProxyExe, TgProxyDir, "Telegram WebSocket Proxy (Flowseal)");

                log(LogLevel.Success, string.Format("tg-ws-proxy {0} установлен в {1} (ярлык создан на рабочем столе).", rel.TagName, TgProxyExe));
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Ошибка установки tg-ws-proxy: " + ex.Message);
                return false;
            }
        }

        public static async Task<bool> InstallOrUpdateZapretAsync(
            Action<LogLevel, string> log,
            Action<ProgressReport> progress)
        {
            try
            {
                if (progress != null) progress(new ProgressReport("Запрос последнего релиза zapret-discord-youtube на GitHub...", -1, true));
                var rel = await FetchZapretLatestAsync();
                if (rel == null || string.IsNullOrEmpty(rel.DownloadUrl))
                {
                    log(LogLevel.Error, "Не удалось найти ZIP-архив в релизах " + ZapretRepo);
                    return false;
                }

                log(LogLevel.Info, string.Format("Найден релиз zapret-discord-youtube {0} ({1})", rel.TagName, rel.AssetName));

                string zipPath = Path.Combine(InstallerEngine.GetTempDownloadDir(), rel.AssetName);
                await InstallerEngine.DownloadFileAsync(rel.DownloadUrl, zipPath, "zapret " + rel.TagName, log, progress);

                if (progress != null) progress(new ProgressReport("Распаковка zapret в " + ZapretDir + "...", -1, true));
                StopProcessByName("winws", log);

                await Task.Run(delegate
                {
                    string staging = Path.Combine(InstallerEngine.GetTempDownloadDir(), "zapret_extract_" + Guid.NewGuid().ToString("N"));
                    if (Directory.Exists(staging)) Directory.Delete(staging, true);
                    ZipFile.ExtractToDirectory(zipPath, staging);

                    // If zip extracted into a single inner folder, unwrap it
                    string sourceRoot = staging;
                    var subDirs = Directory.GetDirectories(staging);
                    var topFiles = Directory.GetFiles(staging);
                    if (topFiles.Length == 0 && subDirs.Length == 1)
                    {
                        sourceRoot = subDirs[0];
                    }

                    if (!Directory.Exists(ZapretDir)) Directory.CreateDirectory(ZapretDir);
                    CopyDirectoryOverwrite(sourceRoot, ZapretDir);

                    try { Directory.Delete(staging, true); } catch { }
                    SystemHelper.UnblockDirectory(ZapretDir);
                    File.WriteAllText(ZapretVerFile, rel.TagName ?? "");
                });

                log(LogLevel.Success, string.Format("zapret-discord-youtube {0} распакован в {1} (без кириллицы, файлы разблокированы).", rel.TagName, ZapretDir));
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Ошибка установки zapret-discord-youtube: " + ex.Message);
                return false;
            }
        }

        public static async Task<bool> InstallOrUpdateAgUnlockerAsync(
            Action<LogLevel, string> log,
            Action<ProgressReport> progress)
        {
            try
            {
                if (progress != null) progress(new ProgressReport("Запрос последнего релиза AI Unlocker на GitHub...", -1, true));
                var rel = await FetchAgUnlockerLatestAsync();
                if (rel == null || string.IsNullOrEmpty(rel.DownloadUrl))
                {
                    log(LogLevel.Error, "Не удалось найти Windows-установщик (.exe) в релизах " + AgUnlockerRepo);
                    return false;
                }

                log(LogLevel.Info, string.Format("Найден релиз AI Unlocker {0} ({1})", rel.TagName, rel.AssetName));

                string installerPath = Path.Combine(InstallerEngine.GetTempDownloadDir(), rel.AssetName);
                await InstallerEngine.DownloadFileAsync(rel.DownloadUrl, installerPath, "AI Unlocker " + rel.TagName, log, progress);

                StopProcessByName("ag_unlocker", log);

                if (progress != null) progress(new ProgressReport("Установка AI Unlocker " + rel.TagName + "...", -1, true));
                int exitCode = await InstallerEngine.RunProcessAsync(
                    installerPath,
                    "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART",
                    log,
                    false,
                    false);

                var st = GetAgUnlockerState();
                if (Directory.Exists(st.InstallDir))
                {
                    try { File.WriteAllText(Path.Combine(st.InstallDir, "version.txt"), rel.TagName ?? ""); } catch { }
                    SystemHelper.UnblockDirectory(st.InstallDir);
                }

                if (exitCode == 0 || st.IsInstalled)
                {
                    log(LogLevel.Success, string.Format("AI Unlocker {0} установлен в {1}.", rel.TagName, st.InstallDir));
                    return true;
                }

                log(LogLevel.Warning, string.Format("Установщик AI Unlocker завершился с кодом {0}.", exitCode));
                return false;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Ошибка установки AI Unlocker: " + ex.Message);
                return false;
            }
        }

        public static bool LaunchAgUnlocker(Action<LogLevel, string> log)
        {
            var st = GetAgUnlockerState();
            if (!st.IsInstalled || !File.Exists(st.MainFilePath))
            {
                log(LogLevel.Warning, "AI Unlocker ещё не установлен.");
                return false;
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = st.MainFilePath,
                    WorkingDirectory = st.InstallDir,
                    UseShellExecute = true,
                    Verb = "runas"
                });
                log(LogLevel.Success, "Запущен AI Unlocker (ag_unlocker.exe с правами администратора).");
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Не удалось запустить AI Unlocker: " + ex.Message);
                return false;
            }
        }

        public static bool LaunchTgProxy(Action<LogLevel, string> log)
        {
            if (!File.Exists(TgProxyExe))
            {
                log(LogLevel.Warning, "tg-ws-proxy ещё не установлен.");
                return false;
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = TgProxyExe,
                    WorkingDirectory = TgProxyDir,
                    UseShellExecute = true
                });
                log(LogLevel.Success, "Запущен TgWsProxy.exe");
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Не удалось запустить tg-ws-proxy: " + ex.Message);
                return false;
            }
        }

        public static bool LaunchZapretBat(string batFileName, Action<LogLevel, string> log)
        {
            string fullPath = Path.Combine(ZapretDir, batFileName);
            if (!File.Exists(fullPath))
            {
                log(LogLevel.Warning, "Файл не найден: " + fullPath);
                return false;
            }
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fullPath,
                    WorkingDirectory = ZapretDir,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                log(LogLevel.Success, "Запущен " + batFileName + " (с правами администратора).");
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "Не удалось запустить " + batFileName + ": " + ex.Message);
                return false;
            }
        }

        public static void StopProcessByName(string procName, Action<LogLevel, string> log)
        {
            try
            {
                var procs = Process.GetProcessesByName(procName);
                foreach (var p in procs)
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(2000);
                        if (log != null) log(LogLevel.Info, "Остановлен процесс " + procName + " (PID " + p.Id + ")");
                    }
                    catch { }
                }
            }
            catch { }
        }

        public static bool IsProcessRunning(string procName)
        {
            try
            {
                return Process.GetProcessesByName(procName).Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsTgAutostartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(TgRunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        public static void SetTgAutostart(bool enable, Action<LogLevel, string> log)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(TgRunValueName, "\"" + TgProxyExe + "\"", RegistryValueKind.String);
                        if (log != null) log(LogLevel.Success, "tg-ws-proxy добавлен в автозагрузку Windows.");
                    }
                    else
                    {
                        if (key.GetValue(TgRunValueName) != null)
                        {
                            key.DeleteValue(TgRunValueName, false);
                        }
                        if (log != null) log(LogLevel.Info, "tg-ws-proxy удалён из автозагрузки Windows.");
                    }
                }
            }
            catch (Exception ex)
            {
                if (log != null) log(LogLevel.Error, "Ошибка настройки автозагрузки: " + ex.Message);
            }
        }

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
