using OpenKh.Tools.ModsManager;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    /// <summary>Core's prompts answered by a FakeUi (as the app's AvaloniaUserPrompt does with dialogs).</summary>
    public sealed class UiUserPrompt : IUserPrompt
    {
        private readonly FakeUi _ui;

        public UiUserPrompt(FakeUi ui) => _ui = ui;

        public bool AskYesNo(string text, string title) => _ui.AskYesNo(text, title).Result;

        public void ShowError(string text, string title) => _ui.ShowMessage(text, title).Wait();
    }
}
