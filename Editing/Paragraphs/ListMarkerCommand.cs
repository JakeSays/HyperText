using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Paragraphs;

// Chooses the bullets or numbers of the whole lists that contain the selected paragraphs.
// Paragraphs outside of lists become a new one.
internal sealed class ListMarkerCommand : ContentCommand
{
    private readonly ListMarkerStyle _style;

    public ListMarkerCommand(ListMarkerStyle style)
    {
        _style = style;
    }

    // Paragraphs outside of a list become one.
    internal override int CountAddedLevels(EditSession session)
    {
        return ListCommand.AddedLevelCount;
    }

    protected override void Change(EditSession session)
    {
        var editor = new ListEditor(session);
        var blocks = new BlockEditor(session);
        var paragraphs = blocks.PrepareSelected();
        var keeper = new SelectionKeeper(session);
        var finishedLists = new HashSet<Element>();
        foreach (var paragraph in paragraphs)
        {
            var current = blocks.Refresh(paragraph);
            if (editor.FindItem(current) is not { ParentElement: { } list })
            {
                finishedLists.Add(editor.Create(current, _style));
            }
            else if (!finishedLists.Contains(list))
            {
                var tag = ListMarkers.FindTag(_style);
                if (list.Tag != tag)
                {
                    list = ListEditor.ChangeKind(list, tag);
                }

                ListMarkers.Set(session.Tree, list, _style);
                finishedLists.Add(list);
            }
        }

        keeper.Restore();
    }
}
