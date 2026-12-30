using System;
using System.Linq;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class AttributeTests
{
    private const string Svg = "http://www.w3.org/2000/svg";
    private const string Link = "http://www.w3.org/1999/xlink";

    private readonly Document _document = new();

    [Fact]
    public void HtmlIgnoresTheCaseOfNames()
    {
        var element = _document.CreateElement("DIV");
        Assert.Equal("DIV", element.NodeName);
        Assert.Equal(HtmlTag.Div, element.Tag);
        element.SetAttribute("Title", "a");
        Assert.Equal("a", element.GetAttribute("TITLE"));
        Assert.Equal("a", element.GetAttribute(HtmlAttribute.Title));
        Assert.True(element.HasAttribute("title"));
        element.RemoveAttribute("tITLE");
        Assert.False(element.HasAttributes);
    }

    [Fact]
    public void OtherElementsKeepTheCaseOfNames()
    {
        var circle = _document.CreateElementWithNamespace(Svg, "svg:Circle");
        Assert.Equal("svg:Circle", circle.NodeName);
        circle.SetAttribute("viewBox", "a");
        Assert.Null(circle.GetAttribute("viewbox"));

        var xml = new Document(DocumentFormat.Xml);
        var element = xml.CreateElement("Div");
        Assert.Equal("Div", element.NodeName);
        Assert.Equal(HtmlTag.Unknown, element.Tag);
        Assert.Equal("div", xml.CreateElement("div").NodeName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a b")]
    [InlineData("a=b")]
    [InlineData("a>")]
    [InlineData("a/b")]
    public void InvalidNamesLeadToErrors(string name)
    {
        var element = _document.CreateElement("p");
        CheckError(DomErrorKind.InvalidCharacter, () => element.SetAttribute(name, ""));
        CheckError(DomErrorKind.InvalidCharacter, () => element.ToggleAttribute(name));
        CheckError(DomErrorKind.InvalidCharacter, () => _document.CreateAttribute(name));
    }

    [Theory]
    [InlineData(null, "a:b")]
    [InlineData("urn:x", "xml:b")]
    [InlineData("urn:x", "xmlns")]
    [InlineData("urn:x", "xmlns:b")]
    [InlineData("http://www.w3.org/2000/xmlns/", "b")]
    public void ANamespaceMustFitThePrefix(string? address, string name)
    {
        var element = _document.CreateElement("p");
        CheckError(DomErrorKind.Namespace, () => element.SetAttributeWithNamespace(address, name, ""));
        CheckError(DomErrorKind.Namespace, () => _document.CreateElementWithNamespace(address, name));
    }

    [Fact]
    public void AnAttributeBelongsToItsNamespace()
    {
        var element = _document.CreateElementWithNamespace(Svg, "a");
        element.SetAttribute("href", "1");
        element.SetAttributeWithNamespace(Link, "xlink:href", "2");
        Assert.Equal("1", element.GetAttribute("href"));
        Assert.Equal("2", element.GetAttribute("xlink:href"));
        Assert.Equal("1", element.GetAttributeWithNamespace("", "href"));
        Assert.Equal("2", element.GetAttributeWithNamespace(Link, "href"));

        // The attribute keeps its first prefix.
        element.SetAttributeWithNamespace(Link, "other:href", "3");
        Assert.Equal("3", element.GetAttribute("xlink:href"));
        element.RemoveAttributeWithNamespace(Link, "href");
        Assert.False(element.HasAttributeWithNamespace(Link, "href"));
        Assert.True(element.HasAttribute("href"));
    }

    [Fact]
    public void AnAttributeIsToggled()
    {
        var element = _document.CreateElement("input");
        Assert.True(element.ToggleAttribute("disabled"));
        Assert.Equal("", element.GetAttribute("disabled"));
        Assert.True(element.ToggleAttribute("disabled", true));
        Assert.False(element.ToggleAttribute("disabled"));
        Assert.False(element.ToggleAttribute("disabled", false));
        Assert.False(element.HasAttribute(HtmlAttribute.Disabled));
    }

    [Fact]
    public void AnAttributeNodeIsConnectedWithItsElement()
    {
        var element = _document.CreateElement("p");
        element.SetAttribute("id", "a");
        var node = element.GetAttributeNode("ID")!;
        Assert.Same(node, element.AttributeNodes[0]);
        Assert.Same(node, element.AttributeNodes["id"]);
        Assert.Same(element, node.OwnerElement);
        node.Value = "b";
        Assert.Equal("b", element.Id);
        element.Id = "c";
        Assert.Equal("c", node.NodeValue);

        element.RemoveAttribute("id");
        Assert.Null(node.OwnerElement);
        Assert.Equal("c", node.Value);
        node.Value = "d";
        Assert.False(element.HasAttribute("id"));
        Assert.Null(element.SetAttributeNode(node));
        Assert.Equal("d", element.Id);
    }

    [Fact]
    public void AnAttributeNodeBelongsToOneElement()
    {
        var first = _document.CreateElement("p");
        var second = _document.CreateElement("p");
        first.SetAttribute("class", "a");
        second.SetAttribute("class", "b");
        var firstNode = first.GetAttributeNode("class")!;
        CheckError(DomErrorKind.AttributeInUse, () => second.SetAttributeNode(firstNode));
        CheckError(DomErrorKind.NotFound, () => second.RemoveAttributeNode(firstNode));
        CheckError(DomErrorKind.NotFound, () => second.AttributeNodes.Remove("id"));

        Assert.Same(firstNode, first.RemoveAttributeNode(firstNode));
        var formerNode = second.SetAttributeNode(firstNode)!;
        Assert.Equal("b", formerNode.Value);
        Assert.Null(formerNode.OwnerElement);
        Assert.Equal("a", second.ClassName);
        Assert.Equal(["class"], second.AttributeNodes.Select(node => node.NodeName));
    }

    [Fact]
    public void AttributeNodesFollowTheirElementToAnotherDocument()
    {
        var element = _document.CreateElement("p");
        element.SetAttribute("id", "a");
        var node = element.GetAttributeNode("id")!;
        var target = new Document();
        target.AdoptNode(element);
        Assert.Same(target, node.Document);
    }

    [Fact]
    public void WordsAreChangedThroughTheList()
    {
        var element = _document.CreateElement("p");
        var words = element.ClassList;
        Assert.Empty(words);
        words.Remove("a");
        Assert.False(element.HasAttribute("class"));

        element.ClassName = " a  b\ta ";
        Assert.Equal(["a", "b"], words);
        Assert.Equal(2, words.Count);
        Assert.Equal("b", words[1]);
        Assert.Null(words[2]);
        words.Add("c", "a");
        Assert.Equal("a b c", element.ClassName);
        words.Remove("b", "x");
        Assert.Equal("a c", words.Value);
        Assert.True(words.Toggle("d"));
        Assert.False(words.Toggle("a"));
        Assert.True(words.Toggle("c", true));
        Assert.False(words.Toggle("x", false));
        Assert.Equal("c d", element.ClassName);
        Assert.True(words.Contains("c"));
        Assert.False(words.Contains("C"));
    }

    [Theory]
    [InlineData("a b c", "b", "x", "a x c", true)]
    [InlineData("a b c", "a", "c", "c b", true)]
    [InlineData("a b c", "c", "a", "a b", true)]
    [InlineData("a b c", "b", "b", "a b c", true)]
    [InlineData("a b c", "x", "y", "a b c", false)]
    public void AWordIsReplaced(string before, string token, string newToken, string after, bool isReplaced)
    {
        var element = _document.CreateElement("p");
        element.ClassName = before;
        Assert.Equal(isReplaced, element.ClassList.Replace(token, newToken));
        Assert.Equal(after, element.ClassName);
    }

    [Fact]
    public void InvalidWordsLeadToErrors()
    {
        var words = _document.CreateElement("p").ClassList;
        CheckError(DomErrorKind.Syntax, () => words.Add(""));
        CheckError(DomErrorKind.InvalidCharacter, () => words.Add("a b", ""));
        CheckError(DomErrorKind.Syntax, () => words.Replace("a b", ""));
        CheckError(DomErrorKind.InvalidCharacter, () => words.Toggle("\n"));
        Assert.Throws<NotSupportedException>(() => words.Supports("a"));
    }

    [Fact]
    public void DataAttributesHaveShortNames()
    {
        var element = _document.CreateElement("p");
        element.SetAttribute("data-item-count", "1");
        element.SetAttribute("data-", "2");
        element.SetAttribute("title", "3");
        element.DataSet["fooBar"] = "4";
        Assert.Equal("4", element.GetAttribute("data-foo-bar"));
        Assert.Equal("1", element.DataSet["itemCount"]);
        Assert.Null(element.DataSet["item-count"]);
        Assert.Null(element.DataSet["title"]);
        Assert.Equal(["itemCount", "", "fooBar"], element.DataSet.Select(entry => entry.Key));

        element.DataSet["itemCount"] = null;
        Assert.False(element.HasAttribute("data-item-count"));
        Assert.True(element.DataSet.Remove("fooBar"));
        Assert.False(element.DataSet.Remove("fooBar"));
        CheckError(DomErrorKind.Syntax, () => element.DataSet["foo-bar"] = "");
        CheckError(DomErrorKind.InvalidCharacter, () => element.DataSet["a b"] = "");
    }

    [Fact]
    public void PrefixesAreLookedUpInTheTree()
    {
        var root = _document.CreateElementWithNamespace("urn:a", "x:root");
        var child = _document.CreateElementWithNamespace("urn:b", "child");
        root.AppendChild(child);
        root.SetAttributeWithNamespace("http://www.w3.org/2000/xmlns/", "xmlns:y", "urn:c");
        Assert.Equal("urn:a", child.LookupNamespace("x"));
        Assert.Equal("urn:b", child.LookupNamespace(null));
        Assert.Equal("urn:c", child.LookupNamespace("y"));
        Assert.Null(child.LookupNamespace("z"));
        Assert.Equal("x", child.LookupPrefix("urn:a"));
        Assert.Equal("y", child.LookupPrefix("urn:c"));
        Assert.True(child.IsDefaultNamespace("urn:b"));
        Assert.False(child.IsDefaultNamespace("urn:a"));
        Assert.Equal("http://www.w3.org/XML/1998/namespace", child.LookupNamespace("xml"));
    }

    private static void CheckError(DomErrorKind expected, Action action)
    {
        Assert.Equal(expected, Assert.Throws<DomException>(action).Kind);
    }
}
