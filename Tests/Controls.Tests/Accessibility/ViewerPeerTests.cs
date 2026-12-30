using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HyperText.Controls.Tests.Viewer;
using Xunit;

namespace HyperText.Controls.Tests.Accessibility;

public sealed class ViewerPeerTests
{
    private const string TwoLinks = "<p>one <a href='https://a.example/1'>first</a></p><p><a href='https://a.example/2'>second</a></p>";

    // Only users of screen readers pay for them.
    [Fact]
    public Task ElementsOnlyExistOnRequest()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Null(ControlAutomationPeer.FromElement(window.Viewer));
            Assert.Empty(window.Viewer.GetVisualChildren());
        });
    }

    [Fact]
    public Task ElementsHaveTypesAndPlaces()
    {
        const string Markup = "<title>News</title><h2 style='margin: 0; font-size: 14px'>Title</h2><ul style='margin: 0; padding: 0'><li>a<li>b</ul><p style='margin: 900px 0 0'>end</p>";
        return ViewerWindow.Run(Markup, window =>
        {
            var message = CreatePeer(window);
            Assert.Equal(AutomationControlType.Document, message.GetAutomationControlType());
            Assert.Equal("News", message.GetName());
            var children = message.GetChildren();
            Assert.Equal(["Title", "", "end"], children.Select(static child => child.GetName()));
            Assert.Equal([2, 0, 0], children.Select(static child => child.GetHeadingLevel()));
            Assert.All(children, child => Assert.Same(message, child.GetParent()));
            var item = children[1].GetChildren()[1];
            Assert.Equal("b", item.GetName());
            Assert.Equal(AutomationControlType.ListItem, item.GetAutomationControlType());
            var className = OperatingSystem.IsLinux()
                ? ""
                : "li";
            Assert.Equal(className, item.GetClassName());

            // The lines are 20 pixels high, and the button is above the message.
            var top = message.GetBoundingRectangle().Top;
            Assert.Equal(new Point(0, top + 40), item.GetBoundingRectangle().TopLeft);
            Assert.Equal(20, item.GetBoundingRectangle().Height);
            Assert.False(item.IsOffscreen());
            Assert.True(children[2].IsOffscreen());
            children[2].BringIntoView();
            Dispatcher.UIThread.RunJobs();
            Assert.True(item.IsOffscreen());
            Assert.False(children[2].IsOffscreen());
        });
    }

    [Fact]
    public Task ProgramCanOpenLink()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            var children = CreatePeer(window).GetChildren();
            Assert.Null(children[0].GetProvider<IInvokeProvider>());
            children[1].GetProvider<IInvokeProvider>()!.Invoke();
            Assert.Equal(["https://a.example/1"], addresses);
        });
    }

    // The program can use the buttons and tabs of a box, and the content changes with them.
    [Fact]
    public Task ProgramCanScrollBox()
    {
        const string Markup = "<style>.s { overflow: hidden; height: 20px; scroll-marker-group: after tabs } .s > div { height: 20px } .s > div::scroll-marker { content: '*' }"
            + " .s::scroll-button(down) { content: '' }</style><div class=s><div>a</div><div>b</div><div>c</div></div>";
        return ViewerWindow.Run(Markup, window =>
        {
            window.Viewer.PlayAnimations = false;
            Dispatcher.UIThread.RunJobs();
            var message = CreatePeer(window);
            var children = message.GetChildren();
            Assert.Equal(["a", "Scroll down", ""], children.Select(static child => child.GetName()));
            var button = children[1];
            Assert.Equal(AutomationControlType.Button, button.GetAutomationControlType());
            Assert.True(button.IsEnabled());
            Assert.True(button.IsKeyboardFocusable());
            var tabs = children[2].GetChildren();
            Assert.Equal(AutomationControlType.Tab, children[2].GetAutomationControlType());
            Assert.False(children[2].IsKeyboardFocusable());
            Assert.Equal([true, false, false], tabs.Select(IsSelected));
            tabs[2].GetProvider<ISelectionItemProvider>()!.Select();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal([false, false, true], tabs.Select(IsSelected));
            Assert.Equal("c", message.GetChildren()[0].GetName());
            Assert.False(button.IsEnabled());
            tabs[0].GetProvider<IInvokeProvider>()!.Invoke();
            Dispatcher.UIThread.RunJobs();
            button.GetProvider<IInvokeProvider>()!.Invoke();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal([false, true, false], tabs.Select(IsSelected));
        });

        static bool IsSelected(AutomationPeer tab)
        {
            return tab.GetProvider<ISelectionItemProvider>()!.IsSelected;
        }
    }

    [Fact]
    public Task FocusedTabIsAnnounced()
    {
        const string Markup = "<style>.s { overflow: hidden; height: 20px; scroll-marker-group: after tabs } .s > div { height: 20px } .s > div::scroll-marker { content: '*' }"
            + "</style><div class=s><div>a</div><div>b</div></div>";
        return ViewerWindow.Run(Markup, window =>
        {
            window.Viewer.PlayAnimations = false;
            Dispatcher.UIThread.RunJobs();
            var tabs = CreatePeer(window).GetChildren()[1].GetChildren();
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.True(tabs[0].HasKeyboardFocus());
            tabs[1].SetFocus();
            Dispatcher.UIThread.RunJobs();
            Assert.False(tabs[0].HasKeyboardFocus());
            Assert.True(tabs[1].HasKeyboardFocus());
        });
    }

    // The focus of Avalonia is on the link, but the keys still work as before.
    [Fact]
    public Task FocusedLinkIsAnnounced()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            var children = CreatePeer(window).GetChildren();
            window.FirstButton.Focus();
            window.Press(Key.Tab);
            Assert.True(window.Viewer.IsFocused);
            window.Press(Key.Tab);
            Assert.Same(children[1], FindFocusedPeer(window));
            Assert.True(children[1].HasKeyboardFocus());
            Assert.Equal("https://a.example/1", window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            Assert.Same(children[2], FindFocusedPeer(window));
            Assert.False(children[1].HasKeyboardFocus());
            window.Press(Key.Enter);
            Assert.Equal(["https://a.example/2"], addresses);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal("https://a.example/1", window.Viewer.FocusedLink);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.True(window.Viewer.IsFocused);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            Assert.True(window.LastButton.IsFocused);
            Assert.Null(window.Viewer.FocusedLink);
        });
    }

    [Fact]
    public Task ProgramCanMoveTheFocus()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            var children = CreatePeer(window).GetChildren();
            window.LastButton.Focus();
            Assert.False(children[0].IsKeyboardFocusable());
            Assert.True(children[2].IsKeyboardFocusable());
            children[2].SetFocus();
            Assert.Equal("https://a.example/2", window.Viewer.FocusedLink);
            Assert.True(children[2].HasKeyboardFocus());

            // A click returns the focus to the message.
            window.Click(5, 5);
            Assert.True(window.Viewer.IsFocused);
            Assert.False(children[2].HasKeyboardFocus());
        });
    }

    [Fact]
    public Task ElementsSurviveNewLayout()
    {
        return ViewerWindow.Run(TwoLinks, window =>
        {
            var changeCount = 0;
            var message = CreatePeer(window);
            var children = message.GetChildren();
            var width = children[0].GetBoundingRectangle().Width;
            message.ChildrenChanged += (_, _) => changeCount++;
            window.Viewer.Zoom = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(children, message.GetChildren());
            Assert.Equal(0, changeCount);
            Assert.Equal(width * 2, children[0].GetBoundingRectangle().Width, 1.0);
        });
    }

    [Fact]
    public Task NewMessageHasNewElements()
    {
        return ViewerWindow.Run(TwoLinks, async window =>
        {
            var changeCount = 0;
            var message = CreatePeer(window);
            Assert.Equal(3, message.GetChildren().Count);
            message.ChildrenChanged += (_, _) => changeCount++;
            await window.Viewer.Load("<p>other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["other"], message.GetChildren().Select(static child => child.GetName()));
            Assert.Equal(1, changeCount);
            window.Viewer.Clear();
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(message.GetChildren());
        });
    }

    [Fact]
    public Task FieldsReportTheirState()
    {
        const string Markup = "<input type=checkbox checked aria-label=a><input type=radio aria-label=b><input value='text' title=c>"
            + "<select title=d><option>x<option selected>y</select><progress value=1 max=4 title=e></progress><details open><summary>f</summary>g</details>";
        return ViewerWindow.Run(Markup, window =>
        {
            var children = CreatePeer(window).GetChildren();
            Assert.Equal(["a", "b", "c", "d", "e", "f", "g"], children.Select(static child => child.GetName()));
            Assert.Equal(ToggleState.On, children[0].GetProvider<IToggleProvider>()!.ToggleState);
            Assert.False(children[1].GetProvider<ISelectionItemProvider>()!.IsSelected);
            Assert.Equal("text", children[2].GetProvider<IValueProvider>()!.Value);
            Assert.Equal("y", children[3].GetProvider<IValueProvider>()!.Value);
            Assert.Equal(0.25, children[4].GetProvider<IRangeValueProvider>()!.Value / children[4].GetProvider<IRangeValueProvider>()!.Maximum);
            Assert.Equal(ExpandCollapseState.Expanded, children[5].GetProvider<IExpandCollapseProvider>()!.ExpandCollapseState);
            Assert.Null(children[0].GetProvider<IInvokeProvider>());

            // The viewer only displays them.
            Assert.False(children[2].IsEnabled());
        });
    }

    // Many elements share an invisible control, but not all of them.
    [Fact]
    public Task LongMessageHasSeveralOwners()
    {
        const int Count = 600;
        var markup = string.Concat(Enumerable.Range(0, Count).Select(static number => $"<p>{number}"));
        return ViewerWindow.Run(markup, async window =>
        {
            var message = CreatePeer(window);
            Assert.Equal(Count, message.GetChildren().Count);
            var layer = Assert.Single(window.Viewer.GetVisualChildren());
            Assert.Equal(3, layer.GetVisualChildren().Count());
            await window.Viewer.Load("<p>other");
            Dispatcher.UIThread.RunJobs();
            Assert.Single(layer.GetVisualChildren());
        });
    }

    private static AutomationPeer CreatePeer(ViewerWindow window)
    {
        return ControlAutomationPeer.CreatePeerForElement(window.Viewer);
    }

    // The element that Avalonia announces for the current focus
    private static AutomationPeer FindFocusedPeer(ViewerWindow window)
    {
        var control = window.Viewer.GetVisualDescendants().OfType<InputElement>().Single(static element => element.IsFocused);
        return ControlAutomationPeer.CreatePeerForElement((Avalonia.Controls.Control)control);
    }
}
