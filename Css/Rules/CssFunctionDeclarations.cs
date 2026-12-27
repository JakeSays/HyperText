using System.Collections.Immutable;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// The local variables and the result of an "@function". A condition can separate them into several parts.
internal sealed class CssFunctionDeclarations : CssRule
{
    public ImmutableArray<CssDescriptorValue> Descriptors { get; }

    public CssFunctionDeclarations(CssSourceRange range, ImmutableArray<CssDescriptorValue> descriptors)
        : base(range)
    {
        Descriptors = descriptors;
    }
}
