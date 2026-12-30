using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// A parameter of an "@function".
internal sealed class CssFunctionParameter
{
    // The name with "--".
    public string Name { get; }

    public CssSyntax Type { get; }

    public CssUnparsedValue? DefaultValue { get; }

    public CssFunctionParameter(string name, CssSyntax type, CssUnparsedValue? defaultValue)
    {
        Name = name;
        Type = type;
        DefaultValue = defaultValue;
    }
}
