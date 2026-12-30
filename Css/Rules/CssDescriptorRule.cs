using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// A rule that describes something other than elements: "@font-face", "@font-palette-values", "@counter-style" or
// "@view-transition".
internal sealed class CssDescriptorRule : CssRule
{
    public CssRuleKind Kind { get; }

    // The name after the kind. A font has its name in a descriptor instead, so this is empty.
    public string Name { get; }

    public ImmutableArray<CssDescriptorValue> Descriptors { get; }

    public CssDescriptorRule(CssSourceRange range, CssRuleKind kind, string name, ImmutableArray<CssDescriptorValue> descriptors)
        : base(range)
    {
        Kind = kind;
        Name = name;
        Descriptors = descriptors;
    }

    // The value of the last declaration of a descriptor. The result is null if there is none.
    public CssValue? Find(CssDescriptor descriptor)
    {
        for (var i = Descriptors.Length; i >= 1; i--)
        {
            if (Descriptors[i - 1].Descriptor == descriptor)
            {
                return Descriptors[i - 1].Value;
            }
        }

        return null;
    }
}
