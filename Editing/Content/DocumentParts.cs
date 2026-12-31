using System;
using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Editing.Content;

// Recognizes the parts of a message, which commands never split by accident.
internal static class DocumentParts
{
    public const string SignatureClass = "htmlcontrol-signature";
    public const string QuoteClass = "htmlcontrol-quote";

    // The style sheets of a quote that keeps its original CSS are in the head of the message. Their
    // rules apply inside of an element with a class that starts like this, and ends with a number.
    public const string SheetClass = "htmlcontrol-sheet";
    public const string ScopeClassPrefix = "htmlcontrol-original-";

    public static bool IsPart(Element element)
    {
        return element.ClassList.Contains(SignatureClass) || element.ClassList.Contains(QuoteClass);
    }

    // Whether the element is a style sheet for a quote.
    public static bool IsSheet(Element element)
    {
        return element.Tag is HtmlTag.Style && element.ClassList.Contains(SheetClass);
    }

    // The style sheets for quotes in the head of a message
    public static List<Element> FindSheets(Document document)
    {
        var sheets = new List<Element>();
        for (var node = document.Head?.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is Element element && IsSheet(element))
            {
                sheets.Add(element);
            }
        }

        return sheets;
    }

    // The classes of quotes that the rules in style sheets need
    public static HashSet<string> FindScopeClasses(Element root)
    {
        var classes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in root.Descendants)
        {
            if (node is not Element element || !element.ClassName.Contains(ScopeClassPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var name in element.ClassList)
            {
                if (name.StartsWith(ScopeClassPrefix, StringComparison.Ordinal))
                {
                    classes.Add(name);
                }
            }
        }

        return classes;
    }

    // Whether a style sheet contains a class of a quote. Its number must not be only the start of
    // another one.
    public static bool HasScopeClass(string text, string name)
    {
        for (var i = text.IndexOf(name, StringComparison.Ordinal); i >= 0; i = text.IndexOf(name, i + 1, StringComparison.Ordinal))
        {
            var end = i + name.Length;
            if (end == text.Length || !char.IsAsciiDigit(text[end]))
            {
                return true;
            }
        }

        return false;
    }

    // The first part of a kind in a message, or null
    public static Element? Find(Element root, string partClass)
    {
        foreach (var node in root.Descendants)
        {
            if (node is Element element && element.ClassList.Contains(partClass))
            {
                return element;
            }
        }

        return null;
    }

    // The outermost part around a node, or null for the text of the message
    public static Element? FindPart(Node node, Element root)
    {
        Element? result = null;
        for (var current = node; current is not null && current != root; current = current.Parent)
        {
            if (current is Element element && IsPart(element))
            {
                result = element;
            }
        }

        return result;
    }

    // Whether the element contains the original of a reply. Other applications also use
    // "blockquote" to move text to the right, and then remove its border.
    public static bool IsQuote(Element element)
    {
        const string Citation = "cite";
        if (element.Tag is not HtmlTag.Blockquote)
        {
            return false;
        }

        return string.Equals(element.GetAttribute(HtmlAttribute.Type), Citation, StringComparison.OrdinalIgnoreCase)
            || element.ClassName.Contains("quote", StringComparison.OrdinalIgnoreCase)
            || element.GetAttribute(HtmlAttribute.Style)?.Contains("border: none", StringComparison.OrdinalIgnoreCase) is not true;
    }

    // Whether a node belongs to an original. The lines with its sender and date count as well.
    public static bool IsInQuote(Node node, Element root)
    {
        for (var current = node; current is not null && current != root; current = current.Parent)
        {
            if (current is Element element && (IsQuote(element) || element.ClassList.Contains(QuoteClass)))
            {
                return true;
            }
        }

        return false;
    }

    // The outermost quote around a node, or null
    public static Element? FindOuterQuote(Node node, Element root)
    {
        Element? result = null;
        for (var current = node; current is not null && current != root; current = current.Parent)
        {
            if (current is Element element && IsQuote(element))
            {
                result = element;
            }
        }

        return result;
    }
}
