using System;
using System.Text;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

// The properties that show an attribute. The generator creates them, so one example for each kind is enough.
public sealed class ElementPropertyTests
{
    private readonly Document _document = new();

    [Theory]
    [InlineData("div", typeof(DivElement))]
    [InlineData("listing", typeof(PreformattedElement))]
    [InlineData("h3", typeof(HeadingElement))]
    [InlineData("section", typeof(HtmlElement))]
    [InlineData("my-element", typeof(HtmlElement))]
    [InlineData("blink", typeof(UnknownElement))]
    [InlineData("image", typeof(UnknownElement))]
    [InlineData("tfoot", typeof(TableSectionElement))]
    public void EachTagHasAClass(string tag, Type expected)
    {
        Assert.IsType(expected, _document.CreateElement(tag));
        Assert.IsType<Element>(_document.CreateElementWithNamespace("http://example.com/", tag));
    }

    [Fact]
    public void EveryKnownTagCanBeCreated()
    {
        foreach (var tag in Enum.GetValues<HtmlTag>())
        {
            if (tag is not HtmlTag.Unknown)
            {
                Assert.IsType<HtmlElement>(_document.CreateElement(tag), false);
            }
        }
    }

    [Fact]
    public void ATextIsEmptyWithoutTheAttribute()
    {
        var element = Create<HtmlElement>("p");
        Assert.Equal("", element.Title);
        element.Title = "a";
        Assert.Equal("a", element.GetAttribute("title"));

        Assert.Null(element.AriaLabel);
        element.AriaLabel = "b";
        Assert.Equal("b", element.GetAttribute("aria-label"));
        element.AriaLabel = null;
        Assert.False(element.HasAttribute("aria-label"));
    }

    [Fact]
    public void AFlagIsThePresenceOfTheAttribute()
    {
        var input = Create<InputElement>("input");
        Assert.False(input.IsDisabled);
        input.SetAttribute("disabled", "false");
        Assert.True(input.IsDisabled);
        input.IsDisabled = false;
        Assert.False(input.HasAttribute("disabled"));
        input.IsDisabled = true;
        Assert.Equal("", input.GetAttribute("disabled"));
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData("x", 1)]
    [InlineData("-5", -5)]
    [InlineData("2147483648", 1)]
    [InlineData("-2147483648", int.MinValue)]
    public void AnIntegerHasADefault(string? value, int expected)
    {
        Assert.Equal(expected, Create<OrderedListElement>("ol", "start", value).Start);
    }

    [Theory]
    [InlineData(null, 6)]
    [InlineData("-1", 6)]
    [InlineData("0", 0)]
    [InlineData("2147483648", 6)]
    public void SomeIntegersAreNeverNegative(string? value, int expected)
    {
        var marquee = Create<MarqueeElement>("marquee", "scrollamount", value);
        Assert.Equal(expected, marquee.ScrollAmount);
        marquee.ScrollAmount = -1;
        Assert.Equal("6", marquee.GetAttribute("scrollamount"));
    }

    [Theory]
    [InlineData(null, 1, 1)]
    [InlineData("-1", 1, 1)]
    [InlineData("0", 1, 0)]
    [InlineData("1001", 1000, 1001)]
    [InlineData("99999999999", 1000, 65534)]
    public void SomeIntegersHaveLimits(string? value, int expectedColumnSpan, int expectedRowSpan)
    {
        Assert.Equal(expectedColumnSpan, Create<TableCellElement>("td", "colspan", value).ColumnSpan);
        var cell = Create<TableCellElement>("td", "rowspan", value);
        Assert.Equal(expectedRowSpan, cell.RowSpan);
        cell.RowSpan = 100000;
        Assert.Equal("100000", cell.GetAttribute("rowspan"));
    }

