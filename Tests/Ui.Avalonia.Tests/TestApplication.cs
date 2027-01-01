using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests;

// An application that does not need a screen. All tests share its thread for windows.
internal sealed class TestApplication : Application
{
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));

    // The session searches for a method with this name.
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<TestApplication>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    public static Task Run(Func<Task> test)
    {
        return Session.Dispatch(RunTest, TestContext.Current.CancellationToken);

        async Task<bool> RunTest()
        {
            await test();
            return true;
        }
    }

    public override void Initialize()
    {
        // A container that scrolls only displays its content if the application has a theme.
        Styles.Add(new FluentTheme());
    }
}
