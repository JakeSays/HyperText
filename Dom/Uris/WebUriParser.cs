using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Uris;

// The parser of the URL Standard. It is a state machine over the characters of the text, and the
// text can contain everything that browsers allow, such as backslashes and missing slashes.
internal sealed class WebUriParser
{
    private const int EndOfText = -1;
    private const int MaximumPort = 65535;
    private const string EncodedAt = "%40";

    private readonly List<int> _input = [];
    private readonly WebUri? _base;
    private readonly WebUri _uri;
    private readonly Encoding _queryEncoding;

    // The part that a setter changes. Null for a whole URI.
    private readonly WebUriParserState? _onlyState;

    private readonly StringBuilder _buffer = new();
    private WebUriParserState _state;
    private int _position;
    private bool _isInsideBrackets;
    private bool _hasAt;
    private bool _hasPasswordColon;

    private WebUriParser(string text, WebUri? baseUri, WebUri uri, WebUriParserState? onlyState, Encoding queryEncoding)
    {
        _base = baseUri;
        _uri = uri;
        _onlyState = onlyState;
        _queryEncoding = queryEncoding;
        _state = onlyState ?? WebUriParserState.SchemeStart;
        foreach (var character in text.EnumerateRunes())
        {
            if (character.Value is not ('\t' or '\n' or '\r'))
            {
                _input.Add(character.Value);
            }
        }
    }

    // The result is null if the text is not a URI.
    public static WebUri? Parse(string text, WebUri? baseUri, Encoding queryEncoding)
    {
        var uri = new WebUri();
        var parser = new WebUriParser(TrimControls(text), baseUri, uri, null, queryEncoding);
        return parser.Run()
            ? uri
            : null;
    }

    // Changes one part of a URI. If the text is not valid for it, the URI stays as it is.
    public static void ChangePart(WebUri uri, string text, WebUriParserState state)
    {
        var changed = uri.Copy();
        var parser = new WebUriParser(text, null, changed, state, Encoding.UTF8);
        if (parser.Run())
        {
            uri.CopyFrom(changed);
        }
    }

    private static string TrimControls(string text)
    {
        var start = 0;
        var end = text.Length;
        while (start < end && text[start] <= ' ')
        {
            start++;
        }

        while (end > start && text[end - 1] <= ' ')
        {
            end--;
        }

        return text[start..end];
    }

    private bool Run()
    {
        while (true)
        {
            var character = _position < _input.Count
                ? _input[_position]
                : EndOfText;
            var result = ReadCharacter(character);
            if (result is not StepResult.Continue)
            {
                return result is StepResult.Done;
            }

            if (_position >= _input.Count)
            {
                return true;
            }

            _position++;
        }
    }

    private StepResult ReadCharacter(int character)
    {
        return _state switch
        {
            WebUriParserState.SchemeStart => ReadSchemeStart(character),
            WebUriParserState.Scheme => ReadScheme(character),
            WebUriParserState.NoScheme => ReadNoScheme(character),
            WebUriParserState.SpecialRelativeOrAuthority => ReadSpecialRelativeOrAuthority(character),
            WebUriParserState.PathOrAuthority => ReadPathOrAuthority(character),
            WebUriParserState.Relative => ReadRelative(character),
            WebUriParserState.RelativeSlash => ReadRelativeSlash(character),
            WebUriParserState.SpecialAuthoritySlashes => ReadSpecialAuthoritySlashes(character),
            WebUriParserState.SpecialAuthorityIgnoreSlashes => ReadSpecialAuthorityIgnoreSlashes(character),
            WebUriParserState.Authority => ReadAuthority(character),
            WebUriParserState.Host => ReadHost(character),
            WebUriParserState.HostName => ReadHost(character),
            WebUriParserState.Port => ReadPort(character),
            WebUriParserState.File => ReadFile(character),
            WebUriParserState.FileSlash => ReadFileSlash(character),
            WebUriParserState.FileHost => ReadFileHost(character),
            WebUriParserState.PathStart => ReadPathStart(character),
            WebUriParserState.Path => ReadPath(character),
            WebUriParserState.OpaquePath => ReadOpaquePath(character),
            WebUriParserState.Query => ReadQuery(character),
            WebUriParserState.Fragment => ReadFragment(character),
            _ => throw new InvalidOperationException("The state of the parser is not defined."),
        };
    }

