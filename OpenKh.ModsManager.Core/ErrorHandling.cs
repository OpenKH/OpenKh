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

        public static void Handle(Exception ex)
        {
            switch (ex)
            {
                case RepositoryNotFoundException _:
                    UserPrompt.Current.ShowError(ex.Message, "Repository not found");
                    break;
                default:
                    UserPrompt.Current.ShowError(ex.Message, "Generic error");
                    break;
            }
        }
    }
}
