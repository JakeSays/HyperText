using System.Collections.Immutable;

namespace HyperText.Css.Changes;

// The result of a change in a style sheet
internal readonly struct SheetChange
{
    public StructureChange Structure { get; }

    // The rules directly in the style sheet that were parsed for this change. All others are the
    // same as before, which is important for the speed of a large style sheet.
    public ImmutableArray<ParsedRule> ParsedRules { get; }

    // The place of the first of these rules after the change
    public int Start { get; }

    public SheetChange(StructureChange structure, ImmutableArray<ParsedRule> parsedRules, int start)
    {
        Structure = structure;
        ParsedRules = parsedRules;
        Start = start;
    }
}
