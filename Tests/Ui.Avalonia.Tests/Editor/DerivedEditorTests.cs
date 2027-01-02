using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// An application with an editor class of its own. The text starts at 8 pixels, and each letter is
// 12 pixels wide.
public sealed class DerivedEditorTests
{
    private const int LineMiddle = 18;
    private const string Style = "style=\"margin: 0; font: 20px/20px Courier New\"";

    [Fact]
    public Task KeysOfTheApplicationComeFirst()
    {
        return Run("<p>ab</p>", static async (window, editor) =>
        {
            window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.Shift);
            Assert.Equal(InputModifiers.Shift, Assert.Single(editor.Controller.Keys).Modifiers);

            // All others have their usual effect.
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Equal("<p>b</p>", editor.Document!.Body!.InnerHtml);
            await Task.CompletedTask;
        });
    }

    [Fact]
    public Task TheMenuHasOtherEntries()
    {
        return Run($"<p {Style}><a href=\"https://a.example/b\">abc</a></p>", static async (window, editor) =>
        {
            ItemCollection? items = null;
            editor.MenuOpening += (_, e) =>
            {
                items = e.Items;
                e.Cancel = true;
            };
            window.MouseDown(new Point(20, LineMiddle), MouseButton.Right);
            window.MouseUp(new Point(20, LineMiddle), MouseButton.Right);
            await EditorWindow.WaitFor(() => items is not null);
            Assert.Equal(["Open link", "Copy link address", null, "Notes"], items!.Select(static item => (item as MenuItem)?.Header));
            var inner = (MenuItem)((MenuItem)items![3]!).Items.Single()!;
            Assert.Equal("New note", inner.Header);
            Assert.Equal(Key.C, inner.InputGesture!.Key);
        });
    }

    [Fact]
    public Task DroppedContentGoesToTheApplication()
    {
        return Run($"<p {Style}>abcd</p>", static async (window, editor) =>
        {
            var document = editor.Document!;
            var body = document.Body!;
            var markup = body.InnerHtml;
            var data = TransferData.Create("x");
            window.DragDrop(new Point(32, LineMiddle), RawDragEventType.DragOver, data, DragDropEffects.Copy);
            window.DragDrop(new Point(32, LineMiddle), RawDragEventType.Drop, data, DragDropEffects.Copy);
            await EditorWindow.WaitFor(() => editor.Controller.DroppedTexts.Count > 0);
            Assert.Equal(["x"], editor.Controller.DroppedTexts);
            Assert.Equal(markup, body.InnerHtml);

            // The caret is at the place for the content.
            Assert.Equal(2, document.Selection.Focus!.Value.Offset);
        });
    }

    [Fact]
    public Task TheApplicationMovesTheSelection()
    {
        return Run($"<p {Style}>abcd</p>", static async (window, editor) =>
        {
            var text = editor.Document!.Body!.FirstChild!.FirstChild!;
            editor.Controller.Select(DomPosition.Create(text, 0), DomPosition.Create(text, 2));
            Dispatcher.UIThread.RunJobs();

            // The first movement starts the drag, and the second one is a part of it.
            window.MouseMove(new Point(14, LineMiddle));
            window.MouseDown(new Point(14, LineMiddle), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(new Point(50, LineMiddle), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.MouseMove(new Point(44, LineMiddle), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.MouseUp(new Point(44, LineMiddle), MouseButton.Left);
            await EditorWindow.WaitFor(() => editor.Controller.Movements.Count > 0);
            var movement = Assert.Single(editor.Controller.Movements);
            Assert.Contains("ab", movement.Key, StringComparison.Ordinal);
            Assert.Equal(DomPosition.Create(text, 3), movement.Value);
            Assert.Equal("abcd", ((Text)text).Data);
        });
    }

    [Fact]
    public Task TheApplicationSelectsSomething()
    {
        return Run("<p>abcd</p><p>ef</p>", static async (_, editor) =>
        {
            var body = editor.Document!.Body!;
            var first = body.FirstChild!.FirstChild!;
            var second = body.LastChild!.FirstChild!;
            editor.Controller.Select(DomPosition.Create(first, 1), DomPosition.Create(first, 3));
            Assert.Equal("bc", editor.SelectedText);
            editor.Controller.Select(DomPosition.Create(second, 2), DomPosition.Create(second, 0));
            Assert.Equal("ef", editor.SelectedText);
            Assert.Equal(0, editor.Document.Selection.Focus!.Value.Offset);
            await Task.CompletedTask;
        });
    }

    private static Task Run(string markup, Func<Window, NoteEditor, Task> test)
    {
        return TestApplication.Run(async () =>
        {
            const double Width = 500;
            const double Height = 300;
            var editor = new NoteEditor();
            var window = new Window { Width = Width, Height = Height, Content = editor };
            window.Show();
            await editor.Load(markup);
            editor.Focus();
            Dispatcher.UIThread.RunJobs();
            await test(window, editor);
            window.Close();
        });
    }
}
