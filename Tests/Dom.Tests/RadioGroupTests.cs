using System.Linq;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class RadioGroupTests
{
    // Each expected text contains the IDs of the buttons that are on.
    [Theory]
    [InlineData("<input type=radio name=n id=a checked><input type=radio name=n id=b checked>", "b")]
    [InlineData("<input type=radio name=n id=a checked><input type=radio name=m id=b checked>", "a b")]
    [InlineData("<input type=radio name=n id=a checked><input type=radio name=N id=b checked>", "a b")]
    [InlineData("<input type=radio id=a checked><input type=radio id=b checked>", "a b")]
    [InlineData("<input type=radio name=n id=a checked><form><input type=radio name=n id=b checked></form>", "a b")]
    [InlineData("<form id=f></form><input type=radio name=n id=a checked form=f><input type=radio name=n id=b checked>", "a b")]
    [InlineData("<input type=radio name=n id=a checked><input type=checkbox name=n id=b checked>", "a b")]
    public void OnlyOneButtonOfAGroupIsOn(string markup, string expected)
    {
        Assert.Equal(expected, GetChecked(new Page(markup)));
    }

    [Fact]
    public void TurningAButtonOnTurnsOffTheOthers()
    {
        var page = new Page("<input type=radio name=n id=a checked><input type=radio name=n id=b><input type=radio name=m id=c checked>");
        page.FindElement<InputElement>("b").IsChecked = true;
        Assert.Equal("b c", GetChecked(page));
        page.FindElement<InputElement>("c").NameAttribute = "n";
        Assert.Equal("c", GetChecked(page));
        page.FindElement<InputElement>("c").IsChecked = false;
        Assert.Equal("", GetChecked(page));
    }

    [Fact]
    public void ANewButtonWins()
    {
        var page = new Page("<p id=x><input type=radio name=n id=a checked></p>");
        var button = (InputElement)page.Document.CreateElement(HtmlTag.Input);
        button.Id = "b";
        button.Type = "radio";
        button.NameAttribute = "n";
        button.IsCheckedByDefault = true;
        page.FindElement().Prepend(button);
        Assert.Equal("b", GetChecked(page));
        button.Remove();
        page.FindElement<InputElement>("a").IsChecked = true;
        Assert.True(button.IsChecked);
        page.FindElement().AppendChild(button);
        Assert.Equal("b", GetChecked(page));
    }

    [Fact]
    public void AnotherTypeOrFormChangesTheGroup()
    {
        var page = new Page("<form id=f></form><input type=radio name=n id=a checked form=f><input type=radio name=n id=b checked><input type=checkbox name=n id=c checked>");
        page.FindElement<InputElement>("c").Type = "radio";
        Assert.Equal("a c", GetChecked(page));
        page.FindElement("a").RemoveAttribute("form");
        Assert.Equal("a", GetChecked(page));
    }

    [Fact]
    public void AResetReturnsToTheMarkup()
    {
        var page = new Page("<form id=f><input type=radio name=n id=a checked><input type=radio name=n id=b><input type=checkbox id=c checked></form>");
        page.FindElement<InputElement>("b").IsChecked = true;
        page.FindElement<InputElement>("c").IsChecked = false;
        page.FindElement<FormElement>("f").Reset();
        Assert.Equal("a c", GetChecked(page));
    }

    [Fact]
    public void AFormFindsItsGroups()
    {
        var page = new Page("<form id=f><input type=radio name=n id=a value=1><input type=radio name=n id=b value=2><input name=t id=c></form>");
        var elements = page.FindElement<FormElement>("f").Elements;
        var group = elements.FindGroupByName("n");
        Assert.Equal(2, group.Count);
        Assert.Equal("", group.Value);
        group.Value = "2";
        Assert.Equal("b", GetChecked(page));
        Assert.Equal("2", group.Value);
        group.Value = "3";
        Assert.Equal("2", group.Value);
        page.FindElement("a").Remove();
        Assert.Single(group);
        Assert.Same(page.FindElement("c"), elements.FindByName("t"));
        Assert.Empty(elements.FindGroupByName("unknown"));
    }

    private static string GetChecked(Page page)
    {
        var buttons = page.Document.FindElementsByTagName("input").Where(element => element is InputElement { IsChecked: true });
        return string.Join(' ', buttons.Select(button => button.Id));
    }
}
