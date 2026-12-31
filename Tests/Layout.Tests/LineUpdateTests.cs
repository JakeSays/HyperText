using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;
using HyperText.Layout.Inline;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Layout.Tests;

// A change in a long text only affects the lines around it. All other lines stay, and those below
// only move.
public sealed class LineUpdateTests
{
    [Fact]
    public void LinesAroundChangeStay()
    {
        var lines = string.Join("<br>", Enumerable.Range(0, 12).Select(static number => $"line number {number}"));
        using var page = new UpdatedPage($"<div id=text>{lines}</div>");
        ChangeText(page, "number 5", "changed number 5");

        // The first line depends on the margins. The word after a line decides about its end, so
        // the line before the change is new, too.
        Assert.Equal([0, 4, 5], FindNewLines(page));
        page.Check();
    }

    [Fact]
    public void LinesOfSingleTextStay()
    {
        var words = string.Join(' ', Enumerable.Repeat("word", 80));
        using var page = new UpdatedPage($"<div id=text>{words}</div>", width: 116);
        var text = (Dom.Text)page.GetElement("text").FirstChild!;
        Assert.Equal(40, CountLines(page));
        text.ReplaceText(102, 1, "x");
        Assert.Equal([0, 9, 10], FindNewLines(page));
        page.Check();
    }

    [Fact]
    public void LongerTextMovesFollowingLines()
    {
        using var page = new UpdatedPage("<div id=text>one<br>two<br>three<br>four<br>five<br>six</div>");
        ChangeText(page, "two", "two two two two two two two two two two two two");
        Assert.Equal(7, CountLines(page));
        page.Check();
    }

    [Fact]
    public void AllLinesAreNewWithAnotherWidth()
    {
        using var page = new UpdatedPage("<div id=text>one<br>two<br>three<br>four<br>five<br>six</div>");
        page.GetElement("text").SetAttribute(HtmlAttribute.Style, "width: 200px");
        Assert.Equal([0, 1, 2, 3, 4, 5], FindNewLines(page));
        page.Check();
    }

    [Theory]
    [InlineData("one<br>two <b>bold<br>text</b> three<br>four<br><i>five<br>six</i><br>seven", "")]
    [InlineData("one two three<br>four five<br>six seven eight<br>nine ten<br>eleven twelve", "text-align: center")]
    [InlineData("one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen", "text-align: justify; width: 150px")]
    [InlineData("one two three four five six seven eight nine ten eleven twelve", "text-align: justify; text-align-last: right; width: 150px")]
    [InlineData("one two three four five six seven eight nine ten eleven twelve", "text-indent: 30px; width: 150px")]
    [InlineData("one two three four five six seven eight nine ten eleven twelve", "direction: rtl; width: 150px")]
    [InlineData("one \u05D0\u05D1\u05D2 \u05D3\u05D4 four five \u05D5\u05D6 seven eight \u05D7\u05D8 ten eleven twelve", "width: 150px")]
    [InlineData("one \u05D0\u05D1\u05D2 four<br>\u05D5\u05D6 seven<br>eight \u05D7\u05D8 ten eleven twelve", "unicode-bidi: plaintext; width: 150px")]
    [InlineData("one two\tthree\n  four five\n\nsix seven\t\teight\nnine ten eleven twelve", "white-space: pre-wrap; width: 150px")]
    [InlineData("one two three\nfour\nfive six\nseven eight\nnine", "white-space: pre")]
    [InlineData("one two three four five six seven eight nine ten eleven twelve", "writing-mode: vertical-rl; height: 150px")]
    [InlineData("onetwothreefourfivesixseveneight nine teneleventwelvethirteen", "overflow-wrap: break-word; width: 100px")]
    [InlineData("one\u00ADtwo\u00ADthree\u00ADfour\u00ADfive\u00ADsix\u00ADseven\u00ADeight\u00ADnine", "width: 120px")]
    [InlineData("one two three four five six seven eight nine ten eleven", "overflow: hidden; text-overflow: ellipsis; white-space: nowrap; width: 100px")]
    [InlineData("one two<span style=\"float: left\">float<br>float<br>float</span> three four five six seven eight nine ten eleven", "width: 200px")]
    [InlineData("one two three <span style=\"display: inline-block; height: 20px\">box</span> four five <img width=20 height=30> six seven", "width: 150px")]
    [InlineData("one two <span style=\"position: relative; top: 3px\">three four five six seven</span> eight nine ten", "width: 150px")]
    [InlineData("one two <span style=\"position: relative\">three <i style=\"position: absolute; left: 0\">four</i> five</span> six seven", "width: 150px")]
    [InlineData("one two <span>three<div>block block block</div>four</span> five six seven eight nine", "width: 150px")]
    [InlineData("one two <span style=\"padding: 5px; border: 1px solid\">three four five six seven eight</span> nine ten eleven", "width: 150px")]
    [InlineData("one two <sup>three four five</sup> six <sub>seven</sub> eight nine ten eleven twelve", "width: 150px; line-height: 1.5")]
    [InlineData("one two three four five six seven eight nine ten", "display: list-item; margin-left: 40px; width: 150px")]
    [InlineData("one two three four five six seven eight nine ten", "width: 0")]
    [InlineData("one two three four five six seven eight nine ten", "font-size: 0")]
    public void ChangedTextIsLikeNewPage(string content, string style)
    {
        string[] newTexts = ["", "x", " ", "new words", "x\u00ADx", "\u05D0"];
        using var original = new UpdatedPage($"<div id=text style=\"{style}\">{content}</div>");
        var textCount = FindTexts(original).Count;
        for (var i = 0; i < textCount; i++)
        {
            foreach (var newText in newTexts)
            {
                using var page = new UpdatedPage($"<div id=text style=\"{style}\">{content}</div>");
                var text = FindTexts(page)[i];
                text.ReplaceText(text.Length / 2, 1, newText);
                page.Update();
                page.Check();
                text.InsertText(0, newText);
                page.Update();
                page.Check();
                text.InsertText(text.Length, newText);
                page.Update();
                page.Check();
            }
        }
    }

