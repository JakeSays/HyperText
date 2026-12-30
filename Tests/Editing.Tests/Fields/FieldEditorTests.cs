using HyperText.Dom.Elements;
using HyperText.Editing.Carets;
using HyperText.Editing.Fields;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Fields;

// Typing into a text field that is not on the screen
public sealed class FieldEditorTests
{
    private const long HistorySize = 100_000;

    [Fact]
    public void TypingIsSingleStep()
    {
        var editor = Create("<input value=ab>");
        editor.Select(1, new FieldPosition(1));
        editor.Insert("x", true);
        editor.Insert("y", true);
        editor.Delete(CaretMovement.PreviousLetter, null);
        editor.Insert("z", false);
        Assert.Equal("axzb", editor.Text);
        Assert.Equal(3, editor.Start);

        // A paste, a deletion and the letters before them are different steps.
        Assert.True(editor.Undo());
        Assert.Equal("axb", editor.Text);
        Assert.True(editor.Undo());
        Assert.Equal("axyb", editor.Text);
        Assert.True(editor.Undo());
        Assert.Equal("ab", editor.Text);
        Assert.False(editor.Undo());
        Assert.True(editor.Redo());
        Assert.Equal("axyb", editor.Text);
        editor.Insert("w", true);
        Assert.False(editor.CanRedo);
    }

    // The limit counts UTF-16 characters, and half of an emoji is not a letter.
    [Fact]
    public void LimitKeepsWholeLetters()
    {
        var editor = Create("<input maxlength=4 value=ab>");
        editor.Select(2, new FieldPosition(2));
        editor.Insert("cd\U0001F600", false);
        Assert.Equal("abcd", editor.Text);
        editor.Select(0, new FieldPosition(1));
        editor.Insert("\U0001F600", false);
        Assert.Equal("bcd", editor.Text);
        editor.Select(0, new FieldPosition(2));
        editor.Insert("\U0001F600", false);
        Assert.Equal("\U0001F600d", editor.Text);
        editor.Select(2, new FieldPosition(2));
        editor.Delete(CaretMovement.PreviousLetter, null);
        Assert.Equal("d", editor.Text);
    }

    [Fact]
    public void CompositionReplacesItself()
    {
        var editor = Create("<input value=ab>");
        editor.Select(0, new FieldPosition(1));
        editor.Compose("k");
        editor.Compose("ka");
        Assert.Equal("kab", editor.Text);
        Assert.Equal(0, editor.CompositionStart);
        editor.Insert("\u304B", true);
        Assert.Equal("\u304Bb", editor.Text);
        Assert.Null(editor.CompositionStart);
        Assert.True(editor.Undo());
        Assert.Equal("ab", editor.Text);
    }

    [Fact]
    public void ReadOnlyTextStays()
    {
        var editor = Create("<input readonly value=ab>");
        editor.SelectAll();
        Assert.Equal("ab", editor.SelectedText);
        Assert.False(editor.IsEditable);
        Assert.False(editor.Insert("x", true));
        Assert.False(editor.Delete(CaretMovement.PreviousLetter, null));
        Assert.Equal("ab", editor.Text);
    }

    [Fact]
    public void PasswordStaysSecret()
    {
        var editor = Create("<input type=password value=secret>");
        editor.SelectAll();
        Assert.True(editor.HasSelection);
        Assert.Equal("", editor.SelectedText);
    }

    // The document has replaced the text, so the old steps do not fit anymore.
    [Fact]
    public void NewValueEndsHistory()
    {
        var editor = Create("<input value=ab>");
        editor.Insert("x", true);
        editor.Field.Value = "other";
        editor.Update();
        Assert.False(editor.CanUndo);
        Assert.InRange(editor.End, 0, "other".Length);
        editor.Insert("y", true);
        editor.Undo();
        Assert.Equal("other", editor.Text);
    }

    // Long texts must not keep the memory forever.
    [Fact]
    public void HistoryHasLimit()
    {
        const int StepCount = 50;
        const int StepLength = 10_000;
        var editor = Create("<textarea></textarea>");
        for (var i = 0; i < StepCount; i++)
        {
            editor.Insert(new string('x', StepLength), false);
        }

        var undoCount = 0;
        while (editor.Undo())
        {
            undoCount++;
        }

        Assert.InRange(undoCount, 1, StepCount - 1);
    }

    private static FieldEditor Create(string markup)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        var editor = new FieldEditor((TextFieldElement)document.Body!.FirstElementChild!, HistorySize);
        editor.Update();
        return editor;
    }
}
