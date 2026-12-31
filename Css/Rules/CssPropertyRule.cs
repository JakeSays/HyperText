using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// Defines the type of a custom property: "@property --size { syntax: '<length>'; inherits: false;
// initial-value: 0px }".
internal sealed class CssPropertyRule : CssRule
{
    public string Name { get; }

    public CssSyntax Syntax { get; }

    public bool IsInherited { get; }

    // Only a universal syntax can lack the value.
    public CssValue? InitialValue { get; }

    public CssPropertyRule(CssSourceRange range, string name, CssSyntax syntax, bool isInherited, CssValue? initialValue)
        : base(range)
    {
        Name = name;
        Syntax = syntax;
        IsInherited = isInherited;
        InitialValue = initialValue;
    }
}
