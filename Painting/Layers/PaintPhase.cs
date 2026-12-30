namespace HyperText.Painting.Layers;

// The steps in which the content of a box is drawn. Each one goes through all boxes, so that for example the text of a block is
// never behind the background of the next one.
internal enum PaintPhase : byte
{
    // The backgrounds and borders of blocks
    BlockBackgrounds,
    Floats,

    // Lines and images
    Foreground,
    Outlines,
}
