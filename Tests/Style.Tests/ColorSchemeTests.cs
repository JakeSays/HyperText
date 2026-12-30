using HyperText.Dom;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class ColorSchemeTests
{
    private const string LightText = "rgb(0, 0, 0)";
    private const string DarkText = "rgb(255, 255, 255)";

    [Theory]
    [InlineData("light dark", true, DarkText)]
    [InlineData("light dark", false, LightText)]
    [InlineData(" DARK ", false, DarkText)]
    [InlineData("light", true, LightText)]
    [InlineData("normal", true, LightText)]
    [InlineData("light, dark", true, LightText)]
    public void MetaElementAnnouncesDesign(string content, bool isDark, string expected)
    {
        using var document = Create($"<meta name=Color-Scheme content='{content}'><p id=t>x", isDark);
        Assert.Equal(expected, document.GetValue("t", "color"));
    }

    // The first valid element counts, and the property is more important.
    [Theory]
    [InlineData("<meta name=color-scheme content='1'><meta name=color-scheme content=dark><meta name=color-scheme content=light>", DarkText)]
    [InlineData("<meta name=color-scheme content=dark><style>:root{color-scheme:light}</style>", LightText)]
    [InlineData("<meta name=color-scheme content=dark><style>:root{color-scheme:normal}</style>", DarkText)]
    [InlineData("<meta name=supported-color-schemes content=dark>", LightText)]
    public void ElementsHaveOrder(string head, string expected)
    {
        using var document = Create(head + "<p id=t>x", true);
        Assert.Equal(expected, document.GetValue("t", "color"));
    }

    [Fact]
    public void ChangedElementChangesColors()
    {
        using var document = Create("<meta id=m name=color-scheme content=light><p id=t>x", true);
        Assert.Equal(LightText, document.GetValue("t", "color"));

        document.Find("m").SetAttribute(HtmlAttribute.Content, "light dark");
        document.Update();
        Assert.Equal(DarkText, document.GetValue("t", "color"));

        document.Find("m").Remove();
        document.Update();
        Assert.Equal(LightText, document.GetValue("t", "color"));
    }

    [Theory]
    [InlineData("<style>@media (prefers-color-scheme:dark){p{color:red}}</style>", true)]
    [InlineData("<style>@media (min-width:1px){p{color:red}}</style>", false)]
    [InlineData("", false)]
    public void EngineFindsRulesForDarkApplications(string head, bool expected)
    {
        using var lightDocument = Create(head + "<p id=t>x", false);
        Assert.Equal(expected, lightDocument.Engine.DependsOnColorScheme());
        using var darkDocument = Create(head + "<p id=t>x", true);
        Assert.Equal(expected, darkDocument.Engine.DependsOnColorScheme());
    }

    private static StyledDocument Create(string html, bool isDark)
    {
        return new StyledDocument("<!DOCTYPE html>" + html, environment: new StyleEnvironment(new MediaEnvironment(isDark: isDark)));
    }
}
