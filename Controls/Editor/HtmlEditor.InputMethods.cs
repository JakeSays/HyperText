using Avalonia;
using Std.Html.Editing.Content;
using Std.Html.Layout.Positions;
using Std.Html.Painting.Pages;

namespace Std.Html.Controls.Editor;

// Input methods, for example for Japanese. They replace the text at the caret until the user confirms it.
public sealed partial class HtmlEditor
{
    private readonly EditorInputClient _inputClient;

    // The last place of the caret. The window of an input method stays there if the caret is not visible.
    internal Rect LastCaretBounds => _caretBounds;

    /// <summary>Creates an empty editor. The next call is one of the methods that start a message.</summary>
    public HtmlEditor()
    {
        _inputClient = new EditorInputClient(this);
        _dropScroller.Scrolled += UpdateDropPlace;
    }

    // The paragraph with the caret, for the input method
    internal string FindSurroundingText(out int start, out int end)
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

    // Displays a text that is not confirmed yet, or removes it.
    internal void SetComposition(string text)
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

    private static void AcceptInputMethods()
    {
        TextInputMethodClientRequestedEvent.AddClassHandler<HtmlEditor>(static (editor, e) =>
        {
            if (editor._editor is not null)
            {
                e.Client = editor._inputClient;
            }
        });
    }
}
