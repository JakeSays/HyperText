namespace HyperText.Layout.Images;

// Where the first row and the first column of the pixels in a file belong on the upright picture.
// The first word is the side of the row, and the second one that of the column, except that the
// sides are exchanged for the last four. The numbers are those of the camera data, and Skia has the
// same ones.
internal enum PixelOrigin
{
    TopLeft = 1,
    TopRight = 2,
    BottomRight = 3,
    BottomLeft = 4,
    LeftTop = 5,
    RightTop = 6,
    RightBottom = 7,
    LeftBottom = 8,
}
