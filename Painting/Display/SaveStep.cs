namespace HyperText.Painting.Display;

// Remembers the clipping and the transformation until the restore step that belongs to it.
internal sealed class SaveStep : PaintStep
{
    public static readonly SaveStep Instance = new();

    private SaveStep()
    {
    }
}
