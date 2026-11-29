using OpenKh.Tools.ModsManager;

namespace OpenKh.Tests.ModsManager
{
    /// <summary>Answers every question with a fixed value and records what was asked or shown.</summary>
    public sealed class RecordingUserPrompt : IUserPrompt
    {
        private readonly bool _answer;

        public RecordingUserPrompt(bool answer) => _answer = answer;

        public List<(string Text, string Title)> Questions { get; } = new();
        public List<(string Text, string Title)> Errors { get; } = new();

        public bool AskYesNo(string text, string title)
        {
            Questions.Add((text, title));
            return _answer;
        }

        public void ShowError(string text, string title) => Errors.Add((text, title));
    }
}
