using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ZenizApp
{
    public class MainWindowController
    {
        private readonly Window _win;
        private readonly List<AppItem> _apps;
        private readonly List<TweakItem> _tweaks;
        private readonly List<CleanOption> _cleanOptions;
        private readonly List<RegistryFixItem> _regFixItems;
        private readonly List<DnsPreset> _dnsPresets;
        private List<StartupEntry> _startupEntries = new List<StartupEntry>();
        private List<UwpEntry> _uwpEntries = new List<UwpEntry>();
        private List<NetworkInterface> _adapters = new List<NetworkInterface>();

        private readonly StringBuilder _logPlainBuffer = new StringBuilder();
        private int _logCount = 0;
        private bool _isBusy = false;
        private bool _suppressTweakEvents = false;
        private bool _suppressTgAutoEvent = false;
        private bool _suppressTtbAutoEvent = false;
        private string _activeTweakCategory = "Все";
        private bool _uwpLoadedOnce = false;
        private bool _startupLoadedOnce = false;
        private bool _hostsLoadedOnce = false;

        private string _latestTgVersion = "";
        private string _latestZapretVersion = "";
        private string _latestAgVersion = "";
        private string _latestTtbVersion = "";

        // Frame & Nav
        private Border _rootBorder;
        private Button _btnAdminBadge, _btnMin, _btnMax, _btnClose;
        private Ellipse _adminDot, _dotWinget, _dotSideAdmin, _statusDot;
        private TextBlock _txtAdminBadge, _txtSideOs, _txtSideBuild, _txtSideWinget, _txtSideAdmin;
        private RadioButton _navHome, _navApps, _navBypasses, _navTweaks, _navTools, _navCustom;
        private TextBlock _txtNavAppsBadge, _txtNavTweaksBadge;
        private FrameworkElement _pageHome, _pageApps, _pageBypasses, _pageTweaks, _pageTools, _pageCustom;

        // Home
        private TextBlock _txtHeroHardware;
        private Button _btnHomeRestorePoint, _btnHomeRefreshAll, _btnQuickGaming, _btnQuickBypasses, _btnQuickTools, _btnQuickDns, _btnGoToApps;

        // Apps
        private CheckBox _chkPreferDirect;
        private Button _btnAppsRefresh, _btnInstallSelected, _btnSelectMissing, _btnSelectNone;
        private TextBox _txtAppSearch;
        private TextBlock _txtAppSearchPlaceholder;
        private UniformGrid _appsGridPanel;

        // Bypasses
        private Button _btnCheckBypassUpdates;
        private Border _badgeTgStatus, _badgeZapretStatus, _badgeAgStatus;
        private TextBlock _txtTgStatus, _txtTgVersions, _txtZapretStatus, _txtZapretVersions, _txtAgStatus, _txtAgVersions;
        private Button _btnTgInstall, _btnTgLaunch, _btnTgStop, _btnTgFolder, _btnTgGithub;
        private CheckBox _toggleTgAutostart;
        private ComboBox _cmbZapretPreset;
        private Button _btnZapretRunPreset, _btnZapretService, _btnZapretInstall, _btnZapretStop, _btnZapretFolder, _btnZapretGithub;
        private Button _btnAgInstall, _btnAgLaunch, _btnAgStop, _btnAgFolder, _btnAgGithub;

        // Tweaks
        private Button _btnTweakRestore, _btnTweakExplorer, _btnTweakGaming, _btnTweakPrivacyPreset, _btnTweakRevertAll;
        private RadioButton _chipAll, _chipGaming, _chipSystem, _chipPrivacy, _chipAppsTel, _chipUi;
        private TextBox _txtTweakSearch;
        private TextBlock _txtTweakSearchPlaceholder;
        private StackPanel _tweaksListPanel;

        // Tools Suite
        private RadioButton _subClean, _subStartup, _subUwp, _subDns, _subRegFix, _subHosts;
        private FrameworkElement _toolCleanerView, _toolStartupView, _toolUwpView, _toolDnsView, _toolRegFixView, _toolHostsView;

        // Cleaner
        private TextBlock _txtCleanSummary;
        private Button _btnCleanAnalyze, _btnCleanRun;
        private StackPanel _cleanOptionsPanel;

        // Startup
        private TextBlock _txtStartupCount;
        private Button _btnStartupRefresh;
        private StackPanel _startupListPanel;

        // UWP
        private TextBox _txtUwpSearch;
        private TextBlock _txtUwpSearchPlaceholder;
        private CheckBox _chkUwpAll;
        private Button _btnUwpRefresh, _btnUwpRemove;
        private StackPanel _uwpListPanel;

        // DNS & Pinger
        private TextBlock _txtCurrentDns, _txtPingOutput;
        private ComboBox _cmbDnsAdapter;
        private Button _btnDnsRefresh, _btnDnsFlushTool, _btnPingRun, _btnPing1111, _btnPing8888, _btnPingDiscord, _btnPingYoutube;
        private TextBox _txtPingHost;
        private UniformGrid _dnsPresetsPanel;

        // RegFix
        private TextBlock _txtRegFixSummary;
        private Button _btnRegFixSelectAll, _btnRegFixApply;
        private UniformGrid _regFixGridPanel;

        // Hosts
        private TextBox _txtHostsIp, _txtHostsDomain, _txtHostsEditor;
        private TextBlock _txtHostsDomainPlaceholder;
        private Button _btnHostsAdd, _btnHostsOpenFolder, _btnHostsReload, _btnHostsRestore, _btnHostsSave;

        // Customization
        private Button _btnCustomRefresh;
        private Border _badgeCursorStatus, _badgeTtbStatus, _badgeWindhawkStatus;
        private TextBlock _txtCursorStatus, _txtTtbStatus, _txtTtbVersions, _txtWindhawkStatus;
        private Button _btnCursorDark, _btnCursorLight, _btnCursorDefault, _btnCursorSettings;
        private Button _btnTtbInstall, _btnTtbLaunch, _btnTtbStop, _btnTtbFolder, _btnTtbGithub;
        private CheckBox _toggleTtbAutostart;
        private Button _btnWindhawkInstall, _btnWindhawkLaunch, _btnWindhawkFolder, _btnWindhawkSite;

        // Status + Log
        private Border _logDrawer;
        private ScrollViewer _logScroll;
        private StackPanel _logItemsPanel;
        private TextBlock _txtStatusMessage;
        private ProgressBar _mainProgressBar;
        private Button _btnToggleLog, _btnCopyLog, _btnClearLog;

        public MainWindowController(Window window)
        {
            _win = window;
            _apps = AppCatalog.CreateDefaultApps();
            _tweaks = TweakManager.CreateTweaks();
            _cleanOptions = CleanerEngine.CreateOptions();
            _regFixItems = RegistryFixEngine.CreateItems();
            _dnsPresets = DnsPingerEngine.GetPresets();

            BindControls();
            WireEvents();

            _win.SourceInitialized += delegate
            {
                SystemHelper.ApplyWindows11Frame(_win);
            };

            _win.StateChanged += delegate
            {
                if (_rootBorder != null)
                {
                    _rootBorder.Margin = _win.WindowState == WindowState.Maximized
                        ? new Thickness(7)
                        : new Thickness(0);
                }
            };

            _win.Loaded += async delegate
            {
                await InitializeAsync();
            };
        }

        private T Find<T>(string name) where T : class
        {
            return _win.FindName(name) as T;
        }

        private void BindControls()
        {
            _rootBorder = Find<Border>("RootBorder");
            _btnAdminBadge = Find<Button>("BtnAdminBadge");
            _adminDot = Find<Ellipse>("AdminDot");
            _txtAdminBadge = Find<TextBlock>("TxtAdminBadge");
            _btnMin = Find<Button>("BtnMin");
            _btnMax = Find<Button>("BtnMax");
            _btnClose = Find<Button>("BtnClose");

            _navHome = Find<RadioButton>("NavHome");
            _navApps = Find<RadioButton>("NavApps");
            _navBypasses = Find<RadioButton>("NavBypasses");
            _navTweaks = Find<RadioButton>("NavTweaks");
            _navTools = Find<RadioButton>("NavTools");
            _navCustom = Find<RadioButton>("NavCustom");
            _txtNavAppsBadge = Find<TextBlock>("TxtNavAppsBadge");
            _txtNavTweaksBadge = Find<TextBlock>("TxtNavTweaksBadge");

            _txtSideOs = Find<TextBlock>("TxtSideOs");
            _txtSideBuild = Find<TextBlock>("TxtSideBuild");
            _dotWinget = Find<Ellipse>("DotWinget");
            _txtSideWinget = Find<TextBlock>("TxtSideWinget");
            _dotSideAdmin = Find<Ellipse>("DotSideAdmin");
            _txtSideAdmin = Find<TextBlock>("TxtSideAdmin");

            _pageHome = Find<FrameworkElement>("PageHome");
            _pageApps = Find<FrameworkElement>("PageApps");
            _pageBypasses = Find<FrameworkElement>("PageBypasses");
            _pageTweaks = Find<FrameworkElement>("PageTweaks");
            _pageTools = Find<FrameworkElement>("PageTools");
            _pageCustom = Find<FrameworkElement>("PageCustom");

            _txtHeroHardware = Find<TextBlock>("TxtHeroHardware");
            _btnHomeRestorePoint = Find<Button>("BtnHomeRestorePoint");
            _btnHomeRefreshAll = Find<Button>("BtnHomeRefreshAll");
            _btnQuickGaming = Find<Button>("BtnQuickGaming");
            _btnQuickBypasses = Find<Button>("BtnQuickBypasses");
            _btnQuickTools = Find<Button>("BtnQuickTools");
            _btnQuickDns = Find<Button>("BtnQuickDns");
            _btnGoToApps = Find<Button>("BtnGoToApps");

            _chkPreferDirect = Find<CheckBox>("ChkPreferDirect");
            _btnAppsRefresh = Find<Button>("BtnAppsRefresh");
            _btnInstallSelected = Find<Button>("BtnInstallSelected");
            _btnSelectMissing = Find<Button>("BtnSelectMissing");
            _btnSelectNone = Find<Button>("BtnSelectNone");
            _txtAppSearch = Find<TextBox>("TxtAppSearch");
            _txtAppSearchPlaceholder = Find<TextBlock>("TxtAppSearchPlaceholder");
            _appsGridPanel = Find<UniformGrid>("AppsGridPanel");

            _btnCheckBypassUpdates = Find<Button>("BtnCheckBypassUpdates");
            _badgeTgStatus = Find<Border>("BadgeTgStatus");
            _txtTgStatus = Find<TextBlock>("TxtTgStatus");
            _txtTgVersions = Find<TextBlock>("TxtTgVersions");
            _btnTgInstall = Find<Button>("BtnTgInstall");
            _btnTgLaunch = Find<Button>("BtnTgLaunch");
            _btnTgStop = Find<Button>("BtnTgStop");
            _btnTgFolder = Find<Button>("BtnTgFolder");
            _btnTgGithub = Find<Button>("BtnTgGithub");
            _toggleTgAutostart = Find<CheckBox>("ToggleTgAutostart");

            _badgeZapretStatus = Find<Border>("BadgeZapretStatus");
            _txtZapretStatus = Find<TextBlock>("TxtZapretStatus");
            _txtZapretVersions = Find<TextBlock>("TxtZapretVersions");
            _cmbZapretPreset = Find<ComboBox>("CmbZapretPreset");
            _btnZapretRunPreset = Find<Button>("BtnZapretRunPreset");
            _btnZapretService = Find<Button>("BtnZapretService");
            _btnZapretInstall = Find<Button>("BtnZapretInstall");
            _btnZapretStop = Find<Button>("BtnZapretStop");
            _btnZapretFolder = Find<Button>("BtnZapretFolder");
            _btnZapretGithub = Find<Button>("BtnZapretGithub");

            _badgeAgStatus = Find<Border>("BadgeAgStatus");
            _txtAgStatus = Find<TextBlock>("TxtAgStatus");
            _txtAgVersions = Find<TextBlock>("TxtAgVersions");
            _btnAgInstall = Find<Button>("BtnAgInstall");
            _btnAgLaunch = Find<Button>("BtnAgLaunch");
            _btnAgStop = Find<Button>("BtnAgStop");
            _btnAgFolder = Find<Button>("BtnAgFolder");
            _btnAgGithub = Find<Button>("BtnAgGithub");

            _btnTweakRestore = Find<Button>("BtnTweakRestore");
            _btnTweakExplorer = Find<Button>("BtnTweakExplorer");
            _btnTweakGaming = Find<Button>("BtnTweakGaming");
            _btnTweakPrivacyPreset = Find<Button>("BtnTweakPrivacyPreset");
            _btnTweakRevertAll = Find<Button>("BtnTweakRevertAll");
            _chipAll = Find<RadioButton>("ChipAll");
            _chipGaming = Find<RadioButton>("ChipGaming");
            _chipSystem = Find<RadioButton>("ChipSystem");
            _chipPrivacy = Find<RadioButton>("ChipPrivacy");
            _chipAppsTel = Find<RadioButton>("ChipAppsTel");
            _chipUi = Find<RadioButton>("ChipUi");
            _txtTweakSearch = Find<TextBox>("TxtTweakSearch");
            _txtTweakSearchPlaceholder = Find<TextBlock>("TxtTweakSearchPlaceholder");
            _tweaksListPanel = Find<StackPanel>("TweaksListPanel");

            // Tools
            _subClean = Find<RadioButton>("SubClean");
            _subStartup = Find<RadioButton>("SubStartup");
            _subUwp = Find<RadioButton>("SubUwp");
            _subDns = Find<RadioButton>("SubDns");
            _subRegFix = Find<RadioButton>("SubRegFix");
            _subHosts = Find<RadioButton>("SubHosts");
            _toolCleanerView = Find<FrameworkElement>("ToolCleanerView");
            _toolStartupView = Find<FrameworkElement>("ToolStartupView");
            _toolUwpView = Find<FrameworkElement>("ToolUwpView");
            _toolDnsView = Find<FrameworkElement>("ToolDnsView");
            _toolRegFixView = Find<FrameworkElement>("ToolRegFixView");
            _toolHostsView = Find<FrameworkElement>("ToolHostsView");

            _txtCleanSummary = Find<TextBlock>("TxtCleanSummary");
            _btnCleanAnalyze = Find<Button>("BtnCleanAnalyze");
            _btnCleanRun = Find<Button>("BtnCleanRun");
            _cleanOptionsPanel = Find<StackPanel>("CleanOptionsPanel");

            _txtStartupCount = Find<TextBlock>("TxtStartupCount");
            _btnStartupRefresh = Find<Button>("BtnStartupRefresh");
            _startupListPanel = Find<StackPanel>("StartupListPanel");

            _txtUwpSearch = Find<TextBox>("TxtUwpSearch");
            _txtUwpSearchPlaceholder = Find<TextBlock>("TxtUwpSearchPlaceholder");
            _chkUwpAll = Find<CheckBox>("ChkUwpAll");
            _btnUwpRefresh = Find<Button>("BtnUwpRefresh");
            _btnUwpRemove = Find<Button>("BtnUwpRemove");
            _uwpListPanel = Find<StackPanel>("UwpListPanel");

            _txtCurrentDns = Find<TextBlock>("TxtCurrentDns");
            _txtPingOutput = Find<TextBlock>("TxtPingOutput");
            _cmbDnsAdapter = Find<ComboBox>("CmbDnsAdapter");
            _btnDnsRefresh = Find<Button>("BtnDnsRefresh");
            _btnDnsFlushTool = Find<Button>("BtnDnsFlushTool");
            _btnPingRun = Find<Button>("BtnPingRun");
            _btnPing1111 = Find<Button>("BtnPing1111");
            _btnPing8888 = Find<Button>("BtnPing8888");
            _btnPingDiscord = Find<Button>("BtnPingDiscord");
            _btnPingYoutube = Find<Button>("BtnPingYoutube");
            _txtPingHost = Find<TextBox>("TxtPingHost");
            _dnsPresetsPanel = Find<UniformGrid>("DnsPresetsPanel");

            _txtRegFixSummary = Find<TextBlock>("TxtRegFixSummary");
            _btnRegFixSelectAll = Find<Button>("BtnRegFixSelectAll");
            _btnRegFixApply = Find<Button>("BtnRegFixApply");
            _regFixGridPanel = Find<UniformGrid>("RegFixGridPanel");

            _txtHostsIp = Find<TextBox>("TxtHostsIp");
            _txtHostsDomain = Find<TextBox>("TxtHostsDomain");
            _txtHostsDomainPlaceholder = Find<TextBlock>("TxtHostsDomainPlaceholder");
            _txtHostsEditor = Find<TextBox>("TxtHostsEditor");
            _btnHostsAdd = Find<Button>("BtnHostsAdd");
            _btnHostsOpenFolder = Find<Button>("BtnHostsOpenFolder");
            _btnHostsReload = Find<Button>("BtnHostsReload");
            _btnHostsRestore = Find<Button>("BtnHostsRestore");
            _btnHostsSave = Find<Button>("BtnHostsSave");

            // Customization
            _btnCustomRefresh = Find<Button>("BtnCustomRefresh");
            _badgeCursorStatus = Find<Border>("BadgeCursorStatus");
            _txtCursorStatus = Find<TextBlock>("TxtCursorStatus");
            _btnCursorDark = Find<Button>("BtnCursorDark");
            _btnCursorLight = Find<Button>("BtnCursorLight");
            _btnCursorDefault = Find<Button>("BtnCursorDefault");
            _btnCursorSettings = Find<Button>("BtnCursorSettings");

            _badgeTtbStatus = Find<Border>("BadgeTtbStatus");
            _txtTtbStatus = Find<TextBlock>("TxtTtbStatus");
            _txtTtbVersions = Find<TextBlock>("TxtTtbVersions");
            _btnTtbInstall = Find<Button>("BtnTtbInstall");
            _btnTtbLaunch = Find<Button>("BtnTtbLaunch");
            _btnTtbStop = Find<Button>("BtnTtbStop");
            _btnTtbFolder = Find<Button>("BtnTtbFolder");
            _btnTtbGithub = Find<Button>("BtnTtbGithub");
            _toggleTtbAutostart = Find<CheckBox>("ToggleTtbAutostart");

            _badgeWindhawkStatus = Find<Border>("BadgeWindhawkStatus");
            _txtWindhawkStatus = Find<TextBlock>("TxtWindhawkStatus");
            _btnWindhawkInstall = Find<Button>("BtnWindhawkInstall");
            _btnWindhawkLaunch = Find<Button>("BtnWindhawkLaunch");
            _btnWindhawkFolder = Find<Button>("BtnWindhawkFolder");
            _btnWindhawkSite = Find<Button>("BtnWindhawkSite");

            _logDrawer = Find<Border>("LogDrawer");
            _logScroll = Find<ScrollViewer>("LogScroll");
            _logItemsPanel = Find<StackPanel>("LogItemsPanel");
            _statusDot = Find<Ellipse>("StatusDot");
            _txtStatusMessage = Find<TextBlock>("TxtStatusMessage");
            _mainProgressBar = Find<ProgressBar>("MainProgressBar");
            _btnToggleLog = Find<Button>("BtnToggleLog");
            _btnCopyLog = Find<Button>("BtnCopyLog");
            _btnClearLog = Find<Button>("BtnClearLog");
        }

        private void WireEvents()
        {
            _btnMin.Click += delegate { _win.WindowState = WindowState.Minimized; };
            _btnMax.Click += delegate
            {
                _win.WindowState = _win.WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized;
            };
            _btnClose.Click += delegate { _win.Close(); };

            _btnAdminBadge.Click += delegate
            {
                if (!SystemHelper.IsAdministrator())
                {
                    if (!SystemHelper.RestartAsAdmin())
                        Log(LogLevel.Warning, "Повышение прав администратора отменено пользователем.");
                }
                else
                {
                    Log(LogLevel.Success, "Приложение уже запущено с правами администратора.");
                }
            };

            new ActivationPage(_win,
                delegate { SwitchPage(Find<FrameworkElement>("PageActivation")); },
                delegate { _txtAppSearch.Text = "Office"; _navApps.IsChecked = true; });

            // Main Nav
            _navHome.Checked += delegate { SwitchPage(_pageHome); };
            _navApps.Checked += delegate { SwitchPage(_pageApps); };
            _navBypasses.Checked += delegate { SwitchPage(_pageBypasses); RefreshBypassUi(); };
            _navTweaks.Checked += delegate { SwitchPage(_pageTweaks); };
            _navTools.Checked += delegate { SwitchPage(_pageTools); EnsureActiveToolInitialized(); };
            _navCustom.Checked += delegate { SwitchPage(_pageCustom); RefreshCustomizationUi(); };

            // Home quick actions
            _btnGoToApps.Click += delegate { _navApps.IsChecked = true; };
            _btnQuickBypasses.Click += delegate { _navBypasses.IsChecked = true; };
            _btnQuickTools.Click += delegate { _navTools.IsChecked = true; };
            _btnHomeRefreshAll.Click += async delegate { await RefreshAllStatesAsync(); };
            _btnHomeRestorePoint.Click += async delegate { await RunRestorePointAsync(); };
            _btnQuickGaming.Click += async delegate { await ApplyPresetAsync(true, false); };
            _btnQuickDns.Click += async delegate { await RunFlushDnsAsync(); };

            // Apps
            _pageApps.SizeChanged += delegate { _appsGridPanel.Columns = _pageApps.ActualWidth < 750 ? 1 : 2; };
            _txtAppSearch.TextChanged += delegate
            {
                _txtAppSearchPlaceholder.Visibility = string.IsNullOrEmpty(_txtAppSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
                RenderAppCards();
            };
            _btnAppsRefresh.Click += async delegate { await RefreshAllStatesAsync(); };
            _btnSelectMissing.Click += delegate
            {
                foreach (var a in _apps) a.IsSelected = !a.IsInstalled;
                RenderAppCards();
                UpdateSelectedAppsCounter();
            };
            _btnSelectNone.Click += delegate
            {
                foreach (var a in _apps) a.IsSelected = false;
                RenderAppCards();
                UpdateSelectedAppsCounter();
            };
            _btnInstallSelected.Click += async delegate { await InstallSelectedAppsAsync(); };

            // Bypasses
            _btnCheckBypassUpdates.Click += async delegate { await CheckBypassReleasesAsync(); };
            _btnTgInstall.Click += async delegate { await RunTgInstallAsync(); };
            _btnTgLaunch.Click += delegate { BypassManager.LaunchTgProxy(Log); RefreshBypassUi(); };
            _btnTgStop.Click += delegate { BypassManager.StopProcessByName("TgWsProxy", Log); RefreshBypassUi(); };
            _btnTgFolder.Click += delegate { SystemHelper.OpenFolder(BypassManager.TgProxyDir); };
            _btnTgGithub.Click += delegate { SystemHelper.OpenUrl("https://github.com/" + BypassManager.TgProxyRepo); };
            _toggleTgAutostart.Checked += delegate
            {
                if (_suppressTgAutoEvent) return;
                if (!File.Exists(BypassManager.TgProxyExe))
                {
                    Log(LogLevel.Warning, "Сначала скачайте tg-ws-proxy, прежде чем включать автозагрузку.");
                    _suppressTgAutoEvent = true; _toggleTgAutostart.IsChecked = false; _suppressTgAutoEvent = false;
                    return;
                }
                BypassManager.SetTgAutostart(true, Log);
            };
            _toggleTgAutostart.Unchecked += delegate
            {
                if (_suppressTgAutoEvent) return;
                BypassManager.SetTgAutostart(false, Log);
            };

            _btnZapretInstall.Click += async delegate { await RunZapretInstallAsync(); };
            _btnZapretRunPreset.Click += delegate
            {
                string selected = _cmbZapretPreset.SelectedItem as string;
                if (string.IsNullOrEmpty(selected))
                {
                    Log(LogLevel.Warning, "Сначала скачайте zapret-discord-youtube и выберите стратегию (.bat).");
                    return;
                }
                BypassManager.LaunchZapretBat(selected, Log);
                Task.Delay(1200).ContinueWith(delegate { _win.Dispatcher.Invoke(new Action(RefreshBypassUi)); });
            };
            _btnZapretService.Click += delegate { BypassManager.LaunchZapretBat("service.bat", Log); };
            _btnZapretStop.Click += delegate { BypassManager.StopProcessByName("winws", Log); RefreshBypassUi(); };
            _btnZapretFolder.Click += delegate { SystemHelper.OpenFolder(BypassManager.ZapretDir); };
            _btnZapretGithub.Click += delegate { SystemHelper.OpenUrl("https://github.com/" + BypassManager.ZapretRepo); };

            _btnAgInstall.Click += async delegate { await RunAgInstallAsync(); };
            _btnAgLaunch.Click += delegate
            {
                BypassManager.LaunchAgUnlocker(Log);
                Task.Delay(1200).ContinueWith(delegate { _win.Dispatcher.Invoke(new Action(RefreshBypassUi)); });
            };
            _btnAgStop.Click += delegate { BypassManager.StopProcessByName("ag_unlocker", Log); RefreshBypassUi(); };
            _btnAgFolder.Click += delegate
            {
                var st = BypassManager.GetAgUnlockerState();
                SystemHelper.OpenFolder(st.InstallDir);
            };
            _btnAgGithub.Click += delegate { SystemHelper.OpenUrl("https://github.com/" + BypassManager.AgUnlockerRepo + "/releases"); };

            // Tweaks
            _chipAll.Checked += delegate { _activeTweakCategory = "Все"; RenderTweakCards(); };
            _chipGaming.Checked += delegate { _activeTweakCategory = "Игры и FPS"; RenderTweakCards(); };
            _chipSystem.Checked += delegate { _activeTweakCategory = "Система"; RenderTweakCards(); };
            _chipPrivacy.Checked += delegate { _activeTweakCategory = "Приватность"; RenderTweakCards(); };
            _chipAppsTel.Checked += delegate { _activeTweakCategory = "Телеметрия ПО"; RenderTweakCards(); };
            _chipUi.Checked += delegate { _activeTweakCategory = "Интерфейс"; RenderTweakCards(); };
            _txtTweakSearch.TextChanged += delegate
            {
                _txtTweakSearchPlaceholder.Visibility = string.IsNullOrEmpty(_txtTweakSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
                RenderTweakCards();
            };

            _btnTweakRestore.Click += async delegate { await RunRestorePointAsync(); };
            _btnTweakExplorer.Click += delegate
            {
                Log(LogLevel.Info, "Перезапуск Проводника Windows...");
                SystemHelper.RestartExplorer();
                Log(LogLevel.Success, "Проводник перезапущен.");
            };
            _btnTweakGaming.Click += async delegate { await ApplyPresetAsync(true, false); };
            _btnTweakPrivacyPreset.Click += async delegate { await ApplyPresetAsync(false, true); };
            _btnTweakRevertAll.Click += async delegate { await RevertAllTweaksAsync(); };

            // Tools sub-tabs
            _subClean.Checked += delegate { SwitchToolView(_toolCleanerView); RenderCleanerOptions(); };
            _subStartup.Checked += async delegate { SwitchToolView(_toolStartupView); await LoadStartupAsync(); };
            _subUwp.Checked += async delegate { SwitchToolView(_toolUwpView); if (!_uwpLoadedOnce) await LoadUwpAsync(); };
            _subDns.Checked += delegate { SwitchToolView(_toolDnsView); RefreshDnsAdaptersUi(); };
            _subRegFix.Checked += delegate { SwitchToolView(_toolRegFixView); RefreshRegFixUi(); };
            _subHosts.Checked += delegate { SwitchToolView(_toolHostsView); if (!_hostsLoadedOnce) ReloadHostsUi(); };

            // Tool: Cleaner
            _btnCleanAnalyze.Click += async delegate { await AnalyzeCleanerAsync(); };
            _btnCleanRun.Click += async delegate { await RunCleanerAsync(); };

            // Tool: Startup
            _btnStartupRefresh.Click += async delegate { await LoadStartupAsync(); };

            // Tool: UWP
            _txtUwpSearch.TextChanged += delegate
            {
                _txtUwpSearchPlaceholder.Visibility = string.IsNullOrEmpty(_txtUwpSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
                RenderUwpList();
            };
            _chkUwpAll.Click += async delegate { await LoadUwpAsync(); };
            _btnUwpRefresh.Click += async delegate { await LoadUwpAsync(); };
            _btnUwpRemove.Click += async delegate { await RemoveSelectedUwpAsync(); };

            // Tool: DNS & Pinger
            _cmbDnsAdapter.SelectionChanged += delegate { UpdateCurrentDnsLabel(); };
            _btnDnsRefresh.Click += delegate { RefreshDnsAdaptersUi(); };
            _btnDnsFlushTool.Click += async delegate { await RunFlushDnsAsync(); };
            _btnPingRun.Click += async delegate { await RunPingAsync(_txtPingHost.Text); };
            _btnPing1111.Click += async delegate { _txtPingHost.Text = "1.1.1.1"; await RunPingAsync("1.1.1.1"); };
            _btnPing8888.Click += async delegate { _txtPingHost.Text = "8.8.8.8"; await RunPingAsync("8.8.8.8"); };
            _btnPingDiscord.Click += async delegate { _txtPingHost.Text = "discord.com"; await RunPingAsync("discord.com"); };
            _btnPingYoutube.Click += async delegate { _txtPingHost.Text = "youtube.com"; await RunPingAsync("youtube.com"); };

            // Tool: RegFix
            _btnRegFixSelectAll.Click += delegate
            {
                bool anyOff = _regFixItems.Any(i => !i.IsSelected);
                foreach (var i in _regFixItems) i.IsSelected = anyOff;
                RenderRegFixGrid();
            };
            _btnRegFixApply.Click += async delegate { await ApplyRegFixesAsync(); };

            // Tool: Hosts
            _txtHostsDomain.TextChanged += delegate
            {
                _txtHostsDomainPlaceholder.Visibility = string.IsNullOrEmpty(_txtHostsDomain.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _btnHostsAdd.Click += delegate
            {
                string ip = (_txtHostsIp.Text ?? "").Trim();
                string dom = (_txtHostsDomain.Text ?? "").Trim();
                if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(dom))
                {
                    Log(LogLevel.Warning, "Укажите IP и домен для добавления в HOSTS.");
                    return;
                }
                string sep = _txtHostsEditor.Text.EndsWith("\n") || string.IsNullOrEmpty(_txtHostsEditor.Text) ? "" : Environment.NewLine;
                _txtHostsEditor.Text = _txtHostsEditor.Text + sep + ip + "       " + dom + Environment.NewLine;
                _txtHostsDomain.Text = "";
                Log(LogLevel.Info, "Добавлена строка (не забудьте нажать «Сохранить HOSTS»): " + ip + " " + dom);
            };
            _btnHostsOpenFolder.Click += delegate { SystemHelper.OpenFolder(System.IO.Path.GetDirectoryName(HostsEngine.HostsFilePath)); };
            _btnHostsReload.Click += delegate { ReloadHostsUi(); };
            _btnHostsSave.Click += delegate
            {
                if (!EnsureAdminOrPrompt("Сохранение файла HOSTS требует прав администратора.")) return;
                HostsEngine.SaveHosts(_txtHostsEditor.Text, Log);
                SetStatus("Файл HOSTS сохранён", false, 0);
            };
            _btnHostsRestore.Click += delegate
            {
                if (!EnsureAdminOrPrompt("Сброс файла HOSTS требует прав администратора.")) return;
                var c = MessageBox.Show("Восстановить стандартный файл Windows HOSTS?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (c != MessageBoxResult.Yes) return;
                if (HostsEngine.RestoreDefault(Log)) ReloadHostsUi();
            };

            // Customization
            _btnCustomRefresh.Click += async delegate { RefreshCustomizationUi(); await CheckTranslucentTbReleaseAsync(false); };
            _btnCursorDark.Click += delegate
            {
                if (CustomizationManager.ApplyCursorTheme(true, Log))
                    SetStatus("Установлен курсор Windows 11 Dark", false, 0);
                RefreshCustomizationUi();
            };
            _btnCursorLight.Click += delegate
            {
                if (CustomizationManager.ApplyCursorTheme(false, Log))
                    SetStatus("Установлен курсор Windows 11 Light", false, 0);
                RefreshCustomizationUi();
            };
            _btnCursorDefault.Click += delegate
            {
                if (CustomizationManager.RestoreDefaultCursors(Log))
                    SetStatus("Возвращён стандартный курсор Windows", false, 0);
                RefreshCustomizationUi();
            };
            _btnCursorSettings.Click += delegate { CustomizationManager.OpenMouseCursorSettings(); };

            _btnTtbInstall.Click += async delegate { await RunTtbInstallAsync(); };
            _btnTtbLaunch.Click += delegate
            {
                CustomizationManager.LaunchTranslucentTb(Log);
                Task.Delay(900).ContinueWith(delegate { _win.Dispatcher.Invoke(new Action(RefreshCustomizationUi)); });
            };
            _btnTtbStop.Click += delegate { BypassManager.StopProcessByName("TranslucentTB", Log); RefreshCustomizationUi(); };
            _btnTtbFolder.Click += delegate { SystemHelper.OpenFolder(CustomizationManager.TranslucentTbDir); };
            _btnTtbGithub.Click += delegate { SystemHelper.OpenUrl("https://github.com/" + CustomizationManager.TranslucentTbRepo); };
            _toggleTtbAutostart.Checked += delegate
            {
                if (_suppressTtbAutoEvent) return;
                if (!CustomizationManager.GetTranslucentTbState().IsInstalled)
                {
                    Log(LogLevel.Warning, "Сначала скачайте TranslucentTB, прежде чем включать автозагрузку.");
                    _suppressTtbAutoEvent = true; _toggleTtbAutostart.IsChecked = false; _suppressTtbAutoEvent = false;
                    return;
                }
                CustomizationManager.SetTtbAutostart(true, Log);
            };
            _toggleTtbAutostart.Unchecked += delegate
            {
                if (_suppressTtbAutoEvent) return;
                CustomizationManager.SetTtbAutostart(false, Log);
            };

            _btnWindhawkInstall.Click += async delegate { await RunWindhawkInstallAsync(); };
            _btnWindhawkLaunch.Click += delegate
            {
                CustomizationManager.LaunchWindhawk(Log);
                Task.Delay(900).ContinueWith(delegate { _win.Dispatcher.Invoke(new Action(RefreshCustomizationUi)); });
            };
            _btnWindhawkFolder.Click += delegate
            {
                var st = CustomizationManager.GetWindhawkState();
                SystemHelper.OpenFolder(st.InstallDir);
            };
            _btnWindhawkSite.Click += delegate { SystemHelper.OpenUrl("https://windhawk.net/mods"); };

            // Log Drawer
            _btnToggleLog.Click += delegate
            {
                bool open = _logDrawer.Visibility != Visibility.Visible;
                _logDrawer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                UpdateLogButtonLabel();
            };
            _btnCopyLog.Click += delegate
            {
                try { Clipboard.SetText(_logPlainBuffer.ToString()); SetStatus("Журнал скопирован в буфер обмена", false, 0); }
                catch { }
            };
            _btnClearLog.Click += delegate
            {
                _logItemsPanel.Children.Clear();
                _logPlainBuffer.Clear();
                _logCount = 0;
                UpdateLogButtonLabel();
            };
        }

        private void SwitchPage(FrameworkElement target)
        {
            var activation = Find<FrameworkElement>("PageActivation");
            activation.Visibility = target == activation ? Visibility.Visible : Visibility.Collapsed;
            _pageHome.Visibility = target == _pageHome ? Visibility.Visible : Visibility.Collapsed;
            _pageApps.Visibility = target == _pageApps ? Visibility.Visible : Visibility.Collapsed;
            _pageBypasses.Visibility = target == _pageBypasses ? Visibility.Visible : Visibility.Collapsed;
            _pageTweaks.Visibility = target == _pageTweaks ? Visibility.Visible : Visibility.Collapsed;
            _pageTools.Visibility = target == _pageTools ? Visibility.Visible : Visibility.Collapsed;
            _pageCustom.Visibility = target == _pageCustom ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SwitchToolView(FrameworkElement target)
        {
            _toolCleanerView.Visibility = target == _toolCleanerView ? Visibility.Visible : Visibility.Collapsed;
            _toolStartupView.Visibility = target == _toolStartupView ? Visibility.Visible : Visibility.Collapsed;
            _toolUwpView.Visibility = target == _toolUwpView ? Visibility.Visible : Visibility.Collapsed;
            _toolDnsView.Visibility = target == _toolDnsView ? Visibility.Visible : Visibility.Collapsed;
            _toolRegFixView.Visibility = target == _toolRegFixView ? Visibility.Visible : Visibility.Collapsed;
            _toolHostsView.Visibility = target == _toolHostsView ? Visibility.Visible : Visibility.Collapsed;
        }

        private void EnsureActiveToolInitialized()
        {
            RenderCleanerOptions();
            RenderDnsPresets();
            if (!_startupLoadedOnce && _subStartup.IsChecked == true)
            {
                var _ = LoadStartupAsync();
            }
        }

        private async Task InitializeAsync()
        {
            Log(LogLevel.Info, "Запуск Optimizer (by zeniz)...");
            SetStatus("Сканирование системы, программ и твиков...", true, -1);

            var sys = await Task.Run(delegate { return SystemHelper.CollectSystemSummary(); });
            ApplySystemSummaryUi(sys);

            await RefreshAllStatesAsync();
            RenderCleanerOptions();
            RenderDnsPresets();

            var _ = CheckBypassReleasesAsync(true);
            var __ = CheckTranslucentTbReleaseAsync(true);
        }

        private void ApplySystemSummaryUi(SystemSummary sys)
        {
            _txtSideOs.Text = sys.OsName;
            _txtSideBuild.Text = sys.OsBuild;
            _txtHeroHardware.Text = string.Format("{0}  •  {1}  •  {2}", sys.OsName, sys.CpuName, sys.RamText);

            _dotWinget.Fill = MakeBrush("#E6E6E6");
            _txtSideWinget.Text = sys.HasWinget ? "WinGet доступен" : "WinGet не найден (Direct)";

            if (sys.IsAdmin)
            {
                _btnAdminBadge.Style = (Style)Application.Current.FindResource("SecondaryButton");
                _adminDot.Fill = MakeBrush("#E6E6E6");
                _txtAdminBadge.Text = "Администратор";
                _txtAdminBadge.Foreground = MakeBrush("#E6E6E6");
                _dotSideAdmin.Fill = MakeBrush("#E6E6E6");
                _txtSideAdmin.Text = "Права администратора";
            }
            else
            {
                _btnAdminBadge.Style = (Style)Application.Current.FindResource("AdminDangerButton");
                _adminDot.Fill = MakeBrush("#E6E6E6");
                _txtAdminBadge.Text = "Выдать права администратора";
                _txtAdminBadge.Foreground = MakeBrush("#FFFFFF");
                _dotSideAdmin.Fill = MakeBrush("#E6E6E6");
                _txtSideAdmin.Text = "Без прав админа";
            }
        }

        private async Task RefreshAllStatesAsync()
        {
            SetStatus("Обновление статусов приложений, обходов и твиков...", true, -1);
            await Task.Run(delegate
            {
                AppCatalog.RefreshInstalledStates(_apps);
                TweakManager.RefreshTweakStates(_tweaks);
                RegistryFixEngine.RefreshStates(_regFixItems);
            });

            RenderAppCards();
            RenderTweakCards();
            RefreshBypassUi();
            RefreshCustomizationUi();
            UpdateKpis();
            UpdateSelectedAppsCounter();

            SetStatus("Готово к работе", false, 0);
        }

        private void UpdateKpis()
        {
            _txtNavAppsBadge.Text = _apps.Count.ToString();
            _txtNavTweaksBadge.Text = _tweaks.Count.ToString();
        }

        // ==================== APPS UI ====================

        private void RenderAppCards()
        {
            _appsGridPanel.Children.Clear();
            _appsGridPanel.Columns = _pageApps.ActualWidth > 0 && _pageApps.ActualWidth < 750 ? 1 : 2;
            string query = (_txtAppSearch.Text ?? "").Trim().ToLowerInvariant();
            foreach (var app in _apps)
            {
                if (!string.IsNullOrEmpty(query))
                {
                    bool match = app.Name.ToLowerInvariant().Contains(query) ||
                                 app.Category.ToLowerInvariant().Contains(query) ||
                                 app.Description.ToLowerInvariant().Contains(query);
                    if (!match) continue;
                }
                _appsGridPanel.Children.Add(BuildAppCard(app));
            }
            ShowEmptySearch(_appsGridPanel);
        }

        private static void ShowEmptySearch(Panel panel)
        {
            if (panel.Children.Count == 0)
                panel.Children.Add(new TextBlock { Text = "Ничего не найдено. Измените фильтр.",
                    Foreground = MakeBrush("#BDBDBD"), Margin = new Thickness(4, 12, 0, 0) });
        }

        private UIElement BuildAppCard(AppItem app)
        {
            var card = new Border
            {
                Background = MakeBrush("#0F0F0F"),
                BorderBrush = MakeBrush(app.IsSelected ? "#E6E6E6" : "#242424"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(15, 14, 15, 14),
                Margin = new Thickness(0, 0, 12, 12)
            };
            card.MouseEnter += delegate { card.Background = MakeBrush("#161616"); };
            card.MouseLeave += delegate { card.Background = MakeBrush("#0F0F0F"); };

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var iconBox = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(10),
                Background = MakeAlphaBrush(app.AccentColor, 36),
                BorderBrush = MakeAlphaBrush(app.AccentColor, 95),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(app.IconData),
                    Fill = MakeBrush(app.AccentColor),
                    Width = 20,
                    Height = 20,
                    Stretch = Stretch.Uniform
                }
            };
            Grid.SetColumn(iconBox, 0);
            top.Children.Add(iconBox);

            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameRow = new WrapPanel { Orientation = Orientation.Horizontal };
            nameRow.Children.Add(new TextBlock
            {
                Text = app.Name,
                FontSize = 14.5,
                FontFamily = new FontFamily("Segoe UI Semibold"),
                Foreground = MakeBrush("#F7F7F7"),
                VerticalAlignment = VerticalAlignment.Center
            });
            nameRow.Children.Add(MakePill(app.Category, "#1A1A1A", "#B5B5B5"));
            titleStack.Children.Add(nameRow);

            var statusRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
            statusRow.Children.Add(new Ellipse
            {
                Width = 6.5,
                Height = 6.5,
                Fill = MakeBrush(app.IsInstalled ? "#E6E6E6" : "#989898"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            statusRow.Children.Add(new TextBlock
            {
                Text = app.IsInstalled ? "Установлено" : "Не установлено",
                FontSize = 11.5,
                Foreground = MakeBrush(app.IsInstalled ? "#E6E6E6" : "#B5B5B5")
            });
            statusRow.Children.Add(new TextBlock { Text = "  •  " + app.BadgeText, FontSize = 11, Foreground = MakeBrush("#989898") });
            titleStack.Children.Add(statusRow);
            Grid.SetColumn(titleStack, 1);
            top.Children.Add(titleStack);

            var chk = new CheckBox
            {
                Style = (Style)Application.Current.FindResource("ModernCheckBox"),
                IsChecked = app.IsSelected,
                VerticalAlignment = VerticalAlignment.Top,
                ToolTip = "Выбрать для пакетной установки"
            };
            chk.Checked += delegate { app.IsSelected = true; card.BorderBrush = MakeBrush("#E6E6E6"); UpdateSelectedAppsCounter(); };
            chk.Unchecked += delegate { app.IsSelected = false; card.BorderBrush = MakeBrush("#242424"); UpdateSelectedAppsCounter(); };
            Grid.SetColumn(chk, 2);
            top.Children.Add(chk);
            Grid.SetRow(top, 0);
            root.Children.Add(top);

            var desc = new TextBlock
            {
                Text = app.Description,
                FontSize = 12,
                Foreground = MakeBrush("#B5B5B5"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 12),
                MinHeight = 32
            };
            Grid.SetRow(desc, 1);
            root.Children.Add(desc);

            var actions = new Grid();
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var btnInstall = new Button
            {
                Style = (Style)Application.Current.FindResource(app.IsInstalled ? "SecondaryButton" : "PrimaryButton"),
                Content = app.IsInstalled ? "Переустановить" : "Установить",
                Padding = new Thickness(14, 6, 14, 6),
                IsEnabled = !_isBusy
            };
            btnInstall.Click += async delegate { await InstallSingleAppAsync(app); };
            Grid.SetColumn(btnInstall, 0);
            actions.Children.Add(btnInstall);

            var btnSite = new Button
            {
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Content = "Сайт ↗",
                Padding = new Thickness(10, 6, 10, 6),
                ToolTip = app.HomepageUrl
            };
            btnSite.Click += delegate { SystemHelper.OpenUrl(app.HomepageUrl); };
            Grid.SetColumn(btnSite, 2);
            actions.Children.Add(btnSite);

            Grid.SetRow(actions, 2);
            root.Children.Add(actions);

            card.Child = root;
            return card;
        }

        private void UpdateSelectedAppsCounter()
        {
            int count = _apps.Count(a => a.IsSelected);
            _btnInstallSelected.Content = string.Format("Установить выбранные ({0})", count);
            _btnInstallSelected.IsEnabled = count > 0 && !_isBusy;
        }

        private async Task InstallSingleAppAsync(AppItem app)
        {
            if (_isBusy) return;
            SetBusy(true);
            bool preferDirect = _chkPreferDirect.IsChecked == true;
            try
            {
                OpenLogDrawerIfClosed();
                bool ok = await InstallerEngine.InstallAppAsync(app, preferDirect, Log, HandleProgress);
                if (ok) app.IsSelected = false;
                await Task.Run(delegate { AppCatalog.RefreshInstalledStates(_apps); });
                RenderAppCards();
                UpdateKpis();
                SetStatus((ok ? "Готово: " : "Ошибка установки: ") + app.Name, false, 0);
            }
            finally
            {
                SetBusy(false);
                RenderAppCards();
                UpdateSelectedAppsCounter();
            }
        }

        private async Task InstallSelectedAppsAsync()
        {
            if (_isBusy) return;
            var targets = _apps.Where(a => a.IsSelected).ToList();
            if (targets.Count == 0) return;

            SetBusy(true);
            bool preferDirect = _chkPreferDirect.IsChecked == true;
            OpenLogDrawerIfClosed();
            int okCount = 0;
            try
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    var app = targets[i];
                    Log(LogLevel.Info, string.Format("=== [{0}/{1}] Установка {2} ===", i + 1, targets.Count, app.Name));
                    bool ok = await InstallerEngine.InstallAppAsync(app, preferDirect, Log, HandleProgress);
                    if (ok) { okCount++; app.IsSelected = false; }
                }
                await Task.Run(delegate { AppCatalog.RefreshInstalledStates(_apps); });
                Log(okCount == targets.Count ? LogLevel.Success : okCount == 0 ? LogLevel.Error : LogLevel.Warning, string.Format("Пакетная установка завершена: успешно {0} из {1}.", okCount, targets.Count));
                SetStatus(string.Format("Установлено {0} из {1} программ", okCount, targets.Count), false, 0);
            }
            finally
            {
                SetBusy(false);
                RenderAppCards();
                UpdateKpis();
                UpdateSelectedAppsCounter();
            }
        }

        // ==================== BYPASSES UI ====================

        private void RefreshBypassUi()
        {
            var tg = BypassManager.GetTgProxyState();
            if (tg.IsInstalled)
            {
                _badgeTgStatus.Background = MakeBrush("#202020");
                _txtTgStatus.Text = tg.IsRunning ? "Запущен" : "Установлен";
                _txtTgStatus.Foreground = MakeBrush("#E6E6E6");
                _btnTgInstall.Content = "Обновить (GitHub)";
            }
            else
            {
                _badgeTgStatus.Background = MakeBrush("#1F1F1F");
                _txtTgStatus.Text = "Не установлен";
                _txtTgStatus.Foreground = MakeBrush("#B5B5B5");
                _btnTgInstall.Content = "Скачать с GitHub";
            }

            _txtTgVersions.Text = string.Format("Локально: {0}  •  GitHub: {1}",
                string.IsNullOrEmpty(tg.LocalVersion) ? "—" : tg.LocalVersion,
                string.IsNullOrEmpty(_latestTgVersion) ? "проверка..." : _latestTgVersion);
            _btnTgLaunch.IsEnabled = tg.IsInstalled && !_isBusy;
            _btnTgStop.IsEnabled = tg.IsRunning && !_isBusy;
            _suppressTgAutoEvent = true;
            _toggleTgAutostart.IsChecked = tg.AutostartEnabled;
            _suppressTgAutoEvent = false;

            var zap = BypassManager.GetZapretState();
            if (zap.IsInstalled)
            {
                _badgeZapretStatus.Background = MakeBrush("#202020");
                _txtZapretStatus.Text = zap.IsRunning ? "winws активен" : "Установлен";
                _txtZapretStatus.Foreground = MakeBrush("#E6E6E6");
                _btnZapretInstall.Content = "Обновить (GitHub ZIP)";
            }
            else
            {
                _badgeZapretStatus.Background = MakeBrush("#1F1F1F");
                _txtZapretStatus.Text = "Не установлен";
                _txtZapretStatus.Foreground = MakeBrush("#B5B5B5");
                _btnZapretInstall.Content = "Скачать с GitHub (ZIP)";
            }

            _txtZapretVersions.Text = string.Format("Локально: {0}  •  GitHub: {1}",
                string.IsNullOrEmpty(zap.LocalVersion) ? "—" : zap.LocalVersion,
                string.IsNullOrEmpty(_latestZapretVersion) ? "проверка..." : _latestZapretVersion);

            string prevSel = _cmbZapretPreset.SelectedItem as string;
            _cmbZapretPreset.Items.Clear();
            if (zap.AvailablePresets.Count > 0)
            {
                foreach (string bat in zap.AvailablePresets) _cmbZapretPreset.Items.Add(bat);
                if (!string.IsNullOrEmpty(prevSel) && zap.AvailablePresets.Contains(prevSel)) _cmbZapretPreset.SelectedItem = prevSel;
                else _cmbZapretPreset.SelectedItem = zap.AvailablePresets.FirstOrDefault(x => x.Equals("general.bat", StringComparison.OrdinalIgnoreCase)) ?? zap.AvailablePresets[0];
            }
            else
            {
                _cmbZapretPreset.Items.Add("Сначала скачайте zapret...");
                _cmbZapretPreset.SelectedIndex = 0;
            }
            _btnZapretRunPreset.IsEnabled = zap.AvailablePresets.Count > 0 && !_isBusy;
            _btnZapretService.IsEnabled = zap.IsInstalled && !_isBusy;
            _btnZapretStop.IsEnabled = zap.IsRunning && !_isBusy;

            var ag = BypassManager.GetAgUnlockerState();
            if (ag.IsInstalled)
            {
                _badgeAgStatus.Background = MakeBrush("#202020");
                _txtAgStatus.Text = ag.IsRunning ? "Запущен" : "Установлен";
                _txtAgStatus.Foreground = MakeBrush("#E6E6E6");
                _btnAgInstall.Content = "Обновить (GitHub)";
            }
            else
            {
                _badgeAgStatus.Background = MakeBrush("#1F1F1F");
                _txtAgStatus.Text = "Не установлен";
                _txtAgStatus.Foreground = MakeBrush("#B5B5B5");
                _btnAgInstall.Content = "Скачать с GitHub";
            }

            _txtAgVersions.Text = string.Format("Локально: {0}  •  GitHub: {1}",
                string.IsNullOrEmpty(ag.LocalVersion) ? "—" : ag.LocalVersion,
                string.IsNullOrEmpty(_latestAgVersion) ? "проверка..." : _latestAgVersion);
            _btnAgLaunch.IsEnabled = ag.IsInstalled && !_isBusy;
            _btnAgStop.IsEnabled = ag.IsRunning && !_isBusy;

            UpdateKpis();
        }

        private async Task CheckBypassReleasesAsync(bool silent = false)
        {
            if (!silent) Log(LogLevel.Info, "Проверка последних релизов обходов на GitHub...");
            try
            {
                var tgTask = BypassManager.FetchTgProxyLatestAsync();
                var zapTask = BypassManager.FetchZapretLatestAsync();
                var agTask = BypassManager.FetchAgUnlockerLatestAsync();
                await Task.WhenAll(tgTask, zapTask, agTask);
                if (tgTask.Result != null) _latestTgVersion = tgTask.Result.TagName;
                if (zapTask.Result != null) _latestZapretVersion = zapTask.Result.TagName;
                if (agTask.Result != null) _latestAgVersion = agTask.Result.TagName;
                if (!silent) Log(LogLevel.Success, string.Format("Актуальные релизы GitHub: tg-ws-proxy {0}, zapret {1}, AI Unlocker {2}", _latestTgVersion, _latestZapretVersion, _latestAgVersion));
            }
            catch (Exception ex)
            {
                if (!silent) Log(LogLevel.Warning, "Не удалось проверить релизы GitHub: " + ex.Message);
            }
            RefreshBypassUi();
        }

        private async Task RunTgInstallAsync()
        {
            if (_isBusy) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            try
            {
                bool ok = await BypassManager.InstallOrUpdateTgProxyAsync(Log, HandleProgress);
                SetStatus(ok ? "tg-ws-proxy установлен и готов к запуску" : "Ошибка установки tg-ws-proxy", false, 0);
            }
            finally { SetBusy(false); RefreshBypassUi(); }
        }

        private async Task RunZapretInstallAsync()
        {
            if (_isBusy) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            try
            {
                bool ok = await BypassManager.InstallOrUpdateZapretAsync(Log, HandleProgress);
                SetStatus(ok ? "zapret-discord-youtube распакован в C:\\zapret" : "Ошибка установки zapret", false, 0);
            }
            finally { SetBusy(false); RefreshBypassUi(); }
        }

        private async Task RunAgInstallAsync()
        {
            if (_isBusy) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            try
            {
                bool ok = await BypassManager.InstallOrUpdateAgUnlockerAsync(Log, HandleProgress);
                SetStatus(ok ? "AI Unlocker (Antigravity) установлен" : "Ошибка установки AI Unlocker", false, 0);
            }
            finally { SetBusy(false); RefreshBypassUi(); }
        }

        // ==================== TWEAKS UI ====================

        private void RenderTweakCards()
        {
            _suppressTweakEvents = true;
            _tweaksListPanel.Children.Clear();
            string q = (_txtTweakSearch != null ? _txtTweakSearch.Text : "") ?? "";
            q = q.Trim().ToLowerInvariant();

            foreach (var tweak in _tweaks)
            {
                if (_activeTweakCategory != "Все" && tweak.Category != _activeTweakCategory) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = tweak.Title.ToLowerInvariant().Contains(q) ||
                               tweak.Description.ToLowerInvariant().Contains(q) ||
                               tweak.Category.ToLowerInvariant().Contains(q);
                    if (!hit) continue;
                }
                _tweaksListPanel.Children.Add(BuildTweakRow(tweak));
            }
            ShowEmptySearch(_tweaksListPanel);
            _suppressTweakEvents = false;
        }

        private UIElement BuildTweakRow(TweakItem tweak)
        {
            var border = new Border
            {
                Background = MakeBrush("#0F0F0F"),
                BorderBrush = MakeBrush(tweak.IsApplied ? "#858585" : "#242424"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            var header = new WrapPanel { Orientation = Orientation.Horizontal };

            header.Children.Add(new TextBlock
            {
                Text = tweak.Title,
                FontSize = 13.5,
                FontFamily = new FontFamily("Segoe UI Semibold"),
                Foreground = MakeBrush("#F7F7F7"),
                VerticalAlignment = VerticalAlignment.Center
            });
            header.Children.Add(MakePill(tweak.Category, "#1A1A1A", "#B5B5B5"));
            bool safe = tweak.RiskBadge == "Безопасно";
            header.Children.Add(MakePill(tweak.RiskBadge, safe ? "#202020" : "#E6E6E6", safe ? "#E6E6E6" : "#080808"));
            if (tweak.RequiresAdmin) header.Children.Add(MakePill("Admin", "#202020", "#E6E6E6"));
            if (tweak.RequiresReboot) header.Children.Add(MakePill("Перезагрузка", "#1E1E1E", "#E6E6E6"));

            left.Children.Add(header);
            left.Children.Add(new TextBlock
            {
                Text = tweak.Description,
                FontSize = 12,
                Foreground = MakeBrush("#B5B5B5"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 0, 0)
            });

            Grid.SetColumn(left, 0);
            grid.Children.Add(left);

            var toggle = new CheckBox
            {
                Style = (Style)Application.Current.FindResource("ModernToggleSwitch"),
                IsChecked = tweak.IsApplied,
                VerticalAlignment = VerticalAlignment.Center
            };
            toggle.Click += async delegate
            {
                if (_suppressTweakEvents) return;
                bool desired = toggle.IsChecked == true;
                bool appliedOk = await ToggleSingleTweakAsync(tweak, desired);
                if (!appliedOk)
                {
                    _suppressTweakEvents = true; toggle.IsChecked = tweak.IsApplied; _suppressTweakEvents = false;
                }
                else
                {
                    border.BorderBrush = MakeBrush(tweak.IsApplied ? "#858585" : "#242424");
                }
            };
            Grid.SetColumn(toggle, 1);
            grid.Children.Add(toggle);

            border.Child = grid;
            return border;
        }

        private async Task<bool> ToggleSingleTweakAsync(TweakItem tweak, bool enable)
        {
            if (tweak.RequiresAdmin && !EnsureAdminOrPrompt(string.Format("Твик «{0}» изменяет системные параметры Windows и требует прав администратора.", tweak.Title)))
                return false;

            try
            {
                SetStatus((enable ? "Применение: " : "Откат: ") + tweak.Title, true, -1);
                await Task.Run(delegate
                {
                    tweak.ApplyState(enable);
                    tweak.IsApplied = tweak.CheckApplied != null ? tweak.CheckApplied() : enable;
                });
                Log(LogLevel.Success, string.Format("{0} твик: {1}", enable ? "Включён" : "Отключён (откат)", tweak.Title));
                if (tweak.RequiresRestartExplorer) Log(LogLevel.Info, "Подсказка: нажмите «Перезапуск Explorer» для мгновенного применения.");
                UpdateKpis();
                SetStatus("Готово: " + tweak.Title, false, 0);
                return true;
            }
            catch (Exception ex)
            {
                Log(LogLevel.Error, string.Format("Ошибка применения «{0}»: {1}", tweak.Title, ex.Message));
                SetStatus("Ошибка твика: " + tweak.Title, false, 0);
                return false;
            }
        }

        private async Task ApplyPresetAsync(bool gaming, bool privacy)
        {
            if (_isBusy) return;
            var targets = _tweaks.Where(t => (gaming && t.InGamingPreset) || (privacy && t.InPrivacyPreset)).ToList();
            if (targets.Count == 0) return;

            if (targets.Any(t => t.RequiresAdmin) && !SystemHelper.IsAdministrator())
            {
                var res = MessageBox.Show(
                    "Часть твиков из пресета требует прав администратора.\n\n«Да» — перезапустить Optimizer (by zeniz) от администратора.\n«Нет» — применить только пользовательские твики.",
                    "Права администратора", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (res == MessageBoxResult.Cancel) return;
                if (res == MessageBoxResult.Yes) { SystemHelper.RestartAsAdmin(); return; }
            }

            SetBusy(true); OpenLogDrawerIfClosed();
            string presetName = gaming ? "Игровой пресет" : "Пресет приватности";
            Log(LogLevel.Info, string.Format("Применение пресета: {0} ({1} твиков)...", presetName, targets.Count));

            int applied = 0;
            bool isAdmin = SystemHelper.IsAdministrator();
            try
            {
                await Task.Run(delegate
                {
                    foreach (var t in targets)
                    {
                        if (t.RequiresAdmin && !isAdmin) { Log(LogLevel.Warning, "Пропущен (нужен Admin): " + t.Title); continue; }
                        try { t.ApplyState(true); applied++; Log(LogLevel.Success, "Применён: " + t.Title); }
                        catch (Exception ex) { Log(LogLevel.Error, "Ошибка в " + t.Title + ": " + ex.Message); }
                    }
                    TweakManager.RefreshTweakStates(_tweaks);
                });
                RenderTweakCards();
                UpdateKpis();
                SetStatus(string.Format("{0}: применено {1} твиков", presetName, applied), false, 0);
            }
            finally { SetBusy(false); }
        }

        private async Task RevertAllTweaksAsync()
        {
            if (_isBusy) return;
            var confirm = MessageBox.Show("Откатить все активные твики к стандартным значениям Windows?", "Подтверждение отката", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            SetBusy(true); OpenLogDrawerIfClosed();
            bool isAdmin = SystemHelper.IsAdministrator();
            try
            {
                await Task.Run(delegate
                {
                    foreach (var t in _tweaks)
                    {
                        if (!t.IsApplied) continue;
                        if (t.RequiresAdmin && !isAdmin) { Log(LogLevel.Warning, "Пропущен откат (нужен Admin): " + t.Title); continue; }
                        try { t.ApplyState(false); Log(LogLevel.Info, "Откат: " + t.Title); }
                        catch (Exception ex) { Log(LogLevel.Error, "Ошибка отката " + t.Title + ": " + ex.Message); }
                    }
                    TweakManager.RefreshTweakStates(_tweaks);
                });
                RenderTweakCards();
                UpdateKpis();
                Log(LogLevel.Success, "Откат твиков завершён.");
                SetStatus("Твики возвращены по умолчанию", false, 0);
            }
            finally { SetBusy(false); }
        }

        // ==================== TOOLS SUITE (OPTIMIZER 17.2) ====================

        // 1. CLEANER
        private void RenderCleanerOptions()
        {
            _cleanOptionsPanel.Children.Clear();
            foreach (var opt in _cleanOptions)
            {
                var row = new Border
                {
                    Background = MakeBrush("#0F0F0F"),
                    BorderBrush = MakeBrush("#242424"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 11, 14, 11),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var chk = new CheckBox
                {
                    Style = (Style)Application.Current.FindResource("ModernCheckBox"),
                    IsChecked = opt.IsChecked,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                var localOpt = opt;
                chk.Checked += delegate { localOpt.IsChecked = true; };
                chk.Unchecked += delegate { localOpt.IsChecked = false; };
                Grid.SetColumn(chk, 0);
                g.Children.Add(chk);

                var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                stack.Children.Add(new TextBlock { Text = opt.Title, FontSize = 13, FontFamily = new FontFamily("Segoe UI Semibold"), Foreground = MakeBrush("#F7F7F7") });
                stack.Children.Add(new TextBlock { Text = opt.Description, FontSize = 11.5, Foreground = MakeBrush("#B5B5B5"), Margin = new Thickness(0, 2, 0, 0) });
                Grid.SetColumn(stack, 1);
                g.Children.Add(stack);

                string szText = opt.IsRecycleBin ? "Корзина" : (opt.PreviewFiles > 0 ? string.Format("{0} ({1} ф.)", CleanerEngine.FormatBytes(opt.PreviewBytes), opt.PreviewFiles) : "—");
                var pill = MakePill(szText, "#181818", opt.PreviewBytes > 0 ? "#E6E6E6" : "#989898");
                Grid.SetColumn(pill, 2);
                g.Children.Add(pill);

                row.Child = g;
                _cleanOptionsPanel.Children.Add(row);
            }
        }

        private async Task AnalyzeCleanerAsync()
        {
            if (_isBusy) return;
            SetBusy(true);
            SetStatus("Анализ временных файлов и кэша браузеров...", true, -1);
            try
            {
                await CleanerEngine.AnalyzeAsync(_cleanOptions);
                long totalBytes = _cleanOptions.Where(o => o.IsChecked).Sum(o => o.PreviewBytes);
                int totalFiles = _cleanOptions.Where(o => o.IsChecked).Sum(o => o.PreviewFiles);
                _txtCleanSummary.Text = string.Format("Найдено к очистке: {0} ({1} файлов)", CleanerEngine.FormatBytes(totalBytes), totalFiles);
                RenderCleanerOptions();
                Log(LogLevel.Info, _txtCleanSummary.Text);
                SetStatus("Анализ очистки завершён", false, 0);
            }
            finally { SetBusy(false); }
        }

        private async Task RunCleanerAsync()
        {
            if (_isBusy) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            SetStatus("Выполняется очистка...", true, -1);
            try
            {
                var res = await CleanerEngine.CleanSelectedAsync(_cleanOptions, Log);
                _txtCleanSummary.Text = string.Format("Очищено: {0} ({1} файлов)", CleanerEngine.FormatBytes(res.Item1), res.Item2);
                foreach (var o in _cleanOptions) { o.PreviewBytes = 0; o.PreviewFiles = 0; }
                RenderCleanerOptions();
                SetStatus(_txtCleanSummary.Text, false, 0);
            }
            finally { SetBusy(false); }
        }

        // 2. STARTUP MANAGER
        private async Task LoadStartupAsync()
        {
            _startupLoadedOnce = true;
            SetStatus("Чтение элементов автозагрузки...", true, -1);
            _startupEntries = await Task.Run(delegate { return StartupEngine.GetStartupEntries(); });
            RenderStartupList();
            SetStatus("Готово к работе", false, 0);
        }

        private void RenderStartupList()
        {
            _startupListPanel.Children.Clear();
            _txtStartupCount.Text = string.Format("Найдено элементов автозагрузки: {0}", _startupEntries.Count);

            foreach (var entry in _startupEntries)
            {
                var localEntry = entry;
                var row = new Border
                {
                    Background = MakeBrush("#0F0F0F"),
                    BorderBrush = MakeBrush("#242424"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 10, 14, 10),
                    Margin = new Thickness(0, 0, 0, 7)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var left = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
                var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
                titleRow.Children.Add(new TextBlock { Text = entry.Name, FontSize = 13, FontFamily = new FontFamily("Segoe UI Semibold"), Foreground = MakeBrush("#F7F7F7") });
                titleRow.Children.Add(MakePill(entry.SourceLabel, "#202020", "#E6E6E6"));
                left.Children.Add(titleRow);
                left.Children.Add(new TextBlock { Text = entry.Command, FontSize = 11, Foreground = MakeBrush("#B5B5B5"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0), ToolTip = entry.Command });
                Grid.SetColumn(left, 0);
                g.Children.Add(left);

                var btnDel = new Button
                {
                    Style = (Style)Application.Current.FindResource("DangerButton"),
                    Content = "Удалить",
                    Padding = new Thickness(10, 5, 10, 5),
                    VerticalAlignment = VerticalAlignment.Center
                };
                btnDel.Click += async delegate
                {
                    if (localEntry.IsMachine && !EnsureAdminOrPrompt("Удаление записи из HKLM/общей автозагрузки требует прав администратора.")) return;
                    var c = MessageBox.Show("Удалить «" + localEntry.Name + "» из автозагрузки Windows?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (c != MessageBoxResult.Yes) return;
                    if (StartupEngine.RemoveEntry(localEntry, Log))
                    {
                        await LoadStartupAsync();
                    }
                };
                Grid.SetColumn(btnDel, 1);
                g.Children.Add(btnDel);

                row.Child = g;
                _startupListPanel.Children.Add(row);
            }
        }

        // 3. UWP APPS
        private async Task LoadUwpAsync()
        {
            _uwpLoadedOnce = true;
            bool includeAll = _chkUwpAll.IsChecked == true;
            SetStatus("Сканирование UWP / Store приложений...", true, -1);
            _uwpEntries = await UwpEngine.GetUwpAppsAsync(includeAll);
            RenderUwpList();
            UpdateUwpButtonCount();
            SetStatus(string.Format("Найдено UWP-приложений: {0}", _uwpEntries.Count), false, 0);
        }

        private void RenderUwpList()
        {
            _uwpListPanel.Children.Clear();
            string q = (_txtUwpSearch.Text ?? "").Trim().ToLowerInvariant();
            foreach (var u in _uwpEntries)
            {
                if (!string.IsNullOrEmpty(q) && !u.Name.ToLowerInvariant().Contains(q)) continue;
                var localU = u;
                var row = new Border
                {
                    Background = MakeBrush("#0F0F0F"),
                    BorderBrush = MakeBrush(u.IsSelected ? "#E6E6E6" : "#242424"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(12, 9, 12, 9),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var chk = new CheckBox
                {
                    Style = (Style)Application.Current.FindResource("ModernCheckBox"),
                    IsChecked = u.IsSelected,
                    IsEnabled = u.IsRemovable,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                chk.Checked += delegate { localU.IsSelected = true; row.BorderBrush = MakeBrush("#E6E6E6"); UpdateUwpButtonCount(); };
                chk.Unchecked += delegate { localU.IsSelected = false; row.BorderBrush = MakeBrush("#242424"); UpdateUwpButtonCount(); };
                Grid.SetColumn(chk, 0);
                g.Children.Add(chk);

                var st = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                st.Children.Add(new TextBlock { Text = u.Name, FontSize = 12.5, FontFamily = new FontFamily("Segoe UI Semibold"), Foreground = MakeBrush("#F7F7F7") });
                st.Children.Add(new TextBlock { Text = u.PackageFullName, FontSize = 10.5, Foreground = MakeBrush("#989898"), TextTrimming = TextTrimming.CharacterEllipsis });
                Grid.SetColumn(st, 1);
                g.Children.Add(st);

                var badge = MakePill(u.IsRemovable ? "Удаляемое" : "Системное", "#202020", "#E6E6E6");
                Grid.SetColumn(badge, 2);
                g.Children.Add(badge);

                row.Child = g;
                _uwpListPanel.Children.Add(row);
            }
        }

        private void UpdateUwpButtonCount()
        {
            int n = _uwpEntries.Count(u => u.IsSelected);
            _btnUwpRemove.Content = string.Format("Удалить выбранные ({0})", n);
            _btnUwpRemove.IsEnabled = n > 0 && !_isBusy;
        }

        private async Task RemoveSelectedUwpAsync()
        {
            if (_isBusy) return;
            var targets = _uwpEntries.Where(u => u.IsSelected).ToList();
            if (targets.Count == 0) return;

            var c = MessageBox.Show(string.Format("Удалить выбранные UWP-приложения ({0} шт.)?", targets.Count), "Удаление UWP", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (c != MessageBoxResult.Yes) return;

            SetBusy(true); OpenLogDrawerIfClosed();
            SetStatus("Удаление UWP-приложений...", true, -1);
            try
            {
                int ok = await UwpEngine.RemovePackagesAsync(targets, Log);
                SetStatus(string.Format("Удалено UWP-приложений: {0} из {1}", ok, targets.Count), false, 0);
                await LoadUwpAsync();
            }
            finally { SetBusy(false); UpdateUwpButtonCount(); }
        }

        // 4. DNS & PINGER
        private void RefreshDnsAdaptersUi()
        {
            _adapters = DnsPingerEngine.GetActiveAdapters();
            _cmbDnsAdapter.Items.Clear();
            _cmbDnsAdapter.Items.Add("Все активные адаптеры");
            foreach (var nic in _adapters) _cmbDnsAdapter.Items.Add(nic.Name);
            _cmbDnsAdapter.SelectedIndex = 0;
            UpdateCurrentDnsLabel();
            RenderDnsPresets();
        }

        private void UpdateCurrentDnsLabel()
        {
            if (_adapters.Count == 0) { _txtCurrentDns.Text = "Активные сетевые адаптеры не найдены"; return; }
            int idx = _cmbDnsAdapter.SelectedIndex;
            if (idx <= 0)
            {
                var parts = _adapters.Select(a => string.Format("{0}: {1}", a.Name, DnsPingerEngine.GetCurrentDnsSummary(a)));
                _txtCurrentDns.Text = "Текущий DNS — " + string.Join("  |  ", parts);
            }
            else if (idx - 1 < _adapters.Count)
            {
                var a = _adapters[idx - 1];
                _txtCurrentDns.Text = string.Format("Текущий DNS ({0}): {1}", a.Name, DnsPingerEngine.GetCurrentDnsSummary(a));
            }
        }

        private void RenderDnsPresets()
        {
            _dnsPresetsPanel.Children.Clear();
            foreach (var preset in _dnsPresets)
            {
                var localPreset = preset;
                var card = new Border
                {
                    Background = MakeBrush("#0A0A0A"),
                    BorderBrush = MakeBrush("#242424"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 8, 8)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var st = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
                st.Children.Add(new TextBlock { Text = preset.Name, FontSize = 12.5, FontFamily = new FontFamily("Segoe UI Semibold"), Foreground = MakeBrush("#F7F7F7") });
                st.Children.Add(new TextBlock { Text = preset.Description, FontSize = 11, Foreground = MakeBrush("#B5B5B5"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
                Grid.SetColumn(st, 0);
                g.Children.Add(st);

                var btn = new Button
                {
                    Style = (Style)Application.Current.FindResource(preset.Name.StartsWith("Cloudflare") ? "PrimaryButton" : "SecondaryButton"),
                    Content = "Применить",
                    Padding = new Thickness(10, 5, 10, 5),
                    VerticalAlignment = VerticalAlignment.Center
                };
                btn.Click += async delegate
                {
                    if (!EnsureAdminOrPrompt("Смена DNS-сервера требует прав администратора.")) return;
                    if (_adapters.Count == 0) { Log(LogLevel.Warning, "Нет активных сетевых адаптеров."); return; }
                    var names = _cmbDnsAdapter.SelectedIndex <= 0
                        ? _adapters.Select(a => a.Name).ToList()
                        : new List<string> { _adapters[_cmbDnsAdapter.SelectedIndex - 1].Name };

                    SetBusy(true); OpenLogDrawerIfClosed();
                    SetStatus("Применение DNS: " + localPreset.Name, true, -1);
                    try
                    {
                        await DnsPingerEngine.ApplyDnsPresetAsync(names, localPreset, Log);
                        await Task.Delay(500);
                        RefreshDnsAdaptersUi();
                        SetStatus("DNS применён: " + localPreset.Name, false, 0);
                    }
                    finally { SetBusy(false); }
                };
                Grid.SetColumn(btn, 1);
                g.Children.Add(btn);

                card.Child = g;
                _dnsPresetsPanel.Children.Add(card);
            }
        }

        private async Task RunPingAsync(string host)
        {
            _txtPingOutput.Text = "Выполняется пинг " + host + "...";
            SetStatus("Пинг " + host + "...", true, -1);
            string res = await DnsPingerEngine.PingHostAsync(host, 4);
            _txtPingOutput.Text = res;
            SetStatus("Готово к работе", false, 0);
        }

        // 5. REGISTRY FIXER
        private void RefreshRegFixUi()
        {
            RegistryFixEngine.RefreshStates(_regFixItems);
            int blocked = _regFixItems.Count(i => i.IsBlocked);
            if (blocked > 0)
            {
                _txtRegFixSummary.Text = string.Format("Обнаружено блокировок в реестре: {0}", blocked);
                _txtRegFixSummary.Foreground = MakeBrush("#E6E6E6");
                foreach (var i in _regFixItems) i.IsSelected = i.IsBlocked;
            }
            else
            {
                _txtRegFixSummary.Text = "Ограничений реестра не обнаружено — всё в норме";
                _txtRegFixSummary.Foreground = MakeBrush("#E6E6E6");
            }
            RenderRegFixGrid();
        }

        private void RenderRegFixGrid()
        {
            _regFixGridPanel.Children.Clear();
            foreach (var item in _regFixItems)
            {
                var local = item;
                var card = new Border
                {
                    Background = MakeBrush("#0F0F0F"),
                    BorderBrush = MakeBrush(item.IsSelected ? "#E6E6E6" : "#242424"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 11, 14, 11),
                    Margin = new Thickness(0, 0, 10, 10)
                };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var chk = new CheckBox
                {
                    Style = (Style)Application.Current.FindResource("ModernCheckBox"),
                    IsChecked = item.IsSelected,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 2, 10, 0)
                };
                chk.Checked += delegate { local.IsSelected = true; card.BorderBrush = MakeBrush("#E6E6E6"); };
                chk.Unchecked += delegate { local.IsSelected = false; card.BorderBrush = MakeBrush("#242424"); };
                Grid.SetColumn(chk, 0);
                g.Children.Add(chk);

                var st = new StackPanel();
                st.Children.Add(new TextBlock { Text = item.Title, FontSize = 13, FontFamily = new FontFamily("Segoe UI Semibold"), Foreground = MakeBrush("#F7F7F7") });
                st.Children.Add(new TextBlock { Text = item.Description, FontSize = 11.5, Foreground = MakeBrush("#B5B5B5"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
                Grid.SetColumn(st, 1);
                g.Children.Add(st);

                var badge = MakePill(item.IsBlocked ? "Заблокировано" : "В норме", "#202020", "#E6E6E6");
                badge.VerticalAlignment = VerticalAlignment.Top;
                Grid.SetColumn(badge, 2);
                g.Children.Add(badge);

                card.Child = g;
                _regFixGridPanel.Children.Add(card);
            }
        }

        private async Task ApplyRegFixesAsync()
        {
            var targets = _regFixItems.Where(i => i.IsSelected).ToList();
            if (targets.Count == 0) { Log(LogLevel.Info, "Выберите пункты для восстановления."); return; }

            OpenLogDrawerIfClosed();
            await Task.Run(delegate
            {
                foreach (var it in targets)
                {
                    try { it.Restore(); Log(LogLevel.Success, "Восстановлено: " + it.Title); }
                    catch (Exception ex) { Log(LogLevel.Error, "Ошибка восстановления " + it.Title + ": " + ex.Message); }
                }
            });
            RefreshRegFixUi();
            SetStatus("Восстановление реестра завершено", false, 0);
        }

        // 6. HOSTS EDITOR
        private void ReloadHostsUi()
        {
            _hostsLoadedOnce = true;
            _txtHostsEditor.Text = HostsEngine.ReadHosts();
        }

        // ==================== CUSTOMIZATION UI ====================

        private void RefreshCustomizationUi()
        {
            string scheme = CustomizationManager.GetActiveCursorSchemeName();
            if (scheme.Equals(CustomizationManager.DarkSchemeName, StringComparison.OrdinalIgnoreCase))
            {
                _badgeCursorStatus.Background = MakeBrush("#202020");
                _txtCursorStatus.Text = "Активен: Dark";
                _txtCursorStatus.Foreground = MakeBrush("#E6E6E6");
            }
            else if (scheme.Equals(CustomizationManager.LightSchemeName, StringComparison.OrdinalIgnoreCase))
            {
                _badgeCursorStatus.Background = MakeBrush("#202020");
                _txtCursorStatus.Text = "Активен: Light";
                _txtCursorStatus.Foreground = MakeBrush("#E6E6E6");
            }
            else
            {
                _badgeCursorStatus.Background = MakeBrush("#1F1F1F");
                _txtCursorStatus.Text = scheme;
                _txtCursorStatus.Foreground = MakeBrush("#B5B5B5");
            }

            var ttb = CustomizationManager.GetTranslucentTbState();
            if (ttb.IsInstalled)
            {
                _badgeTtbStatus.Background = MakeBrush("#202020");
                _txtTtbStatus.Text = ttb.IsRunning ? "Запущен" : "Установлен";
                _txtTtbStatus.Foreground = MakeBrush("#E6E6E6");
                _btnTtbInstall.Content = "Обновить (GitHub)";
            }
            else
            {
                _badgeTtbStatus.Background = MakeBrush("#1F1F1F");
                _txtTtbStatus.Text = "Не установлен";
                _txtTtbStatus.Foreground = MakeBrush("#B5B5B5");
                _btnTtbInstall.Content = "Скачать с GitHub";
            }

            _txtTtbVersions.Text = string.Format("Локально: {0}  •  GitHub: {1}",
                string.IsNullOrEmpty(ttb.LocalVersion) ? "—" : ttb.LocalVersion,
                string.IsNullOrEmpty(_latestTtbVersion) ? "проверка..." : _latestTtbVersion);
            _btnTtbLaunch.IsEnabled = ttb.IsInstalled && !_isBusy;
            _btnTtbStop.IsEnabled = ttb.IsRunning && !_isBusy;
            _suppressTtbAutoEvent = true;
            _toggleTtbAutostart.IsChecked = ttb.AutostartEnabled;
            _suppressTtbAutoEvent = false;

            var wh = CustomizationManager.GetWindhawkState();
            if (wh.IsInstalled)
            {
                _badgeWindhawkStatus.Background = MakeBrush("#202020");
                _txtWindhawkStatus.Text = wh.IsRunning ? "Запущен" : "Установлен";
                _txtWindhawkStatus.Foreground = MakeBrush("#E6E6E6");
                _btnWindhawkInstall.Content = "Переустановить";
            }
            else
            {
                _badgeWindhawkStatus.Background = MakeBrush("#1F1F1F");
                _txtWindhawkStatus.Text = "Не установлен";
                _txtWindhawkStatus.Foreground = MakeBrush("#B5B5B5");
                _btnWindhawkInstall.Content = "Установить";
            }
            _btnWindhawkLaunch.IsEnabled = wh.IsInstalled && !_isBusy;
        }

        private async Task CheckTranslucentTbReleaseAsync(bool silent = false)
        {
            if (!silent) Log(LogLevel.Info, "Проверка последнего релиза TranslucentTB на GitHub...");
            try
            {
                var rel = await CustomizationManager.FetchTranslucentTbLatestAsync();
                if (rel != null) _latestTtbVersion = rel.TagName;
                if (!silent) Log(LogLevel.Success, "Актуальный релиз TranslucentTB: " + _latestTtbVersion);
            }
            catch (Exception ex)
            {
                if (!silent) Log(LogLevel.Warning, "Не удалось проверить релиз TranslucentTB: " + ex.Message);
            }
            RefreshCustomizationUi();
        }

        private async Task RunTtbInstallAsync()
        {
            if (_isBusy) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            try
            {
                bool ok = await CustomizationManager.InstallOrUpdateTranslucentTbAsync(Log, HandleProgress);
                SetStatus(ok ? "TranslucentTB установлен и готов к запуску" : "Ошибка установки TranslucentTB", false, 0);
            }
            finally { SetBusy(false); RefreshCustomizationUi(); }
        }

        private async Task RunWindhawkInstallAsync()
        {
            var whApp = _apps.FirstOrDefault(a => a.Id == "windhawk");
            if (whApp == null) return;
            await InstallSingleAppAsync(whApp);
            RefreshCustomizationUi();
        }

        // ==================== SHARED HELPERS ====================

        private bool EnsureAdminOrPrompt(string reason)
        {
            if (SystemHelper.IsAdministrator()) return true;
            var res = MessageBox.Show(reason + "\n\nПерезапустить Optimizer (by zeniz) от имени администратора?", "Права администратора", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (res == MessageBoxResult.Yes) SystemHelper.RestartAsAdmin();
            return false;
        }

        private async Task RunRestorePointAsync()
        {
            if (_isBusy) return;
            if (!EnsureAdminOrPrompt("Создание точки восстановления требует прав администратора.")) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            SetStatus("Создание точки восстановления Windows...", true, -1);
            try
            {
                bool ok = await TweakManager.CreateRestorePointAsync(Log);
                SetStatus(ok ? "Точка восстановления создана" : "Не удалось создать точку восстановления", false, 0);
            }
            finally { SetBusy(false); }
        }

        private async Task RunFlushDnsAsync()
        {
            if (_isBusy) return;
            SetBusy(true); OpenLogDrawerIfClosed();
            SetStatus("Сброс DNS-кэша...", true, -1);
            try
            {
                await TweakManager.FlushDnsAsync(Log);
                SetStatus("DNS-кэш очищен", false, 0);
            }
            finally { SetBusy(false); }
        }

        private Border MakePill(string text, string bgHex, string fgHex)
        {
            return new Border
            {
                Background = MakeBrush(bgHex),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Margin = new Thickness(7, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 10,
                    FontFamily = new FontFamily("Segoe UI Semibold"),
                    Foreground = MakeBrush(fgHex)
                }
            };
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            _btnInstallSelected.IsEnabled = !busy && _apps.Any(a => a.IsSelected);
            _btnTgInstall.IsEnabled = !busy;
            _btnZapretInstall.IsEnabled = !busy;
            _btnAgInstall.IsEnabled = !busy;
            _btnTtbInstall.IsEnabled = !busy;
            _btnWindhawkInstall.IsEnabled = !busy;
            _btnTweakGaming.IsEnabled = !busy;
            _btnTweakPrivacyPreset.IsEnabled = !busy;
            _btnTweakRevertAll.IsEnabled = !busy;
            _btnCleanAnalyze.IsEnabled = !busy;
            _btnCleanRun.IsEnabled = !busy;
        }

        private void HandleProgress(ProgressReport rep)
        {
            if (rep == null) return;
            SetStatus(rep.Message, rep.IsActive, rep.Percent);
        }

        private void SetStatus(string text, bool active, double percent)
        {
            _win.Dispatcher.BeginInvoke(new Action(delegate
            {
                _txtStatusMessage.Text = text ?? "";
                _statusDot.Fill = MakeBrush("#E6E6E6");
                if (active)
                {
                    _mainProgressBar.Visibility = Visibility.Visible;
                    _mainProgressBar.IsIndeterminate = percent < 0;
                    if (percent >= 0) _mainProgressBar.Value = Math.Max(0, Math.Min(100, percent));
                }
                else
                {
                    _mainProgressBar.IsIndeterminate = false;
                    _mainProgressBar.Value = 0;
                    _mainProgressBar.Visibility = Visibility.Hidden;
                }
            }));
        }

        private void OpenLogDrawerIfClosed()
        {
            _win.Dispatcher.BeginInvoke(new Action(delegate
            {
                if (_logDrawer.Visibility != Visibility.Visible)
                {
                    _logDrawer.Visibility = Visibility.Visible;
                    UpdateLogButtonLabel();
                }
            }));
        }

        private void Log(LogLevel level, string message)
        {
            string stamp = DateTime.Now.ToString("HH:mm:ss");
            string prefix, colorHex;
            switch (level)
            {
                case LogLevel.Success: prefix = "[OK]"; colorHex = "#E6E6E6"; break;
                case LogLevel.Warning: prefix = "[WARN]"; colorHex = "#E6E6E6"; break;
                case LogLevel.Error: prefix = "[ERR]"; colorHex = "#E6E6E6"; break;
                case LogLevel.Command: prefix = "[CMD]"; colorHex = "#E6E6E6"; break;
                default: prefix = "[INFO]"; colorHex = "#E6E6E6"; break;
            }

            string fullLine = string.Format("{0} {1} {2}", stamp, prefix, message);
            _logPlainBuffer.AppendLine(fullLine);

            _win.Dispatcher.BeginInvoke(new Action(delegate
            {
                _logCount++;
                _logItemsPanel.Children.Add(new TextBlock
                {
                    Text = fullLine,
                    FontFamily = new FontFamily("Cascadia Code, Consolas, Courier New"),
                    FontSize = 11.5,
                    Foreground = MakeBrush(colorHex),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 1, 0, 2)
                });
                if (_logItemsPanel.Children.Count > 300) _logItemsPanel.Children.RemoveAt(0);
                _logScroll.ScrollToEnd();
                UpdateLogButtonLabel();
            }));
        }

        private void UpdateLogButtonLabel()
        {
            string arrow = _logDrawer.Visibility == Visibility.Visible ? "▼" : "▲";
            _btnToggleLog.Content = string.Format("Журнал ({0}) {1}", _logCount, arrow);
        }

        private static SolidColorBrush MakeBrush(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }

        private static SolidColorBrush MakeAlphaBrush(string hex, byte alpha)
        {
            var c = (Color)ColorConverter.ConvertFromString(hex);
            return new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        }
    }
}
