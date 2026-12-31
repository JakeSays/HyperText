namespace HyperText.Layout.Images;

// The blocks of a PNG file for animations and colors. Each number consists of the four letters that
// identify the block in the file.
internal enum PngChunkType : uint
{
    // "IHDR", the size and the format of the pixels
    Header = 0x49484452,

    // "acTL", the number of frames and loops
    AnimationControl = 0x6163544C,

    // "fcTL", the place and the time of a frame
    FrameControl = 0x6663544C,

    // "IDAT", the pixels for programs that do not know animations
    ImageData = 0x49444154,

    // "fdAT", the pixels of a frame
    FrameData = 0x66644154,

    // "IEND"
    End = 0x49454E44,

    // "gAMA", the relation between the numbers and the brightness
    Gamma = 0x67414D41,

    // "cHRM", the exact red, green, blue and white
    Primaries = 0x6348524D,

    // "iCCP", an ICC profile
    Profile = 0x69434350,

    // "cICP", numbers for the colors of videos
    ColorCode = 0x63494350,

    // "sRGB", the usual colors of a screen
    StandardColors = 0x73524742,

    // "eXIf", the notes of a camera
    CameraData = 0x65584966,
}
