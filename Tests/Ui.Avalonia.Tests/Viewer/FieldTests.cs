using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using HyperText.Dom.Forms;
using HyperText.Style.Selectors;
using Xunit;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Fields that react to a click, and submitting forms
public sealed class FieldTests
{
    // Each field has a line of its own, which is 20 pixels high.
    private const string Style = "<style>form { margin: 0 } p { margin: 0; height: 20px } input, button { margin: 0; vertical-align: top }</style>";

    [Fact]
    public Task FieldsDoNotReactByDefault()
    {
        const string Markup = "<p><input type=checkbox id=a><p><a href='https://a.example/'>link</a>";
        return ViewerWindow.Run(Style + Markup, static window =>
        {
            Assert.False(window.Viewer.InputEnabled);
            window.Click(5, 5);
            Assert.False(FindInput(window, "a").IsChecked);

            // The Tab key only goes to the link.
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Equal("https://a.example/", window.Viewer.FocusedLink);
        });
    }

    [Fact]
    public Task ClickChangesCheckBox()
    {
        const string Markup = "<p><input type=checkbox id=a><p><label for=a>label</label><p><input type=checkbox id=b disabled>";
        return RunWithInput(Markup, static window =>
        {
            var field = FindInput(window, "a");
            window.Click(5, 5);
            Assert.True(field.IsChecked);
            Assert.Same(field, window.Viewer.Document!.FocusedElement);
            window.Click(10, 30);
            Assert.False(field.IsChecked);

            // A click on a disabled field does not have any effect, except that the other one loses
            // the focus.
            window.Click(5, 45);
            Assert.False(FindInput(window, "b").IsChecked);
            Assert.NotSame(field, window.Viewer.Document.FocusedElement);
        });
    }

    [Fact]
    public Task MovingAwayCancelsClick()
    {
        return RunWithInput("<p><input type=checkbox id=a><p>text", static window =>
        {
            window.PressMouse(5, 5);
            window.MoveMouse(30, 30);
            window.ReleaseMouse(30, 30);
            Assert.False(FindInput(window, "a").IsChecked);
            Assert.False(window.Viewer.HasSelection);
        });
    }

