using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Email;

// Creates the text of a reply or of a forwarded message from the clean copy of the original.
internal static class ReplyMarkup
{
    // The copy is below the place for the new text. The introduction is plain text and can have several lines. The formats are those of new
    // text.
    public static string Create(
        DocumentFragment content,
        string introduction,
        bool isForward,
        Dictionary<InheritedFormat, string> defaultFormats)
    {
        var document = content.Document;
        var quote = document.CreateElement(HtmlTag.Div);
        quote.SetAttribute(HtmlAttribute.Class, DocumentParts.QuoteClass);
        AddIntroduction(quote, introduction, defaultFormats);
        if (isForward)
        {
            quote.AppendChild(content);
        }
        else
        {
            quote.AppendChild(QuoteEditor.CreateCiteQuote(document)).AppendChild(content);
        }

        // The first line is for the new text, and the second one separates it from the original.
        var line = CreateLine(document, "");
        SetDefaultFormat(line, defaultFormats);
        var message = document.CreateFragment();
        message.AppendChild(line);
        message.AppendChild(line.Clone(true));
        message.AppendChild(quote);
        return DocumentMarkup.Create(message);
    }

    private static void AddIntroduction(Element quote, string introduction, Dictionary<InheritedFormat, string> defaultFormats)
    {
        if (introduction.Length == 0)
        {
            return;
        }

        var document = quote.Document;
        var block = document.CreateElement(HtmlTag.Div);
        SetDefaultFormat(block, defaultFormats);
        foreach (var line in introduction.AsSpan().EnumerateLines())
        {
            block.AppendChild(CreateLine(document, line.ToString()));
        }

        quote.AppendChild(block);
    }

    private static Element CreateLine(Document document, string text)
    {
        var line = document.CreateElement(HtmlTag.Div);
        Node content = string.IsNullOrWhiteSpace(text)
            ? document.CreateElement(HtmlTag.Br)
            : document.CreateText(text);
        line.AppendChild(content);
        return line;
    }

    private static void SetDefaultFormat(Element element, Dictionary<InheritedFormat, string> defaultFormats)
    {
        foreach (var (format, value) in defaultFormats)
        {
            StyleText.Set(element, format.PropertyName, value);
        }
    }
}
