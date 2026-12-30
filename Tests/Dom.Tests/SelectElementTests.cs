using System;
using System.Linq;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class SelectElementTests
{
    // Each expected text contains the values of the options that are chosen.
    [Theory]
    [InlineData("<select id=x><option>a<option>b</select>", "a")]
    [InlineData("<select id=x><option disabled>a<option>b</select>", "b")]
    [InlineData("<select id=x><optgroup disabled><option>a</optgroup><option>b</select>", "b")]
    [InlineData("<select id=x><option selected>a<option selected>b<option>c</select>", "b")]
    [InlineData("<select id=x multiple><option selected>a<option selected>b<option>c</select>", "a b")]
    [InlineData("<select id=x multiple><option>a</select>", "")]
    [InlineData("<select id=x size=2><option>a</select>", "")]
    [InlineData("<select id=x size=1><option>a</select>", "a")]
    [InlineData("<select id=x size=0><option>a</select>", "a")]
    [InlineData("<select id=x><option disabled selected>a<option>b</select>", "a")]
    [InlineData("<select id=x></select>", "")]
    public void TheMarkupDescribesTheFirstChoice(string markup, string expected)
    {
        Assert.Equal(expected, GetChoice(new Page(markup)));
    }

    [Fact]
    public void AnOptionHasATextAndAValue()
    {
        var page = new Page("<select id=x><option id=y> a  <b>b</b><script>c</script> </option><option id=z value=v label=l>t</select>");
        var first = page.FindElement<OptionElement>("y");
        Assert.Equal("a b", first.Text);
        Assert.Equal("a b", first.Value);
        Assert.Equal("a b", first.Label);
        Assert.Equal(0, first.Index);
        var second = page.FindElement<OptionElement>("z");
        Assert.Equal("v", second.Value);
        Assert.Equal("l", second.Label);
        Assert.Equal(1, second.Index);
        second.Text = "n";
        Assert.Equal("n", second.TextContent);
    }

    [Fact]
    public void ChoosingAnOptionEndsTheChoiceOfTheOthers()
    {
        var page = new Page("<select id=x><option>a<option>b<option>c</select>");
        var select = page.FindElement<SelectElement>();
        select.SelectedIndex = 1;
        Assert.Equal("b", select.Value);
        select[2]!.IsSelected = true;
        Assert.Equal("c", GetChoice(page));
        select[2]!.IsSelected = false;
        Assert.Equal("a", GetChoice(page));
        select.Value = "b";
        Assert.Equal(1, select.SelectedIndex);
        select.Value = "unknown";
        Assert.Equal(-1, select.SelectedIndex);
        Assert.Equal("", select.Value);
        select.SelectedIndex = 0;
        select.SelectedIndex = 17;
        Assert.Equal("", GetChoice(page));
    }

    [Fact]
    public void AListCanHaveSeveralChoices()
    {
        var page = new Page("<select id=x multiple><option>a<option>b<option>c</select>");
        var select = page.FindElement<SelectElement>();
        select[0]!.IsSelected = true;
        select[2]!.IsSelected = true;
        Assert.Equal("a c", GetChoice(page));
        Assert.Equal("select-multiple", select.Type);
        select.IsMultiple = false;
        Assert.Equal("select-one", select.Type);
        Assert.Equal("c", GetChoice(page));
        select.IsMultiple = true;
        select.SelectedIndex = 1;
        Assert.Equal("b", GetChoice(page));
    }

    [Fact]
    public void TheAttributeCountsUntilTheFirstChange()
    {
        var page = new Page("<select id=x><option>a<option>b<option>c</select>");
        var select = page.FindElement<SelectElement>();
        select[1]!.SetAttribute("selected", "");
        Assert.Equal("b", GetChoice(page));
        select[1]!.RemoveAttribute("selected");
        Assert.Equal("a", GetChoice(page));
        select[1]!.IsSelected = true;
        select[1]!.SetAttribute("selected", "");
        select[1]!.RemoveAttribute("selected");
        Assert.Equal("b", GetChoice(page));
    }

    [Fact]
    public void NewOptionsCanChangeTheChoice()
    {
        var page = new Page("<select id=x><option>a<option selected>b</select>");
        var select = page.FindElement<SelectElement>();
        var option = (OptionElement)page.Document.CreateElement(HtmlTag.Option);
        option.Text = "c";
        option.IsSelectedByDefault = true;
        select.Add(option, 0);
        Assert.Equal("c", GetChoice(page));
        option.Remove();
        Assert.Equal("a", GetChoice(page));
        select.ReplaceChildren();
        Assert.Equal("", GetChoice(page));
        select.AppendChild(option);
        Assert.Equal("c", GetChoice(page));
    }

    [Fact]
    public void TheListCanBeChangedLikeAnArray()
    {
        var page = new Page("<select id=x><option>a<optgroup id=g><option id=y>b</optgroup><option name=n>c</select>");
        var select = page.FindElement<SelectElement>();
        Assert.Equal("a b c", GetValues(select));
        Assert.Same(select.Options[2], select.FindByName("n"));
        select.Options.RemoveAt(0);
        select.RemoveAt(17);
        Assert.Equal("b c", GetValues(select));
        select.Count = 4;
        Assert.Equal("b c  ", GetValues(select));
        select.Options.Count = 1;
        Assert.Equal("b", GetValues(select));
        select[2] = CreateOption(page, "d");
        Assert.Equal("b  d", GetValues(select));
        select[2] = CreateOption(page, "e");
        Assert.Equal("b  e", GetValues(select));
        select[1] = null;
        Assert.Equal("b e", GetValues(select));
        select.Add(CreateOption(page, "f"), select[0]);
        Assert.Equal("f b e", GetValues(select));
        Assert.Same(page.FindElement("g"), select[0]!.Parent);
        Assert.Throws<ArgumentException>(() => select.Add((HtmlElement)page.Document.CreateElement(HtmlTag.P)));
        Assert.Throws<DomException>(() => select.Add(CreateOption(page, "g"), CreateOption(page, "h")));
    }

    [Theory]
    [InlineData("<div><option>a</option></div>", 1)]
    [InlineData("<optgroup><optgroup><option>a</option></optgroup></optgroup>", 0)]
    [InlineData("<datalist><option>a</option></datalist>", 0)]
    [InlineData("<select><option>a</option></select>", 0)]
    public void OnlySomePlacesCount(string content, int expected)
    {
        // The parser would repair some of these, so the elements get their places here.
        var document = new Document();
        var select = (SelectElement)document.CreateElement(HtmlTag.Select);
        ContainerNode parent = select;
        foreach (var part in content.Split('<', '>').Where(part => part is not ("" or "a") && !part.StartsWith('/')))
        {
            parent = parent.AppendChild(document.CreateElement(part));
        }

        Assert.IsType<OptionElement>(parent);
        Assert.Equal(expected, select.Options.Count);
        Assert.Equal(expected, select.Options.Count());
        Assert.Equal(expected, select.SelectedOptions.Count);
    }

    [Fact]
    public void ObserversLearnAboutTheChoice()
    {
        var page = new Page("<select id=x><option>a<option>b</select>");
        var recorder = new StateRecorder();
        page.Document.AddObserver(recorder);
        page.FindElement<SelectElement>().SelectedIndex = 1;
        Assert.Equal(["x"], recorder.Elements);
        page.FindElement<SelectElement>()[1]!.Remove();
        Assert.Equal(["x", "x"], recorder.Elements);
    }

    [Fact]
    public void TheUserCausesEvents()
    {
        var page = new Page("<select id=x><option>a<option>b</select>");
        page.Record("input", "change");
        var select = page.FindElement<SelectElement>();
        select.ChooseByUser(select[1]!, true);
        Assert.Equal("input x, change x", page.FlushEvents());
        Assert.Equal("b", select.Value);
    }

    [Fact]
    public void TheClosedListShowsACopyOfTheOption()
    {
        var page = new Page("<select id=x><button><selectedcontent id=y></selectedcontent></button><option><i>a</i><option><b>b</b></select>");
        var copy = page.FindElement("y");
        Assert.IsType<HtmlElement>(copy.FirstChild);
        Assert.Equal("a", copy.TextContent);
        page.FindElement<SelectElement>().SelectedIndex = 1;
        Assert.Equal("b", copy.TextContent);
        page.FindElement<SelectElement>()[1]!.Remove();
        page.Document.Microtasks.Run();
        Assert.Equal("a", copy.TextContent);
    }

    private static OptionElement CreateOption(Page page, string text)
    {
        var option = (OptionElement)page.Document.CreateElement(HtmlTag.Option);
        option.Text = text;
        return option;
    }

    private static string GetChoice(Page page)
    {
        return string.Join(' ', page.FindElement<SelectElement>().SelectedOptions.Select(option => ((OptionElement)option).Value));
    }

    private static string GetValues(SelectElement select)
    {
        return string.Join(' ', select.Options.Select(option => ((OptionElement)option).Value));
    }
}
