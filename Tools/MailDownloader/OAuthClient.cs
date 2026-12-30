using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;

namespace HyperText.MailDownloader;

internal sealed class OAuthClient
{
    // The registration that Doodle Mail uses. The secret is empty, because this is a public client.
    public static OAuthClient Microsoft { get; } = new(
        "bdf68de0-bedd-4122-8893-28157a0b9a60",
        "",
        "https://login.microsoftonline.com/common/oauth2/v2.0/authorize",
        "https://login.microsoftonline.com/common/oauth2/v2.0/token");

    public string ClientId { get; }

    public string ClientSecret { get; }

    public string AuthorizationUri { get; }

    public string TokenUri { get; }

    public OAuthClient(string clientId, string clientSecret, string authorizationUri, string tokenUri)
    {
        ClientId = clientId;
        ClientSecret = clientSecret;
        AuthorizationUri = authorizationUri;
        TokenUri = tokenUri;
    }

    // Reads the client file that the Google Cloud console provides for a desktop app.
    public static bool ReadGoogleFile(
        string path,
        [NotNullWhen(true)] out OAuthClient? client,
        [NotNullWhen(false)] out string? problem)
    {
        client = null;
        problem = null;

        if (!File.Exists(path))
        {
            problem = $"The Google client file does not exist: {path}";
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("installed", out var installed))
            {
                client = new OAuthClient(
                    installed.GetText("client_id"),
                    installed.GetText("client_secret"),
                    installed.GetText("auth_uri"),
                    installed.GetText("token_uri"));
            }
        }
        catch (JsonException)
        {
            problem = $"The Google client file is not valid JSON: {path}";
            return false;
        }

        if (client is null or { ClientId: "" } or { AuthorizationUri: "" } or { TokenUri: "" })
        {
            client = null;
            problem = $"The Google client file does not describe a desktop app: {path}";
            return false;
        }

        return true;
    }
}
