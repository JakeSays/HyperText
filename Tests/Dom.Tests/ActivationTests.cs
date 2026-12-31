using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using Xunit;

namespace HyperText.Dom.Tests;

// What a click does.
public sealed class ActivationTests
{
    [Fact]
    public void ACheckBoxChangesBeforeItsListeners()
    {
        var page = new Page("<input type=checkbox id=x>");
        var input = page.FindElement<InputElement>();
        input.IsIndeterminate = true;
        var isChecked = false;
        input.AddEventListener("click", _ => isChecked = input.IsChecked);
        page.Record("click", "input", "change");
        input.Click();
        Assert.True(isChecked);
        Assert.True(input.IsChecked);
        Assert.False(input.IsIndeterminate);
        Assert.Equal("click x, input x, change x", page.FlushEvents());
        input.Click();
        Assert.False(input.IsChecked);
    }

    [Fact]
    public void AListenerCanPreventTheChange()
    {
        var page = new Page("<input type=checkbox id=c><input type=radio name=n id=a checked><input type=radio name=n id=b>");
        page.Record("change");
        page.Document.AddEventListener("click", dispatchedEvent => dispatchedEvent.PreventDefault());
        page.FindElement<InputElement>("c").IsIndeterminate = true;
        page.FindElement<InputElement>("c").Click();
        page.FindElement<InputElement>("b").Click();
        Assert.False(page.FindElement<InputElement>("c").IsChecked);
        Assert.True(page.FindElement<InputElement>("c").IsIndeterminate);
        Assert.True(page.FindElement<InputElement>("a").IsChecked);
        Assert.False(page.FindElement<InputElement>("b").IsChecked);
        Assert.Equal("", page.FlushEvents());
    }

    [Fact]
    public void ARadioButtonStaysOn()
    {
        var page = new Page("<input type=radio name=n id=a><input type=radio name=n id=b>");
        page.Record("change");
        page.FindElement<InputElement>("a").Click();
        page.FindElement<InputElement>("b").Click();
        page.FindElement<InputElement>("b").Click();
        Assert.True(page.FindElement<InputElement>("b").IsChecked);
        Assert.Equal("change a, change b", page.FlushEvents());
    }

    [Theory]
    [InlineData("<label id=x><input type=checkbox id=c></label>", true)]
    [InlineData("<label id=x for=c></label><input type=checkbox id=c>", true)]
    [InlineData("<label><b id=x>b</b><input type=checkbox id=c></label>", true)]
    [InlineData("<label id=x for=d><input type=checkbox id=c></label>", false)]
    [InlineData("<label><button id=x></button><input type=checkbox id=c></label>", false)]
    [InlineData("<label><a id=x></a><input type=checkbox id=c></label>", true)]
    [InlineData("<label><a href=a><i id=x></i></a><input type=checkbox id=c></label>", false)]
    [InlineData("<label id=x><input type=checkbox id=c disabled></label>", false)]
    [InlineData("<label id=x><input type=hidden><input type=checkbox id=c></label>", true)]
    [InlineData("<label><i tabindex=0 id=x></i><input type=checkbox id=c></label>", false)]
    public void ALabelClicksItsField(string markup, bool expected)
    {
        var page = new Page(markup);
        page.FindElement<HtmlElement>().Click();
        Assert.Equal(expected, page.FindElement<InputElement>("c").IsChecked);
    }

    [Fact]
    public void AFieldKnowsItsLabels()
    {
        var page = new Page("<label id=a for=x></label><label id=b><input id=x><input id=y></label><label id=c for=x></label>");
        var labels = page.FindElement<InputElement>().Labels!;
        Assert.Equal(3, labels.Count);
        Assert.Same(page.FindElement("b"), labels[1]);
        Assert.Empty(page.FindElement<InputElement>("y").Labels!);
        page.FindElement("a").SetAttribute("for", "y");
        Assert.Equal(2, labels.Count);
        page.FindElement<InputElement>().Type = "hidden";
        Assert.Empty(labels);
        Assert.Null(page.FindElement<InputElement>().Labels);
    }

    [Theory]
    [InlineData("<a id=x href=b>", "open https://example.com/b")]
    [InlineData("<a href='#c' target=t><b id=x>", "open https://example.com/page?old#c t")]
    [InlineData("<base href=/d/ target=u><a id=x href=b>", "open https://example.com/d/b u")]
    [InlineData("<map><area id=x href=b></map>", "open https://example.com/b")]
    [InlineData("<a id=x>", "")]
    [InlineData("<a id=x href='https://['>", "")]
    [InlineData("<a id=x href='javascript:a'>", "")]
    [InlineData("<a id=x href='mailto:a@b.example'>", "open mailto:a@b.example")]
    public void TheHostOpensLinks(string markup, string expected)
    {
        var page = new Page(markup);
        page.FindElement<HtmlElement>().Click();
        Assert.Equal(expected, string.Join(", ", page.Host.Requests));
    }

