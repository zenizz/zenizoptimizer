using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace ZenizApp
{
    // ==================== 1. CLEANER (CleanHelper) ====================
    public class CleanOption
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsChecked { get; set; }
        public bool IsRecycleBin { get; set; }
        public List<string> Paths { get; set; }
        public long PreviewBytes { get; set; }
        public int PreviewFiles { get; set; }

        public CleanOption()
        {
            Paths = new List<string>();
        }
    }

    public static class CleanerEngine
    {
        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        private const uint SHERB_NOCONFIRMATION = 0x00000001;
        private const uint SHERB_NOPROGRESSUI = 0x00000002;
        private const uint SHERB_NOSOUND = 0x00000004;

        public static List<CleanOption> CreateOptions()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string winDir = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";

            var list = new List<CleanOption>
            {
                new CleanOption
                {
                    Id = "temp",
                    Title = "Временные файлы Windows (Temp & Prefetch)",
                    Description = "Папки %TEMP%, C:\\Windows\\Temp и Prefetch",
                    IsChecked = true,
                    Paths = new List<string>
                    {
                        Path.GetTempPath(),
                        Path.Combine(winDir, "Temp"),
                        Path.Combine(winDir, "Prefetch")
                    }
                },
                new CleanOption
                {
                    Id = "minidumps",
                    Title = "Дампы сбоев BSOD (Minidump)",
                    Description = "Файлы аварийных дампов памяти C:\\Windows\\Minidump",
                    IsChecked = true,
                    Paths = new List<string> { Path.Combine(winDir, "Minidump") }
                },
                new CleanOption
                {
                    Id = "wer",
                    Title = "Отчёты об ошибках Windows (WER)",
                    Description = "Архивы и очереди отчётов Windows Error Reporting",
                    IsChecked = true,
                    Paths = new List<string>
                    {
                        Path.Combine(local, @"Microsoft\Windows\WER\ReportArchive"),
                        Path.Combine(local, @"Microsoft\Windows\WER\ReportQueue"),
                        Path.Combine(local, @"Microsoft\Windows\WER\Temp"),
                        Path.Combine(progData, @"Microsoft\Windows\WER\ReportArchive"),
                        Path.Combine(progData, @"Microsoft\Windows\WER\ReportQueue"),
                        Path.Combine(progData, @"Microsoft\Windows\WER\Temp")
                    }
                },
                new CleanOption
                {
                    Id = "chrome_cache",
                    Title = "Кэш Google Chrome",
                    Description = "Cache, Code Cache, GPUCache, ShaderCache (пароли и куки не трогает)",
                    IsChecked = true,
                    Paths = BuildChromiumCachePaths(Path.Combine(local, @"Google\Chrome\User Data"))
                },
                new CleanOption
                {
                    Id = "edge_cache",
                    Title = "Кэш Microsoft Edge",
                    Description = "Cache, Code Cache, GPUCache, ShaderCache (пароли и куки не трогает)",
                    IsChecked = true,
                    Paths = BuildChromiumCachePaths(Path.Combine(local, @"Microsoft\Edge\User Data"))
                },
                new CleanOption
                {
                    Id = "brave_cache",
                    Title = "Кэш Brave Browser",
                    Description = "Cache, Code Cache, GPUCache, ShaderCache",
                    IsChecked = false,
                    Paths = BuildChromiumCachePaths(Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data"))
                },
                new CleanOption
                {
                    Id = "firefox_cache",
                    Title = "Кэш Mozilla Firefox",
                    Description = "Локальный cache2 и shader-cache профилей Firefox",
                    IsChecked = false,
                    Paths = BuildFirefoxCachePaths(local, roaming)
                },
                new CleanOption
                {
                    Id = "recycle",
                    Title = "Очистить Корзину Windows",
                    Description = "Безвозвратно очищает Корзину на всех дисках",
                    IsChecked = false,
                    IsRecycleBin = true
                }
            };

            return list;
        }

        private static List<string> BuildChromiumCachePaths(string userDataRoot)
        {
            string[] rel = new[]
            {
                @"Default\Cache",
                @"Default\Code Cache",
                @"Default\GPUCache",
                @"ShaderCache",
                @"GrShaderCache\GPUCache",
                @"Default\Service Worker\CacheStorage",
                @"Default\Service Worker\ScriptCache"
            };
            var res = new List<string>();
            foreach (string r in rel) res.Add(Path.Combine(userDataRoot, r));
            return res;
        }

        private static List<string> BuildFirefoxCachePaths(string local, string roaming)
        {
            var res = new List<string>();
            string ffLocal = Path.Combine(local, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(ffLocal))
            {
                foreach (string d in Directory.GetDirectories(ffLocal))
                {
                    res.Add(Path.Combine(d, "cache2"));
                }
            }
            string ffRoam = Path.Combine(roaming, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(ffRoam))
            {
                foreach (string d in Directory.GetDirectories(ffRoam))
                {
                    res.Add(Path.Combine(d, "shader-cache"));
                }
            }
            return res;
        }

        public static Task AnalyzeAsync(List<CleanOption> options)
        {
            return Task.Run(delegate
            {
                foreach (var opt in options)
                {
                    opt.PreviewBytes = 0;
                    opt.PreviewFiles = 0;
                    if (!opt.IsChecked || opt.IsRecycleBin) continue;

                    long bytes = 0;
                    int files = 0;
                    foreach (string p in opt.Paths)
                    {
                        if (string.IsNullOrEmpty(p) || !Directory.Exists(p)) continue;
                        ScanDir(p, ref bytes, ref files);
                    }
                    opt.PreviewBytes = bytes;
                    opt.PreviewFiles = files;
                }
            });
        }

        private static void ScanDir(string dir, ref long bytes, ref int files)
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    try
                    {
                        bytes += new FileInfo(f).Length;
                        files++;
                    }
                    catch { }
                }
                foreach (string sub in Directory.GetDirectories(dir))
                {
                    ScanDir(sub, ref bytes, ref files);
                }
            }
            catch { }
        }

        public static Task<Tuple<long, int>> CleanSelectedAsync(List<CleanOption> options, Action<LogLevel, string> log)
        {
            return Task.Run(delegate
            {
                long freedBytes = 0;
                int deletedFiles = 0;

                foreach (var opt in options)
                {
                    if (!opt.IsChecked) continue;
                    if (opt.IsRecycleBin)
                    {
                        try
                        {
                            SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
                            if (log != null) log(LogLevel.Success, "Корзина Windows очищена.");
                        }
                        catch { }
                        continue;
                    }

                    long optBytes = 0;
                    int optFiles = 0;
                    foreach (string p in opt.Paths)
                    {
                        if (string.IsNullOrEmpty(p) || !Directory.Exists(p)) continue;
                        CleanDirContents(p, ref optBytes, ref optFiles);
                    }
                    freedBytes += optBytes;
                    deletedFiles += optFiles;
                    if (log != null && optFiles > 0)
                    {
                        log(LogLevel.Info, string.Format("{0}: удалено {1} файлов ({2})", opt.Title, optFiles, FormatBytes(optBytes)));
                    }
                }

                if (log != null)
                {
                    log(LogLevel.Success, string.Format("Очистка завершена: удалено {0} файлов, освобождено {1}.", deletedFiles, FormatBytes(freedBytes)));
                }
                return Tuple.Create(freedBytes, deletedFiles);
            });
        }

        private static void CleanDirContents(string dir, ref long freedBytes, ref int deletedFiles)
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    try
                    {
                        var fi = new FileInfo(f);
                        long sz = fi.Length;
                        fi.Delete();
                        freedBytes += sz;
                        deletedFiles++;
                    }
                    catch { }
                }
                foreach (string sub in Directory.GetDirectories(dir))
                {
                    CleanDirContents(sub, ref freedBytes, ref deletedFiles);
                    try { Directory.Delete(sub, false); } catch { }
                }
            }
            catch { }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes >= 1024L * 1024L * 1024L) return string.Format("{0:0.00} ГБ", bytes / (1024.0 * 1024.0 * 1024.0));
            if (bytes >= 1024L * 1024L) return string.Format("{0:0.1} МБ", bytes / (1024.0 * 1024.0));
            if (bytes >= 1024L) return string.Format("{0:0.#} КБ", bytes / 1024.0);
            return bytes + " Б";
        }
    }

    // ==================== 2. STARTUP MANAGER (StartupHelper) ====================
    public class StartupEntry
    {
        public string Name { get; set; }
        public string Command { get; set; }
        public string SourceLabel { get; set; } // HKCU Run, HKLM Run, Папка Startup...
        public bool IsRegistry { get; set; }
        public bool IsMachine { get; set; }
        public string RegistrySubKey { get; set; }
        public string FilePath { get; set; }
    }

    public static class StartupEngine
    {
        public static List<StartupEntry> GetStartupEntries()
        {
            var list = new List<StartupEntry>();

            ReadRegRun(list, Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "HKCU Run", false);
            ReadRegRun(list, Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\RunOnce", "HKCU RunOnce", false);
            ReadRegRun(list, Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\Run", "HKLM Run", true);
            ReadRegRun(list, Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\RunOnce", "HKLM RunOnce", true);
            ReadRegRun(list, Registry.LocalMachine, @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\Run", "HKLM (32-bit)", true);

            string userStartup = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Windows\Start Menu\Programs\Startup");
            string commonStartup = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                @"Microsoft\Windows\Start Menu\Programs\Startup");

            ReadFolderStartup(list, userStartup, "Папка пользователя", false);
            ReadFolderStartup(list, commonStartup, "Общая папка", true);

            return list.OrderBy(x => x.Name).ToList();
        }

        private static void ReadRegRun(List<StartupEntry> list, RegistryKey root, string subKey, string label, bool isMachine)
        {
            try
            {
                using (var key = root.OpenSubKey(subKey, false))
                {
                    if (key == null) return;
                    foreach (string name in key.GetValueNames())
                    {
                        string val = Convert.ToString(key.GetValue(name) ?? "");
                        list.Add(new StartupEntry
                        {
                            Name = name,
                            Command = val,
                            SourceLabel = label,
                            IsRegistry = true,
                            IsMachine = isMachine,
                            RegistrySubKey = subKey
                        });
                    }
                }
            }
            catch { }
        }

        private static void ReadFolderStartup(List<StartupEntry> list, string folder, string label, bool isMachine)
        {
            if (!Directory.Exists(folder)) return;
            try
            {
                foreach (string f in Directory.GetFiles(folder))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".ini") continue;
                    list.Add(new StartupEntry
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        Command = f,
                        SourceLabel = label,
                        IsRegistry = false,
                        IsMachine = isMachine,
                        FilePath = f
                    });
                }
            }
            catch { }
        }

        public static bool RemoveEntry(StartupEntry entry, Action<LogLevel, string> log)
        {
            try
            {
                if (entry.IsRegistry)
                {
                    var root = entry.IsMachine ? Registry.LocalMachine : Registry.CurrentUser;
                    using (var key = root.OpenSubKey(entry.RegistrySubKey, true))
                    {
                        if (key != null)
                        {
                            key.DeleteValue(entry.Name, false);
                            if (log != null) log(LogLevel.Success, "Удалено из автозагрузки: " + entry.Name);
                            return true;
                        }
                    }
                }
                else if (!string.IsNullOrEmpty(entry.FilePath) && File.Exists(entry.FilePath))
                {
                    File.Delete(entry.FilePath);
                    if (log != null) log(LogLevel.Success, "Удалён файл автозагрузки: " + entry.Name);
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (log != null) log(LogLevel.Error, "Ошибка удаления из автозагрузки (нужны права Admin для HKLM): " + ex.Message);
            }
            return false;
        }
    }

    // ==================== 3. UWP APPS REMOVER (UWPHelper) ====================
    public class UwpEntry
    {
        public string Name { get; set; }
        public string PackageFullName { get; set; }
        public bool IsRemovable { get; set; }
        public bool IsSelected { get; set; }
    }

    public static class UwpEngine
    {
        public static Task<List<UwpEntry>> GetUwpAppsAsync(bool includeNonRemovable)
        {
            return Task.Run(delegate
            {
                var result = new List<UwpEntry>();
                try
                {
                    string filter = includeNonRemovable
                        ? "Where-Object { -not $_.IsFramework -and -not $_.IsResourcePackage }"
                        : "Where-Object { -not $_.IsFramework -and -not $_.IsResourcePackage -and -not $_.NonRemovable }";
                    string cmd = "Get-AppxPackage | " + filter + " | Sort-Object Name | ForEach-Object { $_.Name + '|' + $_.PackageFullName + '|' + $_.NonRemovable }";

                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + cmd + "\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };

                    using (var p = Process.Start(psi))
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(20000);
                        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (string raw in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string[] parts = raw.Split('|');
                            if (parts.Length < 2) continue;
                            string name = parts[0].Trim();
                            string full = parts[1].Trim();
                            bool nonRem = parts.Length >= 3 && parts[2].Trim().Equals("True", StringComparison.OrdinalIgnoreCase);
                            if (string.IsNullOrEmpty(name) || !seen.Add(name)) continue;
                            result.Add(new UwpEntry
                            {
                                Name = name,
                                PackageFullName = full,
                                IsRemovable = !nonRem
                            });
                        }
                    }
                }
                catch { }
                return result;
            });
        }

        public static Task<int> RemovePackagesAsync(List<UwpEntry> entries, Action<LogLevel, string> log)
        {
            return Task.Run(delegate
            {
                int ok = 0;
                foreach (var e in entries)
                {
                    try
                    {
                        if (log != null) log(LogLevel.Info, "Удаление UWP: " + e.Name + "...");
                        string ps = string.Format("Remove-AppxPackage -Package '{0}' -ErrorAction Stop", e.PackageFullName.Replace("'", "''"));
                        var psi = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"",
                            UseShellExecute = false,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
                        using (var p = Process.Start(psi))
                        {
                            string err = p.StandardError.ReadToEnd();
                            p.WaitForExit(25000);
                            if (p.ExitCode == 0)
                            {
                                ok++;
                                if (log != null) log(LogLevel.Success, "Удалено UWP-приложение: " + e.Name);
                            }
                            else
                            {
                                if (log != null) log(LogLevel.Warning, "Не удалось удалить " + e.Name + ": " + err.Trim());
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (log != null) log(LogLevel.Error, "Ошибка удаления " + e.Name + ": " + ex.Message);
                    }
                }
                return ok;
            });
        }
    }

    // ==================== 4. DNS SWITCHER & PINGER (PingerHelper) ====================
    public class DnsPreset
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsAutomatic { get; set; }
        public string[] IPv4 { get; set; }
        public string[] IPv6 { get; set; }
    }

    public static class DnsPingerEngine
    {
        public static List<DnsPreset> GetPresets()
        {
            return new List<DnsPreset>
            {
                new DnsPreset { Name = "Автоматически (DHCP)", Description = "Стандартный DNS провайдера / роутера", IsAutomatic = true },
                new DnsPreset { Name = "Cloudflare (1.1.1.1)", Description = "Самый быстрый DNS, отлично подходит для Zapret", IPv4 = new[] { "1.1.1.1", "1.0.0.1" }, IPv6 = new[] { "2606:4700:4700::1111", "2606:4700:4700::1001" } },
                new DnsPreset { Name = "Google DNS (8.8.8.8)", Description = "Надёжный глобальный DNS от Google", IPv4 = new[] { "8.8.8.8", "8.8.4.4" }, IPv6 = new[] { "2001:4860:4860::8888", "2001:4860:4860::8844" } },
                new DnsPreset { Name = "Quad9 (9.9.9.9)", Description = "Защищённый DNS с блокировкой вредоносных доменов", IPv4 = new[] { "9.9.9.9", "149.112.112.112" }, IPv6 = new[] { "2620:fe::fe", "2620:fe::9" } },
                new DnsPreset { Name = "AdGuard DNS (94.140.14.14)", Description = "Блокировка рекламы и трекеров на уровне DNS", IPv4 = new[] { "94.140.14.14", "94.140.15.15" }, IPv6 = new[] { "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" } },
                new DnsPreset { Name = "OpenDNS (208.67.222.222)", Description = "Классический быстрый DNS от Cisco", IPv4 = new[] { "208.67.222.222", "208.67.220.220" }, IPv6 = new[] { "2620:119:35::35", "2620:119:53::53" } },
                new DnsPreset { Name = "Alternate DNS (76.76.19.19)", Description = "DNS с фильтрацией рекламы", IPv4 = new[] { "76.76.19.19", "76.223.122.150" }, IPv6 = new[] { "2602:fcbc::ad", "2602:fcbc:2::ad" } }
            };
        }

        public static List<NetworkInterface> GetActiveAdapters()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(a => a.OperationalStatus == OperationalStatus.Up &&
                                (a.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                                 a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) &&
                                a.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
                    .ToList();
            }
            catch
            {
                return new List<NetworkInterface>();
            }
        }

        public static string GetCurrentDnsSummary(NetworkInterface nic)
        {
            if (nic == null) return "—";
            try
            {
                var ips = nic.GetIPProperties().DnsAddresses
                    .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork)
                    .Select(ip => ip.ToString())
                    .ToList();
                return ips.Count > 0 ? string.Join(", ", ips) : "DHCP (авто)";
            }
            catch { return "—"; }
        }

        public static Task<bool> ApplyDnsPresetAsync(List<string> adapterNames, DnsPreset preset, Action<LogLevel, string> log)
        {
            return Task.Run(delegate
            {
                if (!SystemHelper.IsAdministrator())
                {
                    if (log != null) log(LogLevel.Warning, "Для смены DNS требуются права администратора.");
                    return false;
                }
                foreach (string nic in adapterNames)
                {
                    string qNic = "\"" + nic + "\"";
                    if (preset.IsAutomatic)
                    {
                        RunNetsh("interface ipv4 set dnsservers " + qNic + " dhcp");
                        RunNetsh("interface ipv6 set dnsservers " + qNic + " dhcp");
                    }
                    else
                    {
                        RunNetsh(string.Format("interface ipv4 set dnsservers {0} static {1} primary", qNic, preset.IPv4[0]));
                        if (preset.IPv4.Length > 1)
                            RunNetsh(string.Format("interface ipv4 add dnsservers {0} {1} index=2", qNic, preset.IPv4[1]));

                        if (preset.IPv6 != null && preset.IPv6.Length > 0)
                        {
                            RunNetsh(string.Format("interface ipv6 set dnsservers {0} static {1} primary", qNic, preset.IPv6[0]));
                            if (preset.IPv6.Length > 1)
                                RunNetsh(string.Format("interface ipv6 add dnsservers {0} {1} index=2", qNic, preset.IPv6[1]));
                        }
                    }
                    if (log != null) log(LogLevel.Success, string.Format("DNS [{0}] применён для адаптера: {1}", preset.Name, nic));
                }
                RunCmdSimple("ipconfig", "/flushdns");
                return true;
            });
        }

        public static Task<string> PingHostAsync(string host, int count)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrWhiteSpace(host)) return "Укажите домен или IP-адрес.";
                var sb = new StringBuilder();
                try
                {
                    var addrs = Dns.GetHostAddresses(host.Trim());
                    var ipv4 = addrs.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? addrs.FirstOrDefault();
                    if (ipv4 == null) return "Не удалось разрешить адрес: " + host;

                    sb.AppendLine(string.Format("Пинг {0} [{1}] ({2} пакетов):", host.Trim(), ipv4, count));
                    var times = new List<long>();
                    using (var ping = new Ping())
                    {
                        for (int i = 1; i <= count; i++)
                        {
                            var reply = ping.Send(ipv4, 2500);
                            if (reply != null && reply.Status == IPStatus.Success)
                            {
                                times.Add(reply.RoundtripTime);
                                sb.AppendLine(string.Format("  #{0}: ответ от {1} — {2} мс (TTL={3})",
                                    i, reply.Address, reply.RoundtripTime, reply.Options != null ? reply.Options.Ttl : 0));
                            }
                            else
                            {
                                sb.AppendLine(string.Format("  #{0}: превышен интервал ({1})", i, reply != null ? reply.Status.ToString() : "Error"));
                            }
                        }
                    }

                    if (times.Count > 0)
                    {
                        sb.AppendLine(string.Format("Итого: получено {0}/{1}  •  мин: {2} мс  •  средн: {3:0.#} мс  •  макс: {4} мс",
                            times.Count, count, times.Min(), times.Average(), times.Max()));
                    }
                    else
                    {
                        sb.AppendLine("Потеря пакетов 100% — хост не отвечает на ICMP.");
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine("Ошибка: " + ex.Message);
                }
                return sb.ToString().TrimEnd();
            });
        }

        private static void RunNetsh(string args)
        {
            RunCmdSimple("netsh", args);
        }

        private static void RunCmdSimple(string file, string args)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = file,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(8000);
                }
            }
            catch { }
        }
    }

    // ==================== 5. REGISTRY FIXER (MainForm.Registry.cs) ====================
    public class RegistryFixItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsBlocked { get; set; }
        public bool IsSelected { get; set; }
        public Func<bool> CheckBlocked { get; set; }
        public Action Restore { get; set; }
    }

    public static class RegistryFixEngine
    {
        private const string ExplorerPol = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        private const string SystemPol = @"Software\Microsoft\Windows\CurrentVersion\Policies\System";
        private const string CmdPol = @"Software\Policies\Microsoft\Windows\System";

        public static List<RegistryFixItem> CreateItems()
        {
            return new List<RegistryFixItem>
            {
                MakePolicyFix("taskmgr", "Диспетчер задач", "Разблокирует Диспетчер задач (Ctrl+Shift+Esc), если он отключён политикой.", SystemPol, "DisableTaskMgr"),
                MakePolicyFix("cmd", "Командная строка (CMD)", "Возвращает доступ к cmd.exe и запуску .bat-скриптов.", CmdPol, "DisableCMD"),
                MakePolicyFix("control", "Панель управления и Параметры", "Восстанавливает доступ к Панели управления Windows.", ExplorerPol, "NoControlPanel"),
                MakePolicyFix("folderopt", "Параметры папок", "Возвращает окно «Параметры проводника».", ExplorerPol, "NoFolderOptions"),
                MakePolicyFix("run", "Диалог «Выполнить» (Win+R)", "Восстанавливает запуск команд через Win+R.", ExplorerPol, "NoRun"),
                MakePolicyFix("ctxmenu", "Контекстное меню ПКМ", "Возвращает меню правой кнопки мыши на рабочем столе и в Проводнике.", ExplorerPol, "NoViewContextMenu"),
                MakePolicyFix("regedit", "Редактор реестра (Regedit)", "Разблокирует открытие regedit.exe.", SystemPol, "DisableRegistryTools"),
                new RegistryFixItem
                {
                    Id = "firewall",
                    Title = "Брандмауэр Windows",
                    Description = "Включает Windows Defender Firewall обратно для профилей сети.",
                    CheckBlocked = delegate
                    {
                        try
                        {
                            foreach (string prof in new[] { "StandardProfile", "PublicProfile" })
                            {
                                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + prof))
                                {
                                    if (k == null) continue;
                                    object v = k.GetValue("EnableFirewall");
                                    if (v != null && Convert.ToInt32(v) == 0) return true;
                                }
                            }
                        }
                        catch { }
                        return false;
                    },
                    Restore = delegate
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "netsh",
                            Arguments = "advfirewall set allprofiles state on",
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        using (var p = Process.Start(psi)) { if (p != null) p.WaitForExit(8000); }
                    }
                }
            };
        }

        private static RegistryFixItem MakePolicyFix(string id, string title, string desc, string subKey, string valName)
        {
            return new RegistryFixItem
            {
                Id = id,
                Title = title,
                Description = desc,
                CheckBlocked = delegate
                {
                    return IsPolicyNonZero(Registry.CurrentUser, subKey, valName) ||
                           IsPolicyNonZero(Registry.LocalMachine, subKey, valName);
                },
                Restore = delegate
                {
                    DeleteValSafe(Registry.CurrentUser, subKey, valName);
                    if (SystemHelper.IsAdministrator()) DeleteValSafe(Registry.LocalMachine, subKey, valName);
                }
            };
        }

        private static bool IsPolicyNonZero(RegistryKey root, string subKey, string name)
        {
            try
            {
                using (var k = root.OpenSubKey(subKey, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(name);
                    return v != null && Convert.ToInt32(v) != 0;
                }
            }
            catch { return false; }
        }

        private static void DeleteValSafe(RegistryKey root, string subKey, string name)
        {
            try
            {
                using (var k = root.OpenSubKey(subKey, true))
                {
                    if (k != null) k.DeleteValue(name, false);
                }
            }
            catch { }
        }

        public static void RefreshStates(List<RegistryFixItem> items)
        {
            foreach (var it in items)
            {
                try { it.IsBlocked = it.CheckBlocked != null && it.CheckBlocked(); }
                catch { it.IsBlocked = false; }
            }
        }
    }

    // ==================== 6. HOSTS EDITOR (HostsHelper) ====================
    public static class HostsEngine
    {
        public static readonly string HostsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            @"drivers\etc\hosts");

        private const string DefaultHostsContent =
            "# Copyright (c) 1993-2009 Microsoft Corp.\r\n" +
            "# Default Windows HOSTS file restored by ZenizApp\r\n" +
            "#\r\n" +
            "# 127.0.0.1       localhost\r\n" +
            "# ::1             localhost\r\n";

        public static string ReadHosts()
        {
            try
            {
                if (!File.Exists(HostsFilePath)) return DefaultHostsContent;
                return File.ReadAllText(HostsFilePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                return "# Ошибка чтения файла hosts: " + ex.Message;
            }
        }

        public static bool SaveHosts(string content, Action<LogLevel, string> log)
        {
            if (!SystemHelper.IsAdministrator())
            {
                if (log != null) log(LogLevel.Warning, "Для сохранения файла HOSTS требуются права администратора.");
                return false;
            }
            try
            {
                if (File.Exists(HostsFilePath))
                {
                    var fi = new FileInfo(HostsFilePath);
                    if (fi.IsReadOnly) fi.IsReadOnly = false;
                }
                string dir = Path.GetDirectoryName(HostsFilePath);
                string tmp = Path.Combine(dir, ".hosts." + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(tmp, content ?? "", new UTF8Encoding(false));
                if (File.Exists(HostsFilePath)) File.Replace(tmp, HostsFilePath, null);
                else File.Move(tmp, HostsFilePath);

                if (log != null) log(LogLevel.Success, "Файл HOSTS успешно сохранён.");
                return true;
            }
            catch (Exception ex)
            {
                if (log != null) log(LogLevel.Error, "Не удалось сохранить HOSTS: " + ex.Message);
                return false;
            }
        }

        public static bool RestoreDefault(Action<LogLevel, string> log)
        {
            return SaveHosts(DefaultHostsContent, log);
        }
    }
}
