using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.History;
using HyperText.Editing.Output;
using HyperText.Parsing;

namespace HyperText.Editing.Commands;

// Removes all formatting from the message. The caret stays in its line.
internal sealed class ConvertToPlainTextCommand : ContentCommand
{
    private readonly EditStepKind _kind;

    // Texts and pictures that a person cannot see, although their style does not show this
    private readonly HashSet<Node> _hiddenNodes;

    internal override bool IsAllowedInPlainText => true;

    public ConvertToPlainTextCommand(EditStepKind kind, HashSet<Node>? hiddenNodes = null)
    {
        _kind = kind;
        _hiddenNodes = hiddenNodes ?? [];
    }

    protected override EditStepKind FindKind(EditSession session)
    {
        return _kind;
    }

    protected override void Change(EditSession session)
    {
        var copy = new PlainTextConverter(session.HideNodes(_hiddenNodes));
        var root = session.Root;
        if (copy.Content.InnerHtml == root.InnerHtml)
        {
            return;
        }

        while (root.LastChild is { } child)
        {
            child.Remove();
        }

        root.AppendChild(copy.Content);
        var caret = root.Contains(copy.Caret.Node)
            ? copy.Caret
            : new DomPosition(root, 0);
        var paragraph = session.EnsureParagraph(caret);
        session.SetCaret(paragraph.FindPosition(paragraph.FindIndex(caret)));
    }
}