    [Fact]
    public void ALengthMustNotBeNegative()
    {
        var input = Create<InputElement>("input");
        Assert.Equal(-1, input.MaximumLength);
        input.MaximumLength = 5;
        Assert.Equal(5, input.MaximumLength);
        Assert.Equal(DomErrorKind.IndexSize, Assert.Throws<DomException>(() => input.MaximumLength = -1).Kind);
    }

    [Fact]
    public void ASizeIsAlwaysPositive()
    {
        var area = Create<TextAreaElement>("textarea", "rows", "0");
        Assert.Equal(2, area.Rows);
        area.Rows = 7;
        Assert.Equal(7, area.Rows);
        area.Rows = 0;
        Assert.Equal("2", area.GetAttribute("rows"));
    }

    [Fact]
    public void AMaximumIsAlwaysPositive()
    {
        var progress = Create<ProgressElement>("progress", "max", "-1");
        Assert.Equal(1, progress.Maximum);
        progress.Maximum = 2.5;
        Assert.Equal("2.5", progress.GetAttribute("max"));
        progress.Maximum = 0;
        Assert.Equal(2.5, progress.Maximum);
        Assert.Throws<ArgumentOutOfRangeException>(() => progress.Maximum = double.NaN);
    }

    [Fact]
    public void AnAddressIsAbsolute()
    {
        var image = Create<ImageElement>("img");
        Assert.Equal("", image.Source);
        image.Source = " a b.png ";
        Assert.Equal(" a b.png ", image.Source);
        _document.Address = "https://example.com/x/y";
        Assert.Equal("https://example.com/x/a%20b.png", image.Source);
        image.Source = "cid:1@example.com";
        Assert.Equal("cid:1@example.com", image.Source);
        image.Source = "https://[";
        Assert.Equal("https://[", image.Source);
        image.Source = "?é";
        Assert.Equal("https://example.com/x/y?%C3%A9", image.Source);
        _document.Encoding = Encoding.Latin1;
        Assert.Equal("https://example.com/x/y?%E9", image.Source);
    }

