using HyperText.Editing.Content;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Editor;

// Input methods, for example for Japanese
public partial class EditorController
{
    internal override bool AcceptsText => _editor is not null;

    internal override ViewRect LastCaretBounds => FindBounds(_blinkingCaret.PageRect);

    // The paragraph with the caret, for the input method
    internal override string FindSurroundingText(out int start, out int end)
    {
        start = 0;
        end = 0;
        if (_editor is not { Session: { HasSelection: true } session } || session.Paragraphs.FindVisible(session.Start) is not { } paragraph)
        {
            return "";
        }

        var text = new VisibleText(session.Tree, paragraph);
        start = text.FindIndex(session.Start);
        end = text.FindIndex(session.End);
        return text.Characters;
    }

    internal override void SetComposition(string text)
    {
        Run(editor =>
        {
            editor.SetComposition(text);
            return true;
        });
    }

    // The user should see which text is not confirmed yet, and which words are misspelled.
    private protected override void AddMarks(RenderedPage page, PageMarks marks)
    {
        AddMisspellings(page, marks);
        if (_editor?.CompositionStart is { } start && Document?.Selection.Focus is { } end)
        {
            PageSelection.Create(page.Text, start, end)?.AddTo(marks, MarkKind.Composition);
        }
    }
}
