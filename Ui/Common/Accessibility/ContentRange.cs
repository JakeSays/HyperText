using HyperText.Layout.Positions;

namespace HyperText.Ui.Common.Accessibility;

// The content of an element, as a part of the text of the whole page
internal readonly struct ContentRange
{
    public TextRange Characters { get; }

    // How many labels the page had at the end of the element. All others belong to elements after
    // or around this one.
    public int LabelCount { get; }

    public ContentRange(TextRange characters, int labelCount)
    {
        Characters = characters;
        LabelCount = labelCount;
    }
}
