using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Layout.Fragments;
using HyperText.Layout.Inline;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Layout.Tests;

// Hebrew text in the order of the screen, as in very old messages. The first letter is on the left
// then.
public sealed class VisualOrderTests
{
    private const string Text = "\u05D0\u05D1 \u05D2\u05D3";

    [Theory]
    [InlineData("", "", true)]
    [InlineData("-webkit-rtl-ordering: visual", "", false)]
    [InlineData("-webkit-rtl-ordering: visual", "unicode-bidi: isolate", false)]
    [InlineData("-webkit-rtl-ordering: visual", "direction: rtl; unicode-bidi: bidi-override", false)]
    [InlineData("-webkit-rtl-ordering: visual; direction: rtl", "", true)]
    public void PropertyKeepsOrderOfLetters(string blockStyle, string inlineStyle, bool isRightToLeft)
    {
        using var page = new UpdatedPage($"<div id=text style='{blockStyle}'>a<b style='{inlineStyle}'>{Text}</b></div>");
        var items = FindTexts(page.Fragment).Where(static item => item.Characters.End > 1);

        Assert.All(items, item => Assert.Equal(isRightToLeft, item.IsRightToLeft));
    }

    // Both encodings have the same letters, and the order follows from their names.
    [Theory]
    [InlineData("iso-8859-8", CssValueKeyword.Visual)]
    [InlineData("visual", CssValueKeyword.Visual)]
    [InlineData("iso-8859-8-i", CssValueKeyword.Logical)]
    [InlineData("windows-1255", CssValueKeyword.Logical)]
    [InlineData("utf-8", CssValueKeyword.Logical)]
    internal void EncodingDefinesOrder(string charset, CssValueKeyword expected)
    {
        var result = HtmlDecoder.Decode("<p>text</p>"u8, charset);
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(result.Text, TestContext.Current.CancellationToken).Document;
        document.Encoding = result.Encoding;
        using var styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));

        Assert.Equal(expected, styles.GetStyle(document.Body!).Style.User.WebkitRtlOrdering);
    }

    private static List<LineItem> FindTexts(BoxFragment box)
    {
        var texts = box.Lines.Where(static item => item.Kind is LineItemKind.Text).ToList();
        foreach (var child in box.Children)
        {
            texts.AddRange(FindTexts(child.Fragment));
        }

        return texts;
    }
}
