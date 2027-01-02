namespace HyperText.CodeGenerator;

/// <summary>The result of the program for the operating system.</summary>
public enum ExitCode
{
    /// <summary>All files match their definitions now.</summary>
    Success,

    /// <summary>The program only compares, and at least one file does not match.</summary>
    OutOfDate,

    /// <summary>An argument is wrong.</summary>
    InvalidArguments,

    /// <summary>A definition is wrong or missing.</summary>
    InvalidDefinition,
}
