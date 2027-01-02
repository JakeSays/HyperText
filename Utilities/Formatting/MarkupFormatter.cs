using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using HyperText.Parsing;

namespace HyperText.Utilities.Formatting;

// Formats HTML and XML. Only white space changes, so mistakes in the markup stay visible.
internal sealed class MarkupFormatter
{
    private const string LineBreakName = "br";
    private const string StyleName = "style";
    private const string ScriptName = "script";

    // These elements are a part of the text around them. All others start on a new line.
    private static readonly FrozenSet<string> InlineNames = FrozenSet.Create(
        [
            "a", "abbr", "acronym", "b", "bdi", "bdo", "big", LineBreakName, "button", "cite", "code", "data", "del", "dfn", "em", "font", "i", "img", "input",
            "ins", "kbd", "label", "mark", "meter", "nobr", "o:p", "output", "progress", "q", "rp", "rt", "ruby", "s", "samp", "select", "small", "span", "strike",
            "strong", "sub", "sup", "textpath", "time", "tspan", "tt", "u", "var", "wbr",
        ]);

    // These elements do not have an end tag in HTML.
    private static readonly FrozenSet<string> VoidNames = FrozenSet.Create(
        [
            "area", "base", "basefont", "bgsound", LineBreakName, "col", "embed", "frame", "hr", "img", "input", "keygen", "link", "meta", "param", "source", "track",
            "wbr",
        ]);

    // White space is visible in these elements.
    private static readonly FrozenSet<string> UnchangedNames = FrozenSet.Create(["listing", "plaintext", "pre", "textarea", "xmp"]);

    private readonly List<SourceToken> _tokens;
    private readonly bool _isXml;
    private readonly bool _keepsAttributeValues;
    private readonly IndentedText _text;

    // The end tag that belongs to a start tag, and the other way around, or a negative number
    private readonly int[] _partners;

    // The number of tokens before each one that are tags of blocks, and of those that lead to a new
    // line
    private readonly int[] _blockCounts;
    private readonly int[] _lineCounts;

    // The next token after the content of the current element with a style sheet, a script or
    // preformatted text
    private int _styleEnd;
    private int _scriptEnd;
    private int _unchangedEnd;

    private MarkupFormatter(List<SourceToken> tokens, bool isXml, SourceFormatOptions options)
    {
        _tokens = tokens;
        _isXml = isXml;
        _keepsAttributeValues = options.KeepAttributeValues;
        _text = new IndentedText(options);
        _partners = new int[tokens.Count];
        _blockCounts = new int[tokens.Count + 1];
        _lineCounts = new int[tokens.Count + 1];
        FindPartners();
        CountLines();
    }

    public static string Format(string source, bool isXml, SourceFormatOptions options)
    {
        var formatter = new MarkupFormatter(ReadTokens(source, isXml), isXml, options);
        for (var i = 0; i < formatter._tokens.Count; i++)
        {
            formatter.AddToken(i);
        }

        return formatter._text.ToString();
    }

    private static List<SourceToken> ReadTokens(string source, bool isXml)
    {
        var tokenizer = new HtmlTokenizer(source) { AllowCData = isXml };
        var tokens = new List<SourceToken>();
        while (true)
        {
            var token = tokenizer.ReadToken();
            var text = source[tokenizer.TokenStart..tokenizer.TokenEnd];
            if (token.Kind is HtmlTokenKind.EndOfFile)
            {
                // The tokenizer drops an unfinished tag at the end.
                tokens.Add(new SourceToken(HtmlTokenKind.Text, "", text, false));
                return tokens;
            }

            var isTag = token.Kind is HtmlTokenKind.StartTag or HtmlTokenKind.EndTag;
            var name = isTag
                ? token.Name.ToString()
                : "";
            tokens.Add(new SourceToken(token.Kind, name, text, token.IsSelfClosing));

            // In XML, an element such as <title/> is complete already.
            if (isXml && token is { Kind: HtmlTokenKind.StartTag, IsSelfClosing: true })
            {
                tokenizer.SetTextMode(HtmlTextMode.Markup);
            }
        }
    }

