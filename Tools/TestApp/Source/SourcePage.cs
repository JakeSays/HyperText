using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using HyperText.Utilities.Formatting;

namespace HyperText.TestApp.Source;

// Creates a page that displays a source, with numbered lines and colors.
internal static class SourcePage
{
    private const string StyleSheet = """
        body { margin: 0; color: light-dark(#24292f, #d4d4d4); background: light-dark(#ffffff, #1e1e1e); font: 13px/1.45 monospace }
        form, .line-gutter-backdrop { display: none }
        table { width: 100%; border-spacing: 0; table-layout: fixed }
        td { padding: 0; vertical-align: top }
        .line-number { width: 5em; padding-right: 1em; text-align: right; color: light-dark(#8c959f, #6e7681); background: light-dark(#f6f8fa, #252526) }
        .line-number::before { content: attr(value) }
        .line-content { white-space: pre-wrap; overflow-wrap: anywhere; tab-size: 4 }
        a { color: inherit }
        .html-tag { color: light-dark(#116329, #7ee787) }
        .html-attribute-name { color: light-dark(#8250df, #d2a8ff) }
        .html-attribute-value { color: light-dark(#0a3069, #a5d6ff) }
        .html-comment { color: light-dark(#6e7781, #8b949e) }
        .html-doctype, .html-processing-instruction { color: light-dark(#953800, #ffa657) }
        .html-end-of-file { color: light-dark(#cf222e, #ff7b72) }
        .css-rule { color: light-dark(#cf222e, #ff7b72) }
        .css-selector { color: light-dark(#953800, #ffa657) }
        .css-property { color: light-dark(#0550ae, #79c0ff) }
        .css-value { color: light-dark(#0a3069, #a5d6ff) }
        .css-string { color: light-dark(#116329, #7ee787) }
        .css-number { color: light-dark(#8250df, #d2a8ff) }
        """;

    public static string Create(string source, SourceLanguage language, bool isFormatted)
    {
        const string Doctype = "<!DOCTYPE html>";
        var isMarkup = language is not SourceLanguage.PlainText;
        var text = isFormatted
            ? Format(source, language)
            : source;
        var document = new HtmlParser(new HtmlParserOptions()).ParseSourceView(text, isMarkup, true, CancellationToken.None).Document;
        var lines = document.QuerySelectorAll(".line-content");
        foreach (var line in lines)
        {
            IndentWrappedText(line);
        }

        if (isMarkup)
        {
            StyleSheetColors.Apply(lines);
        }

        var style = document.CreateElement(HtmlTag.Style);
        style.TextContent = StyleSheet;
        document.Head!.AppendChild(style);
        return Doctype + document.DocumentElement!.OuterHtml;
    }

    private static string Format(string source, SourceLanguage language)
    {
        return language switch
        {
            SourceLanguage.Html => SourceFormatter.FormatHtml(source),
            SourceLanguage.Xml => SourceFormatter.FormatXml(source),
            SourceLanguage.PlainText => source,
            _ => throw new ArgumentOutOfRangeException(nameof(language), language, "The language is not defined."),
        };
    }

    // If a line is too long for the window, its other parts start a little to the right of the
    // first one.
    private static void IndentWrappedText(Element line)
    {
        const int AdditionalSpace = 4;
        var text = line.TextContent ?? "";
        var indentation = text.Length - text.TrimStart(' ').Length + AdditionalSpace;
        line.SetAttribute(HtmlAttribute.Style, $"padding-left: calc({indentation}ch + 8px); text-indent: -{indentation}ch");
    }
}
