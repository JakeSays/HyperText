using System;
using System.ComponentModel;
using System.Diagnostics;

namespace HyperText.MailDownloader;

internal static class BrowserLauncher
{
    public static void Open(string address)
    {
        Console.WriteLine("Sign in with the browser window that opens. If none opens, go to this address:");
        Console.WriteLine(address);
        Console.WriteLine();

        // In a session of its own, the browser does not receive the Ctrl+C that stops the download.
        var startInfo = new ProcessStartInfo("setsid", ["--fork", "xdg-open", address])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        try
        {
            using var process = Process.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            Console.Error.WriteLine($"The browser could not be opened: {exception.Message}");
        }
    }
}
