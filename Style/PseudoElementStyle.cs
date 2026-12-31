using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Style.Values;

namespace HyperText.Style;

// The style of a part of an element that is not an element itself.
internal sealed class PseudoElementStyle
{
    // The part around this one, for example in "::before::marker", or null for a part of the
    // element itself
    public CssPseudoElement? Owner { get; }

    public CssPseudoElement PseudoElement { get; }

    // The name in lower case. The parts of form fields only differ in this.
    public string Name { get; }

    public ComputedStyle Style { get; }

    // The style at the end of all transitions. Usually, it is the same object.
    public ComputedStyle FinalStyle { get; set; }

    public PseudoElementStyle(CssPseudoElement? owner, CssPseudoElement pseudoElement, string name, ComputedStyle style, ComputedStyle? finalStyle = null)
    {
        FinalStyle = finalStyle ?? style;
        Owner = owner;
        PseudoElement = pseudoElement;
        Name = name;
        Style = style;
    }

    // The strongest effect of the differences between the parts of two elements
    public static StyleChange Compare(ImmutableArray<PseudoElementStyle> first, ImmutableArray<PseudoElementStyle> second)
    {
        if (first.Length != second.Length)
        {
            return StyleChange.Layout;
        }

        var change = StyleChange.None;
        for (var i = 0; i < first.Length; i++)
        {
            if (first[i].Owner != second[i].Owner || first[i].PseudoElement != second[i].PseudoElement || first[i].Name != second[i].Name)
            {
                return StyleChange.Layout;
            }

            change = StyleChanges.Max(change, first[i].Style.Compare(second[i].Style));
        }

        return change;
    }
}
