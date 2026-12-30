namespace HyperText.CodeGenerator;

// The characters of one encoding for the bytes from 0x80 to 0xFF.
internal sealed class SingleByteIndex
{
    public string EncodingIdentifier { get; }

    public string Characters { get; }

    public SingleByteIndex(string encodingIdentifier, string characters)
    {
        EncodingIdentifier = encodingIdentifier;
        Characters = characters;
    }
}
