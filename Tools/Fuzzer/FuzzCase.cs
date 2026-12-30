using System.Threading;

namespace HyperText.Fuzzer;

// The input of one run of a parser, together with the checks for the result.
internal abstract class FuzzCase
{
    public int Number { get; }

    public byte[] Bytes { get; }

    // The end of the file for the input of a failed case
    public abstract string FileExtension { get; }

    protected FuzzCase(int number, byte[] bytes)
    {
        Number = number;
        Bytes = bytes;
    }

    // Lists everything that a test needs besides the input.
    public abstract string Describe();

    public abstract CaseResult Check(CancellationToken cancellationToken);
}
