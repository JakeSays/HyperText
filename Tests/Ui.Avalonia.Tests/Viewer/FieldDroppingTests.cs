using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Xunit;
using DataTransfer = Avalonia.Input.DataTransfer;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Dropping text and files on form fields. Each letter is about 12 pixels wide, and the text starts
// at the edge of the control.
public sealed class FieldDroppingTests
{
    private const int RowMiddle = 10;
    private const int LetterWidth = 12;

    private const string Style = "<!DOCTYPE html><style>body { margin: 0 } p { margin: 0; height: 30px }"
        + "input, textarea { margin: 0; border: 0; padding: 0; font: 20px/20px \"Courier New\", monospace; vertical-align: top; outline: 0; width: 200px; height: 20px }</style>";

    [Fact]
    public Task TextGoesToThePlace()
    {
        return Run("<input id=a value=abcd>", static window =>
        {
            var data = CreateText("x\ny");
            Assert.Equal(DragDropEffects.Copy, window.Drag(2 * LetterWidth, RowMiddle, data));

            // The caret displays where the text would go.
            Assert.NotEqual(Colors.White, window.FindPixel(2 * LetterWidth, 2));
            Assert.Equal("abcd", FindValue(window));
            window.Drop(2 * LetterWidth, RowMiddle, data);
            Assert.Equal("abx ycd", FindValue(window));
            Assert.Equal("x y", window.Viewer.SelectedText);
            Assert.True(window.Viewer.IsFocused);
            window.Press(Key.Z, KeyModifiers.Control);
            Assert.Equal("abcd", FindValue(window));
        });
    }

    [Theory]
    [InlineData("<input id=a disabled>")]
    [InlineData("<input id=a readonly>")]
    [InlineData("<input id=a type=checkbox>")]
    [InlineData("<input id=a type=file>")]
    [InlineData("<div style='height: 20px'>text</div>")]
    public Task TextNeedsTextField(string markup)
    {
        return Run(markup, static window =>
        {
            var data = CreateText("x");
            Assert.Equal(DragDropEffects.None, window.Drag(5, RowMiddle, data));
            window.Drop(5, RowMiddle, data);
            Assert.False(window.Viewer.HasSelection);
        });
    }

    [Fact]
    public Task FormsOnlyReactIfHostAllowsIt()
    {
        return Run("<input id=a>", static window =>
        {
            window.Viewer.InputEnabled = false;
            Dispatcher.UIThread.RunJobs();
            var data = CreateText("x");
            Assert.Equal(DragDropEffects.None, window.Drag(5, RowMiddle, data));
            window.Drop(5, RowMiddle, data);
            Assert.Equal("", FindValue(window));
        });
    }

