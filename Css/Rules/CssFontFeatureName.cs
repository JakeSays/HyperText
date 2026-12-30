using System.Collections.Immutable;

namespace HyperText.Css.Rules;

// A name for one or more numbers of a font feature.
internal sealed class CssFontFeatureName
{
    // The kind of the feature in lower case, such as "swash" or "styleset".
    public string Group { get; }

    public string Name { get; }

    public ImmutableArray<int> Numbers { get; }

    public CssFontFeatureName(string group, string name, ImmutableArray<int> numbers)
    {
        Group = group;
        Name = name;
        Numbers = numbers;
    }
}
