namespace HyperText.Benchmarks;

/// <summary>The result of the program for the operating system.</summary>
public enum ExitCode
{
    /// <summary>The results are complete.</summary>
    Success,

    /// <summary>An argument is wrong, or a directory lacks files.</summary>
    InvalidArguments,
}