    private StepResult ReadSchemeStart(int character)
    {
        if (IsLetter(character))
        {
            _buffer.Append(char.ToLowerInvariant((char)character));
            _state = WebUriParserState.Scheme;
            return StepResult.Continue;
        }

        return _onlyState is null
            ? ReadAgain(WebUriParserState.NoScheme)
            : StepResult.Failed;
    }

    private StepResult ReadScheme(int character)
    {
        if (IsLetter(character) || IsDigit(character) || character is '+' or '-' or '.')
        {
            _buffer.Append(char.ToLowerInvariant((char)character));
            return StepResult.Continue;
        }

        if (character is not ':')
        {
            if (_onlyState is not null)
            {
                return StepResult.Failed;
            }

            // It was not a scheme, so the text is a relative URI.
            _buffer.Clear();
            _state = WebUriParserState.NoScheme;
            _position = -1;
            return StepResult.Continue;
        }

        var scheme = FlushBuffer();
        if (_onlyState is not null)
        {
            return ChangeScheme(scheme);
        }

        _uri.Scheme = scheme;
        if (scheme is WebUri.FileScheme)
        {
            _state = WebUriParserState.File;
        }
        else if (_uri.IsSpecial)
        {
            _state = _base?.Scheme == scheme
                ? WebUriParserState.SpecialRelativeOrAuthority
                : WebUriParserState.SpecialAuthoritySlashes;
        }
        else if (Peek(1) is '/')
        {
            _state = WebUriParserState.PathOrAuthority;
            _position++;
        }
        else
        {
            _uri.OpaquePath = "";
            _state = WebUriParserState.OpaquePath;
        }

        return StepResult.Continue;
    }

    private StepResult ChangeScheme(string scheme)
    {
        if (WebUri.IsSpecialScheme(scheme) != _uri.IsSpecial
            || (scheme is WebUri.FileScheme && (_uri.HasCredentials || _uri.PortNumber is not null))
            || (_uri.Scheme is WebUri.FileScheme && _uri.HostText is ""))
        {
            return StepResult.Failed;
        }

        _uri.Scheme = scheme;
        if (_uri.PortNumber == WebUri.GetDefaultPort(scheme))
        {
            _uri.PortNumber = null;
        }

        return StepResult.Done;
    }

    private StepResult ReadNoScheme(int character)
    {
        if (_base is null || (_base.OpaquePath is not null && character is not '#'))
        {
            return StepResult.Failed;
        }

        if (_base.OpaquePath is not null)
        {
            _uri.Scheme = _base.Scheme;
            CopyPath();
            _uri.Query = _base.Query;
            _uri.Fragment = "";
            _state = WebUriParserState.Fragment;
            return StepResult.Continue;
        }

        var state = _base.Scheme is WebUri.FileScheme
            ? WebUriParserState.File
            : WebUriParserState.Relative;
        return ReadAgain(state);
    }

    private StepResult ReadSpecialRelativeOrAuthority(int character)
    {
        if (character is not '/' || Peek(1) is not '/')
        {
            return ReadAgain(WebUriParserState.Relative);
        }

        _state = WebUriParserState.SpecialAuthorityIgnoreSlashes;
        _position++;
        return StepResult.Continue;
    }

    private StepResult ReadPathOrAuthority(int character)
    {
        if (character is not '/')
        {
            return ReadAgain(WebUriParserState.Path);
        }

        _state = WebUriParserState.Authority;
        return StepResult.Continue;
    }

    private StepResult ReadRelative(int character)
    {
        _uri.Scheme = _base!.Scheme;
        if (IsSlash(character))
        {
            _state = WebUriParserState.RelativeSlash;
            return StepResult.Continue;
        }

        CopyAuthority();
        CopyPath();
        _uri.Query = _base.Query;
        if (BeginQueryOrFragment(character) || character is EndOfText)
        {
            return StepResult.Continue;
        }

        _uri.Query = null;
        _uri.ShortenPath();
        return ReadAgain(WebUriParserState.Path);
    }

