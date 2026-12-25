using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ZenizApp
{
    public static class InstallerEngine
    {
        private static readonly HttpClient _http;

        static InstallerEngine()
        {
            // Enable TLS 1.2 & TLS 1.3 for GitHub API and HTTPS CDNs
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288 | SecurityProtocolType.Tls12;
            }
            catch
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            }

            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            _http = new HttpClient(handler);
            _http.Timeout = TimeSpan.FromMinutes(15);
            _http.DefaultRequestHeaders.Add("User-Agent", "ZenizApp/1.0 (Windows NT 10.0; Win64; x64)");
        }

        public static string GetTempDownloadDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ZenizApp_Downloads");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        public static async Task<GithubReleaseInfo> GetLatestGithubReleaseAsync(string repo, Func<string, bool> assetMatcher)
        {
            string url = string.Format("https://api.github.com/repos/{0}/releases/latest", repo);
            string json = await _http.GetStringAsync(url);

            var serializer = new JavaScriptSerializer();
            var root = serializer.Deserialize<Dictionary<string, object>>(json);

            var info = new GithubReleaseInfo
            {
                TagName = root.ContainsKey("tag_name") ? Convert.ToString(root["tag_name"]) : "",
                HtmlUrl = root.ContainsKey("html_url") ? Convert.ToString(root["html_url"]) : ("https://github.com/" + repo + "/releases"),
                PublishedAt = root.ContainsKey("published_at") ? Convert.ToString(root["published_at"]) : ""
            };

            if (root.ContainsKey("assets") && root["assets"] is System.Collections.ArrayList)
            {
                var assets = (System.Collections.ArrayList)root["assets"];
                foreach (object item in assets)
                {
                    var dict = item as Dictionary<string, object>;
                    if (dict == null) continue;
                    string name = dict.ContainsKey("name") ? Convert.ToString(dict["name"]) : "";
                    if (assetMatcher(name))
                    {
                        info.AssetName = name;
                        info.DownloadUrl = dict.ContainsKey("browser_download_url") ? Convert.ToString(dict["browser_download_url"]) : "";
                        info.AssetSize = dict.ContainsKey("size") ? Convert.ToInt64(dict["size"]) : 0;
                        break;
                    }
                }
            }

            return info;
        }

        public static async Task<string> DownloadFileAsync(
            string url,
            string destinationPath,
            string displayLabel,
            Action<LogLevel, string> log,
            Action<ProgressReport> progress)
        {
            string dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string partPath = destinationPath + ".part";
            if (File.Exists(partPath))
            {
                try { File.Delete(partPath); } catch { }
            }

            log(LogLevel.Info, string.Format("Загрузка {0}...", displayLabel));
            if (progress != null) progress(new ProgressReport("Подключение: " + displayLabel, -1, true));

            using (var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();

                long? totalBytes = response.Content.Headers.ContentLength;
                long received = 0;
                var sw = Stopwatch.StartNew();
                long lastUiUpdateMs = 0;

                using (var contentStream = await response.Content.ReadAsStreamAsync())
                using (var fileStream = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        await fileStream.WriteAsync(buffer, 0, read);
                        received += read;

                        if (progress != null && sw.ElapsedMilliseconds - lastUiUpdateMs >= 120)
                        {
                            lastUiUpdateMs = sw.ElapsedMilliseconds;
                            double speedMb = sw.Elapsed.TotalSeconds > 0.1
                                ? (received / (1024.0 * 1024.0)) / sw.Elapsed.TotalSeconds
                                : 0;

                            if (totalBytes.HasValue && totalBytes.Value > 0)
                            {
                                double pct = Math.Min(100.0, (received * 100.0) / totalBytes.Value);
                                string msg = string.Format(
                                    "Загрузка {0}: {1:0.0} / {2:0.0} МБ ({3:0.0} МБ/с)",
                                    displayLabel,
                                    received / (1024.0 * 1024.0),
                                    totalBytes.Value / (1024.0 * 1024.0),
                                    speedMb);
                                progress(new ProgressReport(msg, pct, true));
                            }
                            else
                            {
                                string msg = string.Format(
                                    "Загрузка {0}: {1:0.0} МБ ({2:0.0} МБ/с)",
                                    displayLabel,
                                    received / (1024.0 * 1024.0),
                                    speedMb);
                                progress(new ProgressReport(msg, -1, true));
                            }
                        }
                    }
                }
            }

            if (File.Exists(destinationPath))
            {
                File.Delete(destinationPath);
            }
            File.Move(partPath, destinationPath);
            SystemHelper.UnblockFile(destinationPath);

            log(LogLevel.Success, string.Format("Файл сохранён: {0}", destinationPath));
            return destinationPath;
        }

        public static Task<int> RunProcessAsync(
            string fileName,
            string arguments,
            Action<LogLevel, string> log,
            bool streamOutput,
            bool runAsAdmin)
        {
            return Task.Run(delegate
            {
                if (log != null)
                {
                    log(LogLevel.Command, string.Format("> {0} {1}", fileName, arguments));
                }

                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments ?? "",
                    UseShellExecute = !streamOutput,
                    CreateNoWindow = streamOutput
                };

                if (runAsAdmin && !streamOutput)
                {
                    psi.Verb = "runas";
                }

                if (streamOutput)
                {
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;
                }

                using (var proc = new Process())
                {
                    proc.StartInfo = psi;
                    if (streamOutput && log != null)
                    {
                        proc.OutputDataReceived += delegate (object s, DataReceivedEventArgs e)
                        {
                            if (!string.IsNullOrWhiteSpace(e.Data))
                            {
                                string line = e.Data.Trim();
                                // Filter noisy spinner lines from winget
                                if (line.Length <= 2 && (line == "-" || line == "\\" || line == "|" || line == "/")) return;
                                if (line.Contains("████████") || line.Contains("▒▒▒▒")) return;
                                log(LogLevel.Info, line);
                            }
                        };
                        proc.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e)
                        {
                            if (!string.IsNullOrWhiteSpace(e.Data))
                            {
                                log(LogLevel.Warning, e.Data.Trim());
                            }
                        };
                    }

                    proc.Start();
                    if (streamOutput)
                    {
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                    }
                    proc.WaitForExit();
                    return proc.ExitCode;
                }
            });
        }

        public static async Task<bool> InstallAppAsync(
            AppItem app,
            bool preferDirectInstaller,
            Action<LogLevel, string> log,
            Action<ProgressReport> progress)
        {
            if (app == null) return false;
            app.IsBusy = true;

            try
            {
                // Case 1: Portable / Direct single EXE (e.g., BoosterX)
                if (app.Kind == InstallKind.DirectPortableOrExe)
                {
                    string targetDir = SystemHelper.ExpandPath(app.PortableTargetDir);
                    if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
                    string targetExe = Path.Combine(targetDir, app.PortableExeName);

                    bool downloaded = false;
                    Exception primaryError = null;
                    try
                    {
                        await DownloadFileAsync(app.DirectUrl, targetExe, app.Name, log, progress);
                        downloaded = true;
                    }
                    catch (Exception ex)
                    {
                        primaryError = ex;
                    }

                    if (!downloaded)
                    {
                        if (!string.IsNullOrEmpty(app.FallbackDirectUrl))
                        {
                            log(LogLevel.Warning, "Основная ссылка недоступна (" + primaryError.Message + "), пробую зеркало...");
                            await DownloadFileAsync(app.FallbackDirectUrl, targetExe, app.Name, log, progress);
                            downloaded = true;
                        }
                        else if (primaryError != null)
                        {
                            throw primaryError;
                        }
                    }

                    if (downloaded)
                    {
                        SystemHelper.CreateDesktopShortcut(app.Name, targetExe, targetDir, app.Description);
                        log(LogLevel.Success, string.Format("{0} установлен в {1} и добавлен ярлык на рабочий стол.", app.Name, targetExe));
                        if (progress != null) progress(new ProgressReport("Запуск " + app.Name + "...", 100, true));

                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = targetExe,
                                WorkingDirectory = targetDir,
                                UseShellExecute = true
                            });
                        }
                        catch (Exception ex)
                        {
                            log(LogLevel.Warning, "Не удалось автоматически запустить " + app.Name + ": " + ex.Message);
                        }
                        return true;
                    }
                    return false;
                }

                // Case 2: WinGet first (unless user prefers direct installer or winget unavailable)
                bool useWinget = !preferDirectInstaller && !string.IsNullOrEmpty(app.WingetId) && SystemHelper.IsWingetAvailable();
                if (useWinget)
                {
                    if (progress != null) progress(new ProgressReport("Установка через WinGet: " + app.Name + "...", -1, true));
                    log(LogLevel.Info, string.Format("Установка {0} через WinGet ({1})...", app.Name, app.WingetId));

                    string args = string.Format(
                        "install --id {0} -e --accept-package-agreements --accept-source-agreements --disable-interactivity",
                        app.WingetId);
                    int code = await RunProcessAsync("winget", args, log, true, false);

                    // 0 = success, -1978335189 (0x8A15002B) = already installed & up to date
                    if (code == 0 || code == -1978335189)
                    {
                        log(LogLevel.Success, string.Format("{0}: установка через WinGet завершена успешно.", app.Name));
                        return true;
                    }

                    log(LogLevel.Warning, string.Format("WinGet вернул код {0} для {1}. Переключаюсь на прямую загрузку установщика...", code, app.Name));
                }

                // Case 3: Direct download fallback (or GitHub release for Telegram)
                string downloadUrl = app.DirectUrl;
                string fileName = app.InstallerFileName;

                if (string.IsNullOrEmpty(downloadUrl) && !string.IsNullOrEmpty(app.GithubRepo))
                {
                    if (progress != null) progress(new ProgressReport("Поиск последнего релиза " + app.Name + " на GitHub...", -1, true));
                    var rel = await GetLatestGithubReleaseAsync(app.GithubRepo, delegate (string name)
                    {
                        string lower = name.ToLowerInvariant();
                        return lower.EndsWith(".exe") &&
                               (lower.Contains("win-x64") || lower.Contains("tsetup-x64") || lower.Contains("setup"));
                    });

                    if (rel != null && !string.IsNullOrEmpty(rel.DownloadUrl))
                    {
                        downloadUrl = rel.DownloadUrl;
                        fileName = rel.AssetName;
                        log(LogLevel.Info, string.Format("Найден релиз {0} ({1})", rel.TagName, rel.AssetName));
                    }
                }

                if (string.IsNullOrEmpty(downloadUrl))
                {
                    if (!string.IsNullOrEmpty(app.HomepageUrl))
                    {
                        log(LogLevel.Warning, string.Format("Открываю официальную страницу загрузки {0}: {1}", app.Name, app.HomepageUrl));
                        SystemHelper.OpenUrl(app.HomepageUrl);
                        return true;
                    }
                    log(LogLevel.Error, "Нет доступной ссылки для загрузки " + app.Name);
                    return false;
                }

                string installerPath = Path.Combine(GetTempDownloadDir(), string.IsNullOrEmpty(fileName) ? (app.Id + "_setup.exe") : fileName);
                await DownloadFileAsync(downloadUrl, installerPath, app.Name, log, progress);

                if (installerPath.EndsWith(".img", StringComparison.OrdinalIgnoreCase))
                {
                    if (progress != null) progress(new ProgressReport("Монтирование образа " + app.Name + "...", -1, true));
                    log(LogLevel.Info, "Монтирование образа диска: " + installerPath);

                    string safePath = installerPath.Replace("'", "''");
                    string psCmd =
                        "$ErrorActionPreference = 'Stop'; " +
                        "$img = Mount-DiskImage -ImagePath '" + safePath + "' -PassThru; " +
                        "Start-Sleep -Milliseconds 700; " +
                        "$vol = ($img | Get-Volume | Select-Object -First 1); " +
                        "if ($vol -and $vol.DriveLetter) { " +
                        "$drv = $vol.DriveLetter + ':\\'; " +
                        "$setup = Join-Path $drv 'Setup.exe'; " +
                        "if (Test-Path $setup) { Write-Output ('Запуск ' + $setup); $process = Start-Process -FilePath $setup -Wait -PassThru; exit $process.ExitCode } " +
                        "else { throw 'В образе не найден Setup.exe.' } " +
                        "} else { Write-Error 'Не удалось получить букву смонтированного диска.' }";

                    int imgCode = await RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + psCmd + "\"", log, true, false);
                    if (imgCode == 3010)
                    {
                        log(LogLevel.Warning, "Для завершения установки требуется перезагрузка.");
                        return true;
                    }
                    if (imgCode == 0)
                    {
                        log(LogLevel.Success, string.Format("Установщик {0} завершил работу.", app.Name));
                        return true;
                    }
                    log(LogLevel.Warning, string.Format("Монтирование/установка {0} завершилась с кодом {1}.", app.Name, imgCode));
                    return false;
                }

                if (progress != null) progress(new ProgressReport("Запуск установщика " + app.Name + "...", 100, true));
                log(LogLevel.Info, "Запуск установщика: " + installerPath);

                int exitCode = await RunProcessAsync(installerPath, app.SilentArgs ?? "", log, false, false);
                if (exitCode == 0)
                {
                    log(LogLevel.Success, string.Format("Установщик {0} завершил работу.", app.Name));
                    return true;
                }
                else
                {
                    log(LogLevel.Warning, string.Format("Установщик {0} завершился с кодом {1}.", app.Name, exitCode));
                    return exitCode == 3010; // reboot required
                }
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, string.Format("Ошибка установки {0}: {1}", app.Name, ex.Message));
                return false;
            }
            finally
            {
                app.IsBusy = false;
            }
        }
    }
}
