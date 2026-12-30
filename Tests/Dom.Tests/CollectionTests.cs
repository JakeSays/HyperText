using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class CollectionTests
{
    private const int LargeCount = 100_000;

    private readonly TreeSample _sample = new("div(p('a' b) 'c' i(b(b)) !d!)");

    private Element Root => (Element)_sample.Root;

    [Fact]
    public void ACollectionShowsTheCurrentTree()
    {
        var elements = Root.ChildElements;
        var bold = Root.FindElementsByTagName("B");
        Assert.Equal(["P", "I"], elements.Select(element => element.NodeName));
        Assert.Equal(3, bold.Count);
        Assert.Equal(2, Root.ChildElementCount);

        Root.AppendChild(_sample.Document.CreateElement("b"));
        Assert.Equal(3, elements.Count);
        Assert.Equal(4, bold.Count);
        Assert.Same(Root.LastChild, bold[3]);
        Assert.Null(bold[4]);
        Assert.Null(bold[-1]);
        Root.ReplaceChildren();
        Assert.Empty(elements);
        Assert.Empty(bold);
    }

    [Fact]
    public void TheSameRequestReturnsTheSameCollection()
    {
        Assert.Same(Root.ChildElements, Root.ChildElements);
        Assert.Same(Root.ChildNodes, Root.ChildNodes);
        Assert.Same(Root.FindElementsByTagName("b"), Root.FindElementsByTagName("b"));
        Assert.NotSame(Root.FindElementsByTagName("b"), Root.FindElementsByTagName("i"));
        Assert.NotSame(Root.FindElementsByTagName("b"), Root.FindElementsByClassName("b"));
    }

    [Fact]
    public void ACollectionIsReadInAnyOrder()
    {
        var elements = Root.FindElementsByTagName("*");
        var expected = new List<Element>();
        foreach (var node in Root.Descendants)
        {
            if (node is Element element)
            {
                expected.Add(element);
            }
        }

        int[] indexes = [4, 3, 0, 2, 1, 4, 0, 3];
        foreach (var index in indexes)
        {
            Assert.Same(expected[index], elements[index]);
        }

        Assert.Equal(expected.Count, elements.Count);
    }

    [Fact]
    public void ALoopWithAnIndexIsFast()
    {
        for (var i = 0; i < LargeCount; i++)
        {
            Root.AppendChild(_sample.Document.CreateElement("u"));
        }

        var count = 0;
        for (var i = 0; i < Root.ChildNodes.Count; i++)
        {
            count += Root.ChildNodes[i] is Element
                ? 1
                : 0;
        }

        for (var i = Root.ChildElements.Count; i >= 1; i--)
        {
            count -= Root.ChildElements[i - 1] is null
                ? 0
                : 1;
        }

        Assert.Equal(0, count);
    }

    [Fact]
    public void ALeafLacksChildren()
    {
        Assert.Empty(_sample.Find(HtmlTag.P).FirstChild!.ChildNodes);
        Assert.Equal(4, Root.ChildNodes.Count);
    }

    [Fact]
    public void ElementsAreFoundByTheirNamespace()
    {
        var circle = _sample.Document.CreateElementWithNamespace("http://www.w3.org/2000/svg", "s:circle");
        var other = _sample.Document.CreateElementWithNamespace(null, "circle");
        Root.Append(circle, other);
        Assert.Equal([circle], Root.FindElementsByTagName("s:circle"));
        Assert.Equal([other], Root.FindElementsByTagName("circle"));
        Assert.Empty(Root.FindElementsByTagName("CIRCLE"));
        Assert.Equal([circle, other], Root.FindElementsByTagNameWithNamespace("*", "circle"));
        Assert.Equal([other], Root.FindElementsByTagNameWithNamespace("", "*"));
        Assert.Equal([circle], Root.FindElementsByTagNameWithNamespace("http://www.w3.org/2000/svg", "*"));
    }

    [Fact]
    public void ElementsAreFoundByTheirClasses()
    {
        var paragraph = _sample.Find(HtmlTag.P);
        paragraph.ClassName = "a B";
        _sample.Find(HtmlTag.I).ClassName = "a";
        Assert.Equal(2, Root.FindElementsByClassName(" a ").Count);
        Assert.Equal([paragraph], Root.FindElementsByClassName("B a"));
        var lowercase = Root.FindElementsByClassName("b");
        Assert.Empty(lowercase);
        Assert.Empty(Root.FindElementsByClassName(" "));

        var quirks = new Document { Mode = DocumentMode.Quirks };
        quirks.AdoptNode(Root);
        Assert.Equal([paragraph], lowercase);
        paragraph.ClassName = "é";
        Assert.Empty(Root.FindElementsByClassName("É"));
    }

    [Fact]
    public void ADocumentHasCollectionsOfItsElements()
    {
        var document = _sample.Document;
        document.AppendChild(Root);
        var link = document.CreateElement("a");
        var form = document.CreateElement("form");
        var image = document.CreateElement("img");
        Root.Append(link, form, image, document.CreateElement("script"), document.CreateElement("embed"));
        Assert.Empty(document.Links);
        Assert.Empty(document.Anchors);
        link.SetAttribute("href", "x");
        link.SetAttribute("name", "n");
        Assert.Equal([link], document.Links);
        Assert.Equal([link], document.Anchors);
        Assert.Equal([form], document.Forms);
        Assert.Equal([image], document.Images);
        Assert.Single(document.Scripts);
        Assert.Single(document.Embeds);
        Assert.Empty(document.Applets);
        Assert.Equal([link], document.FindElementsByName("n"));
        Assert.Same(link, document.Links.FindByName("n"));
        Assert.Null(document.Links.FindByName(""));

        image.Id = "n";
        _sample.Find(HtmlTag.P).SetAttribute("name", "n");
        Assert.Equal([link, image], document.All.FindAllByName("n"));
        Assert.Same(Root, document.All[0]);
    }

    [Fact]
    public void AnElementIsFoundByItsId()
    {
        var document = _sample.Document;
        document.AppendChild(Root);
        Assert.Null(document.FindElementById("x"));
        var paragraph = _sample.Find(HtmlTag.P);
        var italic = _sample.Find(HtmlTag.I);
        italic.Id = "x";
        Assert.Same(italic, document.FindElementById("x"));

        // The first one in the tree counts.
        paragraph.Id = "x";
        Assert.Same(paragraph, document.FindElementById("x"));
        paragraph.Id = "y";
        Assert.Same(italic, document.FindElementById("x"));
        Assert.Same(paragraph, document.FindElementById("y"));

        italic.Remove();
        Assert.Null(document.FindElementById("x"));
        paragraph.AppendChild(italic);
        Assert.Same(italic, document.FindElementById("x"));
        Root.ReplaceChildren();
        Assert.Null(document.FindElementById("x"));
        Assert.Null(document.FindElementById(""));
    }

    [Fact]
    public void AShadowTreeHasItsOwnIds()
    {
        var document = _sample.Document;
        document.AppendChild(Root);
        var shadowRoot = Root.AttachShadowUnchecked(new ShadowRootOptions(ShadowRootMode.Open), false);
        var inner = shadowRoot.AppendChild(document.CreateElement("p"));
        inner.Id = "x";
        Assert.Null(document.FindElementById("x"));
        Assert.Same(inner, shadowRoot.FindElementById("x"));

        // The index moves to the new document together with the shadow root.
        var target = new Document();
        target.AdoptNode(Root);
        inner.Id = "y";
        Assert.Null(shadowRoot.FindElementById("x"));
        Assert.Same(inner, shadowRoot.FindElementById("y"));

        var fragment = document.CreateFragment();
        fragment.AppendChild(document.CreateElement("p")).Id = "z";
        Assert.Same(fragment.FirstChild, fragment.FindElementById("z"));
    }
}
