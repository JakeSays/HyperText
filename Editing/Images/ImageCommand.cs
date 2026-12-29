using System;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Commands;

namespace Std.Html.Editing.Images;

// Changes the selected picture.
internal sealed class ImageCommand : ContentCommand
{
    private readonly Action<ImageElement> _change;

    public ImageCommand(Action<ImageElement> change)
    {
        _change = change;
    }

    // The picture if nothing else is selected, or null
    public static ImageElement? FindSelected(EditSession session)
    {
        if (session.IsCollapsed || session.FindCells() is not null)
        {
            return null;
        }

        var leaves = session.Paragraphs.FindLeaves(session.Start, session.End);
        return leaves.Count == 1
            ? leaves[0] as ImageElement
            : null;
    }

    protected override bool CanChange(EditSession session)
    {
        return FindSelected(session) is not null;
    }

    protected override void Change(EditSession session)
    {
        if (FindSelected(session) is { } image)
        {
            _change(image);
        }
    }
}
