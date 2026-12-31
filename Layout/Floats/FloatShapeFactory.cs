namespace HyperText.Layout.Floats;

// Creates the shapes of floating boxes. The drawing code has the paths and pictures for this, so it
// replaces this class.
internal class FloatShapeFactory
{
    public static readonly FloatShapeFactory Empty = new();

    // Returns null if the lines have to stay outside of the whole box, for example because the
    // picture with the shape has not arrived yet.
    public virtual FloatShape? Create(FloatShapeSource source)
    {
        return null;
    }
}
