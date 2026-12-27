using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Typing;
using Xunit;

namespace Std.Html.Controls.Tests.Editor;

public sealed class TypingTests
{
    private const string EmptyLine = "<div><br></div>";

    [Fact]
    public Task AddressBecomesLinkWhenUserLeaves()
    {
        return EditorWindow.Run(EmptyLine, static window =>
        {
            window.Type("www.a.example");
            Assert.DoesNotContain("<a", window.Markup);
            window.Button.Focus();
            Assert.Equal("<div><a href=\"https://www.a.example\">www.a.example</a></div>", window.Markup);
        });
    }

    // After choosing a font in the toolbar, many people click into the message before they go on writing.
    [Theory]
    [InlineData("")]
    [InlineData("a")]
    public Task ClickKeepsFontForNewText(string text)
    {
        const int RightOfText = 400;
        const int FirstLine = 15;
        return EditorWindow.Run(EmptyLine, window =>
        {
            window.Type(text);
            window.Editor.Execute(EditCommands.SetFont("Arial"));
            window.Button.Focus();
            window.Click(RightOfText, FirstLine);
            Assert.Equal("Arial", window.Editor.State!.Text.Font);
            window.Type("bc");
            Assert.Equal("Arial", window.Editor.State.Text.Font);
            Assert.Equal($"<div>{text}<span style=\"font-family: Arial\">bc</span></div>", window.Markup);
        });
    }

    // The spell checker remembers the words of the message, and these are gone together with the old one.
    [Fact]
    public Task MessageCanChangeWhileUserTypes()
    {
        const string Text = "wrongg wordd and moree";
        const int DictionaryTime = 1000;
        return EditorWindow.Run(EmptyLine, static async window =>
        {
            window.Editor.CheckSpelling = true;
            await Task.Delay(DictionaryTime, TestContext.Current.CancellationToken);
            for (var length = 1; length <= Text.Length; length++)
            {
                window.Type(Text[..length]);
                await window.Editor.StartMessage();
                window.Update();
                Assert.True(window.Editor.IsEmpty);
            }
        });
    }

    // A click on a button of the toolbar can move the focus there, and the link must not come back then.
    [Fact]
    public Task UndoneLinkStaysAway()
    {
        return EditorWindow.Run(EmptyLine, static window =>
        {
            window.Type("www.a.example ");
            Assert.Contains("<a", window.Markup);
            window.Press(Key.Z, KeyModifiers.Control);
            window.Button.Focus();
            Assert.DoesNotContain("<a", window.Markup);
        });
    }

    [Fact]
    public Task HostDecidesAboutAutomaticFormats()
    {
        return EditorWindow.Run(EmptyLine, static window =>
        {
            window.Editor.AutomaticFormats = AutomaticFormats.Dashes;
            window.Type("- a--1/2 ");
            Assert.Equal("<div>- a—1/2&nbsp;</div>", window.Markup);
        });
    }

    [Fact]
    public Task HyphensBecomeLine()
    {
        return EditorWindow.Run(EmptyLine, static window =>
        {
            window.Type("a\n---\nb");
            Assert.Equal("<div>a</div><hr><div>b</div>", window.Markup);
        });
    }

    // The host opens a popup below the caret, so the caret has to be at its new place.
    [Fact]
    public Task HostGetsTextAndPlaceOfCaret()
    {
        return EditorWindow.Run("<div>a <b>b</b></div>", static window =>
        {
            var text = "";
            var before = "";
            Rect? place = null;
            window.Editor.TextTyped += (_, e) =>
            {
                text = e.Text;
                before = window.Editor.GetTextBeforeCaret(4);
                place = window.Editor.CaretBounds;
            };
            window.Press(Key.End);
            var oldPlace = window.Editor.CaretBounds!.Value;
            window.Type(" :s");
            Assert.Equal("s", text);
            Assert.Equal("b :s", before);
            Assert.Equal(oldPlace.Y, place!.Value.Y);
            Assert.True(place.Value.X > oldPlace.X);
            Assert.Equal("", window.Editor.GetTextBeforeCaret(0));

            Assert.True(window.Editor.Execute(EditCommands.ReplaceBeforeCaret(2, "🙂")));
            Assert.Equal("<div>a <b>b 🙂</b></div>", window.Markup);
            Assert.False(window.Editor.CanExecute(EditCommands.ReplaceBeforeCaret(20, "")));
            window.Editor.SelectAll();
            Assert.Null(window.Editor.CaretBounds);
            Assert.Equal("", window.Editor.GetTextBeforeCaret(4));
        });
    }

    [Fact]
    public Task ReportsChangesOfContent()
    {
        return EditorWindow.Run(EmptyLine, static window =>
        {
            var count = 0;
            window.Editor.ContentChanged += (_, _) => count++;
            Assert.True(window.Editor.IsEmpty);
            window.Type("ab");
            Assert.Equal(2, count);
            Assert.False(window.Editor.IsEmpty);
            window.Press(Key.Left);
            window.Editor.MarkSaved();
            Assert.Equal(2, count);
            window.Press(Key.Z, KeyModifiers.Control);
            Assert.Equal(3, count);
            Assert.True(window.Editor.IsEmpty);
        });
    }

    [Theory]
    [InlineData(true, "<ul><li>a<ul><li>b</li></ul></li></ul>", false)]
    [InlineData(false, "<ul><li>a</li><li>b</li></ul>", true)]
    public Task HostDecidesAboutTabKey(bool acceptsTab, string expected, bool leavesEditor)
    {
        return EditorWindow.Run("<ul><li>a</li><li>b</li></ul>", window =>
        {
            window.Editor.AcceptsTab = acceptsTab;
            window.Press(Key.Down);
            window.Press(Key.Home);
            window.Press(Key.Tab);
            Assert.Equal(expected, window.Markup);
            Assert.Equal(leavesEditor, window.Button.IsFocused);
        });
    }
}