    // The field for one file does not choose one of several, and the content of the files can come
    // later.
    [Fact]
    public Task FilesNeedFileField()
    {
        return Run("<p><input id=a type=file><p><input id=b type=file multiple><p><input id=c>", static async window =>
        {
            const int RowHeight = 30;
            var directory = Directory.CreateTempSubdirectory();
            try
            {
                var first = await CreateFile(window, directory.FullName, "a.txt");
                var second = await CreateFile(window, directory.FullName, "b.txt");
                var single = CreateFiles(first);
                var both = CreateFiles(first, second);
                Assert.Equal(DragDropEffects.None, window.Drag(5, RowMiddle, both));
                Assert.Equal(DragDropEffects.Copy, window.Drag(5, RowHeight + RowMiddle, both));
                Assert.Equal(DragDropEffects.None, window.Drag(5, (2 * RowHeight) + RowMiddle, both));
                Assert.Equal(DragDropEffects.Copy, window.Drag(5, RowMiddle, single));

                window.Drop(5, RowMiddle, single);
                await WaitForFiles(window, "a", 1);
                window.Drag(5, RowHeight + RowMiddle, both);
                window.Drop(5, RowHeight + RowMiddle, both);
                await WaitForFiles(window, "b", 2);
                var file = FindField(window, "b").Files[1];
                Assert.Equal("b.txt", file.Name);
                await using var content = file.OpenRead();
                using var reader = new StreamReader(content);
                Assert.Equal("b.txt", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));
            }
            finally
            {
                directory.Delete(true);
            }
        });
    }

    // Moving is one step, and the text cannot move into itself.
    [Theory]
    [InlineData(4, "cdab")]
    [InlineData(1, "abcd")]
    public Task SelectionMovesInField(int target, string expected)
    {
        return Run("<input id=a value=abcd>", window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Home);
            window.Press(Key.Right, KeyModifiers.Shift);
            window.Press(Key.Right, KeyModifiers.Shift);
            Assert.Equal("ab", window.Viewer.SelectedText);
            window.PressMouse(LetterWidth, RowMiddle);

            // The first movement starts the drag, and the second one is a part of it.
            window.DragMouse((target * LetterWidth) + 6, RowMiddle);
            window.DragMouse((target * LetterWidth) + 2, RowMiddle);
            window.ReleaseMouse((target * LetterWidth) + 2, RowMiddle);
            Assert.Equal(expected, FindValue(window));
        });
    }

    // The other field loses the text, except while the user presses the Control key.
    [Theory]
    [InlineData(KeyModifiers.None, "cd", "xaby")]
    [InlineData(KeyModifiers.Control, "abcd", "xaby")]
    public Task SelectionMovesToOtherField(KeyModifiers modifiers, string source, string target)
    {
        return Run("<p><input id=a value=abcd><p><input id=b value=xy>", window =>
        {
            const int OtherRow = 30 + RowMiddle;
            var changeCount = 0;
            FindField(window).AddEventListener("change", _ => changeCount++);
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Home);
            window.Press(Key.Right, KeyModifiers.Shift);
            window.Press(Key.Right, KeyModifiers.Shift);
            window.PressMouse(LetterWidth, RowMiddle);
            window.DragMouse(LetterWidth, OtherRow);
            window.DragMouse(LetterWidth, OtherRow, modifiers);
            window.ReleaseMouse(LetterWidth, OtherRow, modifiers);
            Assert.Equal(source, FindValue(window));
            Assert.Equal(target, FindField(window, "b").Value);
            var expectedCount = source is "cd"
                ? 1
                : 0;
            Assert.Equal(expectedCount, changeCount);
            Assert.Equal("ab", window.Viewer.SelectedText);
        });
    }

    // If the mouse does not move, this is a normal click.
    [Fact]
    public Task ClickOnSelectionSetsCaret()
    {
        return Run("<input id=a value=abcd>", static window =>
        {
            window.Click(LetterWidth, RowMiddle);
            window.Press(Key.A, KeyModifiers.Control);
            Assert.Equal("abcd", window.Viewer.SelectedText);
            window.Click(2 * LetterWidth, RowMiddle);
            Assert.Equal("", window.Viewer.SelectedText);
            window.Type("x");
            Assert.Equal("abxcd", FindValue(window));
        });
    }

    private static DataTransfer CreateText(string text)
    {
        var item = new DataTransferItem();
        item.SetText(text);
        var data = new DataTransfer();
        data.Add(item);
        return data;
    }

    private static DataTransfer CreateFiles(params IStorageFile[] files)
    {
        var data = new DataTransfer();
        foreach (var file in files)
        {
            var item = new DataTransferItem();
            item.SetFile(file);
            data.Add(item);
        }

        return data;
    }

    // The file contains its own name.
    private static async Task<IStorageFile> CreateFile(ViewerWindow window, string directory, string name)
    {
        var path = Path.Combine(directory, name);
        await File.WriteAllTextAsync(path, name, TestContext.Current.CancellationToken);
        var file = await TopLevel.GetTopLevel(window.Viewer)!.StorageProvider.TryGetFileFromPathAsync(new Uri(path));
        Assert.NotNull(file);
        return file;
    }

    private static async Task WaitForFiles(ViewerWindow window, string id, int count)
    {
        const int MaximumWaitCount = 200;
        const int WaitTime = 10;
        for (var i = 0; i < MaximumWaitCount && FindField(window, id).Files.Length != count; i++)
        {
            await Task.Delay(WaitTime, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(count, FindField(window, id).Files.Length);
    }

    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return Run(markup, window =>
        {
            test(window);
            return Task.CompletedTask;
        });
    }

    private static Task Run(string markup, Func<ViewerWindow, Task> test)
    {
        return ViewerWindow.Run("", async window =>
        {
            window.Viewer.InputEnabled = true;
            await window.Viewer.Load(Style + markup);
            Dispatcher.UIThread.RunJobs();
            await test(window);
        });
    }

    private static InputElement FindField(ViewerWindow window, string id = "a")
    {
        return (InputElement)window.Viewer.Document!.FindElementById(id)!;
    }

    private static string FindValue(ViewerWindow window)
    {
        return FindField(window).Value;
    }
}
