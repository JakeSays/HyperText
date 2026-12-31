using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Dom;

namespace HyperText.Parsing.Tests;

// Describes tokens as text, one line for each, so that expected and actual tokens can be compared
// and read.
internal sealed class TokenLog
{
    private readonly List<string> _lines = [];
    private readonly StringBuilder _text = new();

    // Reads tokens the way the tree builder would for simple markup, where the start tag alone
    // decides the state.
    public static string Read(string markup)
    {
        var tokenizer = new HtmlTokenizer(markup);
        var log = new TokenLog();
        for (var token = tokenizer.ReadToken(); token.Kind is not HtmlTokenKind.EndOfFile; token = tokenizer.ReadToken())
        {
            log.AddToken(token);
            if (token.Kind is HtmlTokenKind.StartTag && HtmlElementNames.Find(token.Name) is { } name)
            {
                tokenizer.SetStateAfterStartTag(name.Tag, false);
            }
        }

        return log.ToString();
    }

    public static string Read(HtmlTokenizer tokenizer)
    {
        var log = new TokenLog();
        for (var token = tokenizer.ReadToken(); token.Kind is not HtmlTokenKind.EndOfFile; token = tokenizer.ReadToken())
        {
            log.AddToken(token);
        }

        return log.ToString();
    }

    public static string Escape(string text)
    {
        var escaped = new StringBuilder();
        foreach (var character in text)
        {
            if (char.IsAscii(character) && !char.IsControl(character))
            {
                escaped.Append(character);
            }
            else
            {
                escaped.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}");
            }
        }

        return escaped.ToString();
    }

    public void AddToken(HtmlToken token)
    {
        switch (token.Kind)
        {
            case HtmlTokenKind.Doctype:
                var publicIdentifier = token.HasPublicIdentifier
                    ? token.PublicIdentifier.ToString()
                    : null;
                var systemIdentifier = token.HasSystemIdentifier
                    ? token.SystemIdentifier.ToString()
                    : null;
                AddDoctype(token.Name.ToString(), publicIdentifier, systemIdentifier, token.ForcesQuirks);
                break;
            case HtmlTokenKind.StartTag:
                AddStartTag(token.Name.ToString(), GetAttributes(token), token.IsSelfClosing);
                break;
            case HtmlTokenKind.EndTag:
                AddEndTag(token.Name.ToString());
                break;
            case HtmlTokenKind.Comment:
                AddComment(token.Data.ToString());
                break;
            case HtmlTokenKind.Text:
                AddText(token.Data.ToString());
                break;
            case HtmlTokenKind.ProcessingInstruction:
                AddProcessingInstruction(token.Target.ToString(), token.Data.ToString());
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(token), token.Kind, "The tokenizer does not produce this kind here.");
        }
    }

    public void AddDoctype(string name, string? publicIdentifier, string? systemIdentifier, bool forcesQuirks)
    {
        var line = new StringBuilder($"<!DOCTYPE {Escape(name)}");
        if (publicIdentifier is not null)
        {
            line.Append(CultureInfo.InvariantCulture, $" public={Quote(publicIdentifier)}");
        }

        if (systemIdentifier is not null)
        {
            line.Append(CultureInfo.InvariantCulture, $" system={Quote(systemIdentifier)}");
        }

        if (forcesQuirks)
        {
            line.Append(" quirks");
        }

        line.Append('>');
        AddLine(line.ToString());
    }

    // The attributes are sorted, because the html5lib tests do not specify an order.
    public void AddStartTag(string name, SortedDictionary<string, string> attributes, bool isSelfClosing)
    {
        var line = new StringBuilder($"<{Escape(name)}");
        foreach (var (attributeName, value) in attributes)
        {
            line.Append(CultureInfo.InvariantCulture, $" {Escape(attributeName)}={Quote(value)}");
        }

        if (isSelfClosing)
        {
            line.Append(" /");
        }

        line.Append('>');
        AddLine(line.ToString());
    }

    public void AddEndTag(string name)
    {
        AddLine($"</{Escape(name)}>");
    }

    public void AddComment(string data)
    {
        AddLine($"<!--{Escape(data)}-->");
    }

    public void AddProcessingInstruction(string target, string data)
    {
        AddLine($"<?{Escape(target)} {Escape(data)}>");
    }

    // Adjacent text tokens count as one, because the tree builder joins them anyway.
    public void AddText(string text)
    {
        _text.Append(text);
    }

    public override string ToString()
    {
        FlushText();
        return string.Join('\n', _lines);
    }

    // Only the first of several attributes with the same name counts.
    private static SortedDictionary<string, string> GetAttributes(HtmlToken token)
    {
        var attributes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < token.AttributeCount; i++)
        {
            attributes.TryAdd(token.GetAttributeName(i).ToString(), token.GetAttributeValue(i).ToString());
        }

        return attributes;
    }

    private static string Quote(string text)
    {
        return $"\"{Escape(text)}\"";
    }

    private void AddLine(string line)
    {
        FlushText();
        _lines.Add(line);
    }

    private void FlushText()
    {
        if (_text.Length > 0)
        {
            _lines.Add(Quote(_text.ToString()));
            _text.Clear();
        }
    }
}
