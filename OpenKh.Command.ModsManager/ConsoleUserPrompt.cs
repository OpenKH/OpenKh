using OpenKh.Tools.ModsManager;
using System;

namespace OpenKh.Command.ModsManager
{
    /// <summary>Questions on the terminal (or "yes" with --yes, "no" without a terminal); errors on stderr.</summary>
    public sealed class ConsoleUserPrompt : IUserPrompt
    {
        public bool AssumeYes { get; set; }
        public int Errors { get; private set; }

        public bool AskYesNo(string text, string title)
        {
            if (AssumeYes)
                return true;
            if (Console.IsInputRedirected)
            {
                Console.Error.WriteLine($"{title}: {text} -> no (use --yes to answer yes)");
                return false;
            }
            Console.Write($"{title}: {text} [y/N] ");
            var answer = Console.ReadLine()?.Trim();
            return answer != null && answer.StartsWith("y", StringComparison.OrdinalIgnoreCase);
        }

        public void ShowError(string text, string title)
        {
            Errors++;
            Console.Error.WriteLine($"error: {title}: {text}");
        }
    }
}
