using OpenKh.Tools.ModsManager.Services;
using System;
using System.Windows;

namespace OpenKh.Tools.ModsManager
{
    public static class Helpers
    {
        public static bool Question(string message, string title = null) =>
            MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

        public static void Handle(Action action) => ErrorHandling.Handle(action);

        public static T Handle<T>(Func<T> action) => ErrorHandling.Handle(action);

        public static void Handle(Exception ex) => ErrorHandling.Handle(ex);
    }
}
