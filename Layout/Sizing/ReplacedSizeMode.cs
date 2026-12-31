namespace HyperText.Layout.Sizing;

// Which properties count for the size of an image. Each of the two sizes can depend on the other
// one.
internal enum ReplacedSizeMode
{
    Normal,
    IgnoresInlineSizes,
    IgnoresBlockSizes,
}
