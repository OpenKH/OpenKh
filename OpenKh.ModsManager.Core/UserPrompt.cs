using OpenKh.Common;

namespace OpenKh.Tools.ModsManager
{
    public static class UserPrompt
    {
        /// <summary>
        /// The prompt the logic uses. Front ends set it before anything else runs; until then every
        /// question is answered "no", which never deletes or overwrites anything.
        /// </summary>
        public static IUserPrompt Current { get; set; } = new DecliningUserPrompt();
    }

    /// <summary>Answers "no" to every question and writes errors to the log.</summary>
    public sealed class DecliningUserPrompt : IUserPrompt
    {
        public bool AskYesNo(string text, string title)
        {
            Log.Warn("{0}: {1} -> No", title, text);
            return false;
        }

        public void ShowError(string text, string title) => Log.Err("{0}: {1}", title, text);
    }
}
