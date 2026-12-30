namespace HyperText.Painting.Display;

// Goes back to the last save step or layer. The content of a layer appears at this moment.
internal sealed class RestoreStep : PaintStep
{
    public static readonly RestoreStep Instance = new();

    private RestoreStep()
    {
    }
}
