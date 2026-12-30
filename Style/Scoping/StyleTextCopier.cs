using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;

namespace HyperText.Style.Scoping;

// Copies parts of a style sheet as text for another document. Declarations for other programs stay as they are, although the parser does
// not understand them. Comments are left out, addresses become absolute, and every bracket gets its counterpart.
internal sealed class StyleTextCopier
{
    // Stands for a declaration that is not "position: fixed", up to its end
    private const int OtherDeclaration = -1;

    private readonly Document _document;
    private readonly StringBuilder _output;

    // The size of the unit "rem", or null if it is the usual one
    private readonly double? _rootFontSize;

    // The functions and brackets around the current token, with the characters that end them
    private readonly Stack<Bracket> _brackets = [];

    // The parts of "position: fixed" that were read so far
    private int _positionPartCount;

    public StyleTextCopier(Document document, StringBuilder output, double? rootFontSize)
    {
        _document = document;
        _output = output;
        _rootFontSize = rootFontSize;
    }

    // Copies a part of a style sheet. The base address is that of its file. A condition such as "(min-width: 40rem)" does not depend on the
    // font of the document, in contrast to declarations.
    public void Copy(string source, CssSourceRange range, string? baseAddress, bool hasDeclarations)
    {
        _brackets.Clear();
        _positionPartCount = 0;
        var tokenizer = new CssTokenizer(source, range.Start);
        while (true)
        {
            var token = tokenizer.ReadTokenOrComment();
            if (token.Kind is CssTokenKind.EndOfFile || tokenizer.TokenStart >= range.End)
            {
                break;
            }

            var text = source.AsSpan(tokenizer.TokenStart, tokenizer.Position - tokenizer.TokenStart);
            var isLast = tokenizer.Position == source.Length;
            Copy(token, text, isLast, baseAddress, hasDeclarations);
        }

        while (_brackets.TryPop(out var bracket))
        {
            _output.Append(bracket.End);
        }
    }

    private void Copy(CssToken token, ReadOnlySpan<char> text, bool isLast, string? baseAddress, bool hasDeclarations)
    {
        var isFixed = hasDeclarations && IsFixedPosition(token);
        switch (token.Kind)
        {
            case CssTokenKind.Comment:
                // The words beside it must not become a single one.
                _output.Append(' ');
                break;
            case CssTokenKind.Url:
                _output.Append("url(");
                CssTextFormat.AppendString(_output, CompleteAddress(token.Text.ToString(), baseAddress));
                _output.Append(')');
                break;
            case CssTokenKind.String when IsInAddress():
                CssTextFormat.AppendString(_output, CompleteAddress(token.Text.ToString(), baseAddress));
                break;
            case CssTokenKind.String when isLast:
                // The end can be missing.
                CssTextFormat.AppendString(_output, token.Text.Span);
                break;
            case CssTokenKind.BadUrl:
                _output.Append(text);
                if (isLast && !text.EndsWith(')'))
                {
                    _output.Append(')');
                }

                break;
            case CssTokenKind.Dimension when hasDeclarations && token.Unit is CssUnit.Rem && _rootFontSize is { } size:
                _output.Append(CultureInfo.InvariantCulture, $"{token.Number * size:0.####}px");
                break;
            case CssTokenKind.Identifier when isFixed:
                // The place would not depend on the original anymore, but on the window with the other document.
                _output.Append("absolute");
                break;
            case CssTokenKind.Function:
                _output.Append(text);
                _brackets.Push(new Bracket(')', token.Text.ToString()));
                break;
            case CssTokenKind.LeftParenthesis:
                _output.Append(text);
                _brackets.Push(new Bracket(')', ""));
                break;
            case CssTokenKind.LeftBracket:
                _output.Append(text);
                _brackets.Push(new Bracket(']', ""));
                break;
            case CssTokenKind.LeftBrace:
                _output.Append(text);
                _brackets.Push(new Bracket('}', ""));
                break;
            case CssTokenKind.RightParenthesis:
            case CssTokenKind.RightBracket:
            case CssTokenKind.RightBrace:
                _output.Append(text);
                if (_brackets.TryPeek(out var bracket) && text[0] == bracket.End)
                {
                    _brackets.Pop();
                }

                break;
            case CssTokenKind.Identifier:
            case CssTokenKind.AtKeyword:
            case CssTokenKind.Hash:
            case CssTokenKind.Delimiter:
            case CssTokenKind.Number:
            case CssTokenKind.Percentage:
            case CssTokenKind.Dimension:
            case CssTokenKind.IncludeMatch:
            case CssTokenKind.DashMatch:
            case CssTokenKind.PrefixMatch:
            case CssTokenKind.SuffixMatch:
            case CssTokenKind.SubstringMatch:
            case CssTokenKind.Column:
            case CssTokenKind.UnicodeRange:
            case CssTokenKind.WhiteSpace:
            case CssTokenKind.CommentOpen:
            case CssTokenKind.CommentClose:
            case CssTokenKind.Colon:
            case CssTokenKind.Semicolon:
            case CssTokenKind.Comma:
            case CssTokenKind.String:
            case CssTokenKind.BadString:
            case CssTokenKind.EndOfFile:
                _output.Append(text);
                break;
            default:
                throw new InvalidOperationException("The kind of the token is not defined.");
        }
    }

    // Whether the token completes "position: fixed".
    private bool IsFixedPosition(CssToken token)
    {
        const string Property = "position";
        const string Value = "fixed";
        switch (token.Kind)
        {
            case CssTokenKind.WhiteSpace:
            case CssTokenKind.Comment:
                return false;
            case CssTokenKind.Identifier when _positionPartCount == 0 && HasText(token, Property):
            case CssTokenKind.Colon when _positionPartCount == 1:
                _positionPartCount++;
                return false;
            case CssTokenKind.Identifier when _positionPartCount == 2 && HasText(token, Value):
                _positionPartCount = 0;
                return true;
            case CssTokenKind.Semicolon:
            case CssTokenKind.LeftBrace:
            case CssTokenKind.RightBrace:
                _positionPartCount = 0;
                return false;
            default:
                _positionPartCount = OtherDeclaration;
                return false;
        }
    }

    private static bool HasText(CssToken token, string text)
    {
        return Ascii.EqualsIgnoreCase(token.Text.Span, text);
    }

    // Whether a string at this place is an address.
    private bool IsInAddress()
    {
        if (!_brackets.TryPeek(out var bracket))
        {
            return false;
        }

        foreach (var function in (ReadOnlySpan<string>)["url", "src", "image-set", "-webkit-image-set"])
        {
            if (AsciiLetters.AreEqualIgnoringCase(bracket.Function, function))
            {
                return true;
            }
        }

        return false;
    }

    // An address that does not need the original, or an empty one if it is a script
    private string CompleteAddress(string address, string? baseAddress)
    {
        const string ScriptProtocol = "javascript:";
        var url = new CssUrlValue(address, baseAddress);
        if (address.Length == 0 || url.IsLocal || StyleAddresses.Resolve(_document, url) is not { } absoluteAddress)
        {
            return address;
        }

        return absoluteAddress.StartsWith(ScriptProtocol, StringComparison.Ordinal)
            ? ""
            : absoluteAddress;
    }

    private readonly struct Bracket
    {
        public char End { get; }

        // The name of the function that the bracket belongs to, or an empty text
        public string Function { get; }

        public Bracket(char end, string function)
        {
            End = end;
            Function = function;
        }
    }
}
