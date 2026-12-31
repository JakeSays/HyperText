using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using HyperText.Dom.Popovers;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class PopoverTests
{
    [Fact]
    public void APopoverOpensAndCloses()
    {
        var page = new Page("<div id=x popover></div>");
        page.Record("beforetoggle", "toggle");
        var popover = page.FindElement<HtmlElement>();
        popover.ShowPopover();
        Assert.True(popover.IsPopoverOpen);
        Assert.Equal("beforetoggle x, toggle x", page.FlushEvents());
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => popover.ShowPopover()).Kind);
        popover.HidePopover();
        Assert.False(popover.IsPopoverOpen);
        Assert.Throws<DomException>(popover.HidePopover);
        Assert.True(popover.TogglePopover());
        Assert.False(popover.TogglePopover());
        var options = new TogglePopoverOptions
        {
            Force = false,
        };
        Assert.False(popover.TogglePopover(options));
        options.Force = true;
        Assert.True(popover.TogglePopover(options));
        Assert.True(popover.TogglePopover(options));
    }

    [Fact]
    public void OnlyAPopoverInADocumentCanOpen()
    {
        var page = new Page("<div id=x></div>");
        var element = page.FindElement<HtmlElement>();
        Assert.Equal(DomErrorKind.NotSupported, Assert.Throws<DomException>(() => element.ShowPopover()).Kind);
        element.Popover = "manual";
        element.Remove();
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => element.ShowPopover()).Kind);
    }

    [Fact]
    public void SeveralChangesCauseOneEvent()
    {
        var page = new Page("<div id=x popover></div>");
        var states = "";
        page.FindElement().AddEventListener("toggle", dispatchedEvent =>
        {
            var toggleEvent = (ToggleEvent)dispatchedEvent;
            states += $"{toggleEvent.OldState}>{toggleEvent.NewState} ";
        });
        page.FindElement<HtmlElement>().ShowPopover();
        page.FindElement<HtmlElement>().HidePopover();
        page.Document.Microtasks.Run();
        page.FindElement<HtmlElement>().ShowPopover();
        page.Document.Microtasks.Run();
        Assert.Equal("closed>closed closed>open ", states);
    }

    // Each step is the ID of a popover to open. The expected text contains the ones that are open
    // at the end.
    [Theory]
    [InlineData("<p id=a popover></p><p id=b popover></p>", "a b", "b")]
    [InlineData("<p id=a popover=manual></p><p id=b popover></p>", "a b", "a b")]
    [InlineData("<p id=a popover=manual></p><p id=b popover=manual></p>", "b a", "b a")]
    [InlineData("<div id=a popover><p id=b popover></p></div>", "a b", "a b")]
    [InlineData("<div id=a popover><p id=b popover></p></div><p id=c popover></p>", "a b c", "c")]
    [InlineData("<div id=a popover><p id=b popover></p><p id=c popover></p></div>", "a b c", "a c")]
    [InlineData("<p id=a popover></p><p id=b popover=hint></p>", "a b", "a b")]
    [InlineData("<p id=a popover=hint></p><p id=b popover=hint></p>", "a b", "b")]
    [InlineData("<p id=a popover=hint></p><p id=b popover></p>", "a b", "b")]
    public void AnAutomaticPopoverClosesTheOthers(string markup, string steps, string expected)
    {
        var page = new Page(markup);
        foreach (var id in steps.Split(' '))
        {
            page.FindElement<HtmlElement>(id).ShowPopover();
        }

        Assert.Equal(expected, string.Join(' ', page.Document.OpenElements.TopLayer.Select(element => element.Id)));
    }

    [Fact]
    public void AButtonOpensItsPopover()
    {
        var page = new Page("<div id=a popover><button id=x popovertarget=b></button></div><div id=b popover></div>");
        page.FindElement<HtmlElement>("a").ShowPopover();
        var button = page.FindElement<ButtonElement>();
        button.Click();
        Assert.True(page.FindElement<HtmlElement>("a").IsPopoverOpen);
        Assert.True(page.FindElement<HtmlElement>("b").IsPopoverOpen);
        button.Click();
        Assert.False(page.FindElement<HtmlElement>("b").IsPopoverOpen);
        button.PopoverTargetAction = "hide";
        button.Click();
        Assert.False(page.FindElement<HtmlElement>("b").IsPopoverOpen);
        button.PopoverTargetAction = "show";
        button.Click();
        button.Click();
        Assert.True(page.FindElement<HtmlElement>("b").IsPopoverOpen);
    }

    [Fact]
    public void ARemovedPopoverIsClosed()
    {
        var page = new Page("<div id=d><p id=x popover></p></div>");
        page.FindElement<HtmlElement>().ShowPopover();
        var popover = page.FindElement<HtmlElement>();
        page.Document.Body!.MoveBefore(page.FindElement("d"), null);
        Assert.True(popover.IsPopoverOpen);
        page.FindElement("d").Remove();
        Assert.False(popover.IsPopoverOpen);
        Assert.Empty(page.Document.OpenElements.TopLayer);

        page.Document.Body.AppendChild(popover);
        popover.ShowPopover();
        popover.Popover = "manual";
        Assert.False(popover.IsPopoverOpen);
        popover.ShowPopover();
        popover.RemoveAttribute("popover");
        Assert.False(popover.IsPopoverOpen);
    }

    [Fact]
    public void ListenersCanInterfere()
    {
        var page = new Page("<div id=x popover></div><div id=y popover></div>");
        page.FindElement("x").AddEventListener("beforetoggle", dispatchedEvent => dispatchedEvent.PreventDefault());
        page.FindElement<HtmlElement>("x").ShowPopover();
        Assert.False(page.FindElement<HtmlElement>("x").IsPopoverOpen);
        page.FindElement("y").AddEventListener("beforetoggle", _ => page.FindElement("y").Remove());
        page.FindElement<HtmlElement>("y").ShowPopover();
        Assert.Empty(page.Document.OpenElements.TopLayer);
    }

    [Fact]
    public void TheFocusReturns()
    {
        var page = new Page("<input id=a><div id=x popover><input id=b autofocus></div>");
        page.FindElement("a").Focus();
        page.FindElement<HtmlElement>().ShowPopover();
        Assert.Same(page.FindElement("b"), page.Document.FocusedElement);
        page.FindElement<HtmlElement>().HidePopover();
        Assert.Same(page.FindElement("a"), page.Document.FocusedElement);
    }
}
