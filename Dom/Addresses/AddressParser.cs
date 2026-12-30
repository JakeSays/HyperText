using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Addresses;

// The parser of the URL Standard. It is a state machine over the characters of the text, and the text can contain everything
// that browsers allow, such as backslashes and missing slashes.
internal sealed class AddressParser
{
    private const int EndOfText = -1;
    private const int MaximumPort = 65535;
    private const string EncodedAt = "%40";

    private readonly List<int> _input = [];
    private readonly WebAddress? _base;
    private readonly WebAddress _address;
    private readonly Encoding _queryEncoding;

    // The part that a setter changes. Null for a whole address.
    private readonly AddressParserState? _onlyState;

    private readonly StringBuilder _buffer = new();
    private AddressParserState _state;
    private int _position;
    private bool _isInsideBrackets;
    private bool _hasAt;
    private bool _hasPasswordColon;

    private AddressParser(string text, WebAddress? baseAddress, WebAddress address, AddressParserState? onlyState, Encoding queryEncoding)
    {
        _base = baseAddress;
        _address = address;
        _onlyState = onlyState;
        _queryEncoding = queryEncoding;
        _state = onlyState ?? AddressParserState.SchemeStart;
        foreach (var character in text.EnumerateRunes())
        {
            if (character.Value is not ('\t' or '\n' or '\r'))
            {
                _input.Add(character.Value);
            }
        }
    }

    // The result is null if the text is not an address.
    public static WebAddress? Parse(string text, WebAddress? baseAddress, Encoding queryEncoding)
    {
        var address = new WebAddress();
        var parser = new AddressParser(TrimControls(text), baseAddress, address, null, queryEncoding);
        return parser.Run()
            ? address
            : null;
    }

    // Changes one part of an address. If the text is not valid for it, the address stays as it is.
    public static void ChangePart(WebAddress address, string text, AddressParserState state)
    {
        var changed = address.Copy();
        var parser = new AddressParser(text, null, changed, state, Encoding.UTF8);
        if (parser.Run())
        {
            address.CopyFrom(changed);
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
            AddressParserState.SchemeStart => ReadSchemeStart(character),
            AddressParserState.Scheme => ReadScheme(character),
            AddressParserState.NoScheme => ReadNoScheme(character),
            AddressParserState.SpecialRelativeOrAuthority => ReadSpecialRelativeOrAuthority(character),
            AddressParserState.PathOrAuthority => ReadPathOrAuthority(character),
            AddressParserState.Relative => ReadRelative(character),
            AddressParserState.RelativeSlash => ReadRelativeSlash(character),
            AddressParserState.SpecialAuthoritySlashes => ReadSpecialAuthoritySlashes(character),
            AddressParserState.SpecialAuthorityIgnoreSlashes => ReadSpecialAuthorityIgnoreSlashes(character),
            AddressParserState.Authority => ReadAuthority(character),
            AddressParserState.Host => ReadHost(character),
            AddressParserState.HostName => ReadHost(character),
            AddressParserState.Port => ReadPort(character),
            AddressParserState.File => ReadFile(character),
            AddressParserState.FileSlash => ReadFileSlash(character),
            AddressParserState.FileHost => ReadFileHost(character),
            AddressParserState.PathStart => ReadPathStart(character),
            AddressParserState.Path => ReadPath(character),
            AddressParserState.OpaquePath => ReadOpaquePath(character),
            AddressParserState.Query => ReadQuery(character),
            AddressParserState.Fragment => ReadFragment(character),
            _ => throw new InvalidOperationException("The state of the parser is not defined."),
        };
    }

    private StepResult ReadSchemeStart(int character)
    {
        if (IsLetter(character))
        {
            _buffer.Append(char.ToLowerInvariant((char)character));
            _state = AddressParserState.Scheme;
            return StepResult.Continue;
        }

        return _onlyState is null
            ? ReadAgain(AddressParserState.NoScheme)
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

            // It was not a scheme, so the text is a relative address.
            _buffer.Clear();
            _state = AddressParserState.NoScheme;
            _position = -1;
            return StepResult.Continue;
        }

        var scheme = FlushBuffer();
        if (_onlyState is not null)
        {
            return ChangeScheme(scheme);
        }

        _address.Scheme = scheme;
        if (scheme is WebAddress.FileScheme)
        {
            _state = AddressParserState.File;
        }
        else if (_address.IsSpecial)
        {
            _state = _base?.Scheme == scheme
                ? AddressParserState.SpecialRelativeOrAuthority
                : AddressParserState.SpecialAuthoritySlashes;
        }
        else if (Peek(1) is '/')
        {
            _state = AddressParserState.PathOrAuthority;
            _position++;
        }
        else
        {
            _address.OpaquePath = "";
            _state = AddressParserState.OpaquePath;
        }

