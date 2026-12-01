using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace ZenizApp
{
    public static class AppCatalog
    {
        public static List<AppItem> CreateDefaultApps()
        {
            return new List<AppItem>
            {
                new AppItem
                {
                    Id = "telegram",
                    Name = "Telegram Desktop",
                    Category = "Общение",
                    Description = "Быстрый мессенджер для ПК. При недоступности telegram.org скачивает официальный релиз с GitHub.",
                    BadgeText = "WinGet + GitHub",
                    AccentColor = "#29B6F6",
                    IconData = "M20.665,3.717L2.935,10.554C1.725,11.04 1.732,11.715 2.713,12.016L7.265,13.436L17.797,6.791C18.295,6.488 18.75,6.651 18.376,6.983L9.843,14.684H9.841L9.843,14.685L9.529,19.377C9.989,19.377 10.192,19.166 10.45,18.917L12.661,16.767L17.26,20.164C18.108,20.631 18.717,20.391 18.928,19.379L21.947,5.151C22.256,3.912 21.474,3.351 20.665,3.717Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "Telegram.TelegramDesktop",
                    GithubRepo = "telegramdesktop/tdesktop",
                    InstallerFileName = "TelegramSetup.exe",
                    HomepageUrl = "https://github.com/telegramdesktop/tdesktop/releases",
                    DetectRegistryKeywords = new[] { "Telegram Desktop" },
                    DetectPaths = new[]
                    {
                        @"%APPDATA%\Telegram Desktop\Telegram.exe",
                        @"%LOCALAPPDATA%\Programs\Telegram Desktop\Telegram.exe"
                    }
                },
                new AppItem
                {
                    Id = "discord",
                    Name = "Discord",
                    Category = "Общение",
                    Description = "Голосовой и текстовый чат для игр и сообществ. Рекомендуется в связке с Zapret.",
                    BadgeText = "WinGet + Direct",
                    AccentColor = "#5865F2",
                    IconData = "M19.27,5.33C17.94,4.71 16.5,4.26 15,4A0.09,0.09 0 0,0 14.91,4.04C14.72,4.37 14.52,4.8 14.38,5.14C12.79,4.9 11.21,4.9 9.65,5.14C9.51,4.79 9.3,4.37 9.11,4.04A0.09,0.09 0 0,0 9.02,4C7.52,4.26 6.08,4.71 4.75,5.33A0.08,0.08 0 0,0 4.71,5.36C1.99,9.43 1.24,13.4 1.61,17.32A0.1,0.1 0 0,0 1.65,17.39C3.43,18.7 5.15,19.49 6.84,20.02A0.1,0.1 0 0,0 6.95,19.98C7.35,19.43 7.71,18.85 8.01,18.24A0.09,0.09 0 0,0 7.96,18.11C7.39,17.89 6.85,17.63 6.33,17.33A0.09,0.09 0 0,1 6.32,17.18C6.43,17.1 6.54,17.01 6.64,16.92A0.09,0.09 0 0,1 6.74,16.91C10.16,18.47 13.86,18.47 17.24,16.91A0.09,0.09 0 0,1 17.34,16.92C17.44,17.01 17.55,17.1 17.66,17.18A0.09,0.09 0 0,1 17.65,17.33C17.13,17.64 16.59,17.89 16.02,18.11A0.09,0.09 0 0,0 15.97,18.24C16.28,18.85 16.64,19.43 17.03,19.98A0.1,0.1 0 0,0 17.14,20.02C18.84,19.49 20.56,18.7 22.34,17.39A0.1,0.1 0 0,0 22.38,17.32C22.82,12.78 21.64,8.85 19.31,5.36A0.07,0.07 0 0,0 19.27,5.33ZM8.68,14.81C7.66,14.81 6.82,13.87 6.82,12.72C6.82,11.57 7.64,10.63 8.68,10.63C9.73,10.63 10.56,11.58 10.54,12.72C10.54,13.87 9.72,14.81 8.68,14.81ZM15.32,14.81C14.3,14.81 13.46,13.87 13.46,12.72C13.46,11.57 14.28,10.63 15.32,10.63C16.37,10.63 17.2,11.58 17.18,12.72C17.18,13.87 16.37,14.81 15.32,14.81Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "Discord.Discord",
                    DirectUrl = "https://discord.com/api/downloads/distributions/app/installers/latest?channel=stable&platform=win&arch=x64",
                    InstallerFileName = "DiscordSetup.exe",
                    HomepageUrl = "https://discord.com/download",
                    DetectRegistryKeywords = new[] { "Discord" },
                    DetectPaths = new[]
                    {
                        @"%LOCALAPPDATA%\Discord\Update.exe"
                    }
                },
                new AppItem
                {
                    Id = "steam",
                    Name = "Steam",
                    Category = "Игры",
                    Description = "Игровая платформа Valve: библиотека игр, мастерская, друзья и оверлей.",
                    BadgeText = "WinGet + Direct",
                    AccentColor = "#38BDF8",
                    IconData = "M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22C7.4,22 3.55,18.92 2.36,14.73L6.19,16.31C6.45,17.6 7.6,18.58 8.97,18.58C10.53,18.58 11.8,17.31 11.8,15.75V15.62L15.2,13.19H15.28C17.36,13.19 19.05,11.5 19.05,9.42C19.05,7.34 17.36,5.65 15.28,5.65C13.2,5.65 11.5,7.34 11.5,9.42V9.47L9.13,12.93L8.97,12.92C8.38,12.92 7.83,13.1 7.38,13.41L2,11.2C2.43,6.05 6.73,2 12,2M15.28,7.53C16.32,7.53 17.16,8.38 17.16,9.42C17.16,10.46 16.32,11.3 15.28,11.3C14.24,11.3 13.4,10.46 13.4,9.42C13.4,8.38 14.24,7.53 15.28,7.53M8.97,14.34C9.75,14.34 10.38,14.97 10.38,15.75C10.38,16.53 9.75,17.16 8.97,17.16C8.19,17.16 7.56,16.53 7.56,15.75C7.56,14.97 8.19,14.34 8.97,14.34Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "Valve.Steam",
                    DirectUrl = "https://cdn.fastly.steamstatic.com/client/installer/SteamSetup.exe",
                    InstallerFileName = "SteamSetup.exe",
                    HomepageUrl = "https://store.steampowered.com/about/",
                    DetectRegistryKeywords = new[] { "Steam" },
                    DetectPaths = new[]
                    {
                        @"C:\Program Files (x86)\Steam\steam.exe",
                        @"C:\Program Files\Steam\steam.exe"
                    }
                },
                new AppItem
                {
                    Id = "chrome",
                    Name = "Google Chrome",
                    Category = "Браузер",
                    Description = "Быстрый браузер от Google с поддержкой расширений и DoH (Secure DNS).",
                    BadgeText = "WinGet + Direct",
                    AccentColor = "#FBBF24",
                    IconData = "M12,20L15.46,14H15.45C15.79,13.4 16,12.73 16,12C16,10.8 15.46,9.73 14.62,9H19.41C19.79,9.93 20,10.94 20,12A8,8 0 0,1 12,20M4,12C4,10.54 4.39,9.18 5.07,8L8.54,14H8.55C9.24,15.19 10.5,16 12,16C12.45,16 12.88,15.91 13.29,15.77L10.89,19.91C7,19.37 4,16.04 4,12M15,12A3,3 0 0,1 12,15A3,3 0 0,1 9,12A3,3 0 0,1 12,9A3,3 0 0,1 15,12M12,4C14.96,4 17.54,5.61 18.92,8H12C10.06,8 8.45,9.38 8.08,11.21L5.7,7.08C7.16,5.21 9.44,4 12,4M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "Google.Chrome",
                    DirectUrl = "https://dl.google.com/chrome/install/latest/chrome_installer.exe",
                    InstallerFileName = "ChromeSetup.exe",
                    HomepageUrl = "https://www.google.com/chrome/",
                    DetectRegistryKeywords = new[] { "Google Chrome" },
                    DetectPaths = new[]
                    {
                        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                        @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
                        @"%LOCALAPPDATA%\Google\Chrome\Application\chrome.exe"
                    }
                },
                new AppItem
                {
                    Id = "faceit-ac",
                    Name = "FACEIT Anti-Cheat",
                    Category = "Игры",
                    Description = "Официальный античит-клиент FACEIT для соревновательных матчей в CS2 и других играх.",
                    BadgeText = "WinGet + Direct",
                    AccentColor = "#FF5500",
                    IconData = "M12,1L3,5V11C3,16.55 6.84,21.74 12,23C17.16,21.74 21,16.55 21,11V5L12,1M12,7C13.4,7 14.8,8.1 14.8,9.5V11C15.4,11 16,11.6 16,12.3V15.8C16,16.4 15.4,17 14.7,17H9.2C8.6,17 8,16.4 8,15.7V12.2C8,11.6 8.6,11 9.2,11V9.5C9.2,8.1 10.6,7 12,7M12,8.2C11.2,8.2 10.5,8.7 10.5,9.5V11H13.5V9.5C13.5,8.7 12.8,8.2 12,8.2Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "FACEITLTD.FACEITAC",
                    DirectUrl = "https://anticheat-client.faceit-cdn.net/FACEITInstaller_64.exe",
                    InstallerFileName = "FACEITInstaller_64.exe",
                    HomepageUrl = "https://www.faceit.com/en/anti-cheat",
                    DetectRegistryKeywords = new[] { "FACEIT Anti-Cheat", "FACEIT AC" },
                    DetectPaths = new[]
                    {
                        @"C:\Program Files\FACEIT AC\faceitclient.exe",
                        @"C:\Program Files\FACEIT AC\faceitservice.exe"
                    }
                },
                new AppItem
                {
                    Id = "windhawk",
                    Name = "Windhawk",
                    Category = "Кастомизация",
                    Description = "Маркетплейс модов для Windows 10/11: тонкая настройка панели задач, проводника и интерфейса.",
                    BadgeText = "WinGet + Direct",
                    AccentColor = "#A855F7",
                    IconData = "M3,3H11V11H3V3M13,3H21V11H13V3M3,13H11V21H3V13M16,13H18V16H21V18H18V21H16V18H13V16H16V13Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "RamenSoftware.Windhawk",
                    DirectUrl = "https://ramensoftware.com/downloads/windhawk_setup.exe",
                    InstallerFileName = "windhawk_setup.exe",
                    HomepageUrl = "https://windhawk.net/",
                    DetectRegistryKeywords = new[] { "Windhawk" },
                    DetectPaths = new[]
                    {
                        @"C:\Program Files\Windhawk\windhawk.exe"
                    }
                },
                new AppItem
                {
                    Id = "boosterx",
                    Name = "BoosterX",
                    Category = "Оптимизация",
                    Description = "Популярная утилита глубокой оптимизации Windows для максимального FPS и снижения задержек.",
                    BadgeText = "Official Direct",
                    AccentColor = "#10B981",
                    IconData = "M13,2L3,14H12L11,22L21,10H12L13,2Z",
                    Kind = InstallKind.DirectPortableOrExe,
                    DirectUrl = "https://dl.boosterx.org/BoosterX.exe",
                    FallbackDirectUrl = "https://download.boosterx.org/BoosterX.exe",
                    PortableTargetDir = @"C:\Tools\BoosterX",
                    PortableExeName = "BoosterX.exe",
                    HomepageUrl = "https://boosterx.org/",
                    DetectRegistryKeywords = new[] { "BoosterX" },
                    DetectPaths = new[]
                    {
                        @"C:\Tools\BoosterX\BoosterX.exe",
                        @"C:\Program Files\BoosterX\BoosterX.exe",
                        @"%LOCALAPPDATA%\BoosterX\BoosterX.exe"
                    }
                },
                new AppItem
                {
                    Id = "proxifier",
                    Name = "Proxifier",
                    Category = "Сеть",
                    Description = "Продвинутый прокси-клиент: перенаправляет трафик любых приложений через SOCKS5 / HTTPS прокси.",
                    BadgeText = "WinGet + Direct",
                    AccentColor = "#14B8A6",
                    IconData = "M12,2C6.48,2 2,6.48 2,12C2,17.52 6.48,22 12,22C17.52,22 22,17.52 22,12C22,6.48 17.52,2 12,2M4,12C4,11.39 4.08,10.79 4.21,10.22L8.99,15V16C8.99,17.1 9.9,18 11,18V19.93C7.06,19.43 4,16.07 4,12M17.89,17.4C17.63,16.59 16.89,16 16,16H15V13C15,12.45 14.55,12 14,12H8V10H10C10.55,10 11,9.55 11,9V7H13C14.1,7 15,6.1 15,5V4.59C17.93,5.77 20,8.64 20,12C20,14.08 19.2,15.97 17.89,17.4Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "VentoByte.Proxifier",
                    DirectUrl = "https://www.proxifier.com/download/ProxifierSetup.exe",
                    InstallerFileName = "ProxifierSetup.exe",
                    HomepageUrl = "https://www.proxifier.com/",
                    DetectRegistryKeywords = new[] { "Proxifier" },
                    DetectPaths = new[]
                    {
                        @"C:\Program Files (x86)\Proxifier\Proxifier.exe",
                        @"C:\Program Files\Proxifier\Proxifier.exe"
                    }
                },
                new AppItem
                {
                    Id = "antigravity",
                    Name = "Google Antigravity",
                    Category = "Разработка",
                    Description = "Агентная IDE от Google с поддержкой ИИ-агентов, инструментов и автоматизации разработки.",
                    BadgeText = "WinGet",
                    AccentColor = "#6366F1",
                    IconData = "M12,2L14.8,8.5L22,9.3L16.5,14L18.2,21L12,17.3L5.8,21L7.5,14L2,9.3L9.2,8.5L12,2Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    WingetId = "Google.Antigravity",
                    HomepageUrl = "https://antigravity.google/",
                    DetectRegistryKeywords = new[] { "Antigravity" },
                    DetectPaths = new[]
                    {
                        @"%LOCALAPPDATA%\Programs\Antigravity\Antigravity.exe",
                        @"C:\Program Files\Antigravity\Antigravity.exe"
                    }
                },
                new AppItem
                {
                    Id = "office2021",
                    Name = "Microsoft Office 2021",
                    Category = "Офис",
                    Description = "Официальный образ Microsoft Office Professional 2021 (ru-RU) с автоматическим монтированием .img и запуском установки.",
                    BadgeText = "Official IMG",
                    AccentColor = "#EA580C",
                    IconData = "M3,5.5L13.5,2L20,4V20L13.5,22L3,18.5L13.5,20V5.5L7,7.5V16.5L3,18.5V5.5Z",
                    Kind = InstallKind.WingetWithDirectFallback,
                    DirectUrl = "https://officecdn.microsoft.com/db/492350f6-3a01-4f97-b9c0-c7c6ddf67d60/media/ru-ru/Professional2021Retail.img",
                    InstallerFileName = "Professional2021Retail.img",
                    HomepageUrl = "https://www.microsoft.com/microsoft-365",
                    DetectRegistryKeywords = new[] { "Microsoft Office Professional", "Microsoft Office LTSC", "Office 2021", "Microsoft 365" },
                    DetectPaths = new[]
                    {
                        @"C:\Program Files\Microsoft Office\root\Office16\WINWORD.EXE",
                        @"C:\Program Files (x86)\Microsoft Office\root\Office16\WINWORD.EXE",
                        @"C:\Program Files\Microsoft Office\Office16\WINWORD.EXE"
                    }
                }
            };
        }

        public static void RefreshInstalledStates(List<AppItem> apps)
        {
            var installedNames = ReadInstalledDisplayNames();

            foreach (var app in apps)
            {
                bool found = false;

                if (app.DetectPaths != null)
                {
                    foreach (string rawPath in app.DetectPaths)
                    {
                        string expanded = SystemHelper.ExpandPath(rawPath);
                        if (!string.IsNullOrEmpty(expanded) && File.Exists(expanded))
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found && app.DetectRegistryKeywords != null)
                {
                    foreach (string kw in app.DetectRegistryKeywords)
                    {
                        if (string.IsNullOrEmpty(kw)) continue;
                        string kwLow = kw.ToLowerInvariant();
                        foreach (string name in installedNames)
                        {
                            if (name.Contains(kwLow))
                            {
                                found = true;
                                break;
                            }
                        }
                        if (found) break;
                    }
                }

                app.IsInstalled = found;
                app.StatusText = found ? "Установлено" : "Не установлено";
            }
        }

        private static HashSet<string> ReadInstalledDisplayNames()
        {
            var names = new HashSet<string>();
            string[] subKeys = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            RegistryKey[] roots = new[] { Registry.LocalMachine, Registry.CurrentUser };
            foreach (var root in roots)
            {
                foreach (string path in subKeys)
                {
                    try
                    {
                        using (var key = root.OpenSubKey(path))
                        {
                            if (key == null) continue;
                            foreach (string subName in key.GetSubKeyNames())
                            {
                                try
                                {
                                    using (var sub = key.OpenSubKey(subName))
                                    {
                                        if (sub == null) continue;
                                        string disp = sub.GetValue("DisplayName") as string;
                                        if (!string.IsNullOrWhiteSpace(disp))
                                        {
                                            names.Add(disp.Trim().ToLowerInvariant());
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            return names;
        }
    }
}
