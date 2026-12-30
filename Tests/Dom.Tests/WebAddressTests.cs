using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using HyperText.Dom.Addresses;
using Xunit;

namespace HyperText.Dom.Tests;

// The cases come from the Web Platform Tests.
public sealed class WebAddressTests
{
    // A few cases expect that these characters are allowed. But Unicode 17 has not assigned them, and its table for domains
    // excludes them. Chrome does not pass these cases either.
    private const string FirstUnassignedCharacter = "\U0003E8AC";
    private const string SecondUnassignedCharacter = "\U0003F8CD";

    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "TestData", "Addresses");

    [Fact]
    public void AddressesAreReadLikeInBrowsers()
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
            var baseAddress = baseText is null
                ? null
                : WebAddress.Parse(baseText);
            var address = baseText is not null && baseAddress is null
                ? null
                : WebAddress.Parse(input, baseAddress);
            if (item.TryGetProperty("failure", out _))
            {
                if (address is not null)
                {
                    failures.Add($"'{input}' ({baseText}) must fail, but is {address}");
                }

                continue;
            }

            if (address is null)
            {
                failures.Add($"'{input}' ({baseText}) failed");
                continue;
            }

            foreach (var part in item.EnumerateObject())
            {
                if (part.Name is not ("input" or "base" or "comment" or "searchParams") && GetPart(address, part.Name) != part.Value.GetString())
                {
                    failures.Add($"'{input}' ({baseText}) {part.Name}: '{GetPart(address, part.Name)}' instead of '{part.Value}'");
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
                var address = WebAddress.Parse(href)!;
                SetPart(address, group.Name, value);
                foreach (var part in item.GetProperty("expected").EnumerateObject())
                {
                    if (GetPart(address, part.Name) != part.Value.GetString())
                    {
                        failures.Add($"{href} with {group.Name} '{value}', {part.Name}: '{GetPart(address, part.Name)}' instead of '{part.Value}'");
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

            // A few cases contain half of a surrogate pair, which .NET's JSON reader reports as an error.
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

            var address = WebAddress.Parse($"https://{input}/x");
            if (address?.HostName != expected)
            {
                failures.Add($"'{input}': '{address?.HostName}' instead of '{expected}'");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} failures\n{string.Join('\n', failures)}");
    }

    [Fact]
    public void AQueryCanHaveAnotherEncoding()
    {
        var latin = Encoding.Latin1;
        Assert.Equal("https://a.example/%C3%A9?%E9%26%238364%3B'#%C3%A9".Replace("'", "%27", StringComparison.Ordinal), WebAddress.Parse("https://a.example/é?é€'#é", null, latin)!.Href);
        Assert.Equal("?%C3%A9", WebAddress.Parse("x://a/?é", null, latin)!.Search);
        Assert.Equal("?%C3%A9", WebAddress.Parse("https://a/?é")!.Search);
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

    private static string GetPart(WebAddress address, string name)
    {
        return name switch
        {
            "href" => address.Href,
            "origin" => address.Origin,
            "protocol" => address.Protocol,
            "username" => address.UserName,
            "password" => address.Password,
            "host" => address.Host,
            "hostname" => address.HostName,
            "port" => address.Port,
            "pathname" => address.PathName,
            "search" => address.Search,
            "hash" => address.Hash,
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, "The part is not known."),
        };
    }

    private static void SetPart(WebAddress address, string name, string value)
    {
        switch (name)
        {
            case "protocol":
                address.Protocol = value;
                break;
            case "username":
                address.UserName = value;
                break;
            case "password":
                address.Password = value;
                break;
            case "host":
                address.Host = value;
                break;
            case "hostname":
                address.HostName = value;
                break;
            case "port":
                address.Port = value;
                break;
            case "pathname":
                address.PathName = value;
                break;
            case "search":
                address.Search = value;
                break;
            case "hash":
                address.Hash = value;
                break;
            case "href":
                if (WebAddress.Parse(value) is { } other)
                {
                    address.CopyFrom(other);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "The part is not known.");
        }
    }
}
