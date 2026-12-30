using HyperText.Dom.Focus;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class FocusTests
{
    [Theory]
    [InlineData("<input id=x>", true, 0)]
    [InlineData("<input id=x type=hidden>", false, 0)]
    [InlineData("<input id=x disabled>", false, 0)]
    [InlineData("<input id=x disabled tabindex=0>", false, 0)]
    [InlineData("<a id=x href=a>", true, 0)]
    [InlineData("<a id=x>", false, 0)]
    [InlineData("<a id=x tabindex=-1>", true, -1)]
    [InlineData("<p id=x>", false, -1)]
    [InlineData("<p id=x tabindex=3>", true, 3)]
    [InlineData("<p id=x tabindex=a>", false, -1)]
    [InlineData("<p id=x contenteditable>", true, -1)]
    [InlineData("<div contenteditable><p id=x></div>", false, -1)]
    [InlineData("<details><summary id=x></summary></details>", true, 0)]
    [InlineData("<summary id=x></summary>", false, -1)]
    [InlineData("<div inert><button id=x></button></div>", false, 0)]
    [InlineData("<iframe id=x></iframe>", true, 0)]
    [InlineData("<audio id=x controls></audio>", true, -1)]
    [InlineData("<svg><a id=x href=a></a></svg>", true, 0)]
    public void SomeElementsCanHaveTheFocus(string markup, bool expected, int expectedTabIndex)
    {
        var page = new Page(markup);
        var element = page.FindElement();
        Assert.Equal(expected, element.IsFocusable);
        Assert.Equal(expectedTabIndex, element.TabIndex);
        element.Focus();
        Assert.Equal(expected, page.Document.FocusedElement == element);
        element.Remove();
        Assert.False(element.IsFocusable);
    }

    [Fact]
    public void TheEventsHaveAFixedOrder()
    {
        var page = new Page("<input id=a><input id=b>");
        page.Record("focus", "focusin", "blur", "focusout");
        page.FindElement("a").Focus();
        Assert.Equal("focus a, focusin a", page.FlushEvents());
        page.FindElement("a").Focus();
        Assert.Equal("", page.FlushEvents());
        page.FindElement("b").Focus();
        Assert.Equal("blur a, focusout a, focus b, focusin b", page.FlushEvents());
        page.FindElement("a").Blur();
        Assert.Equal("", page.FlushEvents());
        page.FindElement("b").Blur();
        Assert.Equal("blur b, focusout b", page.FlushEvents());
        Assert.Same(page.Document.Body, page.Document.FocusedElement);
    }

    [Fact]
    public void TheWindowCanLoseTheFocus()
    {
        var page = new Page("<input id=a>");
        page.FindElement("a").Focus();
        page.Record("focus", "blur");
        page.Document.HasFocus = false;
        page.Document.HasFocus = false;
        Assert.Same(page.FindElement("a"), page.Document.FocusedElement);
        page.Document.HasFocus = true;
        Assert.Equal("blur a, focus a", page.FlushEvents());
    }

    [Fact]
    public void ObserversAndTheHostLearnAboutIt()
    {
        var page = new Page("<input id=a><input id=b>");
        var recorder = new StateRecorder();
        page.Document.AddObserver(recorder);
        page.FindElement("a").Focus();
        var options = new FocusOptions
        {
            PreventsScrolling = true,
        };
        page.FindElement("b").Focus(options);
        page.FindElement("b").Remove();
        Assert.Equal([">a", "a>b", "b>"], recorder.Elements);
        Assert.Equal(["reveal a"], page.Host.Requests);
    }

    [Fact]
    public void ARemovedElementLosesTheFocusSilently()
    {
        var page = new Page("<div id=d><input id=a></div><p id=p></p>");
        page.FindElement("a").Focus();
        page.Record("blur", "focusout");
        page.FindElement("d").Remove();
        Assert.Same(page.Document.Body, page.Document.FocusedElement);
        Assert.Equal("", page.FlushEvents());
    }

    [Fact]
    public void AMovedElementKeepsTheFocus()
    {
        var page = new Page("<div id=d><input id=a></div><p id=p></p>");
        page.FindElement("a").Focus();
        page.FindElement("p").MoveBefore(page.FindElement("d"), null);
        Assert.Same(page.FindElement("a"), page.Document.FocusedElement);
        page.Document.Body!.InsertBefore(page.FindElement("d"), null);
        Assert.Same(page.Document.Body, page.Document.FocusedElement);
    }

    [Fact]
    public void AListenerCanMoveTheFocus()
    {
        var page = new Page("<input id=a><input id=b><input id=c>");
        page.FindElement("a").Focus();
        page.FindElement("a").AddEventListener("blur", _ => page.FindElement("c").Focus());
        page.FindElement("b").Focus();
        Assert.Same(page.FindElement("c"), page.Document.FocusedElement);
    }

    [Fact]
    public void EachShadowTreeHidesTheFocusInside()
    {
        var page = new Page("""
            <div id=x><template shadowrootmode=open>
            <div><template shadowrootmode=open><input></template></div><input>
            </template></div><input id=y>
            """);
        var outer = page.FindElement().ShadowRoot!;
        var innerHost = outer.FirstElementChild!;
        var inner = innerHost.ShadowRoot!;
        inner.FirstElementChild!.Focus();
        Assert.Same(page.FindElement(), page.Document.FocusedElement);
        Assert.Same(innerHost, outer.FocusedElement);
        Assert.Same(inner.FirstElementChild, inner.FocusedElement);
        outer.LastElementChild!.Focus();
        Assert.Same(outer.LastElementChild, outer.FocusedElement);
        Assert.Null(inner.FocusedElement);
        page.FindElement("y").Focus();
        Assert.Null(outer.FocusedElement);
    }

    [Fact]
    public void AHostCanDelegateTheFocus()
    {
        var page = new Page("""
            <div id=x><template shadowrootmode=open shadowrootdelegatesfocus><p></p><input id=i><button autofocus></button></template></div>
            """);
        page.FindElement().Focus();
        var root = page.FindElement().ShadowRoot!;
        Assert.Same(root.LastElementChild, root.FocusedElement);
        root.FindElementById("i")!.Focus();
        page.FindElement().Focus();
        Assert.Same(root.FindElementById("i"), root.FocusedElement);
    }
}
