using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using Std.Html.Editing.Commands;
using Xunit;

namespace Std.Html.Controls.Tests.Editor;

// Dragging content into the message, and the selection to another place. The text starts at 8 pixels, each letter is 12 pixels wide, and each line is 20
// pixels high.
public sealed class DroppingTests
{
    private const int LineMiddle = 18;
    private const int SecondLineMiddle = 38;
    private const string Style = "style=\"margin: 0; font: 20px/20px Courier New\"";

    [Fact]
    public Task TextGoesToThePlace()
    {
        return Run("<p*>abcd</p>", static async window =>
        {
            var data = TransferData.Create("x");
            window.DragOver(FindEdge(2), LineMiddle, data);

            // A caret displays the place, but nothing changes yet.
            Assert.NotEqual(Colors.White, window.FindPixel(FindEdge(2), 10));
            Assert.Equal("<p*>abcd</p>", FindMarkup(window));
            window.Drop(FindEdge(2), LineMiddle, data);
            await window.WaitForMarkup(AddStyle("<p*>abxcd</p>"));
            Assert.Equal("x", window.Editor.SelectedText);
            window.Editor.Execute(EditCommands.Undo);
            Assert.Equal("<p*>abcd</p>", FindMarkup(window));
        });
    }

    [Fact]
    public Task MarkupKeepsItsLook()
    {
        return Run("<p*>ab</p>", static async window =>
        {
            var data = TransferData.Create("xy", "<meta charset=\"utf-8\"><i>x</i>y<script>z</script>");
            window.DragOver(FindEdge(1), LineMiddle, data);
            window.Drop(FindEdge(1), LineMiddle, data);
            await window.WaitForMarkup(AddStyle("<p*>a<i>x</i>yb</p>"));
            await EditorWindow.WaitFor(() => window.Editor.SelectedText == "xy");
        });
    }

    [Fact]
    public Task HostGetsFiles()
    {
        return Run("<p*>ab</p>", static async window =>
        {
            var folder = Directory.CreateTempSubdirectory();
            try
            {
                string[] names = [];
                window.Editor.AttachmentRequested += (_, e) => names = [.. e.Items.Select(static item => item.Name)];
                var data = await TransferData.CreateFiles(window.Editor, folder.FullName, "text", TransferData.Picture);
                window.DragOver(FindEdge(1), LineMiddle, data);
                window.Drop(FindEdge(1), LineMiddle, data);
                await EditorWindow.WaitFor(() => names.Length > 0);
                Assert.Equal(["0.txt"], names);
                Assert.Contains("<p*>a<img ", FindMarkup(window), StringComparison.Ordinal);
            }
            finally
            {
                folder.Delete(true);
            }
        });
    }

    // The selection moves in one step, and the user can also copy it.
    [Theory]
    [InlineData(KeyModifiers.None, "<p*>cd</p><p*>x<u>ab</u>y</p>")]
    [InlineData(KeyModifiers.Control, "<p*><u>ab</u>cd</p><p*>x<u>ab</u>y</p>")]
    public Task SelectionGoesToOtherPlace(KeyModifiers modifiers, string expected)
    {
        const string Markup = "<p*><u>ab</u>cd</p><p*>xy</p>";
        return Run(Markup, async window =>
        {
            window.Press(Key.Right, KeyModifiers.Shift);
            window.Press(Key.Right, KeyModifiers.Shift);
            window.DragSelection(FindEdge(1), LineMiddle, FindEdge(1), SecondLineMiddle, modifiers);
            await window.WaitForMarkup(AddStyle(expected));
            await EditorWindow.WaitFor(() => window.Editor.SelectedText == "ab");
            window.Editor.Execute(EditCommands.Undo);
            Assert.Equal(Markup, FindMarkup(window));
        });
    }

    [Fact]
    public Task SelectionCannotGoIntoItself()
    {
        return Run("<p*>abcd</p>", static async window =>
        {
            window.Press(Key.End, KeyModifiers.Shift);
            window.DragSelection(FindEdge(1), LineMiddle, FindEdge(3), LineMiddle);
            await Task.Delay(100, TestContext.Current.CancellationToken);
            window.Update();
            Assert.Equal("<p*>abcd</p>", FindMarkup(window));
            Assert.False(window.Editor.State!.IsModified);
        });
    }

    // If the mouse does not move, this is a click.
    [Fact]
    public Task ClickOnSelectionSetsCaret()
    {
        return Run("<p*>abcd</p>", static window =>
        {
            window.Press(Key.End, KeyModifiers.Shift);
            window.Click(FindEdge(2), LineMiddle);
            Assert.False(window.Editor.HasSelection);
            window.Type("x");
            Assert.Equal("<p*>abxcd</p>", FindMarkup(window));
            return Task.CompletedTask;
        });
    }

    private static Task Run(string markup, Func<EditorWindow, Task> test)
    {
        return EditorWindow.Run(AddStyle(markup), test);
    }

    // The star in the markup stands for the style of a line.
    private static string AddStyle(string markup)
    {
        return markup.Replace("*", " " + Style, StringComparison.Ordinal);
    }

    // The place between two letters
    private static int FindEdge(int offset)
    {
        const int Start = 8;
        const int LetterWidth = 12;
        return Start + (offset * LetterWidth);
    }

    private static string FindMarkup(EditorWindow window)
    {
        return window.Markup.Replace(" " + Style, "*", StringComparison.Ordinal);
    }
}