    [Theory]
    [InlineData(null, "eager", null, "")]
    [InlineData("LAZY", "lazy", "anonymous", "")]
    [InlineData("", "eager", "anonymous", "")]
    [InlineData("use-CREDENTIALS", "eager", "use-credentials", "")]
    [InlineData("origin", "eager", "anonymous", "origin")]
    public void OnlyKnownKeywordsCount(string? value, string expectedLoading, string? expectedOrigin, string expectedPolicy)
    {
        Assert.Equal(expectedLoading, Create<ImageElement>("img", "loading", value).Loading);
        Assert.Equal(expectedOrigin, Create<ImageElement>("img", "crossorigin", value).CrossOrigin);
        Assert.Equal(expectedPolicy, Create<ImageElement>("img", "referrerpolicy", value).ReferrerPolicy);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "auto")]
    [InlineData("Hint", "hint")]
    [InlineData("x", "manual")]
    public void AnEmptyKeywordCanHaveItsOwnMeaning(string? value, string? expected)
    {
        var element = Create<HtmlElement>("div", "popover", value);
        Assert.Equal(expected, element.Popover);
        element.Popover = null;
        Assert.False(element.HasAttribute("popover"));
    }

    [Fact]
    public void AListOfWordsKnowsTheSupportedOnes()
    {
        var link = Create<LinkElement>("link", "rel", "stylesheet x");
        Assert.True(link.RelationList.Contains("x"));
        Assert.True(link.RelationList.Supports("StyleSheet"));
        Assert.False(link.RelationList.Supports("noopener"));
        Assert.True(Create<AnchorElement>("a").RelationList.Supports("noopener"));
        Assert.Throws<NotSupportedException>(() => link.Sizes.Supports("any"));
    }

    [Fact]
    public void AnIdRefersToAnElementOfTheSameTree()
    {
        var root = Create<DivElement>("div", "id", "root");
        var button = root.AppendChild(Create<ButtonElement>("button", "commandfor", "target"));
        Assert.Null(button.CommandForElement);
        var target = root.AppendChild(Create<DivElement>("div", "id", "target"));
        Assert.Same(target, button.CommandForElement);
        button.SetAttribute("commandfor", "root");
        Assert.Same(root, button.CommandForElement);
        button.SetAttribute("aria-controls", "target missing root target");
        Assert.Equal<Element>([target, root, target], button.AriaControlsElements!.Value);
        button.CommandForElement = null;
        button.AriaControlsElements = null;
        Assert.False(button.HasAttributes);
        Assert.Null(button.AriaControlsElements);
    }

    [Fact]
    public void CodeCanConnectElementsWithoutIds()
    {
        var root = Create<DivElement>("div");
        var input = root.AppendChild(Create<InputElement>("input"));
        var first = root.AppendChild(Create<LabelElement>("label"));
        var second = root.AppendChild(Create<LabelElement>("label"));
        input.AriaLabelledByElements = [first, second];
        Assert.Equal("", input.GetAttribute("aria-labelledby"));
        Assert.Equal<Element>([first, second], input.AriaLabelledByElements!.Value);

        // Only elements of the same tree count, as long as they are there.
        first.Remove();
        Assert.Equal<Element>([second], input.AriaLabelledByElements!.Value);
        root.AppendChild(first);
        Assert.Equal<Element>([first, second], input.AriaLabelledByElements!.Value);
        input.AriaActiveDescendantElement = second;
        second.Remove();
        Assert.Null(input.AriaActiveDescendantElement);

        // The next change of the attribute ends the connection.
        input.SetAttribute("aria-labelledby", "");
        Assert.True(input.AriaLabelledByElements!.Value.IsEmpty);
    }

    [Fact]
    public void AReferenceCanLeaveAShadowTreeButNotEnterOne()
    {
        var host = Create<DivElement>("div");
        var wrapper = Create<DivElement>("div");
        wrapper.AppendChild(host);
        var outer = wrapper.AppendChild(Create<LabelElement>("label"));
        var shadowRoot = host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open));
        var inner = shadowRoot.AppendChild(Create<InputElement>("input"));
        inner.AriaDetailsElements = [outer];
        Assert.Equal<Element>([outer], inner.AriaDetailsElements!.Value);
        outer.AriaDetailsElements = [inner];
        Assert.True(outer.AriaDetailsElements!.Value.IsEmpty);
    }

    [Fact]
    public void TheAddressOfALinkHasParts()
    {
        _document.Address = "https://user:secret@example.com:8080/a?b#c";
        var link = Create<AnchorElement>("a");
        Assert.Equal("", link.Href);
        Assert.Equal(":", link.Protocol);
        Assert.Equal("", link.Host);
        link.Host = "x";
        Assert.False(link.HasAttributes);

        link.Href = "";
        Assert.Equal("https://user:secret@example.com:8080/a?b", link.Href);
        Assert.Equal("https://example.com:8080", link.Origin);
        Assert.Equal("https:", link.Protocol);
        Assert.Equal("user", link.UserName);
        Assert.Equal("secret", link.Password);
        Assert.Equal("example.com:8080", link.Host);
        Assert.Equal("example.com", link.HostName);
        Assert.Equal("8080", link.Port);
        Assert.Equal("/a", link.PathName);
        Assert.Equal("?b", link.Search);
        Assert.Equal("", link.Hash);

        link.Protocol = "http";
        link.UserName = "";
        link.Password = "";
        link.HostName = "example.org";
        link.Port = "";
        link.PathName = "x y";
        link.Search = "z";
        link.Hash = "end";
        Assert.Equal("http://example.org/x%20y?z#end", link.GetAttribute("href"));
    }

    private TElement Create<TElement>(string tag, string? attribute = null, string? value = null)
        where TElement : Element
    {
        var element = Assert.IsType<TElement>(_document.CreateElement(tag), false);
        if (attribute is not null && value is not null)
        {
            element.SetAttribute(attribute, value);
        }

        return element;
    }
}
