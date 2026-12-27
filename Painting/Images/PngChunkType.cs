namespace Std.Html.Painting.Images;

// The blocks of a PNG file that an animation needs. Each number consists of the four letters that identify the block in the file.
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
}
