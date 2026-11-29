using Avalonia.Threading;
using OpenKh.Common;

namespace OpenKh.Tools.ModsManager.Avalonia.Services
{
    /// <summary>
    /// Core's questions and errors as dialogs. Core asks from background work (install, build); the caller waits
    /// for the answer there. A question asked on the UI thread itself cannot wait for a dialog: it is answered
    /// "no" and logged.
    /// </summary>
    public sealed class AvaloniaUserPrompt : IUserPrompt
    {
        private readonly IUiServices _ui;

        public AvaloniaUserPrompt(IUiServices ui) => _ui = ui;

        public bool AskYesNo(string text, string title)
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                Log.Warn("{0}: {1} -> No (asked on the UI thread)", title, text);
                return false;
            }
            return Dispatcher.UIThread.InvokeAsync(() => _ui.AskYesNo(text, title)).GetAwaiter().GetResult();
        }

        public void ShowError(string text, string title)
        {
            if (Dispatcher.UIThread.CheckAccess())
                _ = _ui.ShowMessage(text, title);
            else
                Dispatcher.UIThread.InvokeAsync(() => _ui.ShowMessage(text, title)).GetAwaiter().GetResult();
        }
    }
}
