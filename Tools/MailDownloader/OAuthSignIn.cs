using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Security;

namespace HyperText.MailDownloader;

// Signs in through the browser and keeps the tokens in memory only. The tokens are never revoked:
// Google revokes access for a whole app registration, which would sign out other programs that
// share it.
internal sealed class OAuthSignIn : IDisposable
{
    private const int RandomTextByteCount = 32;

    private static readonly TimeSpan RenewalMargin = TimeSpan.FromMinutes(5);

    private readonly HttpClient _httpClient = new();

    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private readonly MailProvider _provider;

    private readonly OAuthClient _client;

    private string _accessToken = "";

    private string _refreshToken = "";

    private DateTimeOffset _renewalTime;

    public OAuthSignIn(MailProvider provider, OAuthClient client)
    {
        _provider = provider;
        _client = client;
    }

    public async Task SignIn(string emailAddress, Action<string> openBrowser)
    {
        using var receiver = new AuthorizationCodeReceiver(_provider.RedirectHost);
        var state = CreateRandomText();
        var codeVerifier = CreateRandomText();

        openBrowser(CreateAuthorizationUri(emailAddress, receiver.RedirectUri, state, codeVerifier));
        var code = await receiver.WaitForCode(state);

        await RequestAccessToken(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["code_verifier"] = codeVerifier,
            ["redirect_uri"] = receiver.RedirectUri,
        });
    }

    // An access token lasts about an hour. Several connections may need a new one at once, and only
    // one of them may renew it.
    public async Task<string> GetAccessToken()
    {
        await _tokenLock.WaitAsync();
        try
        {
            if (DateTimeOffset.UtcNow >= _renewalTime)
            {
                await RequestAccessToken(new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = _refreshToken,
                });
            }

            return _accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _tokenLock.Dispose();
    }

    private string CreateAuthorizationUri(string emailAddress, string redirectUri, string state, string codeVerifier)
    {
        var codeChallenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));
        var parameters = new Dictionary<string, string>(_provider.SignInParameters)
        {
            ["client_id"] = _client.ClientId,
            ["redirect_uri"] = redirectUri,
            ["response_type"] = "code",
            ["scope"] = _provider.Scope,
            ["state"] = state,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256",
            ["login_hint"] = emailAddress,
        };
        var query = string.Join('&', parameters.Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value)}"));
        return $"{_client.AuthorizationUri}?{query}";
    }

    private async Task RequestAccessToken(Dictionary<string, string> fields)
    {
        fields["client_id"] = _client.ClientId;
        if (_client.ClientSecret != "")
        {
            fields["client_secret"] = _client.ClientSecret;
        }

        using var content = new FormUrlEncodedContent(fields);
        using var response = await _httpClient.PostAsync(_client.TokenUri, content);
        await using var body = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(body);
        var result = document.RootElement;

        var accessToken = result.GetText("access_token");
        if (!response.IsSuccessStatusCode || accessToken == "")
        {
            throw new AuthenticationException($"{result.GetText("error")} {result.GetText("error_description")}".Trim());
        }

        _accessToken = accessToken;
        _renewalTime = DateTimeOffset.UtcNow + ReadLifetime(result) - RenewalMargin;

        // Google leaves the refresh token out of a renewal, and Microsoft replaces it.
        var refreshToken = result.GetText("refresh_token");
        if (refreshToken != "")
        {
            _refreshToken = refreshToken;
        }
    }

    private static TimeSpan ReadLifetime(JsonElement result)
    {
        return result.TryGetProperty("expires_in", out var seconds) && seconds.TryGetInt32(out var lifetime)
            ? TimeSpan.FromSeconds(lifetime)
            : TimeSpan.Zero;
    }

    private static string CreateRandomText()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RandomTextByteCount));
    }
}
