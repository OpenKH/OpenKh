using Avalonia.Controls;
using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Avalonia.Views;
using System;

namespace OpenKh.Tools.ModsManager.Avalonia.Services
{
    /// <summary>The window that shows each dialog view-model.</summary>
    public static class ViewLocator
    {
        public static Window WindowFor(object viewModel)
        {
            Window window = viewModel switch
            {
                SetupWizardViewModel => new SetupWizardWindow(),
                InstallModViewModel => new InstallModWindow(),
                ProgressViewModel => new ProgressWindow(),
                CollectionSettingsViewModel => new CollectionSettingsWindow(),
                PresetsViewModel => new PresetsWindow(),
                _ => throw new ArgumentException($"No window for {viewModel?.GetType().Name}"),
            };
            window.DataContext = viewModel;
            return window;
        }
    }
}
