using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Dom.Elements;
using Xunit;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Typing into text fields. Each letter is about 12 pixels wide, and the text starts at the edge of
// the control.
public sealed class TextFieldTests
{
    private const string Style = "<style>form { margin: 0 } p { margin: 0; height: 30px }"
        + "input, textarea { margin: 0; border: 0; padding: 0; font: 20px/20px \"Courier New\", monospace; vertical-align: top; outline: 0; width: 100px; height: 20px }</style>";

    [Fact]
    public Task TypingChangesValue()
    {
        return Run("<p><input id=a value=ac><p><input id=b>", static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);

            // The first letter replaces the selected text.
            Assert.Equal("ac", window.Viewer.SelectedText);
            window.Type("x");
            window.Type("z");
            window.Press(Key.Left);
            window.Type("y");
            Assert.Equal("xyz", FindValue(window));
            window.Press(Key.Back);
            window.Press(Key.Delete);
            Assert.Equal("x", FindValue(window));
            window.Press(Key.Tab);
            window.Type("b");
            Assert.Equal("b", FindValue(window, "b"));
            Assert.Equal("x", FindValue(window));
        });
    }

    // The Space key usually scrolls the message, and the letters must not do anything else either.
    [Fact]
    public Task KeysForTextDoNotScroll()
    {
        return Run("<p><input id=a><div style='height: 2000px'></div>", static window =>
        {
            window.Click(5, 5);
            window.Press(Key.Space);
            window.Press(Key.Down);
            window.Press(Key.End);
            Assert.Equal(0, window.Scroller.Offset.Y);
            window.Press(Key.PageDown);
            Assert.NotEqual(0, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task ClickPlacesCaret()
    {
        return Run("<p><input id=a value=abcd>", static window =>
        {
            window.Click(FindLetter(2), 10);
            window.Type("x");
            Assert.Equal("abxcd", FindValue(window));
            window.Click(95, 10);
            window.Type("y");
            Assert.Equal("abxcdy", FindValue(window));

            // The caret has the color of the text.
            var place = window.Viewer.Controller.LastCaretBounds;
            Assert.Equal(Colors.Black, window.FindPixel(place.Left, place.Top + 2));
        });
    }

    [Fact]
    public Task MouseSelectsText()
    {
        return Run("<p><input id=a value='one two three'>", static window =>
        {
            window.PressMouse(FindLetter(1), 10);
            window.MoveMouse(FindLetter(3), 10);
            window.ReleaseMouse(FindLetter(3), 10);
            Assert.Equal("ne", window.Viewer.SelectedText);
            Assert.True(window.Viewer.HasSelection);
            window.Click(FindLetter(5), 10, 2);
            Assert.Equal("two", window.Viewer.SelectedText);
            window.Click(FindLetter(5), 10, 3);
            Assert.Equal("one two three", window.Viewer.SelectedText);
            window.Click(FindLetter(1), 10);
            Assert.False(window.Viewer.HasSelection);
            window.Click(FindLetter(4), 10, 1, KeyModifiers.Shift);
            Assert.Equal("ne ", window.Viewer.SelectedText);

            // A click on something else removes the selection.
            window.Click(5, 200);
            Assert.False(window.Viewer.HasSelection);
        });
    }

    // This is usual on Windows. The last word of a line does not have spaces after it.
    [Theory]
    [InlineData("<p><input id=a value='one two three'>", 5, "two ")]
    [InlineData("<p><input id=a value='one two'>", 5, "two")]
    [InlineData("<p><textarea id=a>one\ntwo</textarea>", 1, "one")]
    public Task DoubleClickSelectsSpaces(string markup, int letter, string expected)
    {
        return Run(markup, window =>
        {
            window.Viewer.Controller.SelectSpacesAfterWords = true;
            window.Click(FindLetter(letter), 10, 2);
            Assert.Equal(expected, window.Viewer.SelectedText);
        });
    }

    // The field is narrower than its text.
    [Fact]
    public Task TextFollowsCaret()
    {
        return Run("<p><input id=a value='abcdefghijklmnopqrstuvwxyz'>", static window =>
        {
            window.Click(5, 10);
            Assert.InRange(window.Viewer.Controller.LastCaretBounds.Left, 0, 20);
            window.Press(Key.End);
            Assert.InRange(window.Viewer.Controller.LastCaretBounds.Left, 80, 100);
            window.Press(Key.Home);
            Assert.Equal(0, window.Viewer.Controller.LastCaretBounds.Left);
        });
    }

    [Fact]
    public Task KeysMoveBetweenLines()
    {
        return Run("<textarea id=a style='height: 100px; width: 300px'>\nabcd\nef\nghij</textarea>", static window =>
        {
            window.Click(FindLetter(3), 10);
            window.Press(Key.Down);
            Assert.Equal(1, FindCaretLine(window));
            window.Press(Key.Down);
            window.Type("x");
            Assert.Equal("abcd\nef\nghixj", FindValue(window));
            window.Press(Key.Up);
            window.Press(Key.End);
            window.Press(Key.Enter);
            Assert.Equal("abcd\nef\n\nghixj", FindValue(window));
            Assert.Equal(2, FindCaretLine(window));
            window.Press(Key.End, KeyModifiers.Control);
            window.Press(Key.Enter);

            // The last line is empty, but the caret is still in it.
            Assert.Equal(4, FindCaretLine(window));
            window.Type("y");
            Assert.Equal("abcd\nef\n\nghixj\ny", FindValue(window));
        });
    }

    [Fact]
    public Task TextAreaScrollsToCaret()
    {
        return Run("<textarea id=a style='height: 40px; width: 300px'>\na\nb\nc\nd\ne</textarea>", static window =>
        {
            window.Click(5, 10);
            window.Press(Key.End, KeyModifiers.Control);
            Assert.Equal(1, FindCaretLine(window));
            window.Press(Key.Home, KeyModifiers.Control);
            Assert.Equal(0, FindCaretLine(window));
        });
    }

    [Fact]
    public Task ChangesAreReversible()
    {
        return Run("<p><input id=a value=a><p><input id=b><form><input type=reset style='width: auto'></form>", static window =>
        {
            window.Click(95, 10);
            window.Type("b");
            window.Type("c");
            window.Press(Key.Back);
            window.Press(Key.Z, KeyModifiers.Control);
            Assert.Equal("abc", FindValue(window));
            window.Press(Key.Z, KeyModifiers.Control);
            Assert.Equal("a", FindValue(window));
            window.Press(Key.Y, KeyModifiers.Control);
            Assert.Equal("abc", FindValue(window));

            // Leaving the field does not end this.
            window.Click(5, 40);
            window.Click(5, 10);
            window.Press(Key.Z, KeyModifiers.Control);
            Assert.Equal("a", FindValue(window));
        });
    }

    [Fact]
    public Task ClipboardWorks()
    {
        return ViewerWindow.Run(Style + "<p><input id=a value=abc><p><input id=b><p><input type=password id=c value=secret>", static async window =>
        {
            window.Viewer.InputEnabled = true;
            var clipboard = TopLevel.GetTopLevel(window.Viewer)!.Clipboard!;
            window.Click(5, 10);
            window.Press(Key.A, KeyModifiers.Control);
            window.Press(Key.X, KeyModifiers.Control);
            Assert.Equal("", FindValue(window));
            Assert.Equal("abc", await clipboard.TryGetTextAsync());

            // A field with a single line cannot contain a line break.
            await clipboard.SetTextAsync("one\r\ntwo");
            window.Click(5, 40);
            window.Press(Key.V, KeyModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("one two", FindValue(window, "b"));

            // A password stays where it is.
            window.Click(5, 70);
            window.Press(Key.A, KeyModifiers.Control);
            window.Press(Key.X, KeyModifiers.Control);
            Assert.Equal("secret", FindValue(window, "c"));
            Assert.Equal("one\r\ntwo", await clipboard.TryGetTextAsync());
            Assert.Equal("", window.Viewer.SelectedText);
        });
    }

    [Fact]
    public Task AttributesLimitText()
    {
        return Run("<p><input id=a maxlength=3><p><input id=b readonly value=ab><p><input id=c type=number value=5 max=6>", static window =>
        {
            window.Click(5, 10);
            window.Type("a");
            window.Type("bcd");
            Assert.Equal("abc", FindValue(window));

            // The user can still copy the text of a field that only displays it.
            window.Click(5, 40);
            window.Type("x");
            window.Press(Key.Delete);
            Assert.Equal("ab", FindValue(window, "b"));
            window.Press(Key.A, KeyModifiers.Control);
            Assert.Equal("ab", window.Viewer.SelectedText);
            window.Click(5, 70);
            window.Press(Key.Up);
            window.Press(Key.Up);
            Assert.Equal("6", FindValue(window, "c"));
            window.Press(Key.Down);
            Assert.Equal("5", FindValue(window, "c"));
        });
    }

    // The start of a number is not a valid value yet, but the field still displays it.
    [Fact]
    public Task IncompleteNumberStays()
    {
        return Run("<p><input id=a type=number>", static window =>
        {
            window.Click(5, 10);
            window.Type("x");
            window.Type("-");
            var field = (InputElement)window.Viewer.Document!.FindElementById("a")!;
            Assert.Equal("", field.Value);
            Assert.False(field.CheckValidity());
            window.Type("2");
            Assert.Equal("-2", field.Value);
            Assert.True(field.CheckValidity());
        });
    }

    [Fact]
    public Task EnterSubmitsForm()
    {
        const string Markup = "<form action='https://a.example/'><p><input id=a name=a><p><input name=b></form>"
            + "<form action='https://b.example/'><input name=c></form>";
        return Run(Markup, static window =>
        {
            var uris = new List<string>();
            window.Viewer.FormSubmitted += (_, e) => uris.Add(e.Submission.Uri.Href);

            // The other field is still empty, and the form does not have a button.
            window.Click(5, 10);
            window.Type("x");
            window.Press(Key.Enter);
            Assert.Empty(uris);
            window.Click(5, 70);
            window.Type("y");
            window.Press(Key.Enter);
            Assert.Equal(["https://b.example/?c=y"], uris);
        });
    }

    [Fact]
    public Task EventsReportChanges()
    {
        return Run("<p><input id=a><p><input id=b>", static window =>
        {
            var events = new List<string>();
            var field = window.Viewer.Document!.FindElementById("a")!;
            field.AddEventListener("input", _ => events.Add("input"));
            field.AddEventListener("change", _ => events.Add("change"));
            window.Click(5, 10);
            window.Type("a");
            window.Type("b");
            Assert.Equal(["input", "input"], events);
            window.Click(5, 40);
            Assert.Equal(["input", "input", "change"], events);

            // Nothing has changed this time.
            window.Click(5, 10);
            window.Click(5, 40);
            Assert.Equal(3, events.Count);
        });
    }

    [Fact]
    public Task InputMethodReplacesItsText()
    {
        return Run("<p><input id=a value=ad>", static window =>
        {
            window.Click(FindLetter(1), 10);
            window.Viewer.Controller.SetComposition("x");
            window.Viewer.Controller.SetComposition("xy");
            Assert.Equal("axyd", FindValue(window));
            Assert.Equal("axyd", window.Viewer.Controller.FindSurroundingText(out var start, out _));
            Assert.Equal(3, start);

            // The confirmed text replaces the other one, and is a single step for the user.
            window.Viewer.Controller.SetComposition("");
            window.Type("bc");
            Assert.Equal("abcd", FindValue(window));
            window.Press(Key.Z, KeyModifiers.Control);
            Assert.Equal("ad", FindValue(window));
        });
    }

    [Fact]
    public Task EscapeClearsSearchField()
    {
        return Run("<p><input id=a type=search value=abc>", static window =>
        {
            window.Click(5, 10);
            window.Press(Key.Escape);
            Assert.Equal("", FindValue(window));
        });
    }

    // The arrows show the direction on the screen.
    [Fact]
    public Task ArrowsFollowDirectionOfText()
    {
        return Run("<p><input id=a dir=rtl value='&#x5D0;&#x5D1;&#x5D2;'>", static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Home);
            window.Press(Key.Left);
            window.Type("x");
            Assert.Equal("\u05D0x\u05D1\u05D2", FindValue(window));
        });
    }

    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run(Style + markup, window =>
        {
            window.Viewer.InputEnabled = true;
            test(window);
        });
    }

    // The place between two letters
    private static double FindLetter(int number)
    {
        const double LetterWidth = 12;
        return number * LetterWidth;
    }

    // The number of the visible line with the caret. The first one is zero.
    private static int FindCaretLine(ViewerWindow window)
    {
        const double LineHeight = 20;
        return (int)double.Floor(window.Viewer.Controller.LastCaretBounds.Center.Y / LineHeight);
    }

    private static string FindValue(ViewerWindow window, string id = "a")
    {
        return ((TextFieldElement)window.Viewer.Document!.FindElementById(id)!).Value;
    }
}
