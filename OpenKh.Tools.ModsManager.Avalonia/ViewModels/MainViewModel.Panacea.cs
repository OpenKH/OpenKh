using OpenKh.Common;
using OpenKh.Tools.ModsManager.Services;
using System.IO;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>The Panacea Settings menu: the same five toggles and rules as the Windows app.</summary>
    public partial class MainViewModel
    {
        private bool _panaceaConsoleEnabled;
        private bool _panaceaDebugLogEnabled;
        private bool _panaceaSoundDebugEnabled;
        private bool _panaceaCacheEnabled;
        private bool _panaceaQuickMenuEnabled;

        public bool IsPanaceaInstalled => ConfigurationService.PanaceaInstalled;

        private void InitializePanaceaSettings()
        {
            _panaceaConsoleEnabled = ConfigurationService.ShowConsole;
            _panaceaDebugLogEnabled = ConfigurationService.DebugLog;
            _panaceaSoundDebugEnabled = ConfigurationService.SoundDebug;
            _panaceaCacheEnabled = ConfigurationService.EnableCache;
            _panaceaQuickMenuEnabled = ConfigurationService.QuickMenu;
        }

        public bool PanaceaConsoleEnabled
        {
            get => _panaceaConsoleEnabled;
            set
            {
                _panaceaConsoleEnabled = value;
                ConfigurationService.ShowConsole = value;
                if (_panaceaDebugLogEnabled)
                    PanaceaDebugLogEnabled = false;
                OnPropertyChanged();
                UpdatePanaceaSettings();
            }
        }

        public bool PanaceaDebugLogEnabled
        {
            get => _panaceaDebugLogEnabled;
            set
            {
                _panaceaDebugLogEnabled = value;
                ConfigurationService.DebugLog = value;
                if (_panaceaSoundDebugEnabled)
                    PanaceaSoundDebugEnabled = false;
                OnPropertyChanged();
                UpdatePanaceaSettings();
            }
        }

        public bool PanaceaSoundDebugEnabled
        {
            get => _panaceaSoundDebugEnabled;
            set
            {
                _panaceaSoundDebugEnabled = value;
                ConfigurationService.SoundDebug = value;
                OnPropertyChanged();
                UpdatePanaceaSettings();
            }
        }

        public bool PanaceaCacheEnabled
        {
            get => _panaceaCacheEnabled;
            set
            {
                _panaceaCacheEnabled = value;
                ConfigurationService.EnableCache = value;
                OnPropertyChanged();
                UpdatePanaceaSettings();
            }
        }

        public bool PanaceaQuickMenuEnabled
        {
            get => _panaceaQuickMenuEnabled;
            set
            {
                _panaceaQuickMenuEnabled = value;
                ConfigurationService.QuickMenu = value;
                OnPropertyChanged();
                UpdatePanaceaSettings();
            }
        }

        private void UpdatePanaceaSettings()
        {
            var folder = GameFolder;
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                Log.Warn("Unable to update Panacea settings! Game installation directory is not configured or is invalid.");
                return;
            }
            PanaceaSettings.Update(folder, new[]
            {
                ("mod_path", PanaceaSettings.ModPathFor(ConfigurationService.CompiledModPath)),
                ("show_console", $"{_panaceaConsoleEnabled}"),
                ("debug_log", $"{_panaceaDebugLogEnabled}"),
                ("sound_debug", $"{_panaceaSoundDebugEnabled}"),
                ("enable_cache", $"{_panaceaCacheEnabled}"),
                ("quick_menu", $"{_panaceaQuickMenuEnabled}"),
            });
        }
    }
}
