using Xunit;

namespace HyperText.Dom.Tests;

public sealed class DirectionTests
{
    [Theory]
    [InlineData("<p id=x>\u05D0</p>", false)]
    [InlineData("<p id=x dir=rtl></p>", true)]
    [InlineData("<div dir=RTL><p id=x></p></div>", true)]
    [InlineData("<div dir=rtl><p id=x dir=ltr></p></div>", false)]
    [InlineData("<div dir=rtl><p id=x dir=unknown></p></div>", true)]
    [InlineData("<p id=x dir=auto>1 \u05D0a</p>", true)]
    [InlineData("<p id=x dir=auto>1 a\u05D0</p>", false)]
    [InlineData("<p id=x dir=auto><b>\u0627</b></p>", true)]
    [InlineData("<p id=x dir=auto><bdi>\u05D0</bdi>a</p>", false)]
    [InlineData("<p id=x dir=auto><b dir=ltr>a</b>\u05D0</p>", true)]
    [InlineData("<p id=x dir=auto><script>a</script>\u05D0</p>", true)]
    [InlineData("<div dir=rtl><p id=x dir=auto>1</p></div>", false)]
    [InlineData("<bdi id=x>\u05D0</bdi>", true)]
    [InlineData("<input id=x dir=auto value=\u05D0>", true)]
    [InlineData("<textarea id=x dir=auto>\u05D0</textarea>", true)]
    [InlineData("<div dir=rtl><input id=x type=tel></div>", false)]
    [InlineData("<div dir=rtl><input id=x type=text></div>", true)]
    public void TheDirectionComesFromTheMarkupOrTheText(string markup, bool expected)
    {
        Assert.Equal(expected, DirectionRules.IsRightToLeft(new Page(markup).FindElement()));
    }

    // The text of a slot comes from the host, but the slot belongs to the shadow tree.
    [Fact]
    public void AShadowTreeInheritsFromItsHost()
    {
        var page = new Page("<div id=x dir=rtl><template shadowrootmode=open><b><slot dir=auto></slot></b></template>a</div>");
        var inner = page.FindElement().ShadowRoot!.FirstElementChild!;
        Assert.True(DirectionRules.IsRightToLeft(inner));
        Assert.False(DirectionRules.IsRightToLeft(inner.FirstElementChild!));
    }
}
