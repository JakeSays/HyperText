using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Style.Selectors;

namespace Std.Html.Style.Rules;

// The part of a document that the rules of an "@scope" apply to.
internal sealed class StyleScope
{
    // The scope around this one.
    public StyleScope? Outer { get; }

    // The selectors for the root of the scope. If they are null, the root is the parent of the "<style>" element.
    public CssSelectorList? Start { get; }

    public CssSelectorList? End { get; }

    public SelectorContext Context { get; }

    public Element? OwnerParent { get; }

    public StyleScope(StyleScope? outer, CssSelectorList? start, CssSelectorList? end, SelectorContext context, Element? ownerParent)
    {
        Outer = outer;
        Start = start;
        End = end;
        Context = context;
        OwnerParent = ownerParent;
    }
}