    private StepResult ReadRelativeSlash(int character)
    {
        if (_uri.IsSpecial && character is '/' or '\\')
        {
            _state = WebUriParserState.SpecialAuthorityIgnoreSlashes;
            return StepResult.Continue;
        }

        if (character is '/')
        {
            _state = WebUriParserState.Authority;
            return StepResult.Continue;
        }

        CopyAuthority();
        return ReadAgain(WebUriParserState.Path);
    }

    private StepResult ReadSpecialAuthoritySlashes(int character)
    {
        if (character is not '/' || Peek(1) is not '/')
        {
            return ReadAgain(WebUriParserState.SpecialAuthorityIgnoreSlashes);
        }

        _state = WebUriParserState.SpecialAuthorityIgnoreSlashes;
        _position++;
        return StepResult.Continue;
    }

    private StepResult ReadSpecialAuthorityIgnoreSlashes(int character)
    {
        return character is '/' or '\\'
            ? StepResult.Continue
            : ReadAgain(WebUriParserState.Authority);
    }

    private StepResult ReadAuthority(int character)
    {
        if (character is '@')
        {
            var text = FlushBuffer();
            if (_hasAt)
            {
                text = EncodedAt + text;
            }

            AddCredentials(text);
            _hasAt = true;
            return StepResult.Continue;
        }

        if (!IsEndOfAuthority(character))
        {
            Append(character);
            return StepResult.Continue;
        }

        if (_hasAt && _buffer.Length == 0)
        {
            return StepResult.Failed;
        }

        // If "@" does not occur again, this was the host already.
        _position -= CountCharacters(_buffer.ToString()) + 1;
        _buffer.Clear();
        _state = WebUriParserState.Host;
        return StepResult.Continue;
    }

    private void AddCredentials(string text)
    {
        var userName = new StringBuilder(_uri.EncodedUserName);
        var password = new StringBuilder(_uri.EncodedPassword);
        foreach (var character in text.EnumerateRunes())
        {
            if (character.Value is ':' && !_hasPasswordColon)
            {
                _hasPasswordColon = true;
                continue;
            }

            var output = _hasPasswordColon
                ? password
                : userName;
            PercentEncoder.UserInfo.Append(output, character);
        }

        _uri.EncodedUserName = userName.ToString();
        _uri.EncodedPassword = password.ToString();
    }

    private StepResult ReadHost(int character)
    {
        if (_onlyState is not null && _uri.Scheme is WebUri.FileScheme)
        {
            return ReadAgain(WebUriParserState.FileHost);
        }

        if (character is ':' && !_isInsideBrackets)
        {
            if (_buffer.Length == 0 || _onlyState is WebUriParserState.HostName || !SetHost(FlushBuffer()))
            {
                return StepResult.Failed;
            }

            _state = WebUriParserState.Port;
            return StepResult.Continue;
        }

        if (IsEndOfAuthority(character))
        {
            if (_buffer.Length == 0 && (_uri.IsSpecial || (_onlyState is not null && (_uri.HasCredentials || _uri.PortNumber is not null))))
            {
                return StepResult.Failed;
            }

            if (!SetHost(FlushBuffer()))
            {
                return StepResult.Failed;
            }

            return _onlyState is null
                ? ReadAgain(WebUriParserState.PathStart)
                : StepResult.Done;
        }

        _isInsideBrackets = character switch
        {
            '[' => true,
            ']' => false,
            _ => _isInsideBrackets,
        };
        Append(character);
        return StepResult.Continue;
    }

    private bool SetHost(string text)
    {
        if (!HostParser.Parse(text, _uri.IsSpecial, out var host))
        {
            return false;
        }

        _uri.HostText = host;
        return true;
    }

    private StepResult ReadPort(int character)
    {
        if (IsDigit(character))
        {
            _buffer.Append((char)character);
            return StepResult.Continue;
        }

        if (!IsEndOfAuthority(character) && _onlyState is null)
        {
            return StepResult.Failed;
        }

        if (_buffer.Length > 0)
        {
            var text = FlushBuffer();
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port > MaximumPort)
            {
                // A host in front of the port stays changed.
                return _onlyState is WebUriParserState.Host
                    ? StepResult.Done
                    : StepResult.Failed;
            }

            _uri.PortNumber = port == WebUri.GetDefaultPort(_uri.Scheme)
                ? null
                : port;
            if (_onlyState is not null)
            {
                return StepResult.Done;
            }
        }

