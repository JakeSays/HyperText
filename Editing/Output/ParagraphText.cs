using System;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Editing.Content;
using HyperText.Layout.Formulas;
using Text = HyperText.Dom.Text;

namespace HyperText.Editing.Output;

// The characters of a paragraph for a plain text. Each link has its address behind it, each picture is represented by its
// description, and each formula is in one line.
internal sealed class ParagraphText
{
    private const string SafeProtocol = "https://";
    private const string Protocol = "http://";
    private const string MailProtocol = "mailto:";

    private readonly StringBuilder _output = new();

    // The link that the last character belongs to, and the place of its first character in the output
    private AnchorElement? _link;
    private int _linkStart;

    private ParagraphText()
    {
    }

    public static string Create(ContentTree tree, Paragraph paragraph)
    {
        return new ParagraphText().Read(tree, paragraph);
    }

    private string Read(ContentTree tree, Paragraph paragraph)
    {
        var text = new VisibleText(tree, paragraph);
        for (var i = 0; i < text.Characters.Length; i++)
        {
            var node = text.GetNode(i);
            var link = FindLink(tree, node);
            if (link != _link)
            {
                CompleteLink();
                _link = link;
                _linkStart = _output.Length;
            }

            if (node is Text)
            {
                _output.Append(text.Characters[i]);
            }
            else
            {
                AddSymbol(node);
            }
        }

        CompleteLink();
        return _output.ToString();
    }

    private static AnchorElement? FindLink(ContentTree tree, Node node)
    {
        for (var current = node; current is not null && current != tree.Root; current = current.Parent)
        {
            if (current is AnchorElement link)
            {
                return link;
            }
        }

        return null;
    }

    private void AddSymbol(Node symbol)
    {
        const string Line = "----------------------------------------";
        switch (symbol)
        {
            case HorizontalRuleElement:
                _output.Append(Line);
                break;
            case ImageElement image when image.GetAttribute(HtmlAttribute.Alt) is { } description && !string.IsNullOrWhiteSpace(description):
                _output.Append('[').Append(description.Trim()).Append(']');
                break;
            case MathMlElement formula:
                _output.Append(FormulaText.Create(formula));
                break;
            default:
                break;
        }
    }

    private void CompleteLink()
    {
        if (_link?.GetAttribute(HtmlAttribute.Href)?.Trim() is not { } address || !IsUseful(address))
        {
            return;
        }

        var text = _output.ToString(_linkStart, _output.Length - _linkStart).Trim();
        if (Simplify(text).Equals(Simplify(address), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (text.Length > 0)
        {
            _output.Append(' ');
        }

        _output.Append('<').Append(address).Append('>');
    }

    // A link to a place in the message does not lead anywhere in a plain text.
    private static bool IsUseful(string address)
    {
        const string PhoneProtocol = "tel:";
        foreach (var protocol in (ReadOnlySpan<string>)[SafeProtocol, Protocol, MailProtocol, PhoneProtocol])
        {
            if (address.StartsWith(protocol, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    // Many texts of links are their own address in a shorter form.
    private static string Simplify(string address)
    {
        foreach (var protocol in (ReadOnlySpan<string>)[SafeProtocol, Protocol, MailProtocol])
        {
            if (address.StartsWith(protocol, StringComparison.OrdinalIgnoreCase))
            {
                return address[protocol.Length..].TrimEnd('/');
            }
        }

        return address.TrimEnd('/');
    }
}
