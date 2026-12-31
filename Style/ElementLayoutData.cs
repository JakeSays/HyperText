namespace HyperText.Style;

// The layout derives from this class to keep its results on an element. The style engine only
// notifies it of changes.
internal abstract class ElementLayoutData
{
    // Whether something in the element has changed since the last layout
    public bool IsOutdated { get; set; }
}