        if (_onlyState is WebUriParserState.Host)
        {
            return StepResult.Done;
        }

        return _onlyState is null
            ? ReadAgain(WebUriParserState.PathStart)
            : StepResult.Failed;
    }

    private StepResult ReadFile(int character)
    {
        _uri.Scheme = WebUri.FileScheme;
        _uri.HostText = "";
        if (character is '/' or '\\')
        {
            _state = WebUriParserState.FileSlash;
            return StepResult.Continue;
        }

        if (_base?.Scheme is not WebUri.FileScheme)
        {
            return ReadAgain(WebUriParserState.Path);
        }

        _uri.HostText = _base.HostText;
        CopyPath();
        _uri.Query = _base.Query;
        if (BeginQueryOrFragment(character) || character is EndOfText)
        {
            return StepResult.Continue;
        }

        _uri.Query = null;
        if (StartsWithDriveLetter())
        {
            _uri.Segments.Clear();
        }
        else
        {
            _uri.ShortenPath();
        }

        return ReadAgain(WebUriParserState.Path);
    }

    private StepResult ReadFileSlash(int character)
    {
        if (character is '/' or '\\')
        {
            _state = WebUriParserState.FileHost;
            return StepResult.Continue;
        }

        if (_base?.Scheme is WebUri.FileScheme)
        {
            _uri.HostText = _base.HostText;
            if (!StartsWithDriveLetter() && _base.Segments.Count > 0 && WebUri.IsNormalizedDriveLetter(_base.Segments[0]))
            {
                _uri.Segments.Add(_base.Segments[0]);
            }
        }

        return ReadAgain(WebUriParserState.Path);
    }

    private StepResult ReadFileHost(int character)
    {
        if (character is not (EndOfText or '/' or '\\' or '?' or '#'))
        {
            Append(character);
            return StepResult.Continue;
        }

        var text = _buffer.ToString();
        if (_onlyState is null && IsDriveLetter(text))
        {
            // The buffer already contains the first part of the path.
            return ReadAgain(WebUriParserState.Path);
        }

        _buffer.Clear();
        if (text is "")
        {
            _uri.HostText = "";
        }
        else if (!SetHost(text))
        {
            return StepResult.Failed;
        }
        else if (_uri.HostText is "localhost")
        {
            _uri.HostText = "";
        }

        return _onlyState is null
            ? ReadAgain(WebUriParserState.PathStart)
            : StepResult.Done;
    }

    private StepResult ReadPathStart(int character)
    {
        if (_uri.IsSpecial)
        {
            return IsSlash(character)
                ? Continue(WebUriParserState.Path)
                : ReadAgain(WebUriParserState.Path);
        }

        if (_onlyState is null && BeginQueryOrFragment(character))
        {
            return StepResult.Continue;
        }

        if (character is not EndOfText)
        {
            return character is '/'
                ? Continue(WebUriParserState.Path)
                : ReadAgain(WebUriParserState.Path);
        }

        if (_onlyState is not null && _uri.HostText is null)
        {
            _uri.Segments.Add("");
        }

        return StepResult.Continue;
    }

    private StepResult ReadPath(int character)
    {
        var isSlash = IsSlash(character);
        if (character is not EndOfText && !isSlash && (_onlyState is not null || character is not ('?' or '#')))
        {
            PercentEncoder.Path.Append(_buffer, new Rune(character));
            return StepResult.Continue;
        }

        var segment = FlushBuffer();
        if (IsDoubleDot(segment))
        {
            _uri.ShortenPath();
            if (!isSlash)
            {
                _uri.Segments.Add("");
            }
        }
        else if (IsSingleDot(segment))
        {
            if (!isSlash)
            {
                _uri.Segments.Add("");
            }
        }
        else
        {
            var isDrive = _uri.Scheme is WebUri.FileScheme && _uri.Segments.Count == 0 && IsDriveLetter(segment);
            var addedSegment = isDrive
                ? $"{segment[0]}:"
                : segment;
            _uri.Segments.Add(addedSegment);
        }

        BeginQueryOrFragment(character);
        return StepResult.Continue;
    }

    private StepResult ReadOpaquePath(int character)
    {
        if (character is EndOfText)
        {
            _uri.OpaquePath += FlushBuffer();
            return StepResult.Continue;
        }

        if (character is '?' or '#')
        {
            _uri.OpaquePath += FlushBuffer();
            BeginQueryOrFragment(character);
            return StepResult.Continue;
        }

        // At the end, a space would get lost when the URI is read again.
        if (character is ' ' && Peek(1) is '?' or '#')
        {
            _buffer.Append("%20");
        }
        else if (character is ' ')
        {
            _buffer.Append(' ');
        }
        else
        {
            PercentEncoder.Controls.Append(_buffer, new Rune(character));
        }

        return StepResult.Continue;
    }

    private StepResult ReadQuery(int character)
    {
        var isFragment = character is '#' && _onlyState is null;
        if (!isFragment && character is not EndOfText)
        {
            Append(character);
            return StepResult.Continue;
        }

        var encoder = _uri.IsSpecial
            ? PercentEncoder.SpecialQuery
            : PercentEncoder.Query;
        var encoding = _uri.IsSpecial && _uri.Scheme is not ("ws" or "wss")
            ? _queryEncoding
            : Encoding.UTF8;
        _uri.Query += encoder.Encode(FlushBuffer(), encoding);
        if (isFragment)
        {
            BeginQueryOrFragment(character);
        }

        return StepResult.Continue;
    }

    private StepResult ReadFragment(int character)
    {
        if (character is not EndOfText)
        {
            PercentEncoder.Fragment.Append(_buffer, new Rune(character));
            return StepResult.Continue;
        }

        _uri.Fragment += FlushBuffer();
        return StepResult.Continue;
    }

    private bool BeginQueryOrFragment(int character)
    {
        switch (character)
        {
            case '?':
                _uri.Query = "";
                _state = WebUriParserState.Query;
                return true;
            case '#':
                _uri.Fragment = "";
                _state = WebUriParserState.Fragment;
                return true;
            default:
                return false;
        }
    }

    private StepResult Continue(WebUriParserState state)
    {
        _state = state;
        return StepResult.Continue;
    }

    // The next state gets the current character once more.
    private StepResult ReadAgain(WebUriParserState state)
    {
        _state = state;
        _position--;
        return StepResult.Continue;
    }

    private void CopyAuthority()
    {
        _uri.EncodedUserName = _base!.EncodedUserName;
        _uri.EncodedPassword = _base.EncodedPassword;
        _uri.HostText = _base.HostText;
        _uri.PortNumber = _base.PortNumber;
    }

    private void CopyPath()
    {
        _uri.OpaquePath = _base!.OpaquePath;
        _uri.Segments.Clear();
        _uri.Segments.AddRange(_base.Segments);
    }

    private int Peek(int distance)
    {
        var position = _position + distance;
        return position < _input.Count
            ? _input[position]
            : EndOfText;
    }

    private void Append(int character)
    {
        _buffer.Append(new Rune(character).ToString());
    }

    private string FlushBuffer()
    {
        var text = _buffer.ToString();
        _buffer.Clear();
        return text;
    }

    private bool IsSlash(int character)
    {
        return character is '/' || (character is '\\' && _uri.IsSpecial);
    }

    private bool IsEndOfAuthority(int character)
    {
        return character is EndOfText or '?' or '#' || IsSlash(character);
    }

    private bool StartsWithDriveLetter()
    {
        return IsLetter(Peek(0)) && Peek(1) is ':' or '|' && Peek(2) is EndOfText or '/' or '\\' or '?' or '#';
    }

    private static bool IsDriveLetter(string text)
    {
        return text.Length == 2 && char.IsAsciiLetter(text[0]) && text[1] is ':' or '|';
    }

    private static bool IsSingleDot(string segment)
    {
        return segment is "." || segment.Equals("%2e", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDoubleDot(string segment)
    {
        return segment.Replace("%2e", ".", StringComparison.OrdinalIgnoreCase) is "..";
    }

    private static bool IsLetter(int character)
    {
        return character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');
    }

    private static bool IsDigit(int character)
    {
        return character is >= '0' and <= '9';
    }

    private static int CountCharacters(string text)
    {
        var count = 0;
        foreach (var character in text.EnumerateRunes())
        {
            _ = character;
            count++;
        }

        return count;
    }

    private enum StepResult
    {
        Continue,
        Done,
        Failed,
    }
}
