using System;
using Avalonia;

namespace HyperText.TestApp;

// Starts the application. The arguments are files or folders to open.
internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        return AppBuilder.Configure<TestApplication>()
            .UsePlatformDetect()
            .UseHarfBuzz()
            .StartWithClassicDesktopLifetime(args);
    }
}
