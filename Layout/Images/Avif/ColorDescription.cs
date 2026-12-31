namespace HyperText.Layout.Images.Avif;

// What the samples of a picture mean. Both the AVIF file and the coded picture in it can contain
// this information.
internal sealed class ColorDescription
{
    public ColorPrimaries Primaries { get; }

    public TransferCharacteristics Transfer { get; }

    public MatrixCoefficients Matrix { get; }

    // Whether black is 0 and white is the largest number. Otherwise, there is some room below and
    // above, as in television.
    public bool IsFullRange { get; }

    public ColorDescription(ColorPrimaries primaries, TransferCharacteristics transfer, MatrixCoefficients matrix, bool isFullRange)
    {
        Primaries = primaries;
        Transfer = transfer;
        Matrix = matrix;
        IsFullRange = isFullRange;
    }
}
