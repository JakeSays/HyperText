using System;
using System.Collections.Immutable;

namespace HyperText.Style.CustomProperties;

// The custom properties of an element, such as "--accent: red". They are inherited, so most elements share the object of
// their parent.
internal sealed class CustomPropertyValues
{
    private static readonly ImmutableDictionary<string, SubstitutedText> NoValues = ImmutableDictionary.Create<string, SubstitutedText>(StringComparer.Ordinal);

    public static readonly CustomPropertyValues Empty = new(NoValues, NoValues);

    public ImmutableDictionary<string, SubstitutedText> Inherited { get; }

    // The properties that an "@property" rule excludes from inheritance.
    public ImmutableDictionary<string, SubstitutedText> Own { get; }

    public CustomPropertyValues(ImmutableDictionary<string, SubstitutedText> inherited, ImmutableDictionary<string, SubstitutedText> own)
    {
        Inherited = inherited;
        Own = own;
    }

    // The name starts with "--". The result is null if the element does not have a value.
    public SubstitutedText? Find(string name)
    {
        return Own.GetValueOrDefault(name) ?? Inherited.GetValueOrDefault(name);
    }

    public static bool AreEqual(CustomPropertyValues first, CustomPropertyValues second)
    {
        return first == second || (AreEqual(first.Inherited, second.Inherited) && AreEqual(first.Own, second.Own));
    }

    // The properties that a child starts with.
    public CustomPropertyValues ToChild()
    {
        return Own.IsEmpty
            ? this
            : new CustomPropertyValues(Inherited, NoValues);
    }

    private static bool AreEqual(ImmutableDictionary<string, SubstitutedText> first, ImmutableDictionary<string, SubstitutedText> second)
    {
        if (first == second)
        {
            return true;
        }

        if (first.Count != second.Count)
        {
            return false;
        }

        foreach (var (name, value) in first)
        {
            if (!second.TryGetValue(name, out var other) || value.Text != other.Text || value.HasAttributeText != other.HasAttributeText)
            {
                return false;
            }
        }

        return true;
    }
}
