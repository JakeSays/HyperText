using System;

namespace HyperText.Dom;

/// <summary>The caller broke a rule of the DOM.</summary>
public sealed class DomException : Exception
{
    /// <summary>The rule that was broken.</summary>
    public DomErrorKind Kind { get; }

    /// <summary>Creates an exception.</summary>
    /// <param name="kind">The rule that was broken.</param>
    /// <param name="message">A description for the developer of the caller.</param>
    public DomException(DomErrorKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }
}