        return StepResult.Continue;
    }

    private StepResult ChangeScheme(string scheme)
    {
        if (WebAddress.IsSpecialScheme(scheme) != _address.IsSpecial
            || (scheme is WebAddress.FileScheme && (_address.HasCredentials || _address.PortNumber is not null))
            || (_address.Scheme is WebAddress.FileScheme && _address.HostText is ""))
        {
            return StepResult.Failed;
        }

        _address.Scheme = scheme;
        if (_address.PortNumber == WebAddress.GetDefaultPort(scheme))
        {
            _address.PortNumber = null;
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
            _address.Scheme = _base.Scheme;
            CopyPath();
            _address.Query = _base.Query;
            _address.Fragment = "";
            _state = AddressParserState.Fragment;
            return StepResult.Continue;
        }

        var state = _base.Scheme is WebAddress.FileScheme
            ? AddressParserState.File
            : AddressParserState.Relative;
        return ReadAgain(state);
    }

    private StepResult ReadSpecialRelativeOrAuthority(int character)
    {
        if (character is not '/' || Peek(1) is not '/')
        {
            return ReadAgain(AddressParserState.Relative);
        }

        _state = AddressParserState.SpecialAuthorityIgnoreSlashes;
        _position++;
        return StepResult.Continue;
    }

    private StepResult ReadPathOrAuthority(int character)
    {
        if (character is not '/')
        {
            return ReadAgain(AddressParserState.Path);
        }

        _state = AddressParserState.Authority;
        return StepResult.Continue;
    }

    private StepResult ReadRelative(int character)
    {
        _address.Scheme = _base!.Scheme;
        if (IsSlash(character))
        {
            _state = AddressParserState.RelativeSlash;
            return StepResult.Continue;
        }

        CopyAuthority();
        CopyPath();
        _address.Query = _base.Query;
        if (BeginQueryOrFragment(character) || character is EndOfText)
        {
            return StepResult.Continue;
        }

        _address.Query = null;
        _address.ShortenPath();
        return ReadAgain(AddressParserState.Path);
    }

    private StepResult ReadRelativeSlash(int character)
    {
        if (_address.IsSpecial && character is '/' or '\\')
        {
            _state = AddressParserState.SpecialAuthorityIgnoreSlashes;
            return StepResult.Continue;
        }

        if (character is '/')
        {
            _state = AddressParserState.Authority;
            return StepResult.Continue;
        }

        CopyAuthority();
        return ReadAgain(AddressParserState.Path);
    }

    private StepResult ReadSpecialAuthoritySlashes(int character)
    {
        if (character is not '/' || Peek(1) is not '/')
        {
            return ReadAgain(AddressParserState.SpecialAuthorityIgnoreSlashes);
        }

        _state = AddressParserState.SpecialAuthorityIgnoreSlashes;
        _position++;
        return StepResult.Continue;
    }

    private StepResult ReadSpecialAuthorityIgnoreSlashes(int character)
    {
        return character is '/' or '\\'
            ? StepResult.Continue
            : ReadAgain(AddressParserState.Authority);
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
        _state = AddressParserState.Host;
        return StepResult.Continue;
    }

    private void AddCredentials(string text)
    {
        var userName = new StringBuilder(_address.EncodedUserName);
        var password = new StringBuilder(_address.EncodedPassword);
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

        _address.EncodedUserName = userName.ToString();
        _address.EncodedPassword = password.ToString();
    }

    private StepResult ReadHost(int character)
    {
        if (_onlyState is not null && _address.Scheme is WebAddress.FileScheme)
        {
            return ReadAgain(AddressParserState.FileHost);
        }

        if (character is ':' && !_isInsideBrackets)
        {
            if (_buffer.Length == 0 || _onlyState is AddressParserState.HostName || !SetHost(FlushBuffer()))
            {
                return StepResult.Failed;
            }

            _state = AddressParserState.Port;
            return StepResult.Continue;
        }

        if (IsEndOfAuthority(character))
        {
            if (_buffer.Length == 0 && (_address.IsSpecial || (_onlyState is not null && (_address.HasCredentials || _address.PortNumber is not null))))
            {
                return StepResult.Failed;
            }

            if (!SetHost(FlushBuffer()))
            {
                return StepResult.Failed;
            }

            return _onlyState is null
                ? ReadAgain(AddressParserState.PathStart)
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
        if (!HostParser.Parse(text, _address.IsSpecial, out var host))
        {
            return false;
        }

        _address.HostText = host;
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
                return _onlyState is AddressParserState.Host
                    ? StepResult.Done
                    : StepResult.Failed;
            }

            _address.PortNumber = port == WebAddress.GetDefaultPort(_address.Scheme)
                ? null
                : port;
            if (_onlyState is not null)
            {
                return StepResult.Done;
            }
        }

        if (_onlyState is AddressParserState.Host)
        {
            return StepResult.Done;
        }

        return _onlyState is null
            ? ReadAgain(AddressParserState.PathStart)
            : StepResult.Failed;
    }

    private StepResult ReadFile(int character)
    {
        _address.Scheme = WebAddress.FileScheme;
        _address.HostText = "";
        if (character is '/' or '\\')
        {
            _state = AddressParserState.FileSlash;
            return StepResult.Continue;
        }

        if (_base?.Scheme is not WebAddress.FileScheme)
        {
            return ReadAgain(AddressParserState.Path);
        }

        _address.HostText = _base.HostText;
        CopyPath();
        _address.Query = _base.Query;
        if (BeginQueryOrFragment(character) || character is EndOfText)
        {
            return StepResult.Continue;
        }

        _address.Query = null;
        if (StartsWithDriveLetter())
        {
            _address.Segments.Clear();
        }
        else
        {
            _address.ShortenPath();
        }

        return ReadAgain(AddressParserState.Path);
    }

    private StepResult ReadFileSlash(int character)
    {
        if (character is '/' or '\\')
        {
            _state = AddressParserState.FileHost;
            return StepResult.Continue;
        }

        if (_base?.Scheme is WebAddress.FileScheme)
        {
            _address.HostText = _base.HostText;
            if (!StartsWithDriveLetter() && _base.Segments.Count > 0 && WebAddress.IsNormalizedDriveLetter(_base.Segments[0]))
            {
                _address.Segments.Add(_base.Segments[0]);
            }
        }

        return ReadAgain(AddressParserState.Path);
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
            return ReadAgain(AddressParserState.Path);
        }

        _buffer.Clear();
        if (text is "")
        {
            _address.HostText = "";
        }
        else if (!SetHost(text))
        {
            return StepResult.Failed;
        }
        else if (_address.HostText is "localhost")
        {
            _address.HostText = "";
        }

        return _onlyState is null
            ? ReadAgain(AddressParserState.PathStart)
            : StepResult.Done;
    }

    private StepResult ReadPathStart(int character)
    {
        if (_address.IsSpecial)
        {
            return IsSlash(character)
                ? Continue(AddressParserState.Path)
                : ReadAgain(AddressParserState.Path);
        }

        if (_onlyState is null && BeginQueryOrFragment(character))
        {
            return StepResult.Continue;
        }

        if (character is not EndOfText)
        {
            return character is '/'
                ? Continue(AddressParserState.Path)
                : ReadAgain(AddressParserState.Path);
        }

        if (_onlyState is not null && _address.HostText is null)
        {
            _address.Segments.Add("");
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
            _address.ShortenPath();
            if (!isSlash)
            {
                _address.Segments.Add("");
            }
        }
        else if (IsSingleDot(segment))
        {
            if (!isSlash)
            {
                _address.Segments.Add("");
            }
        }
        else
        {
            var isDrive = _address.Scheme is WebAddress.FileScheme && _address.Segments.Count == 0 && IsDriveLetter(segment);
            var addedSegment = isDrive
                ? $"{segment[0]}:"
                : segment;
            _address.Segments.Add(addedSegment);
        }

        BeginQueryOrFragment(character);
        return StepResult.Continue;
    }

    private StepResult ReadOpaquePath(int character)
    {
        if (character is EndOfText)
        {
            _address.OpaquePath += FlushBuffer();
            return StepResult.Continue;
        }

        if (character is '?' or '#')
        {
            _address.OpaquePath += FlushBuffer();
            BeginQueryOrFragment(character);
            return StepResult.Continue;
        }

        // At the end, a space would get lost when the address is read again.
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

        var encoder = _address.IsSpecial
            ? PercentEncoder.SpecialQuery
            : PercentEncoder.Query;
        var encoding = _address.IsSpecial && _address.Scheme is not ("ws" or "wss")
            ? _queryEncoding
            : Encoding.UTF8;
        _address.Query += encoder.Encode(FlushBuffer(), encoding);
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

        _address.Fragment += FlushBuffer();
        return StepResult.Continue;
    }

    private bool BeginQueryOrFragment(int character)
    {
        switch (character)
        {
            case '?':
                _address.Query = "";
                _state = AddressParserState.Query;
                return true;
            case '#':
                _address.Fragment = "";
                _state = AddressParserState.Fragment;
                return true;
            default:
                return false;
        }
    }

    private StepResult Continue(AddressParserState state)
    {
        _state = state;
        return StepResult.Continue;
    }

    // The next state gets the current character once more.
    private StepResult ReadAgain(AddressParserState state)
    {
        _state = state;
        _position--;
        return StepResult.Continue;
    }

    private void CopyAuthority()
    {
        _address.EncodedUserName = _base!.EncodedUserName;
        _address.EncodedPassword = _base.EncodedPassword;
        _address.HostText = _base.HostText;
        _address.PortNumber = _base.PortNumber;
    }

    private void CopyPath()
    {
        _address.OpaquePath = _base!.OpaquePath;
        _address.Segments.Clear();
        _address.Segments.AddRange(_base.Segments);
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
        return character is '/' || (character is '\\' && _address.IsSpecial);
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