    [Fact]
    public Task SpaceChangesCheckBox()
    {
        return RunWithInput("<p><input type=checkbox id=a><p><input type=checkbox id=b>", static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Space);
            Assert.True(FindInput(window, "a").IsChecked);
            window.Press(Key.Tab);
            window.Press(Key.Space);
            window.Press(Key.Space);
            Assert.False(FindInput(window, "b").IsChecked);
        });
    }

    // The Tab key goes to the button that is on, and the arrow keys to the others.
    [Fact]
    public Task ArrowsChooseRadioButton()
    {
        const string Markup = "<p><input type=radio name=n id=a><p><input type=radio name=n id=b checked><p><input type=radio name=n id=c disabled>"
            + "<p><input type=radio name=n id=d><p><input type=checkbox id=e>";
        return RunWithInput(Markup, static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Equal("b", window.Viewer.Document!.FocusedElement!.Id);
            window.Press(Key.Down);
            Assert.Equal("d", FindChecked(window));
            window.Press(Key.Right);
            Assert.Equal("a", FindChecked(window));
            window.Press(Key.Up);
            Assert.Equal("d", FindChecked(window));
            Assert.Equal("d", window.Viewer.Document.FocusedElement!.Id);
            window.Press(Key.Tab);
            Assert.Equal("e", window.Viewer.Document.FocusedElement!.Id);
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal("d", window.Viewer.Document.FocusedElement!.Id);
        });
    }

    [Fact]
    public Task ButtonSubmitsForm()
    {
        const string Markup = "<form action='https://a.example/send'><p><input name=a value=1><p><button name=b value=2>send</button></form>";
        return RunWithInput(Markup, static window =>
        {
            var submissions = Collect(window);
            window.Click(10, 30);
            Assert.Equal("https://a.example/send?a=1&b=2", Assert.Single(submissions).Uri.Href);

            // The Space key and the Enter key work like a click.
            window.Press(Key.Space);
            window.Press(Key.Enter);
            Assert.Equal(3, submissions.Count);
        });
    }

    [Fact]
    public Task ImageSubmitsPlace()
    {
        const string Markup = "<form action='https://a.example/'><input type=image name=i alt='' style='width: 50px; height: 40px; border: 5px solid'></form>";
        return RunWithInput(Markup, static window =>
        {
            var submissions = Collect(window);
            window.Click(25, 15);
            Assert.Equal("https://a.example/?i.x=20&i.y=10", Assert.Single(submissions).Uri.Href);
        });
    }

    [Fact]
    public Task ResetButtonRestoresFields()
    {
        const string Markup = "<form><p><input type=checkbox id=a checked><p><input type=reset></form>";
        return RunWithInput(Markup, static window =>
        {
            window.Click(5, 5);
            Assert.False(FindInput(window, "a").IsChecked);
            window.Click(10, 30);
            Assert.True(FindInput(window, "a").IsChecked);
        });
    }

    // The host only gets a form with valid values. Otherwise, the first field with a problem gets
    // the focus.
    [Fact]
    public Task WrongValueStopsForm()
    {
        const string Markup = "<form action='https://a.example/'><p><input type=checkbox id=a required><p><button>send</button></form>";
        return RunWithInput(Markup, static window =>
        {
            var submissions = Collect(window);
            window.Click(10, 30);
            Assert.Empty(submissions);
            Assert.Equal("a", window.Viewer.Document!.FocusedElement!.Id);
            window.Click(5, 5);
            window.Click(10, 30);
            Assert.Single(submissions);
        });
    }

    // A host can load another message as the reaction to a form.
    [Fact]
    public Task HostCanReplaceMessage()
    {
        return RunWithInput("<form action='https://a.example/'><button>send</button></form>", static window =>
        {
            window.Viewer.FormSubmitted += (_, _) => window.Viewer.Clear();
            window.Click(10, 10);
            Assert.Null(window.Viewer.Document);
        });
    }

    // The label is a usual text, so the user can select it.
    [Fact]
    public Task DraggingSelectsLabel()
    {
        return RunWithInput("<p><label>label <input type=checkbox id=a></label>", static window =>
        {
            window.PressMouse(2, 10);
            window.MoveMouse(25, 10);
            window.ReleaseMouse(25, 10);
            Assert.True(window.Viewer.HasSelection);
            Assert.False(FindInput(window, "a").IsChecked);
        });
    }

    [Fact]
    public Task SettingAppliesAtOnce()
    {
        return RunWithInput("<p><input type=checkbox id=a>", static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Equal("a", window.Viewer.Document!.FocusedElement!.Id);
            window.Viewer.InputEnabled = false;
            Assert.NotEqual("a", window.Viewer.Document.FocusedElement!.Id);
            window.Click(5, 5);
            Assert.False(FindInput(window, "a").IsChecked);
        });
    }

    // A click does not display the ring around a button, but the next key does.
    [Fact]
    public Task KeyDisplaysFocus()
    {
        const string Markup = "<style>button { border: 0; width: 100px; height: 20px; background: white } button:focus-visible { background: red }</style><button type=button></button>";
        return RunWithInput(Markup, static window =>
        {
            window.Click(50, 10);
            Assert.Equal(Colors.White, window.FindPixel(50, 10));
            window.Press(Key.LeftShift);
            Assert.Equal(Colors.Red, window.FindPixel(50, 10));
            window.Click(50, 100);
            window.Click(50, 10);
            Assert.Equal(Colors.White, window.FindPixel(50, 10));
        });
    }

    private static Task RunWithInput(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run(Style + markup, window =>
        {
            window.Viewer.InputEnabled = true;
            test(window);
        });
    }

    private static List<FormSubmission> Collect(ViewerWindow window)
    {
        var submissions = new List<FormSubmission>();
        window.Viewer.FormSubmitted += (_, e) => submissions.Add(e.Submission);
        return submissions;
    }

    private static InputElement FindInput(ViewerWindow window, string id)
    {
        return (InputElement)window.Viewer.Document!.FindElementById(id)!;
    }

    private static string? FindChecked(ViewerWindow window)
    {
        return window.Viewer.Document!.QuerySelectorAll("input:checked").Single().Id;
    }
}
