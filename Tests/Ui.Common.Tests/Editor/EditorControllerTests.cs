using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Editing.Commands;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Tests.Hosting;
using HyperText.Ui.Common.Transfer;
using SkiaSharp;
using Xunit;

namespace HyperText.Ui.Common.Tests.Editor;

// The editor with a toolkit that only exists in memory
public sealed class EditorControllerTests
{
    // How long the caret stays visible or hidden
    private static readonly TimeSpan BlinkInterval = TimeSpan.FromMilliseconds(530);

    private static readonly byte[] Picture = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    [Fact]
    public Task TypingReportsEachStep()
    {
        return TestWindows.RunEditor("", static async window =>
        {
            var stateCount = 0;
            var typedText = "";
            var typedPlace = 0d;
            window.Controller.StateChanged += (_, _) => stateCount++;
            window.Controller.TextTyped += (_, e) =>
            {
                typedText += e.Text;
                typedPlace = window.Controller.CaretBounds!.Value.Left;
            };
            Assert.True(window.Controller.IsEmpty);
            var start = window.Controller.CaretBounds!.Value.Left;
            window.Controller.EnterText("Hello");
            await window.Settle();
            Assert.Equal(1, stateCount);
            Assert.Equal("Hello", typedText);

            // The caret already has its new place.
            Assert.True(typedPlace > start);
            Assert.Equal("Hello", window.Controller.GetTextBeforeCaret(10));
            Assert.False(window.Controller.IsEmpty);
        });
    }

    [Fact]
    public Task CaretBlinks()
    {
        return TestWindows.RunEditor("<p>text</p>", static window =>
        {
            window.PressKey(InputKey.Right);
            var visibleCaret = window.Controller.CreatePicture();
            window.Host.Advance(BlinkInterval);
            Assert.NotEqual(visibleCaret, window.Controller.CreatePicture());
            window.Host.Advance(BlinkInterval);
            Assert.Equal(visibleCaret, window.Controller.CreatePicture());

            // The caret disappears together with the focus.
            window.Host.ChangeFocus(false);
            var hiddenCaret = window.Controller.CreatePicture();
            Assert.NotEqual(visibleCaret, hiddenCaret);
            window.Host.Advance(BlinkInterval);
            Assert.Equal(hiddenCaret, window.Controller.CreatePicture());
            return Task.CompletedTask;
        });
    }

