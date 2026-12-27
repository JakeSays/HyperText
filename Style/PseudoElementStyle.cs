using System.Collections.Immutable;
using Std.Html.Css.Selectors;

namespace Std.Html.Style;

// The style of a part of an element that is not an element itself.
internal sealed class PseudoElementStyle
{
    public CssPseudoElement PseudoElement { get; }

    // The name in lower case. Only this tells the parts of form fields apart.
    public string Name { get; }

    public ComputedStyle Style { get; }

    public PseudoElementStyle(CssPseudoElement pseudoElement, string name, ComputedStyle style)
    {
        PseudoElement = pseudoElement;
        Name = name;
        Style = style;
    }

    public static bool AreEqual(ImmutableArray<PseudoElementStyle> first, ImmutableArray<PseudoElementStyle> second)
    {
        if (first.Length != second.Length)
        {
            return false;
        }

        for (var i = 0; i < first.Length; i++)
        {
            if (first[i].PseudoElement != second[i].PseudoElement || first[i].Name != second[i].Name || first[i].Style != second[i].Style)
            {
                return false;
            }
        }

        return true;
    }
}
