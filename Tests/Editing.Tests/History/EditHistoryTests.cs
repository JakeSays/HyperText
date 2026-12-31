using System;
using HyperText.Dom;
using HyperText.Editing.History;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.History;

public sealed class EditHistoryTests
{
    // Short pauses between two letters belong to normal typing.
    [Theory]
    [InlineData(1, "ab", "")]
    [InlineData(2.9, "ab", "")]
    [InlineData(3, "ab", "a")]
    public void PauseStartsNewStep(double seconds, string typed, string expected)
    {
        var clock = new ManualClock();
        var text = CreateText();
        using var history = new EditHistory(text.Document, clock: clock);
        Append(history, text, "a");
        clock.Advance(seconds);
        Append(history, text, "b");
        Assert.Equal(typed, text.Data);

        history.Undo();
        Assert.Equal(expected, text.Data);
        Assert.Equal(expected.Length > 0, history.CanUndo);

        history.Redo();
        Assert.Equal(typed, text.Data);
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void OtherKindStartsNewStep()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        Append(history, text, "a");
        Append(history, text, "b");
        history.Run(EditStepKind.DeletingBackward, () => text.DeleteText(1, 1));
        history.Run(EditStepKind.DeletingBackward, () => text.DeleteText(0, 1));
        Append(history, text, "c", EditStepKind.Command);
        Append(history, text, "d", EditStepKind.Command);
        Assert.Equal("cd", text.Data);
        foreach (var expected in (string[])["c", "", "ab", ""])
        {
            history.Undo();
            Assert.Equal(expected, text.Data);
        }

        Assert.False(history.CanUndo);
    }

    [Fact]
    public void MovedCaretStartsNewStep()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        Append(history, text, "a");
        history.EndStep();
        Append(history, text, "b");
        history.Undo();
        Assert.Equal("a", text.Data);
    }

    // A command inside of another one is not a step of its own.
    [Fact]
    public void InnerActionBelongsToOuterOne()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        history.Run(EditStepKind.Command, () =>
        {
            Assert.True(history.IsRunning);
            Append(history, text, "a");
            Append(history, text, "b", EditStepKind.Command);

            // Nothing happens while a command is running.
            history.Undo();
        });
        Assert.Equal("ab", text.Data);
        Assert.False(history.IsRunning);
        history.Undo();
        Assert.Equal("", text.Data);
    }

    [Fact]
    public void FailedActionDoesNotChangeAnything()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        Append(history, text, "a");
        var markup = text.Document.Body!.InnerHtml;
        Assert.Throws<InvalidOperationException>(() => history.Run(EditStepKind.Command, () =>
        {
            text.Data = "x";
            text.ParentElement!.SetAttribute(HtmlAttribute.Class, "y");
            text.Remove();
            throw new InvalidOperationException();
        }));
        Assert.Equal(markup, text.Document.Body!.InnerHtml);
        Assert.False(history.IsRunning);
        history.Undo();
        Assert.Equal("", text.Data);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void ActionWithoutChangeIsNotAStep()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        history.Run(EditStepKind.Command, static () => { });
        Assert.False(history.CanUndo);

        // The host prepares the message before the user starts, for example with a signature. The
        // user cannot reverse that.
        Append(history, text, "a", EditStepKind.Preparation);
        Assert.False(history.CanUndo);
        Assert.False(history.IsModified);
        Append(history, text, "b", EditStepKind.Command);
        Append(history, text, "c", EditStepKind.Preparation);
        history.Undo();
        Assert.Equal("ab", text.Data);
    }

    [Fact]
    public void KnowsWhetherMessageIsSaved()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        Assert.False(history.IsModified);
        Append(history, text, "a");
        Assert.True(history.IsModified);
        history.MarkSaved();
        Assert.False(history.IsModified);

        // The saved state is between two steps, although the user has not paused.
        Append(history, text, "b");
        Assert.True(history.IsModified);
        history.Undo();
        Assert.Equal("a", text.Data);
        Assert.False(history.IsModified);
        history.Undo();
        Assert.True(history.IsModified);

        // The user cannot go back to the saved state after another change.
        Append(history, text, "c");
        Assert.True(history.IsModified);
        Assert.False(history.CanRedo);
        history.Undo();
        Assert.True(history.IsModified);
    }

    // Each letter needs some memory. The last step always stays.
    [Fact]
    public void ForgetsOldSteps()
    {
        const int Length = 1000;
        const int StepCount = 10;
        var text = CreateText();
        using var history = new EditHistory(text.Document, Length * sizeof(char) * StepCount / 2);
        for (var i = 0; i < StepCount; i++)
        {
            Append(history, text, new string('a', Length), EditStepKind.Command);
        }

        Assert.Equal(StepCount * Length, text.Length);
        while (history.CanUndo)
        {
            history.Undo();
        }

        Assert.InRange(text.Length, Length, (StepCount - 1) * Length);
        Assert.True(history.IsModified);

        Append(history, text, new string('b', StepCount * StepCount * Length), EditStepKind.Command);
        var length = text.Length;
        history.Undo();
        Assert.True(text.Length < length);
        Assert.False(history.CanUndo);
    }

    // The old steps do not fit to a document that something else has changed.
    [Fact]
    public void OtherChangesRemoveSteps()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        Append(history, text, "a");
        text.Data = "b";
        Assert.False(history.CanUndo);
        Assert.True(history.IsModified);
        history.MarkSaved();
        Assert.False(history.IsModified);
    }

    [Fact]
    public void ProvisionalChangesAreNotSteps()
    {
        var text = CreateText();
        using var history = new EditHistory(text.Document);
        Append(history, text, "a");
        history.RunProvisionally(() => text.AppendText("b"));
        Assert.True(history.HasProvisionalChanges);
        history.RunProvisionally(() => text.AppendText("c"));
        Assert.Equal("ac", text.Data);
        Append(history, text, "d", EditStepKind.Command);
        Assert.False(history.HasProvisionalChanges);
        Assert.Equal("ad", text.Data);
        history.RunProvisionally(() => text.AppendText("e"));
        history.Undo();
        Assert.Equal("a", text.Data);
        history.RunProvisionally(() => text.AppendText("f"));
        history.Redo();
        Assert.Equal("ad", text.Data);
    }

    // Each step has the selection before and after it.
    [Fact]
    public void SelectionBelongsToStep()
    {
        var text = CreateText();
        var selection = text.Document.Selection;
        using var history = new EditHistory(text.Document);
        history.Run(EditStepKind.Command, () =>
        {
            text.Data = "abc";
            selection.SetBaseAndExtent(text, 2, text, 1);
        });
        selection.Collapse(text, 0);
        history.Run(EditStepKind.Command, () => text.Remove());
        history.Undo();
        Assert.Equal(new DomPosition(text, 0), selection.Focus);
        history.Undo();
        history.Redo();
        Assert.Equal(new DomPosition(text, 2), selection.Anchor);
        Assert.Equal(new DomPosition(text, 1), selection.Focus);
    }

    // An empty text in a paragraph
    private static Text CreateText()
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("<p></p>", TestContext.Current.CancellationToken).Document;
        return ((Element)document.Body!.FirstChild!).AppendChild(document.CreateText(""));
    }

    private static void Append(EditHistory history, Text text, string addition, EditStepKind kind = EditStepKind.Typing)
    {
        history.Run(kind, () => text.AppendText(addition));
    }
}
