using System.Collections.Immutable;
using MailKit.Security;

namespace HyperText.MailDownloader;

internal sealed class MailProvider
{
    // Google allows 2,500 MB per day over IMAP. The rest is left for other mail programs on the
    // account.
    private const int GmailMegabytesPerRun = 2000;

    public static MailProvider Gmail { get; } = new(
        "Gmail",
        "imap.gmail.com",
        993,
        SecureSocketOptions.SslOnConnect,
        "https://mail.google.com/",
        "127.0.0.1",
        // Google sends a refresh token only for offline access, and may leave it out unless the
        // user consents again.
        ImmutableDictionary<string, string>.Empty.Add("access_type", "offline").Add("prompt", "consent"),
        GmailMegabytesPerRun,
        6,
        "");

    public static MailProvider Outlook { get; } = new(
        "Outlook",
        "outlook.office365.com",
        993,
        SecureSocketOptions.SslOnConnect,
        "https://outlook.office.com/IMAP.AccessAsUser.All offline_access",
        // Microsoft allows any port only for this name, not for the loopback address.
        "localhost",
        ImmutableDictionary<string, string>.Empty.Add("prompt", "select_account"),
        int.MaxValue,
        3,
        " Outlook.com also has a setting that turns IMAP on.");

    public string Name { get; }

    public string Host { get; }

    public int Port { get; }

    public SecureSocketOptions Security { get; }

    public string Scope { get; }

    public string RedirectHost { get; }

    public ImmutableDictionary<string, string> SignInParameters { get; }

    public int MegabytesPerRun { get; }

    // The default for the command line. Other mail programs on the account need connections too.
    public int ConnectionCount { get; }

    public string SignInAdvice { get; }

    public MailProvider(
        string name,
        string host,
        int port,
        SecureSocketOptions security,
        string scope,
        string redirectHost,
        ImmutableDictionary<string, string> signInParameters,
        int megabytesPerRun,
        int connectionCount,
        string signInAdvice)
    {
        Name = name;
        Host = host;
        Port = port;
        Security = security;
        Scope = scope;
        RedirectHost = redirectHost;
        SignInParameters = signInParameters;
        MegabytesPerRun = megabytesPerRun;
        ConnectionCount = connectionCount;
        SignInAdvice = signInAdvice;
    }
}
