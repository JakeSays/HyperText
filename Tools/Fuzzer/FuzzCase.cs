using System.Threading;

namespace HyperText.Fuzzer;

/// <summary>The input of one run of a parser, together with the checks for the result.</summary>
public abstract class FuzzCase
{
    /// <summary>The number of the case, which decides what is random in it.</summary>
    public int Number { get; }

    /// <summary>The input.</summary>
    public byte[] Bytes { get; }

    /// <summary>The end of the file for the input of a failed case.</summary>
    public abstract string FileExtension { get; }

    /// <summary>Creates a case.</summary>
    /// <param name="number">The number of the case.</param>
    /// <param name="bytes">The input.</param>
    protected FuzzCase(int number, byte[] bytes)
    {
        Number = number;
        Bytes = bytes;
    }

    /// <summary>Lists everything that a test needs besides the input.</summary>
    /// <returns>The text, which is saved together with the input.</returns>
    public abstract string Describe();

    /// <summary>Runs the parser, and checks the result.</summary>
    /// <param name="cancellationToken">Ends the case at the time limit.</param>
    /// <returns>The result.</returns>
    public abstract CaseResult Check(CancellationToken cancellationToken);
}
