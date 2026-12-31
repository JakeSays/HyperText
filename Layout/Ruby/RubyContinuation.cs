using HyperText.Layout.Inline;

namespace HyperText.Layout.Ruby;

// Where the rest of a ruby column starts if a line ends within the column. The base text continues
// at the start of the next line.
internal sealed class RubyContinuation
{
    // The number of the item that starts the column
    public int ColumnItem { get; }

    // The first item after the base text
    public int BaseEndItem { get; }

    // The next character of the annotation
    public InlinePosition AnnotationPosition { get; }

    // The start tag of the annotation, and the first item after its end tag
    public int AnnotationStartItem { get; }

    public int AnnotationEndItem { get; }

    public RubyContinuation(int columnItem, int baseEndItem, InlinePosition annotationPosition, int annotationStartItem, int annotationEndItem)
    {
        ColumnItem = columnItem;
        BaseEndItem = baseEndItem;
        AnnotationPosition = annotationPosition;
        AnnotationStartItem = annotationStartItem;
        AnnotationEndItem = annotationEndItem;
    }

    // The same column with another part of its annotation
    public RubyContinuation MoveTo(InlinePosition annotationPosition)
    {
        return new RubyContinuation(ColumnItem, BaseEndItem, annotationPosition, AnnotationStartItem, AnnotationEndItem);
    }
}
