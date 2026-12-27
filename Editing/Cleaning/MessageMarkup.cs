using System;
using System.Collections.Generic;
using System.Text;
using Std.Html.Dom;
using Std.Html.Editing.Content;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Paragraphs;
using Std.Html.Parsing;

namespace Std.Html.Editing.Cleaning;

// Creates the text of a message for the editor from the clean copy of another one.
internal static class MessageMarkup
{
    // A message with nothing but the copy
    public static string CreateDraft(DocumentFragment content)
    {
        const string Start = "<html><head><meta charset=\"utf-8\">";
        const string Middle = "</head><body>";
        const string End = "</body></html>";
        var output = new StringBuilder();
        AppendDoctype(content.Document.DocumentType, output);
        output.Append(Start);
        foreach (var sheet in TakeSheets(content))
        {
            output.Append(sheet.OuterHtml);
        }

        return output.Append(Middle)
            .Append(content.InnerHtml)
            .Append(End)
            .ToString();
    }

    // Removes the style sheets of a copy with its original CSS, because they belong into the head of the message.
    private static List<Element> TakeSheets(DocumentFragment content)
    {
        var sheets = new List<Element>();
        foreach (var node in content.Descendants)
        {
            if (node is Element element && MessageParts.IsSheet(element))
            {
                sheets.Add(element);
            }
        }

        sheets.ForEach(static sheet => sheet.Remove());
        return sheets;
    }

    // A message with the copy below the place for the new text. The introduction is plain text and can have several lines. The formats
    // are those of new text.
    public static string CreateReply(
        DocumentFragment content,
        string introduction,
        bool isForward,
        Dictionary<InheritedFormat, string> defaultFormats)
    {
        var document = content.Document;
        var quote = document.CreateElement(HtmlTag.Div);
        quote.SetAttribute(HtmlAttribute.Class, MessageParts.QuoteClass);
        AddIntroduction(quote, introduction, defaultFormats);
        if (isForward)
        {
            quote.AppendChild(content);
        }
        else
        {
            quote.AppendChild(QuoteEditor.CreateQuote(document)).AppendChild(content);
        }

        // The first line is for the new text, and the second one separates it from the original.
        var line = CreateLine(document, "");
        SetDefaultFormat(line, defaultFormats);
        var message = document.CreateFragment();
        message.AppendChild(line);
        message.AppendChild(line.Clone(true));
        message.AppendChild(quote);
        return CreateDraft(message);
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

    // The original was made for the rules that its doctype selects, so the new message needs the same one.
    public static void AppendDoctype(DocumentType? doctype, StringBuilder output)
    {
        const char Quote = '"';
        const string PublicKeyword = " PUBLIC ";
        const string SystemKeyword = " SYSTEM ";
        if (doctype is null)
        {
            return;
        }

        output.Append("<!DOCTYPE ").Append(doctype.Name);
        if (doctype.PublicId.Length > 0)
        {
            output.Append(PublicKeyword).Append(Quote).Append(doctype.PublicId).Append(Quote);
        }

        if (doctype.SystemId.Length > 0)
        {
            var separator = doctype.PublicId.Length > 0
                ? " "
                : SystemKeyword;
            output.Append(separator).Append(Quote).Append(doctype.SystemId).Append(Quote);
        }

        output.Append('>');
    }
}
