namespace HyperText.Fuzzer;

/// <summary>The result of the program for the operating system.</summary>
public enum ExitCode
{
    /// <summary>All cases passed.</summary>
    Success,

    /// <summary>At least one case failed.</summary>
    FailureFound,

    /// <summary>An argument is wrong.</summary>
    InvalidArguments,
}
