using System;
using HyperText.Layout.Positions;

namespace HyperText.Controls.Accessibility;

// A part of the text whose element has a label. In the names of the elements around it, the label
// replaces the text.
internal readonly struct LabeledRange : IComparable<LabeledRange>
{
    public TextRange Characters { get; }

    public string Label { get; }

    // The place in the order in which the elements ended. An outer element ends after the ones
    // inside of it.
    public int Index { get; }

    public LabeledRange(TextRange characters, string label, int index)
    {
        Characters = characters;
        Label = label;
        Index = index;
    }

    // Outer elements come before the ones inside of them.
    public int CompareTo(LabeledRange other)
    {
        var result = Characters.Start.CompareTo(other.Characters.Start);
        if (result == 0)
        {
            result = other.Characters.End.CompareTo(Characters.End);
        }

        return result == 0
            ? other.Index.CompareTo(Index)
            : result;
    }
}
