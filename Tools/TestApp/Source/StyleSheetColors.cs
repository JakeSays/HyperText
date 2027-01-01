using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Utilities.Formatting;

namespace HyperText.TestApp.Source;

// Colors the style sheets in the view of a source, because the parser only marks the kinds of HTML
// there.
internal static class StyleSheetColors
{
    private const char LineBreak = '\n';
    private const string TagClass = "html-tag";

    // Each line of the source is a cell of a table.
    public static void Apply(ImmutableArray<Element> lines)
    {
        // The lines of the current style sheet, in which an empty line is null. The list is null
        // outside a style sheet.
        List<Text?>? texts = null;
        foreach (var line in lines)
        {
            var hasText = false;
            for (var node = line.FirstChild; node is not null; node = node.NextSibling)
            {
                if (node is Text text && texts is not null)
                {
                    texts.Add(text);
                    hasText = true;
                }
                else if (IsStart(node))
                {
                    texts = [];
                }
                else if (IsEnd(node) && texts is not null)
                {
                    Color(texts);
                    texts = null;
                }
            }

            if (!hasText)
            {
                texts?.Add(null);
            }
        }
    }

    private static bool IsStart(Node node)
    {
        return node is Element { ClassName: TagClass, TextContent: { } text } && text.StartsWith("<style", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsEnd(Node node)
    {
        return node is Element { ClassName: TagClass, TextContent: ['<', '/', ..] };
    }

    private static void Color(List<Text?> texts)
    {
        var styleSheet = string.Join(LineBreak, texts.ConvertAll(static text => text?.Data));
        var index = 0;
        foreach (var part in StyleSheetReader.Read(styleSheet))
        {
            var lines = part.Text.Split(LineBreak);
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    index++;
                }

                if (lines[i].Length > 0 && texts[index] is { Parent: { } line } text)
                {
                    line.InsertBefore(CreateContent(text.Document, part.Kind, lines[i]), text);
                }
            }
        }

        foreach (var text in texts)
        {
            text?.Remove();
        }
    }

    private static Node CreateContent(Document document, StylePartKind kind, string text)
    {
        var content = document.CreateText(text);
        if (FindClass(kind) is not { } className)
        {
            return content;
        }

        var span = document.CreateElement(HtmlTag.Span);
        span.SetAttribute(HtmlAttribute.Class, className);
        span.AppendChild(content);
        return span;
    }

    // The class for the color, or null for the normal one
    private static string? FindClass(StylePartKind kind)
    {
        return kind switch
        {
            StylePartKind.Comment => "html-comment",
            StylePartKind.AtKeyword => "css-rule",
            StylePartKind.Selector => "css-selector",
            StylePartKind.Property => "css-property",
            StylePartKind.Value => "css-value",
            StylePartKind.String => "css-string",
            StylePartKind.Number => "css-number",
            _ => null,
        };
    }
}
