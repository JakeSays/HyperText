using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using HyperText.Dom.Uris;
using Xunit;

namespace HyperText.Dom.Tests;

// The cases come from the Web Platform Tests.
public sealed class WebUriTests
{
    // A few cases expect that these characters are allowed. But Unicode 17 has not assigned them,
    // and its table for domains excludes them. Chrome does not pass these cases either.
    private const string FirstUnassignedCharacter = "\U0003E8AC";
    private const string SecondUnassignedCharacter = "\U0003F8CD";

    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "TestData", "Uris");

    [Fact]
    public void UrisAreReadLikeInBrowsers()
    {
        using var cases = Read("urltestdata.json");
        var failures = new List<string>();
        foreach (var item in cases.RootElement.EnumerateArray())
        {
            if (item.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }

            var input = item.GetProperty("input").GetString()!;
            var baseText = item.GetProperty("base").GetString();
            var baseUri = baseText is null
                ? null
                : WebUri.Parse(baseText);
            var uri = baseText is not null && baseUri is null
                ? null
                : WebUri.Parse(input, baseUri);
            if (item.TryGetProperty("failure", out _))
            {
                if (uri is not null)
                {
                    failures.Add($"'{input}' ({baseText}) must fail, but is {uri}");
                }

                continue;
            }

            if (uri is null)
            {
                failures.Add($"'{input}' ({baseText}) failed");
                continue;
            }

            foreach (var part in item.EnumerateObject())
            {
                if (part.Name is not ("input" or "base" or "comment" or "searchParams") && GetPart(uri, part.Name) != part.Value.GetString())
                {
                    failures.Add($"'{input}' ({baseText}) {part.Name}: '{GetPart(uri, part.Name)}' instead of '{part.Value}'");
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void PartsAreChangedLikeInBrowsers()
    {
        using var cases = Read("setters_tests.json");
        var failures = new List<string>();
        foreach (var group in cases.RootElement.EnumerateObject())
        {
            if (group.Name is "comment")
            {
                continue;
            }

            foreach (var item in group.Value.EnumerateArray())
            {
                var href = item.GetProperty("href").GetString()!;
                var value = item.GetProperty("new_value").GetString()!;
                var uri = WebUri.Parse(href)!;
                SetPart(uri, group.Name, value);
                foreach (var part in item.GetProperty("expected").EnumerateObject())
                {
                    if (GetPart(uri, part.Name) != part.Value.GetString())
                    {
                        failures.Add($"{href} with {group.Name} '{value}', {part.Name}: '{GetPart(uri, part.Name)}' instead of '{part.Value}'");
                    }
                }
            }
        }

        Assert.Empty(failures);
    }

    [Theory]
    [InlineData("toascii.json")]
    [InlineData("IdnaTestV2.json")]
    public void NamesOfAnyLanguageAreConverted(string file)
    {
        using var cases = Read(file);
        var failures = new List<string>();
        foreach (var item in cases.RootElement.EnumerateArray())
        {
            if (item.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }

            // A few cases contain half of a surrogate pair, which .NET's JSON reader reports as an
            // error.
            var rawInput = item.GetProperty("input").GetRawText();
            if (rawInput.Contains("\\ud", StringComparison.OrdinalIgnoreCase) && !IsReadable(rawInput))
            {
                continue;
            }

            var input = item.GetProperty("input").GetString()!;
            var expected = item.GetProperty("output").GetString();
            if (input is "" || (expected is not null && (input.Contains(FirstUnassignedCharacter, StringComparison.Ordinal) || input.Contains(SecondUnassignedCharacter, StringComparison.Ordinal))))
            {
                continue;
            }

            var uri = WebUri.Parse($"https://{input}/x");
            if (uri?.HostName != expected)
            {
                failures.Add($"'{input}': '{uri?.HostName}' instead of '{expected}'");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} failures\n{string.Join('\n', failures)}");
    }

    [Fact]
    public void AQueryCanHaveAnotherEncoding()
    {
        var latin = Encoding.Latin1;
        Assert.Equal("https://a.example/%C3%A9?%E9%26%238364%3B'#%C3%A9".Replace("'", "%27", StringComparison.Ordinal), WebUri.Parse("https://a.example/é?é€'#é", null, latin)!.Href);
        Assert.Equal("?%C3%A9", WebUri.Parse("x://a/?é", null, latin)!.Search);
        Assert.Equal("?%C3%A9", WebUri.Parse("https://a/?é")!.Search);
    }

    private static bool IsReadable(string json)
    {
        try
        {
            JsonDocument.Parse(json).RootElement.GetString();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static JsonDocument Read(string file)
    {
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, file)));
    }

    private static string GetPart(WebUri uri, string name)
    {
        return name switch
        {
            "href" => uri.Href,
            "origin" => uri.Origin,
            "protocol" => uri.Protocol,
            "username" => uri.UserName,
            "password" => uri.Password,
            "host" => uri.Host,
            "hostname" => uri.HostName,
            "port" => uri.Port,
            "pathname" => uri.PathName,
            "search" => uri.Search,
            "hash" => uri.Hash,
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, "The part is not known."),
        };
    }

    private static void SetPart(WebUri uri, string name, string value)
    {
        switch (name)
        {
            case "protocol":
                uri.Protocol = value;
                break;
            case "username":
                uri.UserName = value;
                break;
            case "password":
                uri.Password = value;
                break;
            case "host":
                uri.Host = value;
                break;
            case "hostname":
                uri.HostName = value;
                break;
            case "port":
                uri.Port = value;
                break;
            case "pathname":
                uri.PathName = value;
                break;
            case "search":
                uri.Search = value;
                break;
            case "hash":
                uri.Hash = value;
                break;
            case "href":
                if (WebUri.Parse(value) is { } other)
                {
                    uri.CopyFrom(other);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "The part is not known.");
        }
    }
}
