using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using Xunit;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// The parts of fields that react to the mouse: the button of a slider, the small buttons in text
// fields, and suggestions
public sealed class FieldPartTests
{
    // Where the middle of a slider's button is at both ends
    private const double SliderStart = 8;
    private const double SliderEnd = 92;

    // A place in the small buttons at the end of a text field
    private const double ButtonLeft = 94;

    private const string Style = "<style>form { margin: 0 } p { margin: 0; height: 30px }"
        + "input { margin: 0; border: 0; padding: 0; font: 20px/20px \"Courier New\", monospace; vertical-align: top; outline: 0; width: 100px; height: 20px }</style>";

    private const string Suggestions = "<datalist id=l><option>apple<option disabled>avocado<option>banana<option value=x label=pear></datalist>";

    [Fact]
    public Task MouseMovesSlider()
    {
        return Run("<p><input id=a type=range>", static window =>
        {
            var events = RecordEvents(window);
            window.PressMouse(SliderEnd, 10);
            Assert.Equal("100", FindValue(window));
            window.MoveMouse((SliderStart + SliderEnd) / 2, 10);
            Assert.Equal("50", FindValue(window));

            // The mouse can leave the slider.
            window.MoveMouse(300, 100);
            Assert.Equal("100", FindValue(window));
            window.MoveMouse(SliderStart, 100);
            Assert.Equal("0", FindValue(window));
            Assert.DoesNotContain("change", events);
            window.ReleaseMouse(SliderStart, 100);
            Assert.Equal(["input", "input", "input", "input", "change"], events);
        });
    }

    [Fact]
    public Task SliderFollowsStepAndDirection()
    {
        return Run("<p><input id=a type=range min=0 max=10 step=5><p><input id=b type=range dir=rtl>", static window =>
        {
            window.Click(SliderStart + 25, 10);
            Assert.Equal("5", FindValue(window));
            window.Click(SliderStart, 40);
            Assert.Equal("100", FindValue(window, "b"));
        });
    }

    // The options of a slider are marks, and the button goes to a mark that is close to the mouse.
    [Fact]
    public Task SliderStopsAtMarks()
    {
        return Run("<p><input id=a type=range list=m><datalist id=m><option>30<option>60</datalist>", static window =>
        {
            const double PixelsPerStep = (SliderEnd - SliderStart) / 100;
            const double Mark = SliderStart + (30 * PixelsPerStep);
            window.PressMouse(Mark + 4, 10);
            Assert.Equal("30", FindValue(window));
            window.MoveMouse(Mark - 4, 10);
            Assert.Equal("30", FindValue(window));
            window.MoveMouse(Mark + (10 * PixelsPerStep), 10);
            Assert.Equal("40", FindValue(window));
            window.ReleaseMouse(Mark + (10 * PixelsPerStep), 10);
        });
    }

    // The theme draws a field in darker colors under the mouse, but only if the user can fill it
    // out.
    [Fact]
    public Task FieldsReactToMouse()
    {
        const string Markup = "<p><input id=a type=range><p><button style='width: 100px; height: 20px'></button>";
        return Run(Markup, static window =>
        {
            const double Thumb = 50;
            var normal = window.FindPixel(Thumb, 10);
            window.MoveMouse(SliderEnd, 10);
            Assert.Equal(normal, window.FindPixel(Thumb, 10));
            window.MoveMouse(Thumb, 10);
            var hovered = window.FindPixel(Thumb, 10);
            Assert.NotEqual(normal, hovered);
            window.PressMouse(Thumb, 10);
            Assert.NotEqual(hovered, window.FindPixel(Thumb, 10));

            // The mouse has gone to the button while the user pressed the slider.
            var button = window.FindPixel(50, 40);
            window.MoveMouse(Thumb, 40);
            Assert.Equal(button, window.FindPixel(50, 40));
            window.ReleaseMouse(Thumb, 40);
            Assert.Equal(normal, window.FindPixel(Thumb, 10));
            Assert.NotEqual(button, window.FindPixel(50, 40));
            window.Viewer.InputEnabled = false;
            Assert.Equal(button, window.FindPixel(50, 40));
        });
    }

