using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Xunit;

namespace Std.Html.Controls.Tests.Viewer;

public sealed class KeyboardSelectionTests
{
    private const string Lines = "<div>one two three</div><div>four five six</div><div>seven eight nine</div>";

    // The key for whole words
    private static readonly KeyModifiers Word = OperatingSystem.IsMacOS()
        ? KeyModifiers.Alt
        : KeyModifiers.Control;

    [Fact]
    public Task ShiftExtendsTheSelection()
    {
        return ViewerWindow.Run(Lines, window =>
        {
            window.Click(0, 10);
            Assert.Equal("", window.Viewer.SelectedText);
            window.Press(Key.Right, KeyModifiers.Shift);
            window.Press(Key.Right, KeyModifiers.Shift);
            Assert.Equal("on", window.Viewer.SelectedText);
            window.Press(Key.Left, KeyModifiers.Shift);
            Assert.Equal("o", window.Viewer.SelectedText);
            window.Press(Key.End, KeyModifiers.Shift);
            Assert.Equal("one two three", window.Viewer.SelectedText);
            window.Press(Key.Home, KeyModifiers.Shift);
            Assert.False(window.Viewer.HasSelection);
        });
    }

    [Fact]
    public Task WordsExtendTheSelection()
    {
        return ViewerWindow.Run(Lines, window =>
        {
            window.Click(0, 10);
            window.Press(Key.Right, KeyModifiers.Shift | Word);
            Assert.Equal("one", window.Viewer.SelectedText.TrimEnd());
            window.Press(Key.Right, KeyModifiers.Shift | Word);
            Assert.Equal("one two", window.Viewer.SelectedText.TrimEnd());
        });
    }

    [Fact]
    public Task LinesExtendTheSelection()
    {
        return ViewerWindow.Run(Lines, window =>
        {
            window.Click(0, 10);
            window.Press(Key.Down, KeyModifiers.Shift);
            Assert.Equal("one two three", window.Viewer.SelectedText.TrimEnd());
            window.Press(Key.Down, KeyModifiers.Shift);
            Assert.Equal($"one two three{Environment.NewLine}four five six", window.Viewer.SelectedText.TrimEnd());
            window.Press(Key.Up, KeyModifiers.Shift);
            Assert.Equal("one two three", window.Viewer.SelectedText.TrimEnd());
        });
    }

    // The start of the selection stays where the mouse began.
    [Fact]
    public Task KeyboardContinuesTheMouse()
    {
        return ViewerWindow.Run(Lines, window =>
        {
            window.Click(5, 30, 2);
            Assert.Equal("four", window.Viewer.SelectedText.TrimEnd());
            window.Press(Key.Right, KeyModifiers.Shift | Word);
            Assert.Equal("four five", window.Viewer.SelectedText.TrimEnd());
        });
    }

    // Before the first click, the viewer does not know where the selection starts.
    [Fact]
    public Task NothingIsSelectedWithoutStart()
    {
        return ViewerWindow.Run(Lines, window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Right, KeyModifiers.Shift);
            Assert.False(window.Viewer.HasSelection);
        });
    }

    // If Shift is not pressed, these keys scroll.
    [Fact]
    public Task ArrowsScroll()
    {
        return ViewerWindow.Run("<div style='height: 2000px'>text</div>", window =>
        {
            window.Click(0, 10);
            window.Press(Key.Down);
            Assert.True(window.Scroller.Offset.Y > 0);
            window.Press(Key.Home);
            Assert.Equal(0, window.Scroller.Offset.Y);
            Assert.False(window.Viewer.HasSelection);
        });
    }

    [Fact]
    public Task EndOfTheSelectionScrollsIntoView()
    {
        return ViewerWindow.Run("<div>one</div><div style='height: 2000px'></div><div>two</div>", window =>
        {
            window.Click(0, 10);
            window.Press(Key.Down, KeyModifiers.Shift);
            Assert.Equal("one", window.Viewer.SelectedText.TrimEnd());
            Assert.True(window.Scroller.Offset.Y > 1500);
        });
    }
}
