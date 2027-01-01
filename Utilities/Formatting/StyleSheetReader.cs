using System;
using System.Collections.Generic;
using HyperText.Css.Syntax;

namespace HyperText.Utilities.Formatting;

// Divides a style sheet into its parts, with the tokenizer of the CSS parser.
internal sealed class StyleSheetReader
{
    private const string FrameStart = "<![CDATA[";
    private const string FrameEnd = "]]>";

    private readonly string _source;

    // The tokens, and the place where each of them starts. The last place is the end of the style
    // sheet.
    private readonly List<CssTokenKind> _kinds = [];
    private readonly List<int> _starts = [];

    private readonly List<StylePart> _parts = [];

    private StyleSheetReader(string source)
    {
        _source = source;
    }

    // All parts together are the source.
    public static List<StylePart> Read(string source)
    {
        var reader = new StyleSheetReader(source);
        var start = 0;
        var end = source.Length;
        var frameStart = source.IndexOf(FrameStart, StringComparison.Ordinal);
        var frameEnd = source.LastIndexOf(FrameEnd, StringComparison.Ordinal);
        if (frameStart >= 0 && frameStart < frameEnd && string.IsNullOrWhiteSpace(source[..frameStart]))
        {
            start = frameStart + FrameStart.Length;
            end = frameEnd;
            reader.Add(StylePartKind.WhiteSpace, 0, frameStart);
            reader.Add(StylePartKind.Frame, frameStart, start);
        }

        reader.ReadTokens(start, end);
        reader.AddParts();
        reader.Add(StylePartKind.Frame, end, source.Length);
        return reader._parts;
    }

    private void ReadTokens(int start, int end)
    {
        var tokenizer = new CssTokenizer(_source[..end], start);
        while (!tokenizer.IsAtEnd)
        {
            _kinds.Add(tokenizer.ReadTokenOrComment().Kind);
            _starts.Add(tokenizer.TokenStart);
        }

        _starts.Add(end);
    }

    private void AddParts()
    {
        var isStatementStart = true;
        var isDeclaration = false;

        // Whether the colon after the property is still missing.
        var isInProperty = false;
        for (var i = 0; i < _kinds.Count; i++)
        {
            var kind = _kinds[i];
            var isContent = kind is not (CssTokenKind.WhiteSpace or CssTokenKind.Comment or CssTokenKind.CommentOpen or CssTokenKind.CommentClose);
            if (isStatementStart && isContent)
            {
                isStatementStart = false;
                isDeclaration = IsDeclaration(i);
                isInProperty = isDeclaration;
            }

            var partKind = FindKind(kind, isDeclaration, isInProperty);
            Add(partKind, _starts[i], _starts[i + 1]);
            isInProperty &= partKind is not StylePartKind.PropertyEnd;
            isStatementStart |= partKind is StylePartKind.BlockStart or StylePartKind.BlockEnd or StylePartKind.StatementEnd;
        }
    }

    // A rule has a block, while the end of a declaration comes before any block.
    private bool IsDeclaration(int start)
    {
        if (_kinds[start] is CssTokenKind.AtKeyword)
        {
            return false;
        }

        var end = _kinds.FindIndex(start, static kind => kind is CssTokenKind.LeftBrace or CssTokenKind.RightBrace or CssTokenKind.Semicolon);
        return end < 0 || _kinds[end] is not CssTokenKind.LeftBrace;
    }

    private static StylePartKind FindKind(CssTokenKind kind, bool isDeclaration, bool isInProperty)
    {
        switch (kind)
        {
            case CssTokenKind.WhiteSpace:
                return StylePartKind.WhiteSpace;
            case CssTokenKind.Comment:
                return StylePartKind.Comment;
            case CssTokenKind.CommentOpen:
            case CssTokenKind.CommentClose:
                return StylePartKind.Frame;
            case CssTokenKind.AtKeyword:
                return StylePartKind.AtKeyword;
            case CssTokenKind.LeftBrace:
                return StylePartKind.BlockStart;
            case CssTokenKind.RightBrace:
                return StylePartKind.BlockEnd;
            case CssTokenKind.Semicolon:
                return StylePartKind.StatementEnd;
            case CssTokenKind.String:
            case CssTokenKind.BadString:
                return StylePartKind.String;
            case CssTokenKind.Colon when isInProperty:
                return StylePartKind.PropertyEnd;
            default:
                return FindContentKind(kind, isDeclaration, isInProperty);
        }
    }

    // The kind of a word or a sign, which only depends on its place.
    private static StylePartKind FindContentKind(CssTokenKind kind, bool isDeclaration, bool isInProperty)
    {
        if (!isDeclaration)
        {
            return StylePartKind.Selector;
        }

        if (isInProperty)
        {
            return StylePartKind.Property;
        }

        return kind is CssTokenKind.Number or CssTokenKind.Percentage or CssTokenKind.Dimension or CssTokenKind.Hash
            ? StylePartKind.Number
            : StylePartKind.Value;
    }

    private void Add(StylePartKind kind, int start, int end)
    {
        if (start < end)
        {
            _parts.Add(new StylePart(kind, _source[start..end]));
        }
    }
}
