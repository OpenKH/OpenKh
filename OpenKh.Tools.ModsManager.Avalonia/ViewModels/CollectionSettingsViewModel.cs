using CommunityToolkit.Mvvm.ComponentModel;
using OpenKh.Tools.ModsManager.Services;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>One optional part of a collection mod.</summary>
    public class CollectionOptionViewModel : ObservableObject
    {
        private readonly CollectionSettingsViewModel _owner;
        private bool _enabled;

        public CollectionOptionViewModel(CollectionSettingsViewModel owner, string name, string author, bool enabled)
        {
            _owner = owner;
            Name = name;
            Author = author;
            _enabled = enabled;
        }

        public string Name { get; }
        public string Author { get; }

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (SetProperty(ref _enabled, value))
                    _owner.Save();
            }
        }
    }

    /// <summary>"Collection Settings": which optional parts of a collection mod are patched.</summary>
    public class CollectionSettingsViewModel : DialogViewModel
    {
        private readonly ModViewModel _mod;
        private CollectionOptionViewModel _selected;

        public CollectionSettingsViewModel(ModViewModel mod)
        {
            _mod = mod;
            Options = new ObservableCollection<CollectionOptionViewModel>(
                ModsService.GetCollectionOptionalMods(mod.Model).Select(o => new CollectionOptionViewModel(this, o.Name, o.Author, o.IsEnabled)));
            _selected = Options.FirstOrDefault();
        }

        public ObservableCollection<CollectionOptionViewModel> Options { get; }

        public CollectionOptionViewModel Selected
        {
            get => _selected;
            set
            {
                SetProperty(ref _selected, value);
                OnPropertyChanged(nameof(IsOptionSelected));
                OnPropertyChanged(nameof(IsOptionUnselected));
            }
        }

        public bool IsOptionSelected => Selected != null;
        public bool IsOptionUnselected => Selected == null;

        /// <summary>The ticked parts go to collection-mods-&lt;GAME&gt;.json and to the mod's model.</summary>
        public void Save()
        {
            var holder = ConfigurationService.EnabledCollectionMods;
            if (!holder.TryGetValue(_mod.Source, out var current))
                holder[_mod.Source] = current = new Dictionary<string, bool>();
            foreach (var option in Options)
                current[option.Name] = option.Enabled;
            ConfigurationService.EnabledCollectionMods = holder;
            _mod.Model.CollectionOptionalEnabledAssets = current;
            _mod.Refresh();
        }
    }
}
