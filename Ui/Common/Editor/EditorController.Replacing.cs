using System;
using HyperText.Editing.Commands;

namespace HyperText.Ui.Common.Editor;

// Exchanging the text that the user has searched
internal partial class EditorController
{
    public bool ReplaceMatch(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (FindCurrentPlace() is not { } place || !Execute(new ReplaceCommand([place], text, false)))
        {
            return false;
        }

        MoveToMatchAfter(_editor!.Session.Start);
        return true;
    }

    public int ReplaceAllMatches(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var places = FindMatchPlaces();
        return Execute(new ReplaceCommand(places, text, true))
            ? places.Count
            : 0;
    }
}
