using Avalonia.Controls;
using Avalonia.Threading;
using OpenKh.Tools.ModsManager.Avalonia.Services;
using OpenKh.Tools.ModsManager.Avalonia.Views;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class AvaloniaUiTest
    {
        [Fact]
        public void AskYesNo_FromABackgroundThread_ShowsTheDialog()
        {
            var (shown, answered, result) = MainWindowTest.Session.Dispatch(() =>
            {
                var owner = new Window();
                owner.Show();
                var ui = new AvaloniaUi(() => owner);
                // Core's extraction asks its retry question from a worker thread.
                var answer = Task.Run(() => ui.AskYesNo("retry?", "An Exception was Caught!"));
                MessageDialog dialog = null;
                for (var i = 0; i < 100 && dialog == null && !answer.IsFaulted; i++)
                {
                    Thread.Sleep(20);
                    Dispatcher.UIThread.RunJobs();
                    dialog = owner.OwnedWindows.OfType<MessageDialog>().SingleOrDefault();
                }
                dialog?.Close(true);
                for (var i = 0; i < 100 && !answer.IsCompleted; i++)
                {
                    Thread.Sleep(20);
                    Dispatcher.UIThread.RunJobs();
                }
                owner.Close();
                return (dialog != null, answer.IsCompletedSuccessfully, answer.IsCompletedSuccessfully && answer.Result);
            }, CancellationToken.None).Result;
            Assert.True(shown);
            Assert.True(answered);
            Assert.True(result);
        }

        [Fact]
        public void OpenCommand_KeepsAPathWithSpacesAsOneArgument()
        {
            var start = AvaloniaUi.OpenCommand("/home/u/OpenKH/openkh/mods/Recom/My Mod 1.2");
            if (OperatingSystem.IsWindows())
                Assert.Equal("/home/u/OpenKH/openkh/mods/Recom/My Mod 1.2", start.FileName);
            else
                Assert.Equal(new[] { "/home/u/OpenKH/openkh/mods/Recom/My Mod 1.2" }, start.ArgumentList);
        }
    }
}
