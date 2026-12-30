using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Threading;
using HyperText.Controls.Fields;
using HyperText.Controls.Tests.Viewer;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Controls.Tests.Accessibility;

// Filling out forms with a screen reader
public sealed class PeerFieldTests
{
    [Fact]
    public Task ProgramChangesFields()
    {
        const string Markup = "<input id=t title=a><input id=s type=range title=b step=10><input id=n type=number title=c><input id=r readonly value=x title=d>";
        return Run(Markup, static window =>
        {
            var children = FindChildren(window);
            children[0].GetProvider<IValueProvider>()!.SetValue("text");
            children[1].GetProvider<IRangeValueProvider>()!.SetValue(72);
            children[2].GetProvider<IRangeValueProvider>()!.SetValue(2.5);
            Assert.Equal("text", FindField(window, "t").Value);
            Assert.Equal("70", FindField(window, "s").Value);
            Assert.Equal("2.5", FindField(window, "n").Value);

            // The user can only read the last one.
            Assert.True(children[3].IsEnabled());
            Assert.True(children[3].GetProvider<IValueProvider>()!.IsReadOnly);
            children[3].GetProvider<IValueProvider>()!.SetValue("y");
            Assert.Equal("x", FindField(window, "r").Value);
            Assert.IsType<BodyElement>(window.Viewer.Document!.FocusedElement);
        });
    }

    [Fact]
    public Task ProgramPressesButtons()
    {
        const string Markup = "<form action='https://a.example/'><input type=checkbox name=c title=a><input type=radio name=r value=1 title=b><input type=submit></form>";
        return Run(Markup, static window =>
        {
            var addresses = new List<string>();
            window.Viewer.FormSubmitted += (_, e) => addresses.Add(e.Submission.Address.Href);
            var children = FindChildren(window);
            var toggle = children[0].GetProvider<IToggleProvider>()!;
            toggle.Toggle();
            Assert.Equal(ToggleState.On, toggle.ToggleState);
            children[1].GetProvider<ISelectionItemProvider>()!.Select();
            Assert.True(children[1].GetProvider<ISelectionItemProvider>()!.IsSelected);
            children[2].GetProvider<IInvokeProvider>()!.Invoke();
            Assert.Equal(["https://a.example/?c=on&r=1"], addresses);
        });
    }

    [Fact]
    public Task ProgramUsesLists()
    {
        const string Markup = "<select id=m title=a><option>one<option>two</select><select id=l size=3 multiple title=b><option>one<option>two<option disabled>three</select>";
        return Run(Markup, static window =>
        {
            var children = FindChildren(window);
            var menu = children[0].GetProvider<IExpandCollapseProvider>()!;
            Assert.Equal(ExpandCollapseState.Collapsed, menu.ExpandCollapseState);
            menu.Expand();
            Assert.Equal(ExpandCollapseState.Expanded, menu.ExpandCollapseState);
            menu.Collapse();
            Assert.Equal(ExpandCollapseState.Collapsed, menu.ExpandCollapseState);
            var options = children[1].GetChildren();
            Assert.Equal([true, true, false], options.Select(static option => option.IsEnabled()));
            options[0].GetProvider<ISelectionItemProvider>()!.Select();
            options[1].GetProvider<ISelectionItemProvider>()!.AddToSelection();
            options[2].GetProvider<ISelectionItemProvider>()!.AddToSelection();
            Assert.Equal("one, two", children[1].GetProvider<IValueProvider>()?.Value ?? FindSelection(window, "l"));
            options[0].GetProvider<ISelectionItemProvider>()!.RemoveFromSelection();
            Assert.Equal("two", FindSelection(window, "l"));
        });
    }

    // A screen reader announces what the user has changed.
    [Fact]
    public Task ChangesAreReported()
    {
        return Run("<style>input { margin: 0; vertical-align: top }</style><input type=checkbox title=a style='width: 20px; height: 20px'><input title=b>", static window =>
        {
            var changes = new List<AutomationProperty>();
            var children = FindChildren(window);
            children[0].PropertyChanged += (_, e) => changes.Add(e.Property);
            children[1].PropertyChanged += (_, e) => changes.Add(e.Property);
            window.Click(10, 10);
            Assert.Equal([TogglePatternIdentifiers.ToggleStateProperty], changes);
            window.Click(40, 10);
            window.Type("x");
            Assert.Equal([TogglePatternIdentifiers.ToggleStateProperty, ValuePatternIdentifiers.ValueProperty], changes);
        });
    }

    [Fact]
    public Task HostTranslatesWords()
    {
        return ViewerWindow.Run("", static async window =>
        {
            window.Viewer.InputEnabled = true;
            window.Viewer.FieldLabels = new FieldLabels { Submit = "Senden", MissingValue = "Bitte ausfüllen" };
            await window.Viewer.Load("<form><input type=submit><input id=t required></form>");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Senden", FindChildren(window)[0].GetName());
            Assert.Equal("Bitte ausfüllen", FindField(window, "t").ValidationMessage);
        });
    }

    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.InputEnabled = true;
            Dispatcher.UIThread.RunJobs();
            test(window);
        });
    }

    private static IReadOnlyList<AutomationPeer> FindChildren(ViewerWindow window)
    {
        return ControlAutomationPeer.CreatePeerForElement(window.Viewer).GetChildren();
    }

    private static InputElement FindField(ViewerWindow window, string id)
    {
        return (InputElement)window.Viewer.Document!.FindElementById(id)!;
    }

    private static string FindSelection(ViewerWindow window, string id)
    {
        var list = (SelectElement)window.Viewer.Document!.FindElementById(id)!;
        return string.Join(", ", list.SelectedOptions.Cast<OptionElement>().Select(static option => option.Text));
    }
}
