using System;

namespace HyperText.Css.Properties;

// Which kinds of images a place supports in addition to addresses.
[Flags]
internal enum CssImageOptions : byte
{
    None = 0,

    // Gradients and other functions that create an image.
    Generated = 1,

    // The function "image-set()".
    Set = 2,

    // An address as a string, so that "url()" is not necessary.
    String = 4,

    Usual = Generated | Set,
}
