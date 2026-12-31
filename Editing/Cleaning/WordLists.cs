using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Cleaning;

// Creates lists from the paragraphs of Word and Outlook. These programs only move such paragraphs
// to the right, put the bullet into the text, and store the list in a property of their own, for
// example "mso-list: l0 level2 lfo1".
internal sealed class WordLists
{
    private const string ListProperty = "mso-list";

    // The open lists, from the outside to the inside
    private readonly List<OpenList> _lists = [];

    public static void Create(DocumentFragment content)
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

        StyleText.Set(paragraph, ListProperty, null);
        StyleText.Set(paragraph, "text-indent", null);
        StyleText.Set(paragraph, "margin-left", null);
        var item = paragraph is HeadingElement
            ? _lists[^1].Element.Document.CreateElement(HtmlTag.Li)
            : BlockEditor.Rename(paragraph, HtmlTag.Li);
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
            if (node is Element element && StyleText.Find(element, ListProperty)?.Equals(MarkerValue, StringComparison.OrdinalIgnoreCase) is true)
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
        foreach (var word in (StyleText.Find(element, ListProperty) ?? "").Split(' '))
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
        return StyleText.Find(element, ListProperty)!.Split(' ')[0];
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
