using System.Windows;

namespace OpenKh.Tools.ModsManager.Services
{
    /// <summary>The WPF Mods Manager's questions and errors: the same message boxes it has always shown.</summary>
    public sealed class WpfUserPrompt : IUserPrompt
    {
        public bool AskYesNo(string text, string title) =>
            MessageBox.Show(text, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, MessageBoxOptions.DefaultDesktopOnly) == MessageBoxResult.Yes;

        public void ShowError(string text, string title) =>
            MessageBox.Show(text, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
