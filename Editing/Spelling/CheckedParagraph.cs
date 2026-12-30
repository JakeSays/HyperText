using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Content;

namespace HyperText.Editing.Spelling;

// The result for a paragraph, which stays valid until its text changes
internal sealed class CheckedParagraph
{
    private readonly List<Node> _leaves;
    private readonly List<string?> _texts;

    public List<Misspelling> Misspellings { get; }

    public CheckedParagraph(Paragraph paragraph, List<Misspelling> misspellings)
    {
        _leaves = paragraph.Leaves;
        _texts = _leaves.ConvertAll(FindText);
        Misspellings = misspellings;
    }

    // Every change of a text creates a new string, so comparing the references is enough.
    public bool IsValid(Paragraph paragraph)
    {
        if (paragraph.Leaves.Count != _leaves.Count)
        {
            return false;
        }

        for (var i = 0; i < _leaves.Count; i++)
        {
            if (paragraph.Leaves[i] != _leaves[i] || !ReferenceEquals(FindText(_leaves[i]), _texts[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static string? FindText(Node leaf)
    {
        return (leaf as Text)?.Data;
    }
}