    // The user returns from another program and goes on writing the same address.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task LeavingCompletesLink(bool isOtherApplication)
    {
        return TestWindows.RunEditor("", window =>
        {
            var destination = isOtherApplication
                ? FocusDestination.OtherApplication
                : FocusDestination.OtherControl;
            window.Type("https://a.example");
            window.Host.ChangeFocus(false, destination);
            Assert.Equal(!isOtherApplication, window.Controller.GetHtml().Contains("<a ", StringComparison.Ordinal));
            return Task.CompletedTask;
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShortcutsFollowSystem(bool isApple)
    {
        return TestWindows.RunEditor("", window =>
        {
            var command = isApple
                ? InputModifiers.Meta
                : InputModifiers.Control;
            window.Host.CurrentShortcuts = KeyboardShortcuts.CreateDefaults(isApple);
            window.Type("a");
            Assert.True(window.PressKey(InputKey.Z, command));
            Assert.True(window.Controller.IsEmpty);
            Assert.True(window.PressKey(InputKey.Z, command | InputModifiers.Shift));
            Assert.False(window.Controller.IsEmpty);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public Task CutMovesContentToClipboard()
    {
        return TestWindows.RunEditor("<p>one <b>two</b></p>", static async window =>
        {
            window.PressKey(InputKey.A, InputModifiers.Control);
            await window.Controller.Cut();
            await window.Settle();
            Assert.True(window.Controller.IsEmpty);
            var content = window.Host.CopiedContent!;
            Assert.Equal("one two", content.Text.Trim());
            window.Host.Clipboard = new MemorySource(content.Text, content.Markup);
            await window.Controller.Paste();
            Assert.Contains("two</b>", window.Controller.GetHtml(), StringComparison.Ordinal);
        });
    }

    // Browsers copy a picture together with its URI, which does not work for everybody.
    [Fact]
    public Task PictureIsBetterThanItsUri()
    {
        return TestWindows.RunEditor("", static async window =>
        {
            window.Host.Clipboard = new MemorySource(markup: "<img src='https://a.example/a.png'>", picture: Picture);
            await window.Controller.Paste();
            var markup = window.Controller.GetHtml();
            Assert.Contains("<img", markup, StringComparison.Ordinal);
            Assert.DoesNotContain("a.example", markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public Task HostReceivesOtherFiles()
    {
        return TestWindows.RunEditor("", static async window =>
        {
            ImmutableArray<TransferFile> receivedFiles = [];
            window.Controller.FilesReceived += files => receivedFiles = files;
            var folder = new MemoryFile("folder", null);
            var text = new MemoryFile("a.txt", "text"u8.ToArray());
            window.Host.Clipboard = new MemorySource(files: [folder, new MemoryFile("a.png", Picture), text]);
            await window.Controller.Paste();
            Assert.Equal([folder, text], receivedFiles);
            Assert.Contains("<img", window.Controller.GetHtml(), StringComparison.Ordinal);
        });
    }

    [Fact]
    public Task DroppedTextIsSelected()
    {
        return TestWindows.RunEditor("<p>text</p>", static async window =>
        {
            var drop = new DropInput(new(400, 20), InputModifiers.None, TransferEffects.Copy | TransferEffects.Move, new MemorySource("new"));
            Assert.Equal(TransferEffects.Copy, window.Controller.DragOver(drop));
            Assert.Equal(TransferEffects.Copy, window.Controller.Drop(drop));
            await window.Settle();
            Assert.Equal("textnew", window.Controller.GetPlainText().Trim());
            Assert.Equal("new", window.Controller.SelectedText);

            // The editor always knows what a drop does, so nothing around it can use the content.
            var empty = new DropInput(new(400, 20), InputModifiers.None, TransferEffects.Copy, new MemorySource());
            Assert.Equal(TransferEffects.None, window.Controller.DragOver(empty));
        });
    }

    // The document moves below the mouse, which stays at its place near the edge.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task DropCaretFollowsScrolling(bool isDelayed)
    {
        var lines = string.Concat(Enumerable.Range(1, 60).Select(static number => $"<p style='margin: 0; font: 14px/20px Arial'>line {number}</p>"));
        return TestWindows.RunEditor(lines, window =>
        {
            window.Scroller.IsDelayed = isDelayed;
            window.Controller.DragOver(CreateDrop());
            var firstPixels = Draw(window);
            window.Host.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(window.Scroller.MaximumPosition.Y, window.Scroller.Position.Y);
            var pixels = Draw(window);
            Assert.False(pixels.AsSpan().SequenceEqual(firstPixels));

            // The caret is at the place of the mouse already, so another event does not move it.
            window.Controller.DragOver(CreateDrop());
            Assert.True(pixels.AsSpan().SequenceEqual(Draw(window)));
            window.Controller.EndDrop();
            Assert.False(pixels.AsSpan().SequenceEqual(Draw(window)));
            return Task.CompletedTask;

            DropInput CreateDrop()
            {
                var position = window.Scroller.ConvertToControl(new(200, 290))!.Value;
                return new DropInput(position, InputModifiers.None, TransferEffects.Copy, new MemorySource("new"));
            }
        });
    }

    [Fact]
    public Task MarkedStateIsSaved()
    {
        return TestWindows.RunEditor("", static window =>
        {
            window.Type("a");
            Assert.True(window.Controller.State!.IsModified);
            window.Controller.MarkSaved();
            Assert.False(window.Controller.State!.IsModified);
            window.Controller.Execute(EditCommands.Undo);
            Assert.True(window.Controller.State!.IsModified);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public Task PlainTextFollowsSetting()
    {
        return TestWindows.RunEditor("<p>one <b>two</b></p>", static window =>
        {
            window.Controller.AllowFormatting = false;
            Assert.DoesNotContain("<b>", window.Controller.GetHtml(), StringComparison.Ordinal);
            window.Controller.Execute(EditCommands.Undo);
            Assert.Contains("<b>", window.Controller.GetHtml(), StringComparison.Ordinal);
            return Task.CompletedTask;
        });
    }

    // The pixels of the whole control
    private static byte[] Draw(MemoryWindow<EditorController> window)
    {
        var size = window.Host.Size;
        using var bitmap = new SKBitmap((int)size.Width, (int)size.Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        window.Controller.CreatePicture()!.Draw(canvas, size);
        canvas.Flush();
        return bitmap.Bytes;
    }
}
