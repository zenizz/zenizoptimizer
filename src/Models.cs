using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ZenizApp
{
    public enum LogLevel
    {
        Info,
        Success,
        Warning,
        Error,
        Command
    }

    public class ProgressReport
    {
        public string Message { get; set; }
        public double Percent { get; set; } // -1 for indeterminate
        public bool IsActive { get; set; }

        public ProgressReport(string message, double percent, bool isActive)
        {
            Message = message;
            Percent = percent;
            IsActive = isActive;
        }
    }

    public class SystemSummary
    {
        public string OsName { get; set; }
        public string OsBuild { get; set; }
        public string CpuName { get; set; }
        public string RamText { get; set; }
        public bool IsAdmin { get; set; }
        public bool HasWinget { get; set; }
        public string ComputerName { get; set; }
    }

    public enum InstallKind
    {
        WingetWithDirectFallback,
        DirectPortableOrExe,
        GithubReleaseExe
    }

    public class AppItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        private bool _isInstalled;
        private bool _isBusy;
        private string _statusText;

        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string BadgeText { get; set; }
        public string AccentColor { get; set; }
        public string IconData { get; set; }

        public InstallKind Kind { get; set; }
        public string WingetId { get; set; }
        public string DirectUrl { get; set; }
        public string FallbackDirectUrl { get; set; }
        public string GithubRepo { get; set; }
        public string GithubAssetPattern { get; set; }
        public string InstallerFileName { get; set; }
        public string SilentArgs { get; set; }
        public string PortableTargetDir { get; set; }
        public string PortableExeName { get; set; }
        public string HomepageUrl { get; set; }

        public string[] DetectRegistryKeywords { get; set; }
        public string[] DetectPaths { get; set; }

        public AppItem()
        {
            _statusText = "Проверка...";
            DetectRegistryKeywords = new string[0];
            DetectPaths = new string[0];
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged("IsSelected");
                }
            }
        }

        public bool IsInstalled
        {
            get { return _isInstalled; }
            set
            {
                if (_isInstalled != value)
                {
                    _isInstalled = value;
                    OnPropertyChanged("IsInstalled");
                }
            }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    OnPropertyChanged("IsBusy");
                }
            }
        }

        public string StatusText
        {
            get { return _statusText; }
            set
            {
                if (_statusText != value)
                {
                    _statusText = value;
                    OnPropertyChanged("StatusText");
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public class GithubReleaseInfo
    {
        public string TagName { get; set; }
        public string HtmlUrl { get; set; }
        public string PublishedAt { get; set; }
        public string AssetName { get; set; }
        public string DownloadUrl { get; set; }
        public long AssetSize { get; set; }
    }

    public class BypassState
    {
        public bool IsInstalled { get; set; }
        public string InstallDir { get; set; }
        public string MainFilePath { get; set; }
        public string LocalVersion { get; set; }
        public string LatestVersion { get; set; }
        public bool AutostartEnabled { get; set; }
        public bool IsRunning { get; set; }
        public List<string> AvailablePresets { get; set; }

        public BypassState()
        {
            AvailablePresets = new List<string>();
        }
    }

    public class TweakItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string RiskBadge { get; set; } // "Безопасно" / "Продвинутый"
        public bool RequiresAdmin { get; set; }
        public bool RequiresRestartExplorer { get; set; }
        public bool RequiresReboot { get; set; }
        public bool InGamingPreset { get; set; }
        public bool InPrivacyPreset { get; set; }

        public Func<bool> CheckApplied { get; set; }
        public Action<bool> ApplyState { get; set; }

        public bool IsApplied { get; set; }
    }
}