    // Many end tags are missing in HTML, so a start tag only gets a partner if its end tag really
    // follows.
    private void FindPartners()
    {
        var openTags = new Stack<int>();
        var openNames = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < _tokens.Count; i++)
        {
            _partners[i] = -1;
            var token = _tokens[i];
            var count = openNames.GetValueOrDefault(token.Name);
            if (token.Kind is HtmlTokenKind.StartTag && HasContent(token))
            {
                openTags.Push(i);
                openNames[token.Name] = count + 1;
            }
            else if (token.Kind is HtmlTokenKind.EndTag && count > 0)
            {
                var start = openTags.Pop();
                while (_tokens[start].Name != token.Name)
                {
                    openNames[_tokens[start].Name]--;
                    start = openTags.Pop();
                }

                openNames[token.Name]--;
                _partners[start] = i;
                _partners[i] = start;
            }
        }
    }

    private bool HasContent(SourceToken token)
    {
        return !token.IsSelfClosing && (_isXml || !VoidNames.Contains(token.Name));
    }

    private void CountLines()
    {
        for (var i = 0; i < _tokens.Count; i++)
        {
            var token = _tokens[i];
            var isTag = token.Kind is HtmlTokenKind.StartTag or HtmlTokenKind.EndTag;
            var isBlock = isTag && !IsInline(token);
            var hasLine = isBlock || token.Name == LineBreakName || (!isTag && token.Kind is not HtmlTokenKind.Text);
            var blockCount = isBlock
                ? 1
                : 0;
            var lineCount = hasLine
                ? 1
                : 0;
            _blockCounts[i + 1] = _blockCounts[i] + blockCount;
            _lineCounts[i + 1] = _lineCounts[i] + lineCount;
        }
    }

    private bool IsInline(SourceToken token)
    {
        return InlineNames.Contains(FindLocalName(token));
    }

    // In XML, a name can have a prefix.
    private string FindLocalName(SourceToken token)
    {
        return _isXml
            ? token.Name[(token.Name.LastIndexOf(':') + 1)..]
            : token.Name;
    }

    // Whether the element of a start tag starts on a new line. A link around a table is a block,
    // too.
    private bool IsBlock(int start)
    {
        var end = _partners[start];
        return !IsInline(_tokens[start]) || (end >= 0 && _blockCounts[end] > _blockCounts[start + 1]);
    }

    // Whether the content of an element has lines of its own.
    private bool HasLines(int start)
    {
        var end = _partners[start];
        if (end < 0 || !IsBlock(start) || UnchangedNames.Contains(_tokens[start].Name))
        {
            return false;
        }

        var isCode = FindLocalName(_tokens[start]) is StyleName or ScriptName;
        return _lineCounts[end] > _lineCounts[start + 1] || (isCode && end > start + 1);
    }

    private void AddToken(int index)
    {
        var token = _tokens[index];
        if (index < _unchangedEnd)
        {
            _text.AddUnchanged(token.Text);
            return;
        }

        switch (token.Kind)
        {
            case HtmlTokenKind.Text when index < _styleEnd:
                StyleSheetFormatter.Add(token.Text, _text);
                break;
            case HtmlTokenKind.Text when index < _scriptEnd:
                _text.AddLines(token.Text);
                break;
            case HtmlTokenKind.Text:
                _text.AddWords(token.Text);
                break;
            case HtmlTokenKind.StartTag:
                AddStartTag(index);
                break;
            case HtmlTokenKind.EndTag:
                AddEndTag(index);
                break;
            case HtmlTokenKind.Doctype:
            case HtmlTokenKind.Comment:
            case HtmlTokenKind.ProcessingInstruction:
                _text.AddLines(token.Text);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(index), token.Kind, "The kind is not possible here.");
        }
    }

    private void AddStartTag(int index)
    {
        var token = _tokens[index];
        var isBlock = IsBlock(index);
        if (isBlock)
        {
            _text.StartLine();
        }

        AddTag(token);
        RememberContent(index);
        if (HasLines(index))
        {
            _text.Depth++;
            _text.StartLine();
        }
        else if (token.Name == LineBreakName || (isBlock && !HasContent(token)))
        {
            _text.StartLine();
        }
    }

    private void AddEndTag(int index)
    {
        var token = _tokens[index];
        var start = _partners[index];
        var isBlock = start < 0
            ? !IsInline(token)
            : IsBlock(start);
        if (start < 0 && isBlock)
        {
            _text.StartLine();
        }
        else if (start >= 0 && HasLines(start))
        {
            _text.Depth--;
            _text.StartLine();
        }

        AddTag(token);
        if (isBlock)
        {
            _text.StartLine();
        }
    }

    // A tag with several lines becomes a single one, apart from the values that stay as they are.
    private void AddTag(SourceToken token)
    {
        if (!token.Text.AsSpan().ContainsAny('\r', '\n'))
        {
            _text.Add(token.Text);
        }
        else if (_keepsAttributeValues)
        {
            AddTagWithValues(token.Text);
        }
        else
        {
            _text.AddWords(token.Text);
        }
    }

    private void AddTagWithValues(ReadOnlySpan<char> tag)
    {
        var scanner = new TagSourceScanner(tag);
        var position = 0;
        while (scanner.MoveNext())
        {
            _text.AddWords(tag[position..scanner.Value.Start.Value]);
            _text.AddUnchanged(tag[scanner.Value]);
            position = scanner.Value.End.Value;
        }

        _text.AddWords(tag[position..]);
    }

    private void RememberContent(int start)
    {
        // If the end tag is missing, the rest of the source is the content.
        var end = _partners[start] < 0
            ? _tokens.Count
            : _partners[start];
        var token = _tokens[start];
        if (!HasContent(token))
        {
            return;
        }

        if (UnchangedNames.Contains(token.Name))
        {
            _unchangedEnd = end;
        }
        else if (FindLocalName(token) is StyleName)
        {
            _styleEnd = end;
        }
        else if (FindLocalName(token) is ScriptName)
        {
            _scriptEnd = end;
        }
    }
}
