using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Addresses;

/// <summary>An absolute address, read and changed exactly as browsers do it.</summary>
/// <remarks>
/// The rules are those of the URL Standard. They differ from .NET's class <c>Uri</c> in many details. Setting a part to a
/// text that is not valid does nothing.
/// </remarks>
public sealed class WebAddress
{
    internal const string FileScheme = "file";
    private const string OpaqueOrigin = "null";
    private const string BlobScheme = "blob";

    /// <summary>The whole address.</summary>
    public string Href
    {
        get
        {
            var output = new StringBuilder(Scheme).Append(':');
            if (HostText is not null)
            {
                output.Append("//");
                if (HasCredentials)
                {
                    output.Append(EncodedUserName);
                    if (EncodedPassword is not "")
                    {
                        output.Append(':').Append(EncodedPassword);
                    }

                    output.Append('@');
                }

                output.Append(Host);
            }
            else if (OpaquePath is null && Segments.Count > 1 && Segments[0] is "")
            {
                // Otherwise, the path would look like a host.
                output.Append("/.");
            }

            output.Append(PathName);
            if (Query is not null)
            {
                output.Append('?').Append(Query);
            }

            if (Fragment is not null)
            {
                output.Append('#').Append(Fragment);
            }

            return output.ToString();
        }
    }

    /// <summary>
    /// The scheme, the host and the port, which decide what belongs together. If the address lacks a web server, this is
    /// the text <c>null</c>.
    /// </summary>
    public string Origin
    {
        get
        {
            if (Scheme is BlobScheme)
            {
                var inner = Parse(PathName);
                return inner?.Scheme is "http" or "https"
                    ? inner.Origin
                    : OpaqueOrigin;
            }

            return IsSpecial && Scheme is not FileScheme
                ? $"{Scheme}://{Host}"
                : OpaqueOrigin;
        }
    }

    /// <summary>The scheme with a colon, such as <c>https:</c>.</summary>
    public string Protocol
    {
        get => $"{Scheme}:";
        set => AddressParser.ChangePart(this, $"{value}:", AddressParserState.SchemeStart);
    }

    /// <summary>The name of the user, or an empty string.</summary>
    public string UserName
    {
        get => EncodedUserName;
        set
        {
            if (CanHavePort)
            {
                EncodedUserName = PercentEncoder.UserInfo.Encode(value);
            }
        }
    }

    /// <summary>The password, or an empty string.</summary>
    public string Password
    {
        get => EncodedPassword;
        set
        {
            if (CanHavePort)
            {
                EncodedPassword = PercentEncoder.UserInfo.Encode(value);
            }
        }
    }

    /// <summary>The host with its port, if this is not the usual one of the scheme.</summary>
    public string Host
    {
        get => PortNumber is null
            ? HostName
            : $"{HostName}:{Port}";
        set
        {
            if (OpaquePath is null)
            {
                AddressParser.ChangePart(this, value, AddressParserState.Host);
            }
        }
    }

    /// <summary>The host but not the port, or an empty string.</summary>
    public string HostName
    {
        get => HostText ?? "";
        set
        {
            if (OpaquePath is null)
            {
                AddressParser.ChangePart(this, value, AddressParserState.HostName);
            }
        }
    }

    /// <summary>The port, or an empty string for the usual one of the scheme.</summary>
    public string Port
    {
        get => PortNumber?.ToString(CultureInfo.InvariantCulture) ?? "";
        set
        {
            if (!CanHavePort)
            {
                return;
            }

            if (value is "")
            {
                PortNumber = null;
            }
            else
            {
                AddressParser.ChangePart(this, value, AddressParserState.Port);
            }
        }
    }

    /// <summary>The path, which starts with a slash if the address has a host.</summary>
    public string PathName
    {
        get
        {
            if (OpaquePath is not null)
            {
                return OpaquePath;
            }

            var output = new StringBuilder();
            foreach (var segment in Segments)
            {
                output.Append('/').Append(segment);
            }

            return output.ToString();
        }

        set
        {
            if (OpaquePath is null)
            {
                Segments.Clear();
                AddressParser.ChangePart(this, value, AddressParserState.PathStart);
            }
        }
    }

