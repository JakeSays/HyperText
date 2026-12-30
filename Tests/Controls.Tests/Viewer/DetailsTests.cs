using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Input;
using Avalonia.Threading;
using HyperText.Dom.Elements;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Controls.Tests.Viewer;

// Opening and closing the elements "details". The title is in the first line, which is 20 pixels high.
public sealed class DetailsTests
{
    private const string Details = "<details id=d><summary>title</summary><p style='height: 100px; margin: 0'>text</p></details>";

    [Fact]
    public Task ClickOpensAndCloses()
    {
        return ViewerWindow.Run(Details, static window =>
        {
            var height = window.Viewer.DesiredSize.Height;
            window.Click(30, 10);
            Assert.True(IsOpen(window));
            Assert.Equal(height + 100, window.Viewer.DesiredSize.Height);
            window.Click(300, 10);
            Assert.False(IsOpen(window));
            Assert.Equal(height, window.Viewer.DesiredSize.Height);

            // Each click counts, and the title does not become a selected word.
            window.Click(30, 10, 2);
            Assert.False(IsOpen(window));
            Assert.False(window.Viewer.HasSelection);
        });
    }

    [Fact]
    public Task ContentDoesNotClose()
    {
        return ViewerWindow.Run(Details, static window =>
        {
            window.Click(30, 10);
            window.Click(30, 40);
            Assert.True(IsOpen(window));
        });
    }

    // The user can also select the text of the title.
    [Fact]
    public Task DraggingSelectsTitle()
    {
        return ViewerWindow.Run(Details, static window =>
        {
            window.MoveMouse(100, 10);
            window.PressMouse(100, 10);
            window.MoveMouse(2, 10);
            window.ReleaseMouse(2, 10);
            Assert.False(IsOpen(window));
            Assert.Equal("title", window.Viewer.SelectedText);
            window.Click(30, 10);
            Assert.True(IsOpen(window));
        });
    }

    // Browsers display a title of their own if the document does not contain one.
    [Fact]
    public Task UsualTitleOpensToo()
    {
        const string Markup = "<details id=d><p style='height: 100px; margin: 0'>text</p></details>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Click(30, 10);
            Assert.True(IsOpen(window));
            window.Click(30, 40);
            Assert.True(IsOpen(window));
            window.Click(30, 10);
            Assert.False(IsOpen(window));
            window.LastButton.Focus();
            window.Press(Key.Tab, KeyModifiers.Shift);
            window.Press(Key.Enter);
            Assert.True(IsOpen(window));
        });
    }

    [Fact]
    public Task KeysOpenAndClose()
    {
        const string Markup = "<details id=d><summary>title</summary><a href='https://a.example/'>link</a></details>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Space);
            Assert.False(IsOpen(window));
            window.Press(Key.Tab);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Enter);
            Assert.True(IsOpen(window));
            window.Press(Key.Space);
            Assert.False(IsOpen(window));

            // The keyboard skips a link in closed details.
            window.Press(Key.Space);
            window.Press(Key.Tab);
            Assert.Equal("https://a.example/", window.Viewer.FocusedLink);
            window.Press(Key.Tab, KeyModifiers.Shift);
            window.Press(Key.Space);
            window.Press(Key.Tab);
            Assert.True(window.LastButton.IsFocused);
        });
    }

    [Fact]
    public Task LinkInTitleOnlyOpensItself()
    {
        const string Markup = "<details id=d><summary><a href='https://a.example/'>link</a> title</summary>text</details>";
        return ViewerWindow.Run(Markup, static window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            window.Click(30, 10);
            Assert.False(IsOpen(window));
            Assert.Equal(["https://a.example/"], addresses);
        });
    }

    [Fact]
    public Task LinkOpensDetailsAroundItsTarget()
    {
        const string Markup = "<a href='#t'>link</a><div style='height: 1000px'></div>"
            + "<details id=d><summary>a</summary><div hidden=until-found><details><summary>b</summary><p id=t>target</p></details></div></details>"
            + "<div style='height: 1000px'></div>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Click(5, 10);
            Assert.True(IsOpen(window));
            Assert.Equal(2, window.Viewer.Document!.QuerySelectorAll("details[open]").Count());
            Assert.InRange(window.Scroller.Offset.Y, 1040, 1100);
        });
    }

    [Fact]
    public Task ScreenReaderOpensAndCloses()
    {
        const string Markup = "<details id=d><summary>title</summary>text</details><details><p>other</p></details>";
        return ViewerWindow.Run(Markup, static window =>
        {
            var message = ControlAutomationPeer.CreatePeerForElement(window.Viewer);
            Assert.Equal(["title", "Details"], message.GetChildren().Select(static child => child.GetName()));
            foreach (var peer in message.GetChildren())
            {
                Assert.True(peer.IsEnabled());
                Assert.True(peer.IsKeyboardFocusable());
                var provider = peer.GetProvider<IExpandCollapseProvider>()!;
                provider.Collapse();
                Assert.Equal(ExpandCollapseState.Collapsed, provider.ExpandCollapseState);
                provider.Expand();
                Assert.Equal(ExpandCollapseState.Expanded, provider.ExpandCollapseState);
            }

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["title", "text", "Details", "other"], message.GetChildren().Select(static child => child.GetName()));
        });
    }

    private static bool IsOpen(ViewerWindow window)
    {
        return ((DetailsElement)window.Viewer.Document!.FindElementById("d")!).IsOpen;
    }
}
