using System.Collections.Immutable;
using System.Linq;

namespace HyperText.Fuzzer;

/// <summary>
/// Everything that is different in each fuzzer: the name, the languages and the text about them.
/// Another repository can have a fuzzer for its own languages, which uses the rest of this one.
/// </summary>
public sealed class FuzzerDescription
{
    /// <summary>The languages. The first one is the default.</summary>
    public ImmutableArray<InputKind> Kinds { get; }

    /// <summary>The help text.</summary>
    public string Usage { get; }

    /// <summary>Creates a description.</summary>
    /// <param name="programName">The name of the program in the help text.</param>
    /// <param name="summary">The purpose of the program and the files that it uses.</param>
    /// <param name="kinds">The languages. The first one is the default.</param>
    public FuzzerDescription(string programName, string summary, ImmutableArray<InputKind> kinds)
    {
        Kinds = kinds;
        Usage = $"""
            Usage: {programName} <failure directory> [<seed directory> ...] [options]

            {summary}
            The input of a failed case is saved in the failure directory. It can contain text of a seed.

            --kind <{string.Join('|', kinds.Select(static kind => kind.Name))}>: what to change ({kinds[0].Name} if not given)
            --first <number>: the number of the first case (1 if not given), which decides what is random
            --count <count>: how many cases to run (100000 if not given)
            --threads <count>: how many cases to run at the same time (half of the processors if not given)
            --seconds <count>: the time limit for a case (10 if not given)
            """;
    }
}
