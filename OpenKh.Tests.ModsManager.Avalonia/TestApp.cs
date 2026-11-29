using Avalonia;
using Avalonia.Headless;
using OpenKh.Tools.ModsManager.Avalonia;

[assembly: AvaloniaTestApplication(typeof(OpenKh.Tests.ModsManager.Avalonia.TestApp))]

namespace OpenKh.Tests.ModsManager.Avalonia
{
    public class TestApp : App
    {
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<TestApp>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
