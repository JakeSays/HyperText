using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Choosing options in lists. Each visible option is 20 pixels high, and the first one is at the top
// of the control.
public sealed class OptionListTests
{
    private const string Style = "<style>form { margin: 0 } select { margin: 0; border: 0; padding: 0; vertical-align: top; width: 100px }"
        + "option { height: 20px; padding: 0 }</style>";

    private const string Menu = "<form><select id=s><option>one<option disabled>two<option>three<option>four</select><input type=reset></form>";
    private const string List = "<select id=s size=4 multiple><option>one<option>two<option disabled>three<option>four</select>";

    [Fact]
    public Task KeysChangeClosedList()
    {
        return Run(Menu, static window =>
        {
            var changeCount = 0;
            FindSelect(window).AddEventListener("change", _ => changeCount++);
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Down);
            Assert.Equal("three", FindChoice(window));
            window.Press(Key.Right);
            Assert.Equal("four", FindChoice(window));
            Assert.Equal(2, changeCount);

            // The list does not go on at the other end.
            window.Press(Key.Down);
            Assert.Equal("four", FindChoice(window));
            Assert.Equal(2, changeCount);
            window.Press(Key.Home);
            Assert.Equal("one", FindChoice(window));
        });
    }

    [Fact]
    public Task KeysChooseInOpenList()
    {
        return Run(Menu, static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Space);
            window.Press(Key.End);
            Assert.Equal("one", FindChoice(window));
            window.Press(Key.Enter);
            Assert.Equal("four", FindChoice(window));

            // The Escape key closes the list, and the choice stays.
            window.Press(Key.Down, KeyModifiers.Alt);
            window.Press(Key.Home);
            window.Press(Key.Escape);
            Assert.Equal("four", FindChoice(window));
            window.Press(Key.Up);
            Assert.Equal("three", FindChoice(window));
        });
    }

    [Fact]
    public Task ClickOpensList()
    {
        return Run(Menu, static window =>
        {
            window.Click(20, 5);
            window.Press(Key.Down);
            Assert.Equal("one", FindChoice(window));
            window.Press(Key.Tab);
            Assert.Equal("three", FindChoice(window));
            Assert.NotSame(FindSelect(window), window.Viewer.Document!.FocusedElement);
        });
    }

    [Fact]
    public Task LettersFindOption()
    {
        const string Markup = "<select id=s><option>apple<option>new age<option>new york<option>berry</select><div style='height: 2000px'></div>";
        return Run(Markup, static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Type("n");
            Assert.Equal("new age", FindChoice(window));
            window.Type("ew");

            // Within a word, a space is a letter like all others.
            window.Press(Key.Space);
            window.Type(" ");
            window.Type("y");
            Assert.Equal("new york", FindChoice(window));
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task MouseChoosesVisibleOptions()
    {
        return Run(List, static window =>
        {
            window.Click(10, 30);
            Assert.Equal("two", FindChoice(window));
            window.Click(10, 70, 1, KeyModifiers.Control);
            Assert.Equal("two four", FindChoice(window));
            window.Click(10, 10);
            Assert.Equal("one", FindChoice(window));

            // A disabled option stays off, even in the middle of a range.
            window.Click(10, 70, 1, KeyModifiers.Shift);
            Assert.Equal("one two four", FindChoice(window));
            window.Click(10, 50);
            Assert.Equal("one two four", FindChoice(window));
        });
    }

    [Fact]
    public Task DraggingChoosesRange()
    {
        return Run(List, static window =>
        {
            var changeCount = 0;
            FindSelect(window).AddEventListener("change", _ => changeCount++);
            window.PressMouse(10, 10);
            window.MoveMouse(10, 30);
            window.MoveMouse(10, 70);
            Assert.Equal("one two four", FindChoice(window));
            window.MoveMouse(10, 30);
            Assert.Equal("one two", FindChoice(window));
            Assert.Equal(0, changeCount);
            window.ReleaseMouse(10, 30);
            Assert.Equal(1, changeCount);
        });
    }

    [Fact]
    public Task KeysChooseVisibleOptions()
    {
        return Run(List, static window =>
        {
            window.Click(10, 10);
            window.Press(Key.Down);
            Assert.Equal("two", FindChoice(window));
            window.Press(Key.Down, KeyModifiers.Shift);
            Assert.Equal("two four", FindChoice(window));
            window.Press(Key.A, KeyModifiers.Control);
            Assert.Equal("one two four", FindChoice(window));

            // With the Control key, the arrow keys only move, and the Space key changes a single
            // option.
            window.Press(Key.End, KeyModifiers.Control);
            window.Press(Key.Up, KeyModifiers.Control);
            Assert.Equal("one two four", FindChoice(window));

            // A ring displays where the user is.
            var color = window.FindPixel(50, 20);
            Assert.NotEqual(color, window.FindPixel(50, 30));
            window.Press(Key.Home, KeyModifiers.Control);
            Assert.NotEqual(color, window.FindPixel(50, 20));
            Assert.Equal(color, window.FindPixel(50, 0));
            window.Press(Key.Space);
            Assert.Equal("two four", FindChoice(window));
        });
    }

    [Fact]
    public Task ResetDoesNotHideNextChange()
    {
        return Run(Menu, static window =>
        {
            var changeCount = 0;
            FindSelect(window).AddEventListener("change", _ => changeCount++);
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.End);
            window.Press(Key.Tab);
            window.Press(Key.Enter);
            Assert.Equal("one", FindChoice(window));
            window.Press(Key.Tab, KeyModifiers.Shift);
            window.Press(Key.End);
            Assert.Equal("four", FindChoice(window));
            Assert.Equal(2, changeCount);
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

    private static SelectElement FindSelect(ViewerWindow window)
    {
        return (SelectElement)window.Viewer.Document!.FindElementById("s")!;
    }

    // The texts of all options that are on
    private static string FindChoice(ViewerWindow window)
    {
        return string.Join(' ', FindSelect(window).SelectedOptions.Cast<OptionElement>().Select(static option => option.Text));
    }
}
