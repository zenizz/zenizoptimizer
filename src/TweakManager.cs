using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace ZenizApp
{
    public static class TweakManager
    {
        private static readonly string[] TelemetryScheduledTasks = new[]
        {
            @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
            @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
            @"\Microsoft\Windows\Application Experience\StartupAppTask",
            @"\Microsoft\Windows\Autochk\Proxy",
            @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
            @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
            @"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
            @"\Microsoft\Windows\Feedback\Siuf\DmClient",
            @"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload",
            @"\Microsoft\Windows\Windows Error Reporting\QueueReporting"
        };

        private static readonly string[] NvidiaTelemetryTasks = new[]
        {
            "NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}",
            "NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}",
            "NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}"
        };

        public static List<TweakItem> CreateTweaks()
        {
            return new List<TweakItem>
            {
                // ================= ИГРЫ И FPS =================
                new TweakItem
                {
                    Id = "ultimate_power",
                    Title = "Схема питания «Максимальная производительность»",
                    Category = "Игры и FPS",
                    Description = "Активирует скрытую схему Ultimate Performance (или High Performance), убирает энергосбережение CPU.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        string outText = RunCmdCapture("powercfg", "/getactivescheme");
                        return outText.IndexOf("e9a42b02-d5df-448d-aa00-03f14749eb61", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               outText.IndexOf("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               outText.IndexOf("Ultimate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               outText.IndexOf("Максимальная", StringComparison.OrdinalIgnoreCase) >= 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        if (enable)
                        {
                            string dup = RunCmdCapture("powercfg", "/duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61");
                            string guid = ExtractGuid(dup);
                            if (!string.IsNullOrEmpty(guid)) RunCmdCapture("powercfg", "/setactive " + guid);
                            else RunCmdCapture("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
                        }
                        else
                        {
                            RunCmdCapture("powercfg", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e");
                        }
                    }
                },
                new TweakItem
                {
                    Id = "game_mode",
                    Title = "Игровой режим Windows (Game Mode)",
                    Category = "Игры и FPS",
                    Description = "Приоритезирует игровые процессы и приостанавливает фоновую активность Windows Update во время игры.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", enable ? 1 : 0);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "disable_gamedvr",
                    Title = "Отключить Game Bar и фоновую запись Game DVR",
                    Category = "Игры и FPS",
                    Description = "Отключает оверлей и захват экрана Xbox Game Bar (Optimizer) — снижает микрофризы и input lag.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AudioCaptureEnabled", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "CursorCaptureEnabled", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "ShowStartupPanel", v);
                        if (SystemHelper.IsAdministrator())
                        {
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", v);
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_xbox_live",
                    Title = "Отключить службы Xbox Live",
                    Category = "Игры и FPS",
                    Description = "Отключает фоновые службы XboxNetApiSvc, XblAuthManager, XblGameSave и XboxGipSvc (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\XblAuthManager", "Start", 3) == 4;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        string[] svcs = new[] { "XboxNetApiSvc", "XblAuthManager", "XblGameSave", "XboxGipSvc", "xbgm" };
                        foreach (string s in svcs) SetServiceStartDword(s, enable ? 4 : 3, enable);
                    }
                },
                new TweakItem
                {
                    Id = "hags",
                    Title = "Аппаратное планирование GPU (HAGS)",
                    Category = "Игры и FPS",
                    Description = "Передаёт планирование памяти видеокарте (HwSchMode=2). Снижает задержку рендеринга.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1) == 2;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", enable ? 2 : 1);
                    }
                },
                new TweakItem
                {
                    Id = "mmcss_gaming",
                    Title = "Приоритет игр (MMCSS) и отключение Network Throttling",
                    Category = "Игры и FPS",
                    Description = "Снимает лимит сетевых пакетов (NetworkThrottlingIndex, Psched QoS=0) и повышает приоритет игр (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        int resp = GetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 20);
                        int net = GetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10);
                        return resp == 0 || net == unchecked((int)0xFFFFFFFF);
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string sp = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
                        const string games = sp + @"\Tasks\Games";
                        if (enable)
                        {
                            SetRegDword(Registry.LocalMachine, sp, "SystemResponsiveness", 0);
                            SetRegDword(Registry.LocalMachine, sp, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF));
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit", 0);
                            SetRegDword(Registry.LocalMachine, games, "GPU Priority", 8);
                            SetRegDword(Registry.LocalMachine, games, "Priority", 6);
                            SetRegString(Registry.LocalMachine, games, "Scheduling Category", "High");
                            SetRegString(Registry.LocalMachine, games, "SFIO Priority", "High");
                        }
                        else
                        {
                            SetRegDword(Registry.LocalMachine, sp, "SystemResponsiveness", 20);
                            SetRegDword(Registry.LocalMachine, sp, "NetworkThrottlingIndex", 10);
                            DeleteRegValue(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit");
                            SetRegDword(Registry.LocalMachine, games, "GPU Priority", 2);
                            SetRegDword(Registry.LocalMachine, games, "Priority", 2);
                            SetRegString(Registry.LocalMachine, games, "Scheduling Category", "Medium");
                            SetRegString(Registry.LocalMachine, games, "SFIO Priority", "Normal");
                        }
                    }
                },
                new TweakItem
                {
                    Id = "mouse_accel",
                    Title = "Отключить ускорение мыши (Raw Aim)",
                    Category = "Игры и FPS",
                    Description = "Выключает «Повышенную точность указателя» Windows (MouseSpeed=0) — стабильный аим в CS2 / FACEIT.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "1") == "0";
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", enable ? "0" : "1");
                        SetRegString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", enable ? "0" : "6");
                        SetRegString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", enable ? "0" : "10");
                    }
                },
                new TweakItem
                {
                    Id = "disable_mpo",
                    Title = "Отключить MPO (Multi-Plane Overlay)",
                    Category = "Игры и FPS",
                    Description = "Устраняет мерцание, чёрные экраны и статтеры при Alt-Tab в играх на видеокартах NVIDIA и AMD.",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 0) == 5;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        if (enable) SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5);
                        else DeleteRegValue(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode");
                    }
                },
                new TweakItem
                {
                    Id = "disable_vbs",
                    Title = "Отключить VBS (Изоляция ядра / Virtualization-Based Security)",
                    Category = "Игры и FPS",
                    Description = "Даёт +5–10% FPS в играх (Optimizer). Внимание: FACEIT AC может требовать включённой виртуализации на некоторых ПК.",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", enable ? 0 : 1);
                    }
                },
                new TweakItem
                {
                    Id = "disable_hpet",
                    Title = "Отключить HPET (High Precision Event Timer)",
                    Category = "Игры и FPS",
                    Description = "Убирает принудительный таймер useplatformclock через bcdedit (Optimizer) — может снизить задержки кадра.",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    CheckApplied = delegate
                    {
                        string outStr = RunCmdCapture("bcdedit", "/enum {current}");
                        return outStr.IndexOf("useplatformclock", StringComparison.OrdinalIgnoreCase) < 0 &&
                               outStr.IndexOf("disabledynamictick", StringComparison.OrdinalIgnoreCase) >= 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        if (enable)
                        {
                            RunCmdCapture("bcdedit", "/deletevalue useplatformclock");
                            RunCmdCapture("bcdedit", "/set disabledynamictick yes");
                        }
                        else
                        {
                            RunCmdCapture("bcdedit", "/deletevalue disabledynamictick");
                        }
                    }
                },
                new TweakItem
                {
                    Id = "tcp_nodelay",
                    Title = "Отключить алгоритм Нейгла (TCPNoDelay)",
                    Category = "Игры и FPS",
                    Description = "Применяет TcpAckFrequency=1 и TCPNoDelay=1 для активных сетевых адаптеров — снижает сетевой пинг.",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        try
                        {
                            using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces"))
                            {
                                if (key == null) return false;
                                foreach (string subName in key.GetSubKeyNames())
                                {
                                    using (var sub = key.OpenSubKey(subName))
                                    {
                                        if (sub == null) continue;
                                        object nd = sub.GetValue("TCPNoDelay");
                                        if (nd != null && Convert.ToInt32(nd) == 1) return true;
                                    }
                                }
                            }
                        }
                        catch { }
                        return false;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                        {
                            if (key == null) return;
                            foreach (string subName in key.GetSubKeyNames())
                            {
                                try
                                {
                                    using (var sub = key.OpenSubKey(subName, true))
                                    {
                                        if (sub == null) continue;
                                        if (sub.GetValue("DhcpIPAddress") == null && sub.GetValue("IPAddress") == null) continue;
                                        if (enable)
                                        {
                                            sub.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                                            sub.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                                        }
                                        else
                                        {
                                            sub.DeleteValue("TcpAckFrequency", false);
                                            sub.DeleteValue("TCPNoDelay", false);
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                },

                // ================= СИСТЕМА (OPTIMIZER UNIVERSAL) =================
                new TweakItem
                {
                    Id = "opt_perf_tweaks",
                    Title = "Твики производительности системы (Optimizer)",
                    Category = "Система",
                    Description = "Уменьшает таймауты зависших задач, ускоряет выключение ПК, включает автодополнение Win+R и малый дамп сбоев.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "AutoEndTasks", "0") == "1" &&
                               GetRegString(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", "5000") == "2000";
                    },
                    ApplyState = delegate (bool enable)
                    {
                        if (enable)
                        {
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "AutoEndTasks", "1");
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "HungAppTimeout", "1000");
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "WaitToKillAppTimeout", "2000");
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "LowLevelHooksTimeout", "1000");
                            SetRegString(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", "2000");
                            SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\CrashControl", "CrashDumpEnabled", 3);
                            SetRegString(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", "Append Completion", "yes");
                            SetRegString(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", "AutoSuggest", "yes");
                        }
                        else
                        {
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "AutoEndTasks", "0");
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "HungAppTimeout", "5000");
                            SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "WaitToKillAppTimeout", "20000");
                            SetRegString(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", "5000");
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_superfetch",
                    Title = "Отключить SysMain (Superfetch)",
                    Category = "Система",
                    Description = "Останавливает фоновую предзагрузку SysMain — полезно для SSD, снижает фоновую нагрузку на диск (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\SysMain", "Start", 2) == 4;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetServiceStartDword("SysMain", enable ? 4 : 2, enable);
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnableSuperfetch", enable ? 0 : 3);
                    }
                },
                new TweakItem
                {
                    Id = "disable_hibernation",
                    Title = "Отключить гибернацию (освободить место на SSD)",
                    Category = "Система",
                    Description = "Удаляет файл hiberfil.sys и освобождает несколько ГБ на диске C: (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        RunCmdCapture("powercfg", enable ? "/h off" : "/h on");
                    }
                },
                new TweakItem
                {
                    Id = "disable_ntfs_timestamp",
                    Title = "Отключить метку последнего доступа NTFS",
                    Category = "Система",
                    Description = "Выполняет fsutil disablelastaccess 1 — уменьшает лишние записи на SSD при чтении файлов (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", 0) != 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        RunCmdCapture("fsutil", enable ? "behavior set disablelastaccess 1" : "behavior set disablelastaccess 0");
                    }
                },
                new TweakItem
                {
                    Id = "disable_error_reporting",
                    Title = "Отключить отчёты об ошибках Windows (WER)",
                    Category = "Система",
                    Description = "Отключает службу WerSvc и отправку отчётов о сбоях программ в Microsoft (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 1 : 0;
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", v);
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", v);
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\PCHealth\ErrorReporting", "DoReport", enable ? 0 : 1);
                        SetServiceStartDword("WerSvc", enable ? 4 : 3, enable);
                    }
                },
                new TweakItem
                {
                    Id = "disable_compat_assistant",
                    Title = "Отключить Помощник совместимости программ (PcaSvc)",
                    Category = "Система",
                    Description = "Останавливает фоновую службу PcaSvc, отслеживающую запуск приложений (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\PcaSvc", "Start", 2) == 4;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetServiceStartDword("PcaSvc", enable ? 4 : 2, enable);
                    }
                },
                new TweakItem
                {
                    Id = "disable_auto_updates",
                    Title = "Отключить автообновления Windows Update",
                    Category = "Система",
                    Description = "Отключает автоматическую скачку и принудительную перезагрузку Windows Update (Optimizer).",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string au = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
                        if (enable)
                        {
                            SetRegDword(Registry.LocalMachine, au, "NoAutoUpdate", 1);
                            SetRegDword(Registry.LocalMachine, au, "AUOptions", 2);
                            SetRegDword(Registry.LocalMachine, au, "NoAutoRebootWithLoggedOnUsers", 1);
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "UxOption", 1);
                        }
                        else
                        {
                            SetRegDword(Registry.LocalMachine, au, "NoAutoUpdate", 0);
                            DeleteRegValue(Registry.LocalMachine, au, "AUOptions");
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "UxOption", 0);
                        }
                    }
                },
                new TweakItem
                {
                    Id = "exclude_wu_drivers",
                    Title = "Исключить драйверы из Windows Update",
                    Category = "Система",
                    Description = "Запрещает Windows Update перезаписывать ваши драйверы видеокарты/чипсета старыми версиями (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 1 : 0;
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", v);
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "ExcludeWUDriversInQualityUpdate", v);
                    }
                },
                new TweakItem
                {
                    Id = "disable_store_updates",
                    Title = "Отключить автообновление приложений Microsoft Store",
                    Category = "Система",
                    Description = "Отключает фоновую автозагрузку обновлений UWP-приложений из Store (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 4) == 2;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", enable ? 2 : 4);
                    }
                },
                new TweakItem
                {
                    Id = "disable_onedrive",
                    Title = "Отключить синхронизацию OneDrive",
                    Category = "Система",
                    Description = "Запрещает фоновую работу и синхронизацию OneDrive через системную политику (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "enable_long_paths",
                    Title = "Включить длинные пути файлов (>260 символов)",
                    Category = "Система",
                    Description = "Убирает ограничение Win32 MAX_PATH — полезно для разработчиков, Git и Node.js (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "disable_modern_standby",
                    Title = "Отключить Modern Standby (S0 Low Power Idle)",
                    Category = "Система",
                    Description = "Возвращает классический сон S3 вместо фоновой сетевой активности во сне (Optimizer).",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power", "PlatformAoAcOverride", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        if (enable) SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power", "PlatformAoAcOverride", 0);
                        else DeleteRegValue(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power", "PlatformAoAcOverride");
                    }
                },
                new TweakItem
                {
                    Id = "disable_sensor_fax",
                    Title = "Отключить службы сенсоров и Факс",
                    Category = "Система",
                    Description = "Отключает ненужные на ПК службы SensrSvc, SensorService и Fax (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\SensrSvc", "Start", 3) == 4;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        foreach (string s in new[] { "SensrSvc", "SensorService", "Fax" })
                            SetServiceStartDword(s, enable ? 4 : 3, enable);
                    }
                },
                new TweakItem
                {
                    Id = "disable_cloud_clipboard",
                    Title = "Отключить облачный буфер обмена Windows",
                    Category = "Система",
                    Description = "Запрещает синхронизацию буфера обмена между устройствами через серверы Microsoft (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "AllowCrossDeviceClipboard", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "AllowCrossDeviceClipboard", v);
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "AllowClipboardHistory", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Clipboard", "EnableClipboardHistory", v);
                    }
                },
                new TweakItem
                {
                    Id = "enable_utc_time",
                    Title = "Системное время в формате UTC (Dual-Boot Linux)",
                    Category = "Система",
                    Description = "Включает RealTimeIsUniversal=1, чтобы часы Windows не сбивались при двойной загрузке с Linux (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    RequiresReboot = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "disable_tpm_check",
                    Title = "Обход проверки TPM 2.0 / CPU для Windows 11",
                    Category = "Система",
                    Description = "Добавляет ключи LabConfig/MoSetup для обновлений Windows 11 без проверки TPM и CPU (Optimizer).",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\Setup\MoSetup", "AllowUpgradesWithUnsupportedTPMOrCPU", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 1 : 0;
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\Setup\MoSetup", "AllowUpgradesWithUnsupportedTPMOrCPU", v);
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\Setup\LabConfig", "BypassTPMCheck", v);
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\Setup\LabConfig", "BypassCPUCheck", v);
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\Setup\LabConfig", "BypassRAMCheck", v);
                        SetRegDword(Registry.LocalMachine, @"SYSTEM\Setup\LabConfig", "BypassSecureBootCheck", v);
                    }
                },

                // ================= ПРИВАТНОСТЬ И ТЕЛЕМЕТРИЯ =================
                new TweakItem
                {
                    Id = "disable_telemetry",
                    Title = "Отключить службы телеметрии Windows (DiagTrack)",
                    Category = "Приватность",
                    Description = "AllowTelemetry=0 + отключение DiagTrack, dmwappushservice и diagnosticshub (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", -1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", enable ? 0 : 1);
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", enable ? 0 : 1);
                        foreach (string s in new[] { "DiagTrack", "dmwappushservice", "diagnosticshub.standardcollector.service", "DcpSvc" })
                            SetServiceStartDword(s, enable ? 4 : 2, enable);
                    }
                },
                new TweakItem
                {
                    Id = "disable_telemetry_tasks",
                    Title = "Отключить задачи телеметрии в Планировщике",
                    Category = "Приватность",
                    Description = "Отключает фоновые задания CompatTelRunner, CEIP, Consolidator, UsbCeip и Feedback (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        string q = RunCmdCapture("schtasks", "/query /tn \"\\Microsoft\\Windows\\Customer Experience Improvement Program\\Consolidator\" /fo LIST");
                        return q.IndexOf("Disabled", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               q.IndexOf("Отключено", StringComparison.OrdinalIgnoreCase) >= 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        string flag = enable ? "/disable" : "/enable";
                        foreach (string t in TelemetryScheduledTasks)
                        {
                            RunCmdCapture("schtasks", string.Format("/change /tn \"{0}\" {1}", t, flag));
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_defender_telemetry",
                    Title = "Отключить телеметрию Windows Defender (Spynet)",
                    Category = "Приватность",
                    Description = "Отключает отправку образцов и телеметрии Defender/MRT, не выключая саму защиту (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SpynetReporting", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string spynet = @"SOFTWARE\Policies\Microsoft\Windows Defender\Spynet";
                        SetRegDword(Registry.LocalMachine, spynet, "SpynetReporting", enable ? 0 : 2);
                        SetRegDword(Registry.LocalMachine, spynet, "SubmitSamplesConsent", enable ? 2 : 1);
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\MRT", "DontReportInfectionInformation", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "disable_copilot_recall",
                    Title = "Отключить Windows Copilot и Recall AI",
                    Category = "Приватность",
                    Description = "Полностью отключает Copilot, кнопку на панели задач и фоновые снимки Recall (Optimizer Win11).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    RequiresRestartExplorer = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int on = enable ? 1 : 0;
                        int off = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", on);
                        SetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", on);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", off);
                        if (SystemHelper.IsAdministrator())
                        {
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", on);
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", on);
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_ads",
                    Title = "Отключить рекламу, рекомендации и тихую установку",
                    Category = "Приватность",
                    Description = "Убирает рекламный ID, промо-уведомления и автоустановку сторонних игр/программ из «Пуска» (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InGamingPreset = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        int ad = GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 1);
                        int silent = GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 1);
                        return ad == 0 && silent == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Mobility", "OptedIn", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested", "Enabled", v);
                        const string cdm = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
                        SetRegDword(Registry.CurrentUser, cdm, "SilentInstalledAppsEnabled", v);
                        SetRegDword(Registry.CurrentUser, cdm, "PreInstalledAppsEnabled", v);
                        SetRegDword(Registry.CurrentUser, cdm, "SystemPaneSuggestionsEnabled", v);
                        SetRegDword(Registry.CurrentUser, cdm, "SubscribedContent-338388Enabled", v);
                        SetRegDword(Registry.CurrentUser, cdm, "SubscribedContent-338389Enabled", v);
                        SetRegDword(Registry.CurrentUser, cdm, "SoftLandingEnabled", v);
                    }
                },
                new TweakItem
                {
                    Id = "disable_bing_cortana",
                    Title = "Отключить Cortana и веб-поиск Bing в «Пуске»",
                    Category = "Приватность",
                    Description = "Поиск в меню «Пуск» ищет только локальные файлы/программы без отправки запросов в Bing и Cortana (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    RequiresRestartExplorer = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", enable ? 1 : 0);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", enable ? 0 : 1);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDeviceSearchHistoryEnabled", enable ? 0 : 1);
                        if (SystemHelper.IsAdministrator())
                        {
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", enable ? 0 : 1);
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableWebSearch", enable ? 1 : 0);
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_ink_typing",
                    Title = "Отключить Windows Ink и телеметрию ввода текста",
                    Category = "Приватность",
                    Description = "Отключает сбор статистики нажатий, аналитику клавиатуры и рабочую область Windows Ink (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Input\Settings", "InsightsEnabled", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Input\Settings", "InsightsEnabled", v);
                        SetRegDword(Registry.CurrentUser, @"SOFTWARE\Microsoft\TabletTip\1.7", "EnableAutocorrection", v);
                        SetRegDword(Registry.CurrentUser, @"SOFTWARE\Microsoft\TabletTip\1.7", "EnableSpellchecking", v);
                        SetRegDword(Registry.CurrentUser, @"SOFTWARE\Microsoft\TabletTip\1.7", "EnableInkingWithTouch", v);
                        if (SystemHelper.IsAdministrator())
                        {
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", "AllowWindowsInkWorkspace", v);
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_smartscreen",
                    Title = "Отключить фильтр SmartScreen",
                    Category = "Приватность",
                    Description = "Отключает проверку скачиваемых .exe/.bat через SmartScreen (Optimizer). Используйте осторожно.",
                    RiskBadge = "Продвинутый",
                    RequiresAdmin = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen", enable ? 0 : 1);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", "SaveZoneInformation", enable ? 1 : 2);
                    }
                },

                // ================= ТЕЛЕМЕТРИЯ ПРОГРАММ (OPTIMIZER APPS) =================
                new TweakItem
                {
                    Id = "disable_nvidia_telemetry",
                    Title = "Отключить телеметрию NVIDIA",
                    Category = "Телеметрия ПО",
                    Description = "Отключает службу NvTelemetryContainer и фоновые задачи отправки отчётов драйвера NVIDIA (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InGamingPreset = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\NvTelemetryContainer", "Start", 2) == 4;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetServiceStartDword("NvTelemetryContainer", enable ? 4 : 2, enable);
                        string flag = enable ? "/disable" : "/enable";
                        foreach (string t in NvidiaTelemetryTasks)
                            RunCmdCapture("schtasks", string.Format("/change /tn \"{0}\" {1}", t, flag));
                    }
                },
                new TweakItem
                {
                    Id = "disable_chrome_telemetry",
                    Title = "Отключить телеметрию Google Chrome",
                    Category = "Телеметрия ПО",
                    Description = "Отключает MetricsReporting, ChromeCleanup и UserFeedback через политики Chrome (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "MetricsReportingEnabled", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string k = @"SOFTWARE\Policies\Google\Chrome";
                        if (enable)
                        {
                            SetRegDword(Registry.LocalMachine, k, "MetricsReportingEnabled", 0);
                            SetRegDword(Registry.LocalMachine, k, "ChromeCleanupReportingEnabled", 0);
                            SetRegDword(Registry.LocalMachine, k, "ChromeCleanupEnabled", 0);
                            SetRegDword(Registry.LocalMachine, k, "UserFeedbackAllowed", 0);
                        }
                        else
                        {
                            DeleteRegValue(Registry.LocalMachine, k, "MetricsReportingEnabled");
                            DeleteRegValue(Registry.LocalMachine, k, "ChromeCleanupReportingEnabled");
                            DeleteRegValue(Registry.LocalMachine, k, "ChromeCleanupEnabled");
                            DeleteRegValue(Registry.LocalMachine, k, "UserFeedbackAllowed");
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_edge_telemetry",
                    Title = "Отключить телеметрию и боковую панель Microsoft Edge",
                    Category = "Телеметрия ПО",
                    Description = "Отключает телеметрию Edge, кнопку Discover/Sidebar и назойливые предложения (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string k = @"SOFTWARE\Policies\Microsoft\Edge";
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.LocalMachine, k, "PersonalizationReportingEnabled", v);
                        SetRegDword(Registry.LocalMachine, k, "UserFeedbackAllowed", v);
                        SetRegDword(Registry.LocalMachine, k, "HubsSidebarEnabled", v);
                        SetRegDword(Registry.LocalMachine, k, "WebWidgetAllowed", v);
                        SetRegDword(Registry.LocalMachine, k, "DefaultBrowserSettingsCampaignEnabled", v);
                        SetRegDword(Registry.CurrentUser, k, "HubsSidebarEnabled", v);
                    }
                },
                new TweakItem
                {
                    Id = "disable_firefox_telemetry",
                    Title = "Отключить телеметрию Mozilla Firefox",
                    Category = "Телеметрия ПО",
                    Description = "Устанавливает политику DisableTelemetry=1 и DisableDefaultBrowserAgent=1 для Firefox (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableTelemetry", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string k = @"SOFTWARE\Policies\Mozilla\Firefox";
                        if (enable)
                        {
                            SetRegDword(Registry.LocalMachine, k, "DisableTelemetry", 1);
                            SetRegDword(Registry.LocalMachine, k, "DisableDefaultBrowserAgent", 1);
                        }
                        else
                        {
                            DeleteRegValue(Registry.LocalMachine, k, "DisableTelemetry");
                            DeleteRegValue(Registry.LocalMachine, k, "DisableDefaultBrowserAgent");
                        }
                    }
                },
                new TweakItem
                {
                    Id = "disable_office_telemetry",
                    Title = "Отключить телеметрию Microsoft Office",
                    Category = "Телеметрия ПО",
                    Description = "Отключает отправку диагностических данных и CEIP в Office 2016/2019/2021/365 (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Office\16.0\OSM", "Enablelogging", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Office\16.0\OSM", "Enablelogging", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Office\16.0\OSM", "EnableUpload", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Office\Common\ClientTelemetry", "DisableTelemetry", enable ? 1 : 0);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Office\16.0\Common", "SendCustomerData", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Office\16.0\Common\Feedback", "Enabled", v);
                    }
                },
                new TweakItem
                {
                    Id = "disable_vs_telemetry",
                    Title = "Отключить телеметрию Visual Studio",
                    Category = "Телеметрия ПО",
                    Description = "Отключает TurnOffSwitch, Feedback и сбор логов Visual Studio (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 1 : 0;
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch", v);
                        if (SystemHelper.IsAdministrator())
                        {
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", "DisableFeedbackDialog", v);
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", "DisableEmailInput", v);
                            SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", "DisableScreenshotCapture", v);
                        }
                    }
                },

                // ================= ИНТЕРФЕЙС WINDOWS 10 / 11 =================
                new TweakItem
                {
                    Id = "classic_context_menu",
                    Title = "Классическое контекстное меню Windows 11",
                    Category = "Интерфейс",
                    Description = "Возвращает полное меню ПКМ сразу без лишнего нажатия «Показать дополнительные параметры» (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    RequiresRestartExplorer = true,
                    CheckApplied = delegate
                    {
                        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32"))
                        {
                            return k != null;
                        }
                    },
                    ApplyState = delegate (bool enable)
                    {
                        const string basePath = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
                        if (enable)
                        {
                            using (var k = Registry.CurrentUser.CreateSubKey(basePath + @"\InprocServer32"))
                            {
                                if (k != null) k.SetValue("", "", RegistryValueKind.String);
                            }
                        }
                        else
                        {
                            try { Registry.CurrentUser.DeleteSubKeyTree(basePath, false); } catch { }
                        }
                    }
                },
                new TweakItem
                {
                    Id = "taskbar_left",
                    Title = "Выровнять панель задач Windows 11 по левому краю",
                    Category = "Интерфейс",
                    Description = "Перемещает кнопку «Пуск» и значки панели задач влево, как в классической Windows (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", enable ? 0 : 1);
                    }
                },
                new TweakItem
                {
                    Id = "disable_widgets_chat",
                    Title = "Скрыть виджеты, новости и Чат на панели задач",
                    Category = "Интерфейс",
                    Description = "Убирает значки Виджетов (TaskbarDa) и Чата/Teams (TaskbarMn) с панели задач (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    RequiresRestartExplorer = true,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarMn", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "HideSCAMeetNow", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "explorer_compact",
                    Title = "Компактный режим Проводника Windows 11",
                    Category = "Интерфейс",
                    Description = "Уменьшает лишние отступы между файлами и папками в Проводнике (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "UseCompactMode", 0) == 1;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "UseCompactMode", enable ? 1 : 0);
                    }
                },
                new TweakItem
                {
                    Id = "show_extensions",
                    Title = "Показывать расширения файлов в Проводнике",
                    Category = "Интерфейс",
                    Description = "Отображает .exe, .bat, .zip и все расширения — удобно и безопасно при работе со скриптами.",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    RequiresRestartExplorer = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", enable ? 0 : 1);
                    }
                },
                new TweakItem
                {
                    Id = "disable_quick_access",
                    Title = "Отключить историю «Быстрого доступа» Проводника",
                    Category = "Интерфейс",
                    Description = "Скрывает недавно открытые файлы и часто используемые папки в Проводнике (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InPrivacyPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowRecent", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        int v = enable ? 0 : 1;
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowRecent", v);
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowFrequent", v);
                    }
                },
                new TweakItem
                {
                    Id = "disable_snap_assist",
                    Title = "Отключить всплывающую сетку Snap Assist",
                    Category = "Интерфейс",
                    Description = "Отключает меню разметки окон при наведении на кнопку «Развернуть» (Optimizer Win11).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    CheckApplied = delegate
                    {
                        return GetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "EnableSnapAssistFlyout", 1) == 0;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "EnableSnapAssistFlyout", enable ? 0 : 1);
                    }
                },
                new TweakItem
                {
                    Id = "fast_ui_startup",
                    Title = "Ускорить отклик меню и убрать задержку автозагрузки",
                    Category = "Интерфейс",
                    Description = "Снижает MenuShowDelay до 10 мс и убирает задержку StartupDelayInMSec после входа (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        string delay = GetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", "400");
                        int dVal = 400;
                        int.TryParse(delay, out dVal);
                        return dVal <= 20;
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", enable ? "10" : "400");
                        if (enable) SetRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0);
                        else DeleteRegValue(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec");
                    }
                },
                new TweakItem
                {
                    Id = "disable_sticky_keys",
                    Title = "Отключить залипание клавиш (5× Shift)",
                    Category = "Интерфейс",
                    Description = "Убирает раздражающее всплывающее окно при частых нажатиях Shift во время игр (Optimizer).",
                    RiskBadge = "Безопасно",
                    RequiresAdmin = false,
                    InGamingPreset = true,
                    CheckApplied = delegate
                    {
                        return GetRegString(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "510") == "506";
                    },
                    ApplyState = delegate (bool enable)
                    {
                        SetRegString(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", enable ? "506" : "510");
                    }
                }
            };
        }

        public static void RefreshTweakStates(List<TweakItem> tweaks)
        {
            foreach (var t in tweaks)
            {
                try { t.IsApplied = t.CheckApplied != null && t.CheckApplied(); }
                catch { t.IsApplied = false; }
            }
        }

        public static Task<bool> CreateRestorePointAsync(Action<LogLevel, string> log)
        {
            return Task.Run(delegate
            {
                if (!SystemHelper.IsAdministrator())
                {
                    log(LogLevel.Warning, "Для создания точки восстановления требуются права администратора.");
                    return false;
                }

                try
                {
                    log(LogLevel.Info, "Создание точки восстановления Windows (ZenizApp Backup)...");
                    string ps = "Enable-ComputerRestore -Drive 'C:\\' -ErrorAction SilentlyContinue; Checkpoint-Computer -Description 'ZenizApp Backup' -RestorePointType 'MODIFY_SETTINGS'";
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using (var p = Process.Start(psi))
                    {
                        string err = p.StandardError.ReadToEnd();
                        p.WaitForExit(60000);
                        if (p.ExitCode == 0)
                        {
                            log(LogLevel.Success, "Точка восстановления успешно создана.");
                            return true;
                        }
                        else
                        {
                            log(LogLevel.Warning, "Windows ограничила создание точки (возможно, уже создавалась за последние 24ч): " + err.Trim());
                            return false;
                        }
                    }
                }
                catch (Exception ex)
                {
                    log(LogLevel.Error, "Ошибка создания точки восстановления: " + ex.Message);
                    return false;
                }
            });
        }

        public static Task<double> CleanTempFilesAsync(Action<LogLevel, string> log)
        {
            return Task.Run(delegate
            {
                long freedBytes = 0;
                int deletedFiles = 0;

                var dirs = new List<string> { Path.GetTempPath(), @"C:\Windows\Temp", @"C:\Windows\Prefetch" };
                foreach (string dir in dirs)
                {
                    if (!Directory.Exists(dir)) continue;
                    try
                    {
                        foreach (string file in Directory.GetFiles(dir))
                        {
                            try
                            {
                                var fi = new FileInfo(file);
                                long sz = fi.Length;
                                fi.Delete();
                                freedBytes += sz;
                                deletedFiles++;
                            }
                            catch { }
                        }
                        foreach (string sub in Directory.GetDirectories(dir))
                        {
                            try
                            {
                                long subSz = GetDirectorySizeSafe(sub);
                                Directory.Delete(sub, true);
                                freedBytes += subSz;
                            }
                            catch { }
                        }
                    }
                    catch { }
                }

                double freedMb = freedBytes / (1024.0 * 1024.0);
                log(LogLevel.Success, string.Format("Очистка завершена: удалено {0} файлов, освобождено {1:0.1} МБ.", deletedFiles, freedMb));
                return freedMb;
            });
        }

        public static Task FlushDnsAsync(Action<LogLevel, string> log)
        {
            return Task.Run(delegate
            {
                string res = RunCmdCapture("ipconfig", "/flushdns");
                log(LogLevel.Success, "DNS-кэш Windows очищен.");
                if (!string.IsNullOrWhiteSpace(res)) log(LogLevel.Info, res.Trim().Replace("\r\n", " "));
            });
        }

        private static long GetDirectorySizeSafe(string path)
        {
            long total = 0;
            try
            {
                foreach (string f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                {
                    try { total += new FileInfo(f).Length; } catch { }
                }
            }
            catch { }
            return total;
        }

        private static int GetRegDword(RegistryKey root, string subKey, string valueName, int defaultVal)
        {
            try
            {
                using (var k = root.OpenSubKey(subKey, false))
                {
                    if (k == null) return defaultVal;
                    object val = k.GetValue(valueName);
                    if (val == null) return defaultVal;
                    return Convert.ToInt32(val);
                }
            }
            catch { return defaultVal; }
        }

        private static string GetRegString(RegistryKey root, string subKey, string valueName, string defaultVal)
        {
            try
            {
                using (var k = root.OpenSubKey(subKey, false))
                {
                    if (k == null) return defaultVal;
                    object val = k.GetValue(valueName);
                    return val == null ? defaultVal : val.ToString();
                }
            }
            catch { return defaultVal; }
        }

        private static void SetRegDword(RegistryKey root, string subKey, string valueName, int value)
        {
            using (var k = root.CreateSubKey(subKey))
            {
                if (k != null) k.SetValue(valueName, value, RegistryValueKind.DWord);
            }
        }

        private static void SetRegString(RegistryKey root, string subKey, string valueName, string value)
        {
            using (var k = root.CreateSubKey(subKey))
            {
                if (k != null) k.SetValue(valueName, value, RegistryValueKind.String);
            }
        }

        private static void DeleteRegValue(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (var k = root.OpenSubKey(subKey, true))
                {
                    if (k != null) k.DeleteValue(valueName, false);
                }
            }
            catch { }
        }

        private static void SetServiceStartDword(string serviceName, int startValue, bool stopNow)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName, true))
                {
                    if (k != null) k.SetValue("Start", startValue, RegistryValueKind.DWord);
                }
            }
            catch { }

            if (stopNow)
            {
                try
                {
                    using (var sc = new ServiceController(serviceName))
                    {
                        if (sc.Status == ServiceControllerStatus.Running)
                        {
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(4));
                        }
                    }
                }
                catch { }
            }
        }

        private static string RunCmdCapture(string fileName, string args)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    string outStr = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    return outStr ?? "";
                }
            }
            catch { return ""; }
        }

        private static string ExtractGuid(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var match = System.Text.RegularExpressions.Regex.Match(
                text,
                @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
            return match.Success ? match.Value : "";
        }
    }
}
