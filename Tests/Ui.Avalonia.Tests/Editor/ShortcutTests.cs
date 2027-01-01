using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Interactivity;
using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// The keys for commands on Windows and Linux
public sealed class ShortcutTests
{
    private const KeyModifiers Command = KeyModifiers.Control;
    private const KeyModifiers ShiftedCommand = KeyModifiers.Control | KeyModifiers.Shift;

    // The whole text is selected.
    [Theory]
    [InlineData("<p>ab</p>", Key.B, Command, "<p><b>ab</b></p>")]
    [InlineData("<p><b>ab</b></p>", Key.B, Command, "<p>ab</p>")]
    [InlineData("<p>ab</p>", Key.I, Command, "<p><i>ab</i></p>")]
    [InlineData("<p>ab</p>", Key.U, Command, "<p><u>ab</u></p>")]
    [InlineData("<p>ab</p>", Key.D5, ShiftedCommand, "<p><s>ab</s></p>")]
    [InlineData("<p><b style=\"color: red\">ab</b></p>", Key.OemPipe, Command, "<p>ab</p>")]
    [InlineData("<div>ab</div>", Key.D7, ShiftedCommand, "<ol><li>ab</li></ol>")]
    [InlineData("<div>ab</div>", Key.D8, ShiftedCommand, "<ul><li>ab</li></ul>")]
    [InlineData("<ul><li>ab</li></ul>", Key.D8, ShiftedCommand, "<div>ab</div>")]
    [InlineData("<p>ab</p>", Key.E, ShiftedCommand, "<p style=\"text-align: center\">ab</p>")]
    [InlineData("<p>ab</p>", Key.R, ShiftedCommand, "<p style=\"text-align: right\">ab</p>")]
    [InlineData("<p style=\"text-align: center\">ab</p>", Key.L, ShiftedCommand, "<p>ab</p>")]
    [InlineData("<p>ab</p>", Key.OemCloseBrackets, Command, "<p style=\"margin-left: 40px\">ab</p>")]
    [InlineData("<p style=\"margin-left: 40px\">ab</p>", Key.OemOpenBrackets, Command, "<p>ab</p>")]
    // The whole message is empty afterward, so the next text does not have the format of the old
    // one.
    [InlineData("<h1>ab</h1>", Key.Back, KeyModifiers.None, "<div><br></div>")]
    [InlineData("<h1>ab</h1>", Key.Delete, KeyModifiers.None, "<div><br></div>")]
    public Task KeyChangesSelection(string markup, Key key, KeyModifiers modifiers, string expected)
    {
        return EditorWindow.Run(markup, window =>
        {
            window.Press(Key.A, Command);
            window.Press(key, modifiers);
            Assert.Equal(expected, window.Markup);
            window.Press(Key.Z, Command);
            Assert.Equal(markup, window.Markup);
            window.Press(Key.Y, Command);
            Assert.Equal(expected, window.Markup);
        });
    }

    // The caret is inside the second word.
    [Theory]
    [InlineData(Key.Back, KeyModifiers.None, "<p>one wo three</p>")]
    [InlineData(Key.Back, KeyModifiers.Shift, "<p>one wo three</p>")]
    [InlineData(Key.Back, Command, "<p>one wo three</p>")]
    [InlineData(Key.Back, ShiftedCommand, "<p>wo three</p>")]
    [InlineData(Key.Delete, KeyModifiers.None, "<p>one to three</p>")]
    [InlineData(Key.Delete, ShiftedCommand, "<p>one t</p>")]
    [InlineData(Key.Enter, KeyModifiers.None, "<p>one t</p><p>wo three</p>")]
    [InlineData(Key.Enter, KeyModifiers.Shift, "<p>one t<br>wo three</p>")]
    public Task KeyWorksAtCaret(Key key, KeyModifiers modifiers, string expected)
    {
        const int CaretOffset = 5;
        return EditorWindow.Run("<p>one two three</p>", window =>
        {
            for (var i = 0; i < CaretOffset; i++)
            {
                window.Press(Key.Right);
            }

            window.Press(key, modifiers);
            Assert.Equal(expected, window.Markup);
        });
    }

    [Theory]
    [InlineData(Key.End, KeyModifiers.Shift, "one two")]
    [InlineData(Key.End, ShiftedCommand, "one two\n\nthree")]
    [InlineData(Key.Right, KeyModifiers.Shift, "o")]
    [InlineData(Key.Down, KeyModifiers.Shift, "one two\n\n")]
    [InlineData(Key.A, Command, "one two\n\nthree")]
    public Task KeySelectsText(Key key, KeyModifiers modifiers, string expected)
    {
        return EditorWindow.Run("<p>one two</p><p>three</p>", window =>
        {
            window.Press(key, modifiers);
            Assert.Equal(expected, window.Editor.SelectedText.ReplaceLineEndings("\n"));
        });
    }

    // All other keys belong to the application.
    [Theory]
    [InlineData(Key.S, Command)]
    [InlineData(Key.F5, KeyModifiers.None)]
    [InlineData(Key.Escape, KeyModifiers.None)]
    [InlineData(Key.C, Command)]
    public Task ApplicationGetsOtherKeys(Key key, KeyModifiers modifiers)
    {
        return EditorWindow.Run("<p>one</p>", window =>
        {
            var isHandled = true;
            window.Editor.AddHandler(InputElement.KeyDownEvent, (_, e) => isHandled = e.Handled, RoutingStrategies.Bubble, true);
            window.Press(key, modifiers);
            Assert.False(isHandled);
            Assert.Equal("<p>one</p>", window.Markup);
        });
    }

    // A plain text does not have any formats.
    [Fact]
    public Task FormatsNeedFormattedMessage()
    {
        return EditorWindow.Run("<p>one</p>", static window =>
        {
            window.Editor.AllowFormatting = false;
            window.Update();
            window.Press(Key.A, Command);
            var markup = window.Markup;
            window.Press(Key.B, Command);
            Assert.Equal(markup, window.Markup);
            Assert.False(window.Editor.CanExecute(EditCommands.ToggleBold));
        });
    }
}
