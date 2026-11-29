using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using OpenKh.Tools.ModsManager.Avalonia.Views;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.Services
{
    public sealed class AvaloniaUi : IUiServices
    {
        private readonly IClassicDesktopStyleApplicationLifetime _desktop;
        private readonly Func<Window> _owner;

        public AvaloniaUi(IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;
            // Dialogs belong to the topmost open window of the app.
            _owner = () => _desktop.Windows.LastOrDefault(w => w.IsActive) ?? _desktop.MainWindow;
        }

        /// <summary>Dialogs owned by the given window (tests).</summary>
        public AvaloniaUi(Func<Window> owner) => _owner = owner;

        private Window Owner => _owner();

        // Core calls back from worker threads (extraction retries, progress); windows live on the UI thread.
        private static Task<T> OnUiThread<T>(Func<Task<T>> action) =>
            Dispatcher.UIThread.CheckAccess() ? action() : Dispatcher.UIThread.InvokeAsync(action);

        public Task<bool> AskYesNo(string text, string title) =>
            OnUiThread(() => new MessageDialog(text, title, yesNo: true).ShowDialog<bool>(Owner));

        public Task ShowMessage(string text, string title) =>
            OnUiThread(() => new MessageDialog(text, title, yesNo: false).ShowDialog<bool>(Owner));

        public void Open(string urlOrPath) => Process.Start(OpenCommand(urlOrPath))?.Dispose();

        /// <summary>Opens a URL or folder with the desktop's program; the path stays one argument.</summary>
        public static ProcessStartInfo OpenCommand(string urlOrPath)
        {
            if (OperatingSystem.IsWindows())
                return new ProcessStartInfo(urlOrPath) { UseShellExecute = true };
            var start = new ProcessStartInfo("xdg-open");
            start.ArgumentList.Add(urlOrPath);
            return start;
        }

        public Task<string> PickFile(string title, string filterName, IReadOnlyList<string> extensions) =>
            OnUiThread(() => PickFileOnUi(title, filterName, extensions));

        private async Task<string> PickFileOnUi(string title, string filterName, IReadOnlyList<string> extensions)
        {
            var files = await Owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                FileTypeFilter = new[] { new FilePickerFileType(filterName) { Patterns = extensions.Select(e => "*." + e).ToList() } },
            });
            return files.FirstOrDefault()?.TryGetLocalPath();
        }

        public Task<string> PickFolder(string title) => OnUiThread(() => PickFolderOnUi(title));

        private async Task<string> PickFolderOnUi(string title)
        {
            var folders = await Owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
            return folders.FirstOrDefault()?.TryGetLocalPath();
        }

        public Task<bool> ShowDialog(object viewModel) => OnUiThread(async () =>
            await ViewLocator.WindowFor(viewModel).ShowDialog<bool?>(Owner) == true);

        public void Show(object viewModel) =>
            _ = OnUiThread(() => { ViewLocator.WindowFor(viewModel).Show(Owner); return Task.FromResult(true); });

        public void Exit() => _desktop?.Shutdown();

        public Task OnUi(Action action) => Dispatcher.UIThread.InvokeAsync(action).GetTask();
    }
}