    [Fact]
    public void AnImageMapOnAServerGetsThePlace()
    {
        var page = new Page("<a href=/a?b><img id=x ismap></a>");
        var options = new MouseEventOptions
        {
            Bubbles = true,
        };
        var click = new MouseEvent("click", options)
        {
            OffsetX = 7.9,
            OffsetY = 2,
        };
        page.FindElement().DispatchEvent(click);
        Assert.Equal(["open https://example.com/a?b?7,2"], page.Host.Requests);
    }

    [Fact]
    public void AListenerCanPreventALink()
    {
        var page = new Page("<a id=x href=b>");
        page.Document.Body!.AddEventListener("click", dispatchedEvent => dispatchedEvent.PreventDefault());
        page.FindElement<AnchorElement>().Click();
        Assert.Empty(page.Host.Requests);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("color")]
    public void TheHostOpensPickers(string type)
    {
        var page = new Page($"<input id=x type={type}>");
        page.FindElement<InputElement>().Click();
        Assert.Equal(["pick x"], page.Host.Requests);
        page.FindElement<InputElement>().IsDisabled = true;
        page.FindElement<InputElement>().Click();
        Assert.Single(page.Host.Requests);
    }

    [Theory]
    [InlineData("<button id=x></button>", "submit")]
    [InlineData("<button id=x type=RESET></button>", "reset")]
    [InlineData("<button id=x type=unknown></button>", "submit")]
    [InlineData("<button id=x command=a></button>", "button")]
    [InlineData("<button id=x command=a type=submit></button>", "submit")]
    [InlineData("<select><button id=x></button></select>", "button")]
    public void AButtonHasOneOfThreeTypes(string markup, string expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<ButtonElement>().Type);
    }

    [Fact]
    public void AButtonCanSendACommand()
    {
        var page = new Page("<button id=x commandfor=d command=show-modal></button><dialog id=d></dialog><button id=c commandfor=d command=close value=v></button>");
        page.Record("command");
        page.FindElement<ButtonElement>().Click();
        Assert.True(page.FindElement<DialogElement>("d").IsOpen);
        page.FindElement<ButtonElement>("c").Click();
        Assert.False(page.FindElement<DialogElement>("d").IsOpen);
        Assert.Equal("v", page.FindElement<DialogElement>("d").ReturnValue);
        Assert.Equal("command d, command d", page.FlushEvents());

        // The host can have its own commands, which only arrive there with an event.
        var button = page.FindElement<ButtonElement>();
        button.Command = "--Mine";
        var command = "";
        page.FindElement("d").AddEventListener("command", dispatchedEvent =>
        {
            command = ((CommandEvent)dispatchedEvent).Command;
            Assert.Same(button, ((CommandEvent)dispatchedEvent).Source);
        });
        button.Click();
        Assert.Equal("--Mine", command);
        button.Command = "unknown";
        Assert.Equal("", button.Command);
        button.Click();
        Assert.Equal("command d", page.FlushEvents());
        button.Command = "Toggle-Popover";
        Assert.Equal("toggle-popover", button.Command);
    }

    [Fact]
    public void ADisabledFieldIgnoresClicks()
    {
        var page = new Page("<fieldset disabled><input type=checkbox id=x></fieldset>");
        page.Record("click");
        page.FindElement<InputElement>().Click();
        Assert.False(page.FindElement<InputElement>().IsChecked);
        Assert.Equal("", page.FlushEvents());
    }

    [Fact]
    public void ASummaryOpensAndClosesTheDetails()
    {
        var page = new Page("<details id=d><summary id=x><b id=b>b</b><a id=a href=c>c</a></summary><summary id=y></summary></details>");
        page.Record("toggle");
        page.FindElement<HtmlElement>("b").Click();
        Assert.True(page.FindElement<DetailsElement>("d").IsOpen);
        Assert.Equal("toggle d", page.FlushEvents());
        page.FindElement<HtmlElement>("a").Click();
        page.FindElement<HtmlElement>("y").Click();
        Assert.True(page.FindElement<DetailsElement>("d").IsOpen);
        page.FindElement<HtmlElement>("x").Click();
        Assert.False(page.FindElement<DetailsElement>("d").IsOpen);
    }

    [Fact]
    public void OnlyOneOfAGroupOfDetailsIsOpen()
    {
        var page = new Page("<details id=a name=n open></details><details id=b name=n open></details><details id=c name=m open></details>");
        Assert.True(page.FindElement<DetailsElement>("a").IsOpen);
        Assert.False(page.FindElement<DetailsElement>("b").IsOpen);
        Assert.True(page.FindElement<DetailsElement>("c").IsOpen);
        page.FindElement<DetailsElement>("b").IsOpen = true;
        Assert.False(page.FindElement<DetailsElement>("a").IsOpen);

        // For a new name or a new element, the one that was open already wins.
        page.FindElement<DetailsElement>("c").NameAttribute = "n";
        Assert.False(page.FindElement<DetailsElement>("c").IsOpen);
        var added = (DetailsElement)page.Document.CreateElement(HtmlTag.Details);
        added.NameAttribute = "n";
        added.IsOpen = true;
        page.Document.Body!.Prepend(added);
        Assert.False(added.IsOpen);
        Assert.True(page.FindElement<DetailsElement>("b").IsOpen);
    }
}
