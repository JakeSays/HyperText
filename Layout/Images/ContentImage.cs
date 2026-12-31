using HyperText.Layout.Boxes;

namespace HyperText.Layout.Images;

// An image that fills the content of a box. The library that draws images derives its own classes
// from this one.
internal abstract class ContentImage
{
    // Whether the element is an "object" or "embed". As in browsers, it is a window for the file
    // then, so the property "object-fit" does not have an effect. The view box of a drawing always
    // fits into the window, and a drawing that lacks one keeps its own scale.
    public virtual bool IsFrame => false;

    // The same image for such an element
    public virtual ContentImage Frame => this;

    // The natural size for the layout. The density is the number of pixels of the image for each
    // CSS pixel.
    public abstract ReplacedContent CreateContent(float density);

    // The part of the image that a URI selects with the text after the number sign. The text can be
    // empty.
    public virtual ContentImage FindPart(string fragment)
    {
        return this;
    }

    // The same image with the direction that the pixels have in the file. Usually, a picture is
    // upright.
    public virtual ContentImage WithoutTurn()
    {
        return this;
    }
}
