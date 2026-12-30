using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Input;
using Xunit;

namespace HyperText.Controls.Tests.Viewer;

public sealed class LinkNavigationTests
{
    private const string TwoLinks = "<p>one <a href='https://a.example/1'>first</a> two <a href='https://a.example/2'>second</a> three</p>";

    [Fact]
    public Task TabGoesThroughLinks()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            window.FirstButton.Focus();
            window.Press(Key.Tab);
            Assert.True(window.Viewer.IsFocused);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            Assert.Equal("https://a.example/1", window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            Assert.Equal("https://a.example/2", window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            Assert.True(window.LastButton.IsFocused);
            Assert.Null(window.Viewer.FocusedLink);
        });
    }

    [Fact]
    public Task ShiftGoesInTheOtherDirection()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            window.LastButton.Focus();
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal("https://a.example/2", window.Viewer.FocusedLink);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal("https://a.example/1", window.Viewer.FocusedLink);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.True(window.Viewer.IsFocused);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.True(window.FirstButton.IsFocused);
        });
    }

    [Fact]
    public Task EnterActivatesLink()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            window.Viewer.Focus();
            window.Press(Key.Enter);
            Assert.Empty(addresses);
            window.Press(Key.Tab);
            window.Press(Key.Enter);
            Assert.Equal(["https://a.example/1"], addresses);
        });
    }

    // A number changes the order, and the key skips everything that is not visible.
    [Fact]
    public Task OnlyVisibleLinksHaveTheFocus()
    {
        const string Markup = "<a href='#1'>a</a><a href='#2' style='display: none'>b</a><a href='#3' style='visibility: hidden'>c</a><a href='#4' tabindex='-1'>d</a>"
            + "<a href='#5'></a><a href='#6' tabindex='2'>e</a><a href='#7' tabindex='1'>f</a><a name='x'>g</a><a href='#8' style='display: block; height: 9px'></a>"
            + "<p style='position: absolute; left: 0; width: 99999px; position-visibility: no-overflow'><a href='#9'>h</a></p>";
        return ViewerWindow.Run(Markup, window =>
        {
            window.Viewer.Focus();
            Assert.Equal(["#7", "#6", "#1", "#8"], FindLinks(window));
        });
    }

    [Fact]
    public Task PartsOfImagesAreLinks()
    {
        const string Markup = "<img usemap='#m' width='60' height='40' alt=''><map name='m'><area href='#1' shape='rect' coords='0,0,9,9'></map>"
            + "<svg width='50' height='50'><a href='#2'><rect width='9' height='9'/></a></svg><map name='unused'><area href='#3' coords='0,0,9,9'></map>";
        return ViewerWindow.Run(Markup, window =>
        {
            window.Viewer.Focus();
            Assert.Equal(["#1", "#2"], FindLinks(window));
        });
    }

    // The property "reading-flow" can follow the order on the screen.
    [Theory]
    [InlineData("display: flex; flex-direction: row-reverse", "#1 #2 #3 #4")]
    [InlineData("display: flex; flex-direction: row-reverse; reading-flow: flex-visual", "#3 #2 #1 #4")]
    [InlineData("display: flex; flex-direction: row-reverse; reading-flow: flex-flow", "#1 #2 #3 #4")]
    [InlineData("display: flex; flex-wrap: wrap-reverse; width: 60px; reading-flow: flex-visual", "#3 #2 #1 #4")]
    [InlineData("display: flex; flex-wrap: wrap-reverse; width: 60px; reading-flow: flex-flow", "#1 #2 #3 #4")]
    [InlineData("display: grid; grid-template: 'c b' 'a .'; reading-flow: grid-rows", "#3 #2 #1 #4")]
    [InlineData("display: grid; grid-template: 'c b' 'a .'; reading-flow: grid-columns", "#3 #1 #2 #4")]
    [InlineData("display: grid; grid-template: 'c b' 'a .'; reading-flow: grid-order", "#1 #2 #3 #4")]
    [InlineData("display: grid; grid-template: 'c b' 'a .'; reading-flow: flex-visual", "#1 #2 #3 #4")]
    [InlineData("reading-flow: source-order; --order: -1", "#3 #1 #2 #4")]
    [InlineData("--order: -1", "#1 #2 #3 #4")]
    public Task DocumentDefinesOrder(string style, string expected)
    {
        const string Items = "<p style='grid-area: a; width: 50px'><a href='#1'>one</a></p>"
            + "<p style='grid-area: b; width: 50px'><a href='#2'>two</a></p>"
            + "<div style='display: contents; reading-order: var(--order, 0)'><p style='grid-area: c; width: 50px'><a href='#3'>three</a></p></div>";
        return ViewerWindow.Run($"<div style=\"{style}\">{Items}</div><a href='#4'>four</a>", window =>
        {
            window.Viewer.Focus();
            Assert.Equal(expected, string.Join(' ', FindLinks(window)));
        });
    }

    // The number of a link only counts inside of the box around it.
    [Fact]
    public Task NumberCountsInsideOfOrderedBox()
    {
        const string Markup = "<div style='display: flex; reading-flow: flex-flow'><p><a href='#1'>a</a><a href='#2' tabindex='1'>b</a></p><p><a href='#3'>c</a></p></div>"
            + "<a href='#4' tabindex='2'>d</a>";
        return ViewerWindow.Run(Markup, window =>
        {
            window.Viewer.Focus();
            Assert.Equal(["#4", "#2", "#1", "#3"], FindLinks(window));
        });
    }

    [Theory]
    [InlineData("<div inert><a href='#1'>one</a></div>")]
    [InlineData("<div style='interactivity: inert'><a href='#1'>one</a></div>")]
    [InlineData("<div style='interactivity: inert'><p><a href='#1'>one</a></p></div>")]
    public Task InertLinkDoesNotReact(string markup)
    {
        const double X = 5;
        const double Y = 10;
        return ViewerWindow.Run($"<style>p {{ margin: 0 }}</style>{markup}<a href='#2'>two</a>", window =>
        {
            window.Viewer.LinkActivated += static (_, e) => Assert.Fail(e.Address);
            window.Click(X, Y);
            window.Viewer.SelectAll();
            Assert.Equal("two", window.Viewer.SelectedText);
            window.Viewer.ClearSelection();
            Assert.Equal(["#2"], FindLinks(window));
        });
    }

    // After a click, the key continues from this place.
    [Fact]
    public Task ClickIsTheStart()
    {
        const string Markup = "<div><a href='#1'>first</a></div><div>text</div><div><a href='#2'>second</a></div>";
        return ViewerWindow.Run(Markup, window =>
        {
            window.Click(5, 30);
            window.Press(Key.Tab);
            Assert.Equal("#2", window.Viewer.FocusedLink);
            window.Click(5, 30);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal("#1", window.Viewer.FocusedLink);

            // A click on a link does not display the ring, but the next link follows it.
            window.Click(5, 10);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            Assert.Equal("#2", window.Viewer.FocusedLink);
        });
    }

    [Fact]
    public Task HiddenLinkScrollsIntoView()
    {
        return ViewerWindow.Run("<div style='height: 1000px'>text</div><a href='#1'>link</a><div style='height: 1000px'></div>", window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.InRange(window.Scroller.Offset.Y, 1020 - window.Scroller.Viewport.Height, 1000);
        });
    }

    // The control goes to the place itself, and the host does not have to do anything.
    [Theory]
    [InlineData("#news", "<h2 id='news'>news</h2>")]
    [InlineData("#news", "<a name='news'></a><div>news</div>")]
    [InlineData("#a%20b", "<div id='a b'>news</div>")]
    [InlineData("#a%20b", "<div id='a%20b'>news</div>")]
    public Task LinkLeadsToPlaceInMessage(string address, string target)
    {
        var markup = $"<a href='{address}'>link</a><div style='height: 1000px'></div>{target}<a href='#'>top</a><div style='height: 2000px'></div>";
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.LinkActivated += (_, e) => Assert.Fail(e.Address);
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Equal(address, window.Viewer.FocusedLink);
            window.Press(Key.Enter);
            Assert.InRange(window.Scroller.Offset.Y, 1000, 1100);
            Assert.Null(window.Viewer.FocusedLink);

            // The key continues from the target.
            window.Press(Key.Tab);
            Assert.Equal("#", window.Viewer.FocusedLink);
            window.Press(Key.Enter);
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task UnknownPlaceDoesNothing()
    {
        return ViewerWindow.Run("<a href='#x'>link</a><div style='height: 1000px'></div>", window =>
        {
            window.Viewer.LinkActivated += (_, e) => Assert.Fail(e.Address);
            window.Click(5, 10);
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    // While another control has the focus, the message does not display the ring.
    [Fact]
    public Task RingReturnsWithFocus()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.LastButton.Focus();
            Assert.Null(window.Viewer.FocusedLink);
            Assert.False(window.Viewer.Document!.HasFocus);
            window.Viewer.Focus();
            Assert.Equal("https://a.example/1", window.Viewer.FocusedLink);
            Assert.True(window.Viewer.Document.HasFocus);
        });
    }

    // Presses the Tab key until the focus leaves the message. The result only contains the last part of each address.
    private static List<string> FindLinks(ViewerWindow window)
    {
        const int MaximumCount = 20;
        var links = new List<string>();
        for (var i = 0; i < MaximumCount; i++)
        {
            window.Press(Key.Tab);
            if (window.Viewer.FocusedLink is not { } link)
            {
                break;
            }

            links.Add(link[link.IndexOf('#')..]);
        }

        return links;
    }
}
