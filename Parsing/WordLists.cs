using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

/// <summary>
/// Creates lists from the paragraphs of Word and Outlook. In their HTML, a list consists of
/// paragraphs that are moved to the right and contain the bullet as text. The list itself is in a
/// property that only these programs support, for example <c>mso-list: l0 level2 lfo1</c>.
/// </summary>
public sealed class WordLists
{
    private const string ListProperty = "mso-list";

    // The open lists, from the outside to the inside
    private readonly List<OpenList> _lists = [];

    private WordLists()
    {
    }

    /// <summary>
    /// Replaces all such paragraphs by <c>ul</c> and <c>ol</c> elements. Other content stays as it
    /// is.
    /// </summary>
    /// <param name="content">A document, or the content of the clipboard.</param>
    public static void Create(ContainerNode content)
    {
        var paragraphs = new List<Element>();
        foreach (var node in content.Descendants)
        {
            if (node is ParagraphElement or DivElement or HeadingElement && FindLevel((Element)node) is not null)
            {
                paragraphs.Add((Element)node);
            }
        }

        var converter = new WordLists();
        foreach (var paragraph in paragraphs)
        {
            converter.Convert(paragraph);
        }
    }

    private void Convert(Element paragraph)
    {
        var level = FindLevel(paragraph)!.Value;
        var name = FindListName(paragraph);
        var marker = RemoveMarker(paragraph);
        if (_lists.Count > 0 && FindPreviousElement(paragraph) != _lists[0].Element)
        {
            // Other content is between.
            _lists.Clear();
        }

        while (_lists.Count > 0 && (_lists[^1].Level > level || (_lists[^1].Level == level && _lists[^1].Name != name)))
        {
            _lists.RemoveAt(_lists.Count - 1);
        }

        if (_lists.Count == 0 || _lists[^1].Level < level)
        {
            AddList(paragraph, level, name, marker);
        }

        RemoveListStyle(paragraph);
        var item = paragraph is HeadingElement
            ? _lists[^1].Element.Document.CreateElement(HtmlTag.Li)
            : CreateItem(paragraph);
        _lists[^1].Element.AppendChild(item);
        if (paragraph is HeadingElement)
        {
            item.AppendChild(paragraph);
        }
    }

    private void AddList(Element paragraph, int level, string name, string marker)
    {
        var list = CreateList(paragraph.Document, marker);
        if (_lists.Count > 0 && _lists[^1].Element.LastElementChild is { } outerItem)
        {
            outerItem.AppendChild(list);
        }
        else
        {
            paragraph.Parent!.InsertBefore(list, paragraph);
        }

        _lists.Add(new OpenList(list, level, name));
    }

    // The bullet or number of the first item decides about the kind of the list.
    private static Element CreateList(Document document, string marker)
    {
        var text = marker.Trim('(', ')', '.');
        var isNumber = text.Length > 0 && text.Length < marker.Length && IsNumber(text);
        var tag = isNumber
            ? HtmlTag.Ol
            : HtmlTag.Ul;
        var list = document.CreateElement(tag);
        if (!isNumber)
        {
            return list;
        }

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            if (number != 1)
            {
                list.SetAttribute(HtmlAttribute.Start, number.ToString(CultureInfo.InvariantCulture));
            }

            return list;
        }

        // The first item has one of these: "a", "A", "i" or "I".
        list.SetAttribute(HtmlAttribute.Type, text[..1]);
        return list;
    }

    private static bool IsNumber(string text)
    {
        foreach (var character in text)
        {
            if (!char.IsAsciiLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    // Removes the bullet or number from the text of a paragraph. The result is this text.
    private static string RemoveMarker(Element paragraph)
    {
        const string MarkerValue = "Ignore";
        foreach (var node in paragraph.Descendants)
        {
            if (node is Element element && FindListProperty(element)?.Equals(MarkerValue, StringComparison.OrdinalIgnoreCase) is true)
            {
                var text = element.TextContent ?? "";
                element.Remove();
                return text.Trim();
            }
        }

        return "";
    }

    // The level of a paragraph in a list, or null if it is a normal one
    private static int? FindLevel(Element element)
    {
        const string LevelPrefix = "level";
        foreach (var word in (FindListProperty(element) ?? "").Split(' '))
        {
            if (word.StartsWith(LevelPrefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(word.AsSpan(LevelPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var level))
            {
                return level;
            }
        }

        return null;
    }

    private static string FindListName(Element element)
    {
        return FindListProperty(element)!.Split(' ')[0];
    }

    // The value of the property in the "style" attribute, or null
    private static string? FindListProperty(Element element)
    {
        foreach (var declaration in (element.GetAttribute(HtmlAttribute.Style) ?? "").Split(';'))
        {
            var separator = declaration.IndexOf(':');
            if (separator > 0 && declaration.AsSpan(0, separator).Trim().Equals(ListProperty, StringComparison.OrdinalIgnoreCase))
            {
                return declaration[(separator + 1)..].Trim();
            }
        }

        return null;
    }

    // Removes the list and the distances that replace it, because a list has its own.
    private static void RemoveListStyle(Element element)
    {
        var style = new StringBuilder();
        foreach (var declaration in element.GetAttribute(HtmlAttribute.Style)!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var name = declaration.Split(':')[0].TrimEnd().ToLowerInvariant();
            if (name is not (ListProperty or "text-indent" or "margin-left"))
            {
                style.Append(declaration).Append("; ");
            }
        }

        if (style.Length == 0)
        {
            element.RemoveAttribute(HtmlAttribute.Style);
        }
        else
        {
            element.SetAttribute(HtmlAttribute.Style, style.ToString().TrimEnd());
        }
    }

    // A list item with the attributes and the content of a paragraph, in its place
    private static Element CreateItem(Element paragraph)
    {
        var item = paragraph.Document.CreateElement(HtmlTag.Li);
        foreach (var attribute in paragraph.Attributes.Entries)
        {
            item.SetAttribute(attribute.Name, attribute.Value);
        }

        while (paragraph.FirstChild is { } child)
        {
            item.AppendChild(child);
        }

        paragraph.Remove();
        return item;
    }

    private static Element? FindPreviousElement(Element element)
    {
        for (var node = element.PreviousSibling; node is not null; node = node.PreviousSibling)
        {
            if (node is Element previous)
            {
                return previous;
            }

            if (node is Text text && !string.IsNullOrWhiteSpace(text.Data))
            {
                return null;
            }
        }

        return null;
    }

    private readonly struct OpenList
    {
        public Element Element { get; }

        public int Level { get; }

        public string Name { get; }

        public OpenList(Element element, int level, string name)
        {
            Element = element;
            Level = level;
            Name = name;
        }
    }
}
