using System;
using System.Collections.Immutable;

namespace HyperText.Fuzzer;

/// <summary>A language of the input, and the source of its cases.</summary>
public sealed class InputKind
{
    private readonly Func<ImmutableArray<string>, CaseFactory> _createFactory;

    /// <summary>The word for the option "--kind".</summary>
    public string Name { get; }

    /// <summary>Creates a language.</summary>
    /// <param name="name">The word for the option "--kind".</param>
    /// <param name="createFactory">
    /// Creates the source of the cases. The argument contains the directories with the seeds.
    /// </param>
    public InputKind(string name, Func<ImmutableArray<string>, CaseFactory> createFactory)
    {
        Name = name;
        _createFactory = createFactory;
    }

    /// <summary>Creates the source of the cases.</summary>
    /// <param name="seedDirectories">The directories with the seeds, or an empty list.</param>
    /// <returns>The source.</returns>
    public CaseFactory CreateFactory(ImmutableArray<string> seedDirectories)
    {
        return _createFactory(seedDirectories);
    }
}
