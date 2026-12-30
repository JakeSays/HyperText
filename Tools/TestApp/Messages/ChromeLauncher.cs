using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace HyperText.TestApp.Messages;

// Opens a message in Chrome, to compare it with the control.
internal static class ChromeLauncher
{
    private const string FolderName = "HyperText.TestApp";
    private const string FileName = "message.html";

    // Returns false if Chrome is not installed.
    public static bool Open(OpenedMessage message)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FileName);
        File.WriteAllText(path, message.Markup, new UTF8Encoding(true));
        foreach (var program in FindPrograms())
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo(program) { ArgumentList = { path } });
                return true;
            }
            catch (Win32Exception)
            {
                // The next name can still exist.
            }
        }

        return false;
    }

    private static string[] FindPrograms()
    {
        if (OperatingSystem.IsWindows())
        {
            return [@"C:\Program Files\Google\Chrome\Application\chrome.exe", @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"];
        }

        return OperatingSystem.IsMacOS()
            ? ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"]
            : ["google-chrome", "google-chrome-stable", "chromium", "chromium-browser"];
    }
}
