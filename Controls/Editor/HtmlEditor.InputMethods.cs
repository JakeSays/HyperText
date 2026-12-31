using Avalonia;
using HyperText.Controls.Html;
using HyperText.Editing.Content;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Editor;

// Input methods, for example for Japanese
public partial class HtmlEditor
{
    private readonly HtmlInputClient _inputClient;

    internal override Rect LastCaretBounds => FindBounds(_blinkingCaret.PageRect);

    /// <summary>
    /// Creates an empty editor. The next call is <see cref="StartDocument" /> or
    /// <see cref="Load" />.
    /// </summary>
    public HtmlEditor()
    {
        // The default depends on the class.
        _options.UseCiteQuotes = UseCiteQuotes;
        _blinkingCaret = new BlinkingCaret(UpdateTopList);
        _inputClient = new HtmlInputClient(this);
        _dropScroller.Scrolled += UpdateDropPlace;
    }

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
