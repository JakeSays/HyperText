using System;
using HyperText.Editing.Commands;

namespace HyperText.Controls.Editor;

// Exchanging the text that the user has searched
public partial class HtmlEditor
{
    /// <summary>
    /// Exchanges the current match of the last search, and goes on to the next one. The new text
    /// looks like the start of the old one.
    /// </summary>
    /// <param name="text">
    /// The new text. An empty one deletes the match. Line breaks become spaces.
    /// </param>
    /// <returns>False if the search does not have a match.</returns>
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

    /// <summary>
    /// Exchanges all matches of the last search in one step. The selection stays.
    /// </summary>
    /// <param name="text">
    /// The new text. An empty one deletes the matches. Line breaks become spaces.
    /// </param>
    /// <returns>The number of the exchanged matches.</returns>
    public int ReplaceAllMatches(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var places = FindMatchPlaces();
        return Execute(new ReplaceCommand(places, text, true))
            ? places.Count
            : 0;
    }
}
