using CommunityToolkit.Mvvm.Input;
using OpenKh.Tools.ModsManager.Avalonia.Services;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.IO;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>"Install a new mod or Lua Script...": a GitHub repository, or a local mod archive / Lua file.</summary>
    public class InstallModViewModel : DialogViewModel
    {
        public static readonly string[] LocalExtensions = { "zip", "kh2pcpatch", "kh1pcpatch", "compcpatch", "bbspcpatch", "dddpcpatch", "lua" };

        private readonly IUiServices _ui;
        private string _repositoryName;

        public InstallModViewModel(IUiServices ui)
        {
            _ui = ui;
            InstallCommand = new AsyncRelayCommand(Install, () => !string.IsNullOrWhiteSpace(RepositoryName));
            SelectLocalFileCommand = new AsyncRelayCommand(SelectLocalFile);
            CloseCommand = new RelayCommand(() => Close(false));
        }

        public string RepositoryName
        {
            get => _repositoryName;
            set
            {
                SetProperty(ref _repositoryName, value?.Trim());
                InstallCommand?.NotifyCanExecuteChanged();
            }
        }

        public string PlatformURL { get; set; }
        public string BranchName { get; set; }
        public bool IsZipFile { get; private set; }
        public bool IsLuaFile { get; private set; }

        public AsyncRelayCommand InstallCommand { get; }
        public AsyncRelayCommand SelectLocalFileCommand { get; }
        public RelayCommand CloseCommand { get; }

        /// <summary>A local archive or Lua file instead of a repository.</summary>
        public void UseLocalFile(string path)
        {
            RepositoryName = path;
            IsLuaFile = Path.GetExtension(path).Equals(".lua", StringComparison.OrdinalIgnoreCase);
            IsZipFile = !IsLuaFile;
        }

        /// <summary>The Windows app's warning for mods and authors OpenKH does not recommend; true to go on.</summary>
        public async Task<bool> ConfirmInstall()
        {
            string warning = null;
            if (ModsService.IsUserBlocked(RepositoryName))
                warning = "The author of this mod violated OpenKH rules therefore we do not recommend their mods. Do you wish to install it anyway?";
            else if (ModsService.IsModBlocked(RepositoryName))
                warning = "The selected mod violates OpenKH rules, therefore we do not recommend its installation. Do you wish to install it anyway?";
            return warning == null || await _ui.AskYesNo(warning, $"Warning on installing {RepositoryName}");
        }

        private async Task Install()
        {
            if (await ConfirmInstall())
                Close(true);
        }

        private async Task SelectLocalFile()
        {
            var file = await _ui.PickFile("Select and install Mod Archive or Lua Script", "Mod archive", LocalExtensions);
            if (file == null)
                return;
            UseLocalFile(file);
            Close(true);
        }
    }
}
