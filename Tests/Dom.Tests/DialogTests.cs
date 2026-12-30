using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class DialogTests
{
    [Fact]
    public void ADialogBoxOpensAndCloses()
    {
        var page = new Page("<dialog id=x></dialog>");
        page.Record("beforetoggle", "toggle", "close", "cancel");
        var dialog = page.FindElement<DialogElement>();
        dialog.Show();
        dialog.Show();
        Assert.True(dialog.IsOpen);
        Assert.False(dialog.IsModal);
        Assert.Equal("beforetoggle x, toggle x", page.FlushEvents());
        Assert.Throws<DomException>(dialog.ShowModal);
        dialog.Close("a");
        dialog.Close("b");
        Assert.False(dialog.IsOpen);
        Assert.Equal("a", dialog.ReturnValue);
        Assert.Equal("beforetoggle x, toggle x, close x", page.FlushEvents());
        dialog.Close();
        Assert.Equal("a", dialog.ReturnValue);
    }

    [Fact]
    public void AModalDialogBoxDisablesTheRest()
    {
        var page = new Page("<input id=a><dialog id=x><input id=b></dialog>");
        page.FindElement("a").Focus();
        var dialog = page.FindElement<DialogElement>();
        dialog.ShowModal();
        dialog.ShowModal();
        Assert.True(dialog.IsModal);
        Assert.Throws<DomException>(dialog.Show);
        Assert.Same(page.FindElement("b"), page.Document.FocusedElement);
        Assert.False(page.FindElement("a").IsFocusable);
        page.FindElement("a").Focus();
        Assert.Same(page.FindElement("b"), page.Document.FocusedElement);
        dialog.Close();
        Assert.Same(page.FindElement("a"), page.Document.FocusedElement);
        Assert.Null(page.Document.OpenElements.ModalDialog);
    }

    [Theory]
    [InlineData("<dialog id=x></dialog>", "x")]
    [InlineData("<dialog id=x autofocus><input id=a></dialog>", "x")]
    [InlineData("<dialog id=x><p></p><input id=a><input id=b></dialog>", "a")]
    [InlineData("<dialog id=x><input id=a><input id=b autofocus></dialog>", "b")]
    [InlineData("<dialog id=x><p id=p tabindex=-1></p><input id=a></dialog>", "a")]
    public void TheFocusMovesInside(string markup, string expected)
    {
        var page = new Page(markup);
        page.FindElement<DialogElement>().ShowModal();
        Assert.Equal(expected, page.Document.FocusedElement!.Id);
    }

    [Fact]
    public void AListenerCanKeepItOpen()
    {
        var page = new Page("<dialog id=x></dialog>");
        var dialog = page.FindElement<DialogElement>();
        dialog.ShowModal();
        dialog.AddEventListener("cancel", dispatchedEvent => dispatchedEvent.PreventDefault(), new EventListenerOptions(isOnce: true));
        dialog.RequestClose("a");
        Assert.True(dialog.IsOpen);
        dialog.RequestClose("a");
        Assert.False(dialog.IsOpen);
        Assert.Equal("a", dialog.ReturnValue);
        dialog.AddEventListener("beforetoggle", dispatchedEvent => dispatchedEvent.PreventDefault());
        dialog.ShowModal();
        Assert.False(dialog.IsOpen);
    }

    [Fact]
    public void WhatClosesItDependsOnTheMode()
    {
        var dialog = new Page("<dialog id=x></dialog>").FindElement<DialogElement>();
        Assert.Equal("none", dialog.ClosedBy);
        dialog.ShowModal();
        Assert.Equal("closerequest", dialog.ClosedBy);
        dialog.ClosedBy = "ANY";
        Assert.Equal("any", dialog.ClosedBy);
    }

    [Fact]
    public void ARemovedDialogBoxIsNotModalAnymore()
    {
        var page = new Page("<dialog id=x></dialog><input id=a>");
        var dialog = page.FindElement<DialogElement>();
        dialog.ShowModal();
        dialog.Remove();
        Assert.True(dialog.IsOpen);
        Assert.False(dialog.IsModal);
        Assert.True(page.FindElement("a").IsFocusable);
        Assert.Throws<DomException>(() =>
        {
            dialog.IsOpen = false;
            dialog.ShowModal();
        });
    }

    [Fact]
    public void ADialogBoxClosesPopovers()
    {
        var page = new Page("<p id=a popover></p><dialog id=x></dialog><dialog id=y popover></dialog>");
        page.FindElement<HtmlElement>("a").ShowPopover();
        page.FindElement<DialogElement>().ShowModal();
        Assert.False(page.FindElement<HtmlElement>("a").IsPopoverOpen);
        page.FindElement<DialogElement>("y").ShowPopover();
        Assert.Throws<DomException>(page.FindElement<DialogElement>("y").ShowModal);
    }
}
