using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenKh.Tools.ModsManager.Models;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>One installed mod in the list and in the details pane.</summary>
    public partial class ModViewModel : ObservableObject
    {
        private readonly ModModel _model;
        private readonly Action _enabledChanged;
        private int _updateCount;

        public ModViewModel(ModModel model, Action enabledChanged,
            Func<ModViewModel, Task> update = null, Func<ModViewModel, Task> collectionSettings = null)
        {
            _model = model;
            _enabledChanged = enabledChanged;
            UpdateCommand = new AsyncRelayCommand(() => update?.Invoke(this) ?? Task.CompletedTask);
            CollectionSettingsCommand = new AsyncRelayCommand(() => collectionSettings?.Invoke(this) ?? Task.CompletedTask);
            var links = ModSource.Links(model.Name, model.Path, model.Metadata?.OriginalAuthor);
            Author = links.Author;
            Name = Title ?? links.Name;
            SourceUrl = links.SourceUrl;
            ReportBugUrl = links.ReportBugUrl;
            AuthorUrl = links.AuthorUrl;
        }

        public ModModel Model => _model;
        public AsyncRelayCommand UpdateCommand { get; }
        public AsyncRelayCommand CollectionSettingsCommand { get; }
        public string Source => _model.Name;
        public string Path => _model.Path;
        public string Name { get; }
        public string Author { get; }
        public string Title => _model.Metadata?.Title;
        public string Description => _model.Metadata?.Description;
        public string AuthorUrl { get; }
        public string SourceUrl { get; }
        public string ReportBugUrl { get; }
        public bool IsHosted => Source.Contains('/');
        public bool IsLocal => !IsHosted;
        public bool IsCollection => _model.Metadata?.IsCollection == true;

        /// <summary>The mod's icon.png / preview.png when present.</summary>
        public string IconPath => File.Exists(_model.IconImageSource) ? _model.IconImageSource : null;
        public string PreviewPath => File.Exists(_model.PreviewImageSource) ? _model.PreviewImageSource : null;
        public bool HasPreview => PreviewPath != null;

        public bool Enabled
        {
            get => _model.IsEnabled;
            set
            {
                if (_model.IsEnabled == value)
                    return;
                _model.IsEnabled = value;
                OnPropertyChanged();
                _enabledChanged();
            }
        }

        public int UpdateCount
        {
            get => _updateCount;
            set
            {
                SetProperty(ref _updateCount, value);
                OnPropertyChanged(nameof(IsUpdateAvailable));
                OnPropertyChanged(nameof(UpdateText));
            }
        }

        public bool IsUpdateAvailable => UpdateCount > 0;
        public string UpdateText => $"The mod is {UpdateCount} updates behind.";

        public string FilesToPatch => string.Join('\n', GetFilesToPatch());

        /// <summary>Raised after the mod's files or metadata changed (update, collection settings).</summary>
        public void Refresh()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(FilesToPatch));
        }

        // As the Windows app: optional collection assets only when enabled, collection assets of this game only.
        private IEnumerable<string> GetFilesToPatch()
        {
            foreach (var asset in _model.Metadata?.Assets ?? Enumerable.Empty<Patcher.AssetFile>())
            {
                var isOptionalEnabled = false;
                if (asset.CollectionOptional == true)
                {
                    _model.CollectionOptionalEnabledAssets?.TryGetValue(asset.Name, out isOptionalEnabled);
                    if (!isOptionalEnabled)
                        continue;
                }
                if (IsCollection && asset.Game != ConfigurationService.LaunchGame)
                    continue;
                yield return isOptionalEnabled ? $"{asset.Name} (optional, enabled)" : asset.Name;
                foreach (var multi in asset.Multi ?? Enumerable.Empty<Patcher.Multi>())
                    yield return multi.Name;
            }
        }
    }
}
