using System;
using System.Collections.Generic;
using HyperText.Css.Values;
using HyperText.Style.CustomProperties;
using HyperText.Style.Rules;

namespace HyperText.Style.Cascade;

// The variables of a function from an "@function" rule while a value uses it. A value is null if it
// is not valid, and then hides a variable with the same name outside of the function.
internal sealed class FunctionCall
{
    public ScopedFunction Function { get; }

    // The function whose body contains this call, or null for a property of the element
    public FunctionCall? Outer { get; }

    public Dictionary<string, SubstitutedText?> Arguments { get; } = new(StringComparer.Ordinal);

    // The variables in the body as they are in the style sheet, and those that are finished
    public Dictionary<string, CssValue> Declarations { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SubstitutedText?> Variables { get; } = new(StringComparer.Ordinal);

    // A default value of a parameter does not see the later parameters, but these hide variables
    // outside of the function anyway.
    public FunctionCall(ScopedFunction function, FunctionCall? outer)
    {
        Function = function;
        Outer = outer;
        foreach (var parameter in function.Rule.Parameters)
        {
            Arguments[parameter.Name] = null;
        }
    }

    // The type of a parameter. The result is null if there is none with this name.
    public CssSyntax? FindType(string name)
    {
        foreach (var parameter in Function.Rule.Parameters)
        {
            if (parameter.Name == name)
            {
                return parameter.Type;
            }
        }

        return null;
    }
}
