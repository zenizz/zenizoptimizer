using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ZenizApp
{
    internal sealed class ActivationPage
    {
        private readonly TextBlock status, notice;
        private readonly Button activate, refresh;

        internal ActivationPage(Window window, Action showPage, Action showOffice)
        {
            status = (TextBlock)window.FindName("TxtLicense");
            notice = (TextBlock)window.FindName("TxtLicenseNotice");
            activate = (Button)window.FindName("BtnActivateWindows");
            refresh = (Button)window.FindName("BtnLicenseRefresh");
            var nav = (RadioButton)window.FindName("NavActivation");
            nav.Checked += async delegate { showPage(); await CheckAsync(false); };
            ((Button)window.FindName("BtnGoActivation")).Click += delegate { nav.IsChecked = true; };
            refresh.Click += async delegate { await CheckAsync(false); };
            activate.Click += async delegate { await CheckAsync(true); };
            ((Button)window.FindName("BtnWindowsSettings")).Click += delegate { Open("ms-settings:activation"); };
            ((Button)window.FindName("BtnOfficeKey")).Click += delegate { Open("https://www.office.com/setup"); };
            ((Button)window.FindName("BtnOfficeCatalog")).Click += delegate { showOffice(); };
            ((Button)window.FindName("BtnOfficeOpen")).Click += delegate
            {
                string app = FindOffice();
                if (app == null)
                    notice.Text = "Word и Excel не найдены в стандартных папках Office 2016 и новее. Откройте приложение через «Пуск» или установите Office.";
                else Open(app);
            };
        }

        private static string FindOffice()
        {
            foreach (var folder in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            foreach (string sub in new[] { @"Microsoft Office\root\Office16", @"Microsoft Office\Office16" })
            foreach (string exe in new[] { "WINWORD.EXE", "EXCEL.EXE" })
            {
                string root = Environment.GetFolderPath(folder);
                if (string.IsNullOrEmpty(root)) continue;
                string path = Path.Combine(root, sub, exe);
                if (File.Exists(path)) return path;
            }
            return null;
        }

        private void Open(string target)
        {
            notice.Text = "";
            try
            {
                using (Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })) { }
            }
            catch (Exception ex) { notice.Text = "Не удалось открыть: " + ex.Message; }
        }

        private static bool? IsLicensed()
        {
            const string query = "SELECT LicenseStatus FROM SoftwareLicensingProduct " +
                "WHERE ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL AND LicenseIsAddon=FALSE";
            using (var search = new ManagementObjectSearcher(query))
            {
                search.Options.Timeout = TimeSpan.FromSeconds(15);
                using (var rows = search.Get())
                {
                    bool found = false;
                    foreach (ManagementObject row in rows)
                    using (row)
                    {
                        if (row["LicenseStatus"] == null) continue;
                        found = true;
                        if (Convert.ToInt32(row["LicenseStatus"]) == 1) return true;
                    }
                    return found ? (bool?)false : null;
                }
            }
        }

        private async Task CheckAsync(bool requestActivation)
        {
            if (!refresh.IsEnabled) return;
            refresh.IsEnabled = activate.IsEnabled = false;
            notice.Text = "";
            try
            {
                if (requestActivation)
                {
                    status.Text = "Завершите активацию в системном окне…";
                    string dir = Environment.SystemDirectory;
                    var start = new ProcessStartInfo(Path.Combine(dir, "wscript.exe"),
                        "\"" + Path.Combine(dir, "slmgr.vbs") + "\" /ato")
                        { UseShellExecute = true, Verb = "runas", WorkingDirectory = dir };
                    try
                    {
                        using (var process = Process.Start(start))
                            await Task.Run(() => process.WaitForExit());
                    }
                    catch (System.ComponentModel.Win32Exception ex)
                    {
                        notice.Text = ex.NativeErrorCode == 1223 ? "Активация отменена." :
                            "Не удалось запустить активацию. Откройте параметры Windows. " + ex.Message;
                    }
                }
                status.Text = "Проверяем лицензию…";
                bool? licensed = await Task.Run(() => IsLicensed());
                status.Text = licensed == true ? "Windows активирована" : licensed == false ?
                    "Windows не активирована" : "Статус неизвестен. Проверьте параметры активации.";
                activate.IsEnabled = licensed != true;
            }
            catch (Exception ex)
            {
                status.Text = "Статус недоступен. Проверьте параметры Windows.";
                notice.Text = ex.Message;
                activate.IsEnabled = true;
            }
            finally { refresh.IsEnabled = true; }
        }
    }
}
