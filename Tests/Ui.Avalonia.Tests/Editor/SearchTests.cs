using System.Threading.Tasks;
using Avalonia.Input;
using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Finding and exchanging text
public sealed class SearchTests
{
    [Fact]
    public Task MovesFromMatchToMatch()
    {
        return EditorWindow.Run("<p>one two</p><p>One</p>", static window =>
        {
            var editor = window.Editor;
            Assert.True(editor.Find("one"));
            Assert.Equal(2, editor.MatchCount);
            Assert.Equal(1, editor.CurrentMatch);
            editor.FindNext();
            Assert.Equal(2, editor.CurrentMatch);
            editor.FindNext();
            Assert.Equal(1, editor.CurrentMatch);
            editor.FindPrevious();
            Assert.Equal(2, editor.CurrentMatch);

            Assert.True(editor.Find("One", true));
            Assert.Equal(1, editor.MatchCount);
            Assert.False(editor.Find("three"));
            Assert.Equal(0, editor.CurrentMatch);
            editor.FindNext();
            Assert.Equal(0, editor.CurrentMatch);
        });
    }

    // The search starts at the caret, and its marks do not change the message.
    [Fact]
    public Task SearchStartsAtCaret()
    {
        return EditorWindow.Run("<p>one</p><p>one one</p><p>one</p>", static window =>
        {
            var markup = window.Markup;
            window.Press(Key.Down);
            Assert.True(window.Editor.Find("one"));
            Assert.Equal(2, window.Editor.CurrentMatch);
            window.Press(Key.Right);
            window.Editor.Find("one");
            Assert.Equal(3, window.Editor.CurrentMatch);
            window.Press(Key.End, KeyModifiers.Control);
            window.Editor.Find("one");
            Assert.Equal(1, window.Editor.CurrentMatch);
            window.Editor.ClearSearch();
            Assert.Equal(0, window.Editor.MatchCount);
            Assert.Equal(markup, window.Markup);
            Assert.False(window.Editor.State!.CanUndo);
        });
    }

    [Fact]
    public Task MatchesFollowMessage()
    {
        return EditorWindow.Run("<p>one</p>", static window =>
        {
            window.Editor.Find("one");
            window.Type("one ");
            Assert.Equal(2, window.Editor.MatchCount);
            window.Editor.SelectAll();
            window.Press(Key.Delete);
            Assert.Equal(0, window.Editor.MatchCount);
        });
    }

    // The new text looks like the start of the old one, and each change is a step of its own.
    [Fact]
    public Task ExchangesOneMatchAfterTheOther()
    {
        return EditorWindow.Run("<p>a <b>on</b>e b one</p>", static window =>
        {
            var editor = window.Editor;
            editor.Find("one");
            Assert.True(editor.ReplaceMatch("two"));
            Assert.Equal("<p>a <b>two</b> b one</p>", window.Markup);
            Assert.Equal(1, editor.MatchCount);
            Assert.True(editor.ReplaceMatch(""));
            Assert.Equal("<p>a <b>two</b> b</p>", window.Markup.Replace(" </p>", "</p>").Replace("&nbsp;</p>", "</p>"));
            Assert.False(editor.ReplaceMatch("x"));
            editor.Execute(EditCommands.Undo);
            Assert.Equal("<p>a <b>two</b> b one</p>", window.Markup);
            editor.Execute(EditCommands.Undo);
            Assert.Equal("<p>a <b>on</b>e b one</p>", window.Markup);
        });
    }

    // The new text can contain the old one.
    [Fact]
    public Task ExchangesAllMatchesInOneStep()
    {
        return EditorWindow.Run("<p>one <b>on</b>e</p><p>one</p>", static window =>
        {
            var editor = window.Editor;
            Assert.Equal(0, editor.ReplaceAllMatches("x"));
            editor.Find("one");
            Assert.Equal(3, editor.ReplaceAllMatches("one\none"));
            Assert.Equal("<p>one one <b>one one</b></p><p>one one</p>", window.Markup);
            window.Update();
            Assert.Equal(6, editor.MatchCount);
            editor.Execute(EditCommands.Undo);
            Assert.Equal("<p>one <b>on</b>e</p><p>one</p>", window.Markup);
        });
    }
}
