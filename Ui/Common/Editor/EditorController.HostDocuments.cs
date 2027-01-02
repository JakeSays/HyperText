using System;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Editing.History;
using HyperText.Painting.Loading;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Common.Editor;

// Documents that belong to the host. The user changes the document itself and not a copy, and the
// host can change it, too.
public partial class EditorController
{
    // Whether a command of the user is running. Its changes do not come from the host.
    private bool _isRunningCommand;

    // Replaces the history of this control from the next document on, or null.
    internal HostHistory? HostHistory { get; set; }

    internal bool AllowResizing { get; set; } = true;

    // Whether new lines are "p" elements. Otherwise, they are "div" elements.
    internal bool UseParagraphElements
    {
        get => _options.LineTag is HtmlTag.P;
        set => _options.LineTag = value
            ? HtmlTag.P
            : HtmlTag.Div;
    }

    /// <summary>
    /// Finds the elements that the user can only change as a whole, for example a diagram. The
    /// value counts from the next document on. The default is null.
    /// </summary>
    public Predicate<Element>? IsObject
    {
        get => _options.IsObject;
        set => _options.IsObject = value;
    }

    private protected override bool IsChangingDocument => _isRunningCommand;

    internal Task<LoadOutcome> Load(Document document, string? uri = null, bool keepsFiles = false)
    {
        return LoadHostDocument(document, uri, keepsFiles);
    }

    /// <summary>
    /// Selects a part of the document. After the next layout, the control scrolls to the caret.
    /// </summary>
    /// <param name="anchor">The place where the selection starts.</param>
    /// <param name="focus">The place of the caret, which can be in front of the start.</param>
    public void Select(DomPosition anchor, DomPosition focus)
    {
        if (_editor is not { } editor)
        {
            return;
        }

        editor.Session.Select(anchor, focus);
        RememberCaret(null);
        _showsCaretAfterLayout = true;
        if (!_isRunningCommand)
        {
            // Otherwise, this happens at the end of the command.
            ReportSelection();
        }
    }

    /// <summary>
    /// Removes a text from the input method that the user has not confirmed yet. An application
    /// does this before it changes the document.
    /// </summary>
    public void EndComposition()
    {
        if (_editor is { HasComposition: true })
        {
            SetComposition("");
        }
    }

    private protected override bool AllowsHostChanges(LoadedDocument loadedDocument)
    {
        return loadedDocument.IsHostDocument;
    }
}
