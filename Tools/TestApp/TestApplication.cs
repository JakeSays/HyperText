using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace HyperText.TestApp;

// A small application to try out the controls. It also is an example of a host.
internal sealed class TestApplication : Application
{
    public override void Initialize()
    {
        Name = "HyperText TestApp";
        RequestedThemeVariant = ThemeVariant.Light;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            desktop.MainWindow = window;
            window.OpenPaths(desktop.Args ?? []);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
