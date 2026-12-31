using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using HyperText.Layout.Positions;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Layout.Tests;

// Selecting, copying and searching the text of a page
public sealed class SelectionTests
{
    // Each line contains a page and the text that Chrome copies.
    [Fact]
    public void CopiedTextIsThatOfChrome()
    {
        var differences = new List<string>();
        foreach (var line in ReadData("SelectedTexts.txt"))
        {
            var fields = line.Split('\t');
            using var page = new SelectedPage(fields[0]);
            var text = PlainTextBuilder.Build(page.CreateSelection(), true);
            var expected = JsonDocument.Parse(fields[1]).RootElement.GetString();
            if (text != expected)
            {
                differences.Add($"{fields[0]}\n    Chrome {fields[1]}\n    actual {JsonSerializer.Serialize(text)}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }

    // Each line contains a page, the searched text, whether its case matters, and the matches in
    // Chrome.
    [Fact]
    public void MatchesAreThoseOfChrome()
    {
        var differences = new List<string>();
        foreach (var line in ReadData("FoundTexts.txt"))
        {
            var fields = line.Split('\t');
            using var page = new UpdatedPage(fields[0]);
            var text = PageText.Create(page.Tree, page.Fragment);
            var matches = PageSearch.Find(text, fields[1], bool.Parse(fields[2]), CultureInfo.InvariantCulture)
                .Select(match => RemoveInvisible(text.Parts[match.Part].Content!.Text[match.Range.Start..match.Range.End]))
                .ToList();
            var expected = JsonDocument.Parse(fields[3]).RootElement.EnumerateArray().Select(static match => RemoveInvisible(match.GetString()!));
            if (!matches.SequenceEqual(expected))
            {
                differences.Add($"{fields[0]} {fields[1]}\n    Chrome {fields[3]}\n    actual {JsonSerializer.Serialize(matches)}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }

    // Chrome does not find some of these, and also finds hidden text. But only the text on the
    // screen counts.
    [Theory]
    [InlineData("<p>ab<span style=\"float: right\">x</span>cd</p>", "bc")]
    [InlineData("<p>ab<span style=\"position: absolute; top: 100px\">x</span>cd</p>", "bc")]
    [InlineData("<p>a<b class=c>z</b></p>", "axyz")]
    // An empty box hides everything in it, apart from absolute boxes.
    [InlineData("<div style=\"height: 0; overflow: hidden\">ab</div><p>ab</p>", "ab")]
    [InlineData("<div style=\"max-height: 0; opacity: 0; overflow: hidden\"><div>ab</div></div><p>ab</p>", "ab")]
    [InlineData("<div style=\"height: 0; overflow: hidden\"><div style=\"position: absolute\">ab</div></div>", "ab")]
    // The narrow form of a letter with its mark
    [InlineData("<p>\uFF8A \uFF8A\uFF9E</p>", "\u3070")]
    public void SearchFindsWhatIsVisible(string markup, string text)
    {
        using var page = new UpdatedPage(markup, ".c::before { content: 'xy' }");
        Assert.Single(PageSearch.Find(PageText.Create(page.Tree, page.Fragment), text, false, CultureInfo.InvariantCulture));
    }

    // The keyboard only has straight quotes, so they stand for the others, even if the case
    // matters.
    [Theory]
    [InlineData("it\u2019s", "it's")]
    [InlineData("it's", "it\u2019s")]
    [InlineData("\u2018a\u2019", "'a'")]
    [InlineData("\u201Ca\u201D", "\"a\"")]
    [InlineData("\u05D0\u05F4\u05D1", "\u05D0\"\u05D1")]
    [InlineData("\u05D0\u05F3", "\u05D0'")]
    public void SearchFindsOtherQuotes(string content, string text)
    {
        using var page = new UpdatedPage($"<p>{content}</p>");
        var pageText = PageText.Create(page.Tree, page.Fragment);
        Assert.Single(PageSearch.Find(pageText, text, true, CultureInfo.InvariantCulture));
        Assert.Single(PageSearch.Find(pageText, text, false, CultureInfo.InvariantCulture));
    }

    // The mark covers the hidden part as well.
    [Fact]
    public void MatchContainsHiddenText()
    {
        using var page = new UpdatedPage("<p>xa<i style=\"visibility: hidden\">b</i>cx</p>");
        var match = Assert.Single(PageSearch.Find(PageText.Create(page.Tree, page.Fragment), "ac", false, CultureInfo.InvariantCulture));
        Assert.Equal(1, match.Range.Start);
        Assert.Equal(4, match.Range.End);
    }

    // The order of the two ends does not matter.
    [Fact]
    public void SelectionCanGoBackward()
    {
        using var page = new SelectedPage("<p>a[b</p><p>c]d</p>");
        var selection = PageSelection.Create(page.Text, page.End, page.Start);
        Assert.Equal("b\n\nc", PlainTextBuilder.Build(selection!, true));
    }

    [Theory]
    [InlineData("<p>a[]b</p>")]
    [InlineData("<p>a[<b>]b</b></p>")]
    [InlineData("<p>[]</p>")]
    public void SelectionCanBeEmpty(string markup)
    {
        using var page = new SelectedPage(markup);
        var selection = page.CreateSelection();
        Assert.Null(selection.Shrink());
        Assert.Equal("", PlainTextBuilder.Build(selection, true));
        Assert.Null(SelectedContentBuilder.Build(selection, page.Styles));
    }

    // Copied text usually has the case of the document, and a screen reader needs that of the page.
    [Theory]
    [InlineData(true, "ab Cd")]
    [InlineData(false, "AB CD")]
    public void CaseCanBeThatOfDocument(bool usesOriginalCase, string expected)
    {
        using var page = new SelectedPage("<p style=\"text-transform: uppercase\">[ab <b>Cd</b>]</p>");
        Assert.Equal(expected, PlainTextBuilder.Build(page.CreateSelection(), usesOriginalCase));
    }

    // Only the outermost element needs a style here.
    [Theory]
    [InlineData("<p>a[b <b>c]d</b></p>", "<span>b <b>c</b></span>")]
    [InlineData("<p>a[b</p><p>c]d</p>", "<div><p>b</p><p>c</p></div>")]
    // Items need their list, and cells their table.
    [InlineData("<ul><li>a[b</li><li>c]d</li></ul>", "<div><ul><li>b</li><li>c</li></ul></div>")]
    [InlineData("<table><tr><td>[a</td><td>b]</td></tr></table>", "<div><table><tbody><tr><td>a</td><td>b</td></tr></tbody></table></div>")]
    // A part of a link is still a link.
    [InlineData("<p><a href=\"https://a.example/\">a[b]c</a></p>", "<span><a href=\"https://a.example/\">b</a></span>")]
    // The same applies to an underlined or marked text.
    [InlineData("<p><i><u>a[b]c</u></i></p>", "<span><i><u>b</u></i></span>")]
    [InlineData("<p><span style=\"background: yellow\">a[b]c</span></p>", "<span><span style=\"background: yellow\">b</span></span>")]
    // Hidden content, scripts and identifiers do not belong to the copy.
    [InlineData("<p>[a<b hidden>b</b><script>c</script><i id=x class=y onclick=z title=t>d</i>]</p>", "<span>a<i title=\"t\">d</i></span>")]
    [InlineData("<p>[a<b style=\"user-select: none\">b<i style=\"user-select: text\">c</i></b>d]</p>", "<span>a<i style=\"user-select: text\">c</i>d</span>")]
    public void CopyHasStructureOfPage(string markup, string expected)
    {
        using var page = new SelectedPage(markup);
        var content = SelectedContentBuilder.Build(page.CreateSelection(), page.Styles)!;
        content.RemoveAttribute("style");
        Assert.Equal(expected, content.OuterHtml);
    }

    // The copy does not need the style sheet of the page.
    [Fact]
    public void CopyKeepsLook()
    {
        using var page = new SelectedPage("<p class=a>a[b <b>c]d</b></p>", ".a { color: red; font-size: 20px } .a b { font-weight: 900; background: blue }");
        var content = SelectedContentBuilder.Build(page.CreateSelection(), page.Styles)!;
        Assert.Equal("color: #ff0000; font-family: Ahem; font-size: 20px", content.GetAttribute("style"));
        Assert.Equal("background-color: blue; font-weight: 900", content.LastElementChild!.GetAttribute("style"));
    }

    // A part of a line gets the format of its new paragraph, and whole paragraphs keep theirs.
    [Theory]
    [InlineData("<div class=a>a[b]c</div>", "font-family: Ahem; font-size: 10px")]
    [InlineData("<div class=a><p>a[b</p><p>c]d</p></div>", "font-family: Ahem; font-size: 10px; direction: rtl; line-height: 30px; text-align: center")]
    public void PartialLineLacksFormatOfParagraph(string markup, string expected)
    {
        using var page = new SelectedPage(markup, ".a { direction: rtl; line-height: 30px; text-align: center }");
        Assert.Equal(expected, SelectedContentBuilder.Build(page.CreateSelection(), page.Styles)!.GetAttribute("style"));
    }

    // A double click selects a word, and a triple click a paragraph.
    [Theory]
    [InlineData("<p>one t[]wo three</p>", TextUnit.Word, "one two three 4 - one two three 7")]
    [InlineData("<p>one t<b>w[]</b>o three</p>", TextUnit.Word, "one t 4 - o three 1")]
    [InlineData("<p>one t[]wo three</p>", TextUnit.Paragraph, "one two three 0 - one two three 13")]
    [InlineData("<p>a<br>one t<b>w[]</b>o<br>b</p>", TextUnit.Paragraph, "one t 0 - o 1")]
    [InlineData("<p>one</p><p>t[]wo</p>", TextUnit.Paragraph, "two 0 - two 3")]
    [InlineData("<p>one t[]wo three</p>", TextUnit.Letter, "one two three 5 - one two three 5")]
    internal void FindsUnitAroundPosition(string markup, TextUnit unit, string expected)
    {
        using var page = new SelectedPage(markup);
        Assert.Equal(expected, SelectedPage.Describe(page.Text.FindUnit(page.Start, unit)!.Value));
    }

    // On Windows, a double click also selects the spaces after a word, but never a line break.
    [Theory]
    [InlineData("<p>one[] two</p>", "one two 4")]
    [InlineData("<pre>one[]  two</pre>", "one  two 5")]
    [InlineData("<p>one[] <b>&nbsp;two</b></p>", "\u00A0two 1")]
    [InlineData("<p>one[]<br>two</p>", "one 3")]
    [InlineData("<pre>one[] \t\n two</pre>", "one \t\n two 5")]
    [InlineData("<p>one[]</p><p>two</p>", "one 3")]
    [InlineData("<p>o[]ne two</p>", "one two 1")]
    public void SkipsSpacesAfterWord(string markup, string expected)
    {
        using var page = new SelectedPage(markup);
        var end = page.Text.SkipSpaces(page.Start);
        Assert.Equal($"{expected} - {expected}", SelectedPage.Describe(new PositionRange(end, end)));
    }

    // Only the marks for the selection are visible, and one for each block is enough.
    [Fact]
    public void MarksCoverSelectedText()
    {
        using var page = new SelectedPage("<p>a[b<b>c</b></p><p><i style=\"user-select: none\">d</i></p><p>e]f</p>");
        var marks = new PageMarks();
        page.CreateSelection().AddTo(marks);
        var ranges = new List<string>();
        foreach (var part in page.Text.Parts)
        {
            var block = part.Content!.Block;
            foreach (var mark in marks.FindMarks(block) ?? [])
            {
                ranges.Add($"{part.Node.TextContent}: {mark.Range.Start} - {mark.Range.End}");
            }
        }

        Assert.Equal(["ab: 1 - 3", "c: 1 - 3", "ef: 0 - 1"], ranges);
    }

    private static string[] ReadData(string name)
    {
        return File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "TestData", name));
    }

    // Possible line breaks, and characters that separate the directions of texts
    private static string RemoveInvisible(string text)
    {
        const char LineBreakOpportunity = '\u200B';
        const char FirstIsolate = '\u2066';
        const char LastIsolate = '\u2069';
        return string.Concat(text.Where(static character => character is not LineBreakOpportunity and not (>= FirstIsolate and <= LastIsolate)));
    }
}
