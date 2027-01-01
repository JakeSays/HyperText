using System;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Dom.Elements;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Tests.Hosting;
using HyperText.Ui.Common.Transfer;
using Xunit;

namespace HyperText.Ui.Common.Tests.Viewer;

// The viewer with a toolkit that only exists in memory
public sealed class ViewerControllerTests
{
    private const string TwoLines = "<p>first line</p><p><a href='https://a.example/'>second</a> line</p>";

    // A valid picture with a single pixel
    private const string Picture = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    [Fact]
    public Task DocumentUsesWidthOfContainer()
    {
        return TestWindows.RunViewer("<div style='height: 1000px'></div>", static window =>
        {
            Assert.Equal(500, window.Host.Size.Width);
            Assert.Equal(1000, window.Host.Size.Height);
            Assert.NotNull(window.Controller.CreatePicture());
        });
    }

    [Fact]
    public Task KeysMoveContainer()
    {
        return TestWindows.RunViewer(TwoLines, static window =>
        {
            Assert.True(window.PressKey(InputKey.Down));
            Assert.True(window.PressKey(InputKey.Space));
            Assert.True(window.PressKey(InputKey.Space, InputModifiers.Shift));
            Assert.True(window.PressKey(InputKey.Left));
            Assert.True(window.PressKey(InputKey.End));
            Assert.False(window.PressKey(InputKey.Down, InputModifiers.Shift));
            Assert.Equal([ScrollStep.LineDown, ScrollStep.PageDown, ScrollStep.PageUp, ScrollStep.LineLeft, ScrollStep.End], window.Scroller.Steps);

            // If the control is not in a container, something else can use the key.
            window.Host.Scroller = null;
            Assert.False(window.PressKey(InputKey.Down));
        });
    }

    [Fact]
    public Task LinkReactsToMouse()
    {
        return TestWindows.RunViewer(TwoLines, static window =>
        {
            string? uri = null;
            window.Controller.LinkActivated += (_, e) => uri = e.Uri;
            window.MoveMouse(10, 10);
            Assert.Null(window.Controller.HoveredLink);
            Assert.Equal(PointerShape.Text, window.Host.Pointer);
            window.MoveMouse(10, 30);
            Assert.Equal("https://a.example/", window.Controller.HoveredLink);
            Assert.Equal(PointerShape.Pointer, window.Host.Pointer);
            window.Click(10, 30);
            Assert.Equal("https://a.example/", uri);
            window.Controller.LeavePointer();
            Assert.Null(window.Controller.HoveredLink);
            Assert.Null(window.Host.Pointer);
        });
    }

    [Fact]
    public Task ThirdClickSelectsParagraph()
    {
        return TestWindows.RunViewer(TwoLines, static async window =>
        {
            window.Click(10, 10, 2);
            Assert.Equal("first", window.Controller.SelectedText.Trim());
            window.Host.Advance(TimeSpan.FromSeconds(1));
            window.Click(10, 10, 3);
            Assert.Equal("first line", window.Controller.SelectedText.Trim());
            await window.Controller.Copy();
            Assert.Equal("first line", window.Host.CopiedContent!.Text.Trim());
            Assert.Contains("first line", window.Host.CopiedContent.Markup, StringComparison.Ordinal);
            Assert.Null(window.Host.CopiedContent.Picture);
        });
    }

    [Fact]
    public Task SelectionCanBeDragged()
    {
        return TestWindows.RunViewer(TwoLines, static window =>
        {
            window.Controller.SelectAll();
            window.PressMouse(10, 10);
            window.MoveMouse(12, 10, PointerButtons.Left);
            Assert.Null(window.Host.DraggedContent);
            window.MoveMouse(60, 10, PointerButtons.Left);
            Assert.StartsWith("first line", window.Host.DraggedContent!.Text, StringComparison.Ordinal);
        });
    }

