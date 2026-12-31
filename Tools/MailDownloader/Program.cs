using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Security;

namespace HyperText.MailDownloader;

internal static class Program
{
    public static async Task<int> Main(string[] arguments)
    {
        if (!DownloadOptions.Parse(arguments, out var options, out var problem))
        {
            Console.Error.WriteLine(problem);
            Console.Error.WriteLine();
            Console.Error.WriteLine(DownloadOptions.Usage);
            return (int)ExitCode.InvalidArguments;
        }

        var client = OAuthClient.Microsoft;
        if (options.Provider == MailProvider.Gmail
            && !OAuthClient.ReadGoogleFile(options.ClientFile, out client, out problem))
        {
            Console.Error.WriteLine(problem);
            return (int)ExitCode.InvalidArguments;
        }

        var exitCode = await Download(options, client);
        return (int)exitCode;
    }

    private static async Task<ExitCode> Download(DownloadOptions options, OAuthClient client)
    {
        using var stopSource = new CancellationTokenSource();
        using var signIn = new OAuthSignIn(options.Provider, client);
        MessageDownloader? downloader = null;
        var problem = "";
        try
        {
            var store = new MessageStore(options.OutputDirectory);
            await signIn.SignIn(options.EmailAddress, BrowserLauncher.Open);

            // Until here Ctrl+C ends the process, because there is nothing to finish.
            Console.CancelKeyPress += (_, eventArguments) =>
            {
                // The first Ctrl+C finishes the current messages and signs out. The second ends the
                // process.
                eventArguments.Cancel = !stopSource.IsCancellationRequested;
                stopSource.Cancel();
            };

            downloader = new MessageDownloader(options.Provider, options, store, signIn);
            await downloader.Download(stopSource.Token);
            if (downloader.HasPendingMessages && !stopSource.IsCancellationRequested)
            {
                problem = $"The download stopped: {downloader.LastProblem}";
            }
        }
        catch (AuthenticationException exception)
        {
            problem = $"The sign-in failed: {exception.Message}\n"
                + $"Check that you chose {options.EmailAddress} in the browser.{options.Provider.SignInAdvice}";
        }
        catch (Exception exception) when (FailureReason.IsExpected(exception))
        {
            problem = $"The download stopped: {FailureReason.GetText(exception)}";
        }

        if (downloader is not null)
        {
            ReportCounts(downloader, options);
        }

        if (problem != "")
        {
            Console.Error.WriteLine(problem);
        }

        return problem == "" && downloader is { FailedCount: 0 }
            ? ExitCode.Success
            : ExitCode.DownloadFailed;
    }

    private static void ReportCounts(MessageDownloader downloader, DownloadOptions options)
    {
        Console.WriteLine($"{downloader.SavedCount} messages saved to {options.OutputDirectory}");
        if (downloader.FailedCount > 0)
        {
            Console.WriteLine($"{downloader.FailedCount} messages could not be downloaded");
        }

        if (downloader.LaterCount > 0)
        {
            Console.WriteLine($"{downloader.LaterCount} messages are left for the next run");
        }
    }
}
