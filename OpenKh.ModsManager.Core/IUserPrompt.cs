namespace OpenKh.Tools.ModsManager
{
    /// <summary>
    /// The questions and errors the Mods Manager logic shows to the user. Each front end (WPF, Avalonia,
    /// command line) provides its own implementation and sets it in <see cref="UserPrompt.Current"/> at start-up.
    /// </summary>
    public interface IUserPrompt
    {
        /// <summary>Asks a yes / no question; returns true for yes. "No" is the default answer.</summary>
        bool AskYesNo(string text, string title);

        /// <summary>Shows an error message.</summary>
        void ShowError(string text, string title);
    }
}
