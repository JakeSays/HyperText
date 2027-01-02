using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Style.Tests;

// A change of an element only affects those beside it that can look different because of it.
public sealed class SiblingUpdateTests
{
    private const string Red = "rgb(255, 0, 0)";

    // Each rule has a property of its own, so that a wrong style of any of them is visible.
    private const string SiblingRules = """
        <style>
        div + section { top: 1px }
        div + section + article { right: 2px }
        .a ~ section { bottom: 3px }
        :first-child { left: 4px }
        :last-child > div { width: 5px }
        :only-child { height: 6px }
        section:nth-child(2n) { min-width: 7px }
        div:nth-last-of-type(2) { min-height: 8px }
        :is(div + .a) + section { max-width: 9px }
        div:empty + * { max-height: 10px }
        :nth-child(2 of .a) { margin-top: 11px }
        .a + * div { margin-left: 12px }
        article:not(:last-child) section { margin-right: 13px }
        :first-child + div { margin-bottom: 14px }
        div:first-of-type { padding-top: 15px }
        </style>
        """;

    private static readonly string[] Properties =
    [
        "top",
        "right",
        "bottom",
        "left",
        "width",
        "height",
        "min-width",
        "min-height",
        "max-width",
        "max-height",
        "margin-top",
        "margin-left",
        "margin-right",
        "margin-bottom",
        "padding-top",
    ];

    private static readonly string[] Names = ["div", "section", "article"];

    [Theory]
    [InlineData("p:first-child", "<div><b id=r>x</b><p id=t>y</div>")]
    [InlineData("p:last-child", "<div><p id=t>x</p><b id=r>y</b></div>")]
    [InlineData("p:only-child", "<div><p id=t>x</p><b id=r>y</b></div>")]
    [InlineData("p:nth-child(2)", "<div><b id=r>x</b><b>y</b><p id=t>z</div>")]
    [InlineData("p:only-of-type", "<div><p id=t>x</p><b>y</b><p id=r>z</div>")]
    [InlineData("i + p", "<div><i>x</i><b id=r>y</b><p id=t>z</div>")]
    [InlineData("i + u + p", "<div><i>x</i><b id=r>y</b><u>y</u><p id=t>z</div>")]
    [InlineData(":is(i + u) + p", "<div><i>x</i><b id=r>y</b><u>y</u><p id=t>z</div>")]
    [InlineData(":first-child + p", "<div><b id=r>x</b><b>y</b><p id=t>z</div>")]
    [InlineData("i + div p", "<i>x</i><b id=r>y</b><div><p id=t>z</div>")]
    [InlineData("div:empty + p", "<div><b id=r>x</b></div><p id=t>y")]
    public void RemovedElementChangesStyle(string selector, string html)
    {
        using var document = new StyledDocument($"<style>{selector}{{color:red}}</style>{html}");
        var previousColor = document.GetValue("t", "color");

        document.Find("r").Remove();

        Assert.NotEqual(Red, previousColor);
        Assert.Equal(Red, document.GetValue("t", "color"));
    }

    [Theory]
    [InlineData(".a + p", "<b id=s>x</b><p id=t>y")]
    [InlineData(".a + b + p", "<b id=s>x</b><b>y</b><p id=t>z")]
    [InlineData(":is(.a + b) + p", "<b id=s>x</b><b>y</b><p id=t>z")]
    [InlineData("p:nth-child(2 of .a, p)", "<b id=s>x</b><p id=t>y")]
    public void ClassChangesNeighbor(string selector, string html)
    {
        using var document = new StyledDocument($"<style>{selector}{{color:red}}</style><div>{html}</div>");
        var previousColor = document.GetValue("t", "color");

        document.Find("s").SetAttribute("class", "a");

        Assert.NotEqual(Red, previousColor);
        Assert.Equal(Red, document.GetValue("t", "color"));
    }

    [Fact]
    public void RemovedElementChangesStyleInShadowTree()
    {
        using var document = new StyledDocument(
            "<div id=h><template shadowrootmode=open><b>x</b><p>y</p><style>p:first-child{color:red}</style></template></div>");
        var root = document.Find("h").ShadowRoot!;
        var first = root.FirstElementChild!;
        var paragraph = first.NextElementSibling!;
        var previousColor = document.GetValue(paragraph, "color");

        first.Remove();

        Assert.NotEqual(Red, previousColor);
        Assert.Equal(Red, document.GetValue(paragraph, "color"));
    }

    // The rule for table rows does not matter here, although it depends on the position.
    [Fact]
    public void InsertedElementDoesNotAffectFartherOnes()
    {
        const int ParagraphCount = 100;
        const int AffectedCount = 2;
        var paragraphs = string.Concat(Enumerable.Repeat("<p>x</p>", ParagraphCount));
        using var document = new StyledDocument(
            $$"""
            <style>tr:nth-child(even) { color: red } p + p { top: 1px } div > :first-child { left: 1px }</style>
            <div id=d>{{paragraphs}}<p id=n>y</p>{{paragraphs}}</div>
            """);

        document.Find("d").InsertBefore(document.Document.CreateElement("p"), document.Find("n"));
        document.Update();

        Assert.Equal(AffectedCount, document.Engine.StyledCount);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void StylesAreThoseOfNewDocument(int seed)
    {
        const int ChangeCount = 150;
        const int MaximumCount = 40;
        var random = new Random(seed);
        using var document = new StyledDocument($"{SiblingRules}<main id=m><div></div></main>");
        var main = document.Find("m");
        for (var i = 0; i < ChangeCount; i++)
        {
            var elements = GetElements(main);
            var element = elements[random.Next(elements.Count)];
            Change(document.Document, element, random, element != main && elements.Count > MaximumCount / 2, elements.Count < MaximumCount);
            document.Update();

            using var expected = new StyledDocument(SiblingRules + main.OuterHtml);
            Assert.Equal(GetStyles(expected), GetStyles(document));
        }
    }

    private static void Change(Document document, Element element, Random random, bool canRemove, bool canAdd)
    {
        const int ChangeKindCount = 4;
        switch (random.Next(ChangeKindCount))
        {
            case 0 when canRemove:
                element.Remove();
                break;
            case 1:
                var value = element.HasAttribute("class")
                    ? ""
                    : "a";
                element.SetAttribute("class", value);
                break;
            case 2 when element.FirstChild is Text text:
                text.Data = text.Data.Length == 0
                    ? "x"
                    : "";
                break;
            case 3 when element.FirstChild is null:
                element.Append("x");
                break;
            default:
                if (canAdd)
                {
                    var next = element.FirstChild;
                    while (next is not null && random.Next(2) == 0)
                    {
                        next = next.NextSibling;
                    }

                    element.InsertBefore(document.CreateElement(Names[random.Next(Names.Length)]), next);
                }

                break;
        }
    }

    private static List<Element> GetElements(Element main)
    {
        List<Element> elements = [main];
        foreach (var node in main.Descendants)
        {
            if (node is Element element)
            {
                elements.Add(element);
            }
        }

        return elements;
    }

    private static List<string> GetStyles(StyledDocument document)
    {
        return [.. GetElements(document.Find("m")).Select(GetStyle)];

        string GetStyle(Element element)
        {
            return $"{element.Name.LocalName}: {string.Join(' ', Properties.Select(property => document.GetValue(element, property)))}";
        }
    }
}
