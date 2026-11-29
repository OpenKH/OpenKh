using OpenKh.Tools.ModsManager.Services;
using System;

namespace OpenKh.Tools.ModsManager
{
    /// <summary>Runs an action and shows any exception it throws through <see cref="UserPrompt.Current"/>.</summary>
    public static class ErrorHandling
    {
        public static void Handle(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Handle(ex);
            }
        }

        public static T Handle<T>(Func<T> action)
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                Handle(ex);
                return default;
            }
        }

        public static void Handle(Exception ex) => UserPrompt.Current.ShowError(ex.Message, TitleFor(ex));

        /// <summary>The error box title the Mods Manager uses for an exception.</summary>
        public static string TitleFor(Exception ex) =>
            ex is RepositoryNotFoundException ? "Repository not found" : "Generic error";
    }
}
