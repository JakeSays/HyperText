namespace HyperText.Painting.Display;

// What an area is filled with: a color, a gradient, or a repeated image.
internal abstract class PaintFill
{
    // The steps of a repeated image, or null if it does not consist of steps.
    public virtual DisplayList? Drawing => null;
}