    [Fact]
    public Task MenuShowsShortcutOfSystem()
    {
        return TestWindows.RunViewer(TwoLines, static async window =>
        {
            window.Host.CurrentShortcuts = KeyboardShortcuts.CreateDefaults(true);
            window.Controller.SelectAll();
            await window.Controller.OpenMenu(null);
            var entry = window.Host.Menu!.Entries.Single(entry => entry.Label == window.Controller.MenuLabels.Copy);
            Assert.Equal(new KeyShortcut(InputKey.C, InputModifiers.Meta), entry.Shortcut);
            Assert.True(entry.IsEnabled);
            entry.Action!();
            Assert.NotNull(window.Host.CopiedContent);
        });
    }

    // The next entry of the property applies if the toolkit cannot display images.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ToolkitDecidesAboutPointerImages(bool supportsImages)
    {
        return TestWindows.RunViewer($"<div style='height: 200px; cursor: url({Picture}), wait'></div>", async window =>
        {
            window.Host.SupportsPointerImages = supportsImages;
            await window.Settle();
            window.MoveMouse(100, 100);
            Assert.Equal(supportsImages, window.Host.PointerImage is not null);
            if (!supportsImages)
            {
                Assert.Equal(PointerShape.Wait, window.Host.Pointer);
            }
        });
    }

    [Fact]
    public Task ListOpensBelowField()
    {
        return TestWindows.RunViewer("<select style='margin: 0; width: 100px; height: 20px'><option>one<option disabled>two<option>three</select>", static window =>
        {
            window.Controller.InputEnabled = true;
            window.Host.UpdateLayout();
            window.Click(10, 10);
            var popup = Assert.IsType<OptionPopup>(window.Host.Popup);
            Assert.Equal(100, window.Host.Area.Width);
            Assert.Equal(0, popup.CurrentIndex);
            window.PressKey(InputKey.Down);
            Assert.Equal(2, popup.CurrentIndex);
            window.PressKey(InputKey.Enter);
            Assert.Null(window.Host.Popup);
            Assert.Equal("three", ((SelectElement)window.Controller.Document!.QuerySelector("select")!).Value);
        });
    }

    // As in Chrome, the message disappears after some time.
    [Fact]
    public Task ProblemDisappears()
    {
        return TestWindows.RunViewer("<form action='https://a.example/'><input required style='margin: 0'><button style='margin: 0'>Go</button></form>", static window =>
        {
            window.Controller.InputEnabled = true;
            window.Host.UpdateLayout();
            window.Host.ChangeFocus(true);
            window.PressKey(InputKey.Tab);
            window.PressKey(InputKey.Tab);
            window.PressKey(InputKey.Space);
            var popup = Assert.IsType<ProblemPopup>(window.Host.Popup);
            Assert.NotEmpty(popup.Text);
            window.Host.Advance(popup.Duration - TimeSpan.FromMilliseconds(1));
            Assert.Same(popup, window.Host.Popup);
            window.Host.Advance(TimeSpan.FromMilliseconds(1));
            Assert.Null(window.Host.Popup);
        });
    }

    [Fact]
    public Task FileCanBeDroppedOnField()
    {
        return TestWindows.RunViewer("<input type=file style='margin: 0; width: 200px'>", static async window =>
        {
            var source = new MemorySource(files: [new MemoryFile("a.txt", "a"u8.ToArray())]);
            var drop = new DropInput(new(50, 10), InputModifiers.None, TransferEffects.Copy, source);
            Assert.Null(window.Controller.DragOver(drop));
            window.Controller.InputEnabled = true;
            window.Host.UpdateLayout();
            Assert.Equal(TransferEffects.Copy, window.Controller.DragOver(drop));
            Assert.Equal(TransferEffects.Copy, window.Controller.Drop(drop));
            await window.Settle();
            var field = (InputElement)window.Controller.Document!.QuerySelector("input")!;
            Assert.Equal("a.txt", Assert.Single(field.Files).Name);
        });
    }
}
