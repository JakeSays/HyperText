using System;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class AttributeSetTests
{
    private const int LongerThanShared = 5000;

    private readonly Document _document = new();

    [Fact]
    public void EqualAttributesShareOneSet()
    {
        var first = _document.GetSharedAttributes([Create("class", "a"), Create("data-id", "1")]);
        var second = _document.GetSharedAttributes([Create("class", "a"), Create("data-id", "1")]);
        Assert.Same(first, second);
    }

    [Fact]
    public void DifferentAttributesDoNotShareASet()
    {
        var original = _document.GetSharedAttributes([Create("class", "a"), Create("title", "b")]);
        var otherValue = _document.GetSharedAttributes([Create("class", "a"), Create("title", "c")]);
        var otherAttribute = _document.GetSharedAttributes([Create("class", "a"), Create("alt", "b")]);
        var shorter = _document.GetSharedAttributes([Create("class", "a")]);
        // The order matters, because it has to survive when the tree is turned into HTML again.
        var otherOrder = _document.GetSharedAttributes([Create("title", "b"), Create("class", "a")]);
        Assert.NotSame(original, otherValue);
        Assert.NotSame(original, otherAttribute);
        Assert.NotSame(original, shorter);
        Assert.NotSame(original, otherOrder);
        Assert.Equal("title", otherOrder.Entries[0].Name.LocalName);
    }

    [Fact]
    public void AVeryLongSetIsNotShared()
    {
        var value = new string('x', LongerThanShared);
        var first = _document.GetSharedAttributes([Create("style", value)]);
        var second = _document.GetSharedAttributes([Create("style", value)]);
        Assert.NotSame(first, second);
        Assert.Equal(value, first.GetValue(HtmlAttribute.Style));
    }

    [Fact]
    public void NoAttributesGiveTheEmptySet()
    {
        Assert.Same(AttributeSet.Empty, _document.GetSharedAttributes([]));
        Assert.Null(AttributeSet.Empty.Id);
        Assert.Empty(AttributeSet.Empty.Classes);
        Assert.Null(AttributeSet.Empty.GetValue(HtmlAttribute.Href));
    }

    [Theory]
    [InlineData("", new string[0])]
    [InlineData(" \t\n\f\r ", new string[0])]
    [InlineData("one", new[] { "one" })]
    [InlineData("  one\ttwo\nthree\ffour\rfive  ", new[] { "one", "two", "three", "four", "five" })]
    [InlineData("a\u00A0b", new[] { "a\u00A0b" })]
    public void ClassesAreSplitAtWhiteSpace(string value, string[] expected)
    {
        var attributes = _document.GetSharedAttributes([Create("class", value)]);
        Assert.Equal(expected, attributes.Classes);
    }

    [Theory]
    [InlineData("top", "top")]
    [InlineData(" top ", " top ")]
    [InlineData("", null)]
    public void TheIdIsKeptAsItIs(string value, string? expected)
    {
        var attributes = _document.GetSharedAttributes([Create("id", value)]);
        Assert.Equal(expected, attributes.Id);
        Assert.Equal(value, attributes.GetValue(HtmlAttribute.Id));
    }

    [Fact]
    public void AnAttributeInANamespaceIsNotAnHtmlAttribute()
    {
        var attributes = _document.GetSharedAttributes([new ElementAttribute(ForeignAttributeNames.XLinkHref, "#a")]);
        Assert.Null(attributes.GetValue(HtmlAttribute.Href));
        Assert.Null(attributes.GetValue(HtmlAttributeNames.Href));
        Assert.Equal("#a", attributes.GetValue(ForeignAttributeNames.XLinkHref));
    }

    [Fact]
    public void AnUnknownAttributeIsFoundByItsNameObject()
    {
        var attributes = _document.GetSharedAttributes([Create("data-a", "1"), Create("data-b", "2")]);
        var name = _document.GetAttributeName("data-b");
        Assert.Equal("2", attributes.GetValue(name));
        Assert.Throws<ArgumentOutOfRangeException>(() => attributes.GetValue(HtmlAttribute.Unknown));
    }

    [Fact]
    public void AChangeLeavesTheOriginalSetAsItWas()
    {
        var original = _document.GetSharedAttributes([Create("class", "a"), Create("title", "b")]);

        var replaced = original.SetValue(HtmlAttributeNames.Class, "c d");
        Assert.Equal(["c", "d"], replaced.Classes);
        Assert.Equal("class", replaced.Entries[0].Name.LocalName);

        var extended = original.SetValue(HtmlAttributeNames.Id, "top");
        Assert.Equal("top", extended.Id);
        Assert.Equal(3, extended.Entries.Length);

        var reduced = original.Remove(HtmlAttributeNames.Class);
        Assert.Empty(reduced.Classes);
        Assert.Single(reduced.Entries);

        Assert.Same(original, original.Remove(HtmlAttributeNames.Id));
        Assert.Equal(["a"], original.Classes);
        Assert.Equal(2, original.Entries.Length);
    }

    [Fact]
    public void EqualTextSharesOneString()
    {
        const string Source = "\n    <td>\n    ";
        var first = _document.GetSharedString(Source.AsSpan(0, 5));
        var second = _document.GetSharedString(Source.AsSpan(9));
        Assert.Equal("\n    ", first);
        Assert.Same(first, second);
        Assert.Same("", _document.GetSharedString(""));

        var text = new string('x', LongerThanShared);
        Assert.Equal(text, _document.GetSharedString(text));
        Assert.NotSame(_document.GetSharedString(text), _document.GetSharedString(text));
    }

    private ElementAttribute Create(string name, string value)
    {
        var attributeName = _document.GetAttributeName(name);
        return new ElementAttribute(attributeName, value);
    }
}