    [Fact]
    public Task KeysMoveSlider()
    {
        return Run("<p><input id=a type=range value=50><div style='height: 2000px'></div>", static window =>
        {
            var events = RecordEvents(window);
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Up);
            Assert.Equal("51", FindValue(window));
            window.Press(Key.Left);
            Assert.Equal("50", FindValue(window));
            window.Press(Key.PageDown);
            Assert.Equal("40", FindValue(window));
            window.Press(Key.End);
            Assert.Equal("100", FindValue(window));
            Assert.Equal(8, events.Count);

            // At the end, nothing changes, and the message must not scroll.
            window.Press(Key.PageUp);
            Assert.Equal(8, events.Count);
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task ArrowsChangeNumber()
    {
        return Run("<p><input id=a type=number value=5 max=6>", static window =>
        {
            window.Click(ButtonLeft, 4);
            Assert.Equal("6", FindValue(window));
            window.Click(ButtonLeft, 4);
            Assert.Equal("6", FindValue(window));
            window.Click(ButtonLeft, 16);
            Assert.Equal("5", FindValue(window));
        });
    }

    // The buttons would not have any effect in a message that only displays its fields.
    [Fact]
    public Task ButtonsAreOnlyVisibleForInput()
    {
        return ViewerWindow.Run(Style + "<p><input id=a type=number value=5>", static window =>
        {
            window.MoveMouse(ButtonLeft, 10);
            Assert.Equal(Colors.White, window.FindPixel(ButtonLeft, 5));
            window.Viewer.InputEnabled = true;
            Assert.NotEqual(Colors.White, window.FindPixel(ButtonLeft, 5));
            window.MoveMouse(10, 200);
            Assert.Equal(Colors.White, window.FindPixel(ButtonLeft, 5));
            window.Click(5, 10);
            window.MoveMouse(10, 200);
            Assert.NotEqual(Colors.White, window.FindPixel(ButtonLeft, 5));
        });
    }

    [Fact]
    public Task CrossClearsSearchField()
    {
        return Run("<p><input id=a type=search value=abc>", static window =>
        {
            // The button only works if the user releases the mouse above it.
            const double CrossLeft = 88;
            window.PressMouse(CrossLeft, 10);
            window.ReleaseMouse(10, 100);
            Assert.Equal("abc", FindValue(window));
            window.Click(CrossLeft, 10);
            Assert.Equal("", FindValue(window));
        });
    }

    [Fact]
    public Task TypingFindsSuggestions()
    {
        return Run("<form action='https://a.example/'><input id=a name=a list=l></form>" + Suggestions, static window =>
        {
            var submissionCount = 0;
            window.Viewer.FormSubmitted += (_, _) => submissionCount++;
            window.Click(5, 10);
            window.Type("a");
            window.Press(Key.Down);
            window.Press(Key.Down);

            // The suggestion only replaces the text when the user confirms it.
            Assert.Equal("a", FindValue(window));
            window.Press(Key.Enter);
            Assert.Equal("banana", FindValue(window));
            Assert.Equal(0, submissionCount);

            // The user has not gone to a suggestion this time, so the key submits the form.
            window.Type("x");
            window.Press(Key.Enter);
            Assert.Equal(1, submissionCount);
        });
    }

    [Fact]
    public Task LabelsFindSuggestions()
    {
        return Run("<input id=a list=l>" + Suggestions, static window =>
        {
            window.Click(5, 10);
            window.Type("PEA");
            window.Press(Key.Down);
            window.Press(Key.Enter);
            Assert.Equal("x", FindValue(window));

            // The Escape key only closes the suggestions.
            window.Press(Key.A, KeyModifiers.Control);
            window.Type("b");
            window.Press(Key.Down);
            window.Press(Key.Escape);
            Assert.Equal("b", FindValue(window));
        });
    }

    [Fact]
    public Task SuggestionReplacesLastAddress()
    {
        const string Markup = "<input id=a type=email multiple list=l><datalist id=l><option>one@a.example<option>two@a.example</datalist>";
        return Run(Markup, static window =>
        {
            window.Click(5, 10);
            window.Type("x@a.example,tw");
            window.Press(Key.Down);
            window.Press(Key.Enter);
            Assert.Equal("x@a.example,two@a.example", FindValue(window));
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

    private static List<string> RecordEvents(ViewerWindow window)
    {
        var events = new List<string>();
        var field = window.Viewer.Document!.FindElementById("a")!;
        field.AddEventListener("input", _ => events.Add("input"));
        field.AddEventListener("change", _ => events.Add("change"));
        return events;
    }

    private static string FindValue(ViewerWindow window, string id = "a")
    {
        return ((InputElement)window.Viewer.Document!.FindElementById(id)!).Value;
    }
}
