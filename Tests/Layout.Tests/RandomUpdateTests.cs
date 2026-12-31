using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Parsing;
using Xunit;
using Xunit.Sdk;

namespace HyperText.Layout.Tests;

// Changes random pages step by step. After each step, the updated layout has to be equal to a
// completely new one.
public sealed class RandomUpdateTests
{
    // Content whose layout depends on more than the element itself
    private static readonly string[] Parts =
    [
        "<ol><li>one<li>two<li value=9>nine<li>ten</ol>",
        "<ul><li>x<ol type=i><li>y<li>z</ol></ul>",
        "<p>text <q>quote <q>inner</q></q> and more words for a second line of the paragraph</p>",
        "one<br>two <b>bold<br>text</b> three<br>four<br><i>five<br>six</i><br>seven",
        "<p class=before>generated</p>",
        "<p class=count>counted <span class=number></span></p>",
        "<div style=\"float: left; width: 50px; height: 25px\">float</div>",
        "<div style=\"clear: both\"></div>",
        "<fieldset><legend>title</legend>content</fieldset>",
        "<table border=1><tr><td>a<td rowspan=2>b c d<tr><td>longer text</table>",
        "<div style=\"display: flex\"><div>a</div><p>b<br>c</p><fieldset>d</fieldset></div>",
        "<div style=\"display: grid; grid-template-columns: auto 1fr\"><div>a</div><p>b<br>c</p><div style=\"grid-column: span 2\">d</div></div>",
        "<div style=\"display: grid; grid-auto-flow: column\"><div style=\"display: grid; grid-template-rows: subgrid; grid-row: span 2\"><div>a</div>b</div>c</div>",
        "<span style=\"position: relative\">inline <i style=\"position: absolute; left: 5px\">absolute</i> end</span>",
        "<span>inline <div>block</div> end</span>",
        "<div style=\"text-align: justify; width: 120px\">some words that need more than a single line in this box</div>",
        "<div dir=rtl>\u05D0\u05D1\u05D2 text \u05D3\u05D4 and more \u05D5\u05D6 words in both directions</div>",
        "<pre>first line\n  second\tline\n\nlast line</pre>",
        "<div style=\"margin: 20px 0\"><p>margins</p><div contenteditable></div></div>",
        "<div style=\"display: inline-block; width: 80px\">box with its own lines</div> beside the box",
        "<div class=first>(letter and <b>first line</b> <i>of a block with several lines</i><p>and more</p></div>",
        "<div class=first><div style=\"float: left\">float</div><p><b>letter</b> in an inner block</p>after it</div>",
        "<div class=large><b>large</b> letter with several lines beside it and more below<p>and after it</p></div>",
        "<div class=trimmed><p>trimmed text</p><div><p>with several lines in each of its inner blocks</p></div><p></p></div>",
        "<div style=\"columns: 2\">some words that need several lines <h3 style=\"column-span: all\">title</h3><p>and more words below the title</p></div>",
        "<div style=\"columns: 3; column-fill: auto; height: 30px\"><div style=\"position: relative\">some words <b style=\"position: absolute; bottom: 0\">absolute</b></div></div>",
    ];

    private static readonly string[] Texts = ["x", " ", "new words", "a longer text that probably needs a line of its own", "\n", "\u05D0"];

    private static readonly string[] Styles =
    [
        "", "display: block", "display: inline", "display: none", "padding: 4px", "float: right", "width: 90px", "position: relative; top: 2px", "font-size: 20px",
        "white-space: pre-wrap", "text-indent: 20px", "vertical-align: top", "margin-top: 30px", "direction: rtl", "text-align: center", "cursor: pointer",
        "display: grid", "grid-area: 2 / 2", "writing-mode: vertical-lr; padding: 5%", "height: 50%", "height: stretch", "margin: 5%",
        "columns: 2", "columns: 3; height: 35px", "break-inside: avoid", "break-before: column", "column-span: all", "contain: layout", "contain: size",
    ];

    [Fact]
    public void UpdatedPagesAreLikeNewOnes()
    {
        const int PageCount = 200;
        for (var seed = 0; seed < PageCount; seed++)
        {
            CheckPage(new Random(seed), seed);
        }
    }

    private static void CheckPage(Random random, int seed)
    {
        const int PartCount = 4;
        const int StepCount = 8;
        const string StyleSheet = ".before::before { content: 'before ' } .count { counter-increment: n } .number::before { content: counter(n) }"
            + " .first::first-letter { float: left; font-size: 30px } .first::first-line { font-size: 20px }"
            + " .large::first-letter { initial-letter: 3 } .trimmed { line-height: 30px; text-box: trim-both cap alphabetic }";
        var markup = string.Concat(Enumerable.Range(0, PartCount).Select(_ => PickPart(random)));
        using var page = new UpdatedPage(markup, StyleSheet, width: 250);
        for (var i = 0; i < StepCount; i++)
        {
            var before = page.Document.Body!.InnerHtml;
            var change = Change(page, random);
            page.Update();
            try
            {
                page.Check();
            }
            catch (EqualException exception)
            {
                Assert.Fail($"Page {seed}, step {i}: {change} in {before}: {exception.Message}");
            }
        }
    }

    private static string PickPart(Random random)
    {
        return Parts[random.Next(Parts.Length)];
    }

    // The result describes the change.
    private static string Change(UpdatedPage page, Random random)
    {
        var elements = new List<Element> { page.Document.Body! };
        var texts = new List<Dom.Text>();
        foreach (var node in page.Document.Body!.Descendants)
        {
            if (node is Element child)
            {
                elements.Add(child);
            }
            else if (node is Dom.Text childText)
            {
                texts.Add(childText);
            }
        }

        const int ChangeCount = 6;
        var element = elements[random.Next(elements.Count)];
        var kind = texts.Count == 0
            ? ChangeCount - 1
            : random.Next(ChangeCount);
        switch (kind)
        {
            case 0:
            case 1:
                var text = texts[random.Next(texts.Count)];
                var newText = Texts[random.Next(Texts.Length)];
                text.InsertText(random.Next(text.Length + 1), newText);
                return $"\"{newText}\" inserted";
            case 2:
                var shortened = texts[random.Next(texts.Count)];
                var start = random.Next(shortened.Length + 1);
                shortened.DeleteText(start, random.Next(shortened.Length - start + 1));
                return "text deleted";
            case 3 when element != page.Document.Body:
                element.Remove();
                return $"{element.Name.LocalName} removed";
            case 4:
                var style = Styles[random.Next(Styles.Length)];
                element.SetAttribute(HtmlAttribute.Style, style);
                return $"{element.Name.LocalName} has the style \"{style}\"";
            default:
                var part = PickPart(random);
                var container = page.Document.CreateElement(HtmlTag.Div);
                container.InnerHtml = part;
                element.InsertBefore(container, element.FirstChild);
                return $"{part} added to {element.Name.LocalName}";
        }
    }
}