    /// <summary>The query with its question mark, or an empty string.</summary>
    public string Search
    {
        get => string.IsNullOrEmpty(Query)
            ? ""
            : $"?{Query}";
        set
        {
            if (value is "")
            {
                Query = null;
                return;
            }

            Query = "";
            var text = value.StartsWith('?')
                ? value[1..]
                : value;
            AddressParser.ChangePart(this, text, AddressParserState.Query);
        }
    }

    /// <summary>The place in the document with its number sign, or an empty string.</summary>
    public string Hash
    {
        get => string.IsNullOrEmpty(Fragment)
            ? ""
            : $"#{Fragment}";
        set
        {
            if (value is "")
            {
                Fragment = null;
                return;
            }

            Fragment = "";
            var text = value.StartsWith('#')
                ? value[1..]
                : value;
            AddressParser.ChangePart(this, text, AddressParserState.Fragment);
        }
    }

    internal string Scheme { get; set; } = "";

    internal string EncodedUserName { get; set; } = "";

    internal string EncodedPassword { get; set; } = "";

    // Null if the address does not have a place for a host, as in "mailto:".
    internal string? HostText { get; set; }

    // Null for the usual port of the scheme.
    internal int? PortNumber { get; set; }

    // The path of an address that lacks slashes, such as "a@b.example" in "mailto:a@b.example". Null for all others.
    internal string? OpaquePath { get; set; }

    internal List<string> Segments { get; } = [];

    internal string? Query { get; set; }

    internal string? Fragment { get; set; }

    internal bool HasCredentials => EncodedUserName is not "" || EncodedPassword is not "";

    // Whether the scheme is one of those that the web itself uses. Special rules exist for them.
    internal bool IsSpecial => IsSpecialScheme(Scheme);

    private bool CanHavePort => !string.IsNullOrEmpty(HostText) && Scheme is not FileScheme;

    internal WebAddress()
    {
    }

    /// <summary>Reads an address.</summary>
    /// <param name="text">The text. White space around it does not matter.</param>
    /// <param name="baseAddress">What a relative address refers to, or null if only absolute ones are possible.</param>
    /// <param name="queryEncoding">The encoding of the page, which counts for the query. Null means UTF-8.</param>
    /// <returns>The address, or null if the text is not one.</returns>
    public static WebAddress? Parse(string text, WebAddress? baseAddress = null, Encoding? queryEncoding = null)
    {
        return AddressParser.Parse(text, baseAddress, queryEncoding ?? Encoding.UTF8);
    }

    /// <summary>Returns the same text as <see cref="Href" />.</summary>
    /// <returns>The whole address.</returns>
    public override string ToString()
    {
        return Href;
    }

    internal static bool IsSpecialScheme(string scheme)
    {
        return scheme is "http" or "https" or "ws" or "wss" or "ftp" or FileScheme;
    }

    internal static int? GetDefaultPort(string scheme)
    {
        return scheme switch
        {
            "http" or "ws" => 80,
            "https" or "wss" => 443,
            "ftp" => 21,
            _ => null,
        };
    }

    internal static bool IsNormalizedDriveLetter(string segment)
    {
        return segment.Length == 2 && char.IsAsciiLetter(segment[0]) && segment[1] is ':';
    }

    // The drive letter of a file stays.
    internal void ShortenPath()
    {
        if (Segments.Count == 0 || (Scheme is FileScheme && Segments.Count == 1 && IsNormalizedDriveLetter(Segments[0])))
        {
            return;
        }

        Segments.RemoveAt(Segments.Count - 1);
    }

    internal WebAddress Copy()
    {
        var copy = new WebAddress();
        copy.CopyFrom(this);
        return copy;
    }

    internal void CopyFrom(WebAddress other)
    {
        Scheme = other.Scheme;
        EncodedUserName = other.EncodedUserName;
        EncodedPassword = other.EncodedPassword;
        HostText = other.HostText;
        PortNumber = other.PortNumber;
        OpaquePath = other.OpaquePath;
        Segments.Clear();
        Segments.AddRange(other.Segments);
        Query = other.Query;
        Fragment = other.Fragment;
    }
}
