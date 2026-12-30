using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;

namespace HyperText.MailDownloader;

internal sealed class DownloadOptions
{
    public const string Usage = """
        Usage: mail-downloader <email address> <directory> [options]

        Signs in through the browser, downloads mail over IMAP, and saves each message as an .eml file.
        It skips spam, trash and messages that are already in the directory, and starts with the newest mail.
        Nothing on the server changes.

        --outlook: the account is at Outlook or Microsoft 365, not at Gmail
        --recent: only mail from the last 30 days
        --days <count>: only mail from the last <count> days
        --limit <count>: stop after this many messages
        --megabytes <count>: stop after this many megabytes (2000 for Gmail, which allows 2500 per day)
        --connections <count>: how many connections to use, from 1 to 10 (6 for Gmail and 3 for Outlook if not given)
        --client <file>: the Google client file to sign in with, instead of the one Doodle Mail uses
        """;

    private const int RecentDayCount = 30;

    // About a hundred years, which keeps the first day a valid date.
    private const int MaximumDayCount = 36500;

    // Gmail allows 15 connections for an account, and other mail programs need some of them.
    private const int MaximumConnectionCount = 10;

    public string EmailAddress { get; }

    public string OutputDirectory { get; }

    public MailProvider Provider { get; }

    // No value means mail of any age.
    public int? DayCount { get; }

    public int MaximumMessageCount { get; }

    public int MaximumMegabytes { get; }

    public int ConnectionCount { get; }

    public string ClientFile { get; }

    public DownloadOptions(
        string emailAddress,
        string outputDirectory,
        MailProvider provider,
        int? dayCount,
        int maximumMessageCount,
        int maximumMegabytes,
        int connectionCount,
        string clientFile)
    {
        EmailAddress = emailAddress;
        OutputDirectory = outputDirectory;
        Provider = provider;
        DayCount = dayCount;
        MaximumMessageCount = maximumMessageCount;
        MaximumMegabytes = maximumMegabytes;
        ConnectionCount = connectionCount;
        ClientFile = clientFile;
    }

    public static bool Parse(
        string[] arguments,
        [NotNullWhen(true)] out DownloadOptions? options,
        [NotNullWhen(false)] out string? problem)
    {
        options = null;
        problem = null;

        var positionalArguments = new List<string>();
        var provider = MailProvider.Gmail;
        int? dayCount = null;
        var maximumMessageCount = int.MaxValue;
        int? maximumMegabytes = null;
        int? connectionCount = null;
        var clientFile = GetDoodleMailClientFile();

        for (var i = 0; i < arguments.Length; i++)
        {
            var argument = arguments[i];
            var value = i + 1 < arguments.Length
                ? arguments[i + 1]
                : "";
            switch (argument)
            {
                case "--outlook":
                    provider = MailProvider.Outlook;
                    break;
                case "--recent":
                    dayCount = RecentDayCount;
                    break;
                case "--days" when ParseCount(value, MaximumDayCount, out var days):
                    dayCount = days;
                    i++;
                    break;
                case "--limit" when ParseCount(value, int.MaxValue, out var count):
                    maximumMessageCount = count;
                    i++;
                    break;
                case "--megabytes" when ParseCount(value, int.MaxValue, out var megabytes):
                    maximumMegabytes = megabytes;
                    i++;
                    break;
                case "--connections" when ParseCount(value, MaximumConnectionCount, out var connections):
                    connectionCount = connections;
                    i++;
                    break;
                case "--client" when value != "":
                    clientFile = value;
                    i++;
                    break;
                case "--days" or "--limit" or "--megabytes" or "--connections" or "--client":
                    problem = $"{argument} needs a valid value after it.";
                    return false;
                default:
                    if (argument.StartsWith('-'))
                    {
                        problem = $"Unknown option: {argument}";
                        return false;
                    }

                    positionalArguments.Add(argument);
                    break;
            }
        }

        if (positionalArguments is not [var emailAddress, var outputDirectory])
        {
            problem = "An email address and a directory are needed.";
            return false;
        }

        if (!emailAddress.Contains('@'))
        {
            problem = $"Not an email address: {emailAddress}";
            return false;
        }

        options = new DownloadOptions(
            emailAddress,
            outputDirectory,
            provider,
            dayCount,
            maximumMessageCount,
            maximumMegabytes ?? provider.MegabytesPerRun,
            connectionCount ?? provider.ConnectionCount,
            clientFile);
        return true;
    }

    private static bool ParseCount(string text, int maximum, out int count)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count >= 1
            && count <= maximum;
    }

    private static string GetDoodleMailClientFile()
    {
        var dataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(dataDirectory, "DoodleMail", "gmail_secret.json");
    }
}