    [Theory]
    [InlineData("<b><div>block</div></b>")]
    [InlineData("<i style=\"position: absolute\">absolute</i>")]
    [InlineData("<br><br>")]
    [InlineData("<div style=\"float: left; height: 45px; width: 0\"></div>")]
    public void ChangedElementIsLikeNewPage(string newContent)
    {
        // The change can be in the same element as the lines before and after it.
        const string Markup = "<div id=text><span>one<br>two<br>three <b id=x></b><br>four<br>five<br>six</span></div>";
        using var page = new UpdatedPage(Markup);
        page.GetElement("x").InnerHtml = newContent;
        page.Update();
        page.Check();
        page.GetElement("x").InnerHtml = "";
        page.Update();
        page.Check();
    }

    [Fact]
    public void LineBesideFloatDoesNotStay()
    {
        // In a block with the width 0, a line beside the floating box is as narrow as all others.
        // The box still moves the line.
        const string Content = "<div style=\"float: left; width: 20px\" id=float>a<br>b<br>c</div>";
        using var page = new UpdatedPage($"<div style=\"width: 0\">{Content}<div id=text>one two three four five six</div></div>");
        page.GetElement("float").InnerHtml = "a";
        page.Update();
        page.Check();
    }

    // Only the height of a block around the text changes, but some places in the lines depend on
    // it.
    [Theory]
    [InlineData("<span style=\"position: relative; top: 10%\">moved</span>")]
    [InlineData("<span style=\"position: relative; bottom: 10%\">moved</span>")]
    [InlineData("<img style=\"width: 10px; height: 10%\">")]
    [InlineData("<span style=\"display: inline-block; height: 10%\">box</span>")]
    [InlineData("<span style=\"display: inline-block\"><span style=\"display: inline-block; height: 10%\">box</span></span>")]
    public void PercentagesFollowHeight(string content)
    {
        var lines = string.Join("<br>", Enumerable.Range(0, 8).Select(number => $"{number} {content}"));
        using var page = new UpdatedPage(
            "<div style=\"display: flex; flex-direction: column; height: 300px\"><div id=first style=\"height: 200px\"></div>"
                + $"<div style=\"flex: 1; min-height: 0\"><div id=text style=\"height: 100%\">{lines}</div></div></div>");
        page.GetElement("first").SetAttribute(HtmlAttribute.Style, "height: 20px");
        page.Update();
        page.Check();
        page.GetElement("first").SetAttribute(HtmlAttribute.Style, "height: 280px");
        page.Update();
        page.Check();
    }

    [Fact]
    public void LinesInOldDocumentAreLikeNewPage()
    {
        const string Markup = "<div id=text><font size=5>one<br>two</font><br><span>three<br><br>four</span> five<br>six</div>";
        using var page = new UpdatedPage(Markup, documentType: "");
        foreach (var text in FindTexts(page))
        {
            text.InsertText(1, "x");
            page.Update();
            page.Check();
        }
    }

    private static List<Dom.Text> FindTexts(UpdatedPage page)
    {
        var texts = new List<Dom.Text>();
        foreach (var node in page.GetElement("text").Descendants)
        {
            if (node is Dom.Text text)
            {
                texts.Add(text);
            }
        }

        return texts;
    }

    private static void ChangeText(UpdatedPage page, string oldText, string newText)
    {
        var text = FindTexts(page).Single(node => node.Data.Contains(oldText));
        text.Data = text.Data.Replace(oldText, newText);
    }

    private static int CountLines(UpdatedPage page)
    {
        page.Update();
        return GetItems(page).Count(static item => item.Kind is LineItemKind.Line);
    }

    // Updates the page. The result has the numbers of all lines whose text got new glyphs.
    private static List<int> FindNewLines(UpdatedPage page)
    {
        var oldRuns = GetItems(page).Where(static item => item.Shape is not null).Select(static item => item.Shape!.Parts[0]).ToList();
        page.Update();
        var newLines = new List<int>();
        var line = -1;
        foreach (var item in GetItems(page))
        {
            if (item.Kind is LineItemKind.Line)
            {
                line++;
            }
            else if (item.Shape is { } shape && !oldRuns.Exists(old => old.HasSameGlyphs(shape.Parts[0])))
            {
                newLines.Add(line);
            }
        }

        return newLines;
    }

    private static ImmutableArray<LineItem> GetItems(UpdatedPage page)
    {
        return page.GetBox("text").LastResult!.Box.Lines;
    }
}
