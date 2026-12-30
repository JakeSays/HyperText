using HyperText.Dom;

namespace HyperText.Editing.History;

// Another value of an attribute
internal sealed class AttributeChange : EditChange
{
    private const int OverheadSize = 200;

    private readonly Element _element;
    private readonly AttributeSet _before;
    private readonly AttributeSet _after;

    public override long Size { get; }

    public AttributeChange(Element element, AttributeSet before, AttributeSet after)
    {
        _element = element;
        _before = before;
        _after = after;
        var length = 0L;
        foreach (var entry in before.Entries)
        {
            length += entry.Value.Length;
        }

        Size = OverheadSize + (length * sizeof(char));
    }

    public override void Undo()
    {
        _element.RestoreAttributes(_before);
    }

    public override void Redo()
    {
        _element.RestoreAttributes(_after);
    }
}
