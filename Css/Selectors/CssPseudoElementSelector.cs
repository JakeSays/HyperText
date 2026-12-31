using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A selector for something that is not an element of the document, such as "::before" or
// "::part(button)".
internal sealed class CssPseudoElementSelector : CssSimpleSelector
{
    private const string Universal = "*";

    public CssPseudoElement PseudoElement { get; }

    // The name in lowercase. Inner elements only differ in their names.
    public string Name { get; }

    // The argument of "::slotted()" and "::cue()".
    public CssSelectorList? Selectors { get; }

    // Whether the argument starts with "*", as in "::highlight(*)" and
    // "::view-transition-old(*.a)".
    public bool IsUniversal { get; }

    // All other arguments. For a view transition, the classes follow after the name.
    public ImmutableArray<string> Arguments { get; }

    public override CssNestingKind NestingKind => Selectors?.NestingKind ?? CssNestingKind.None;

    public CssPseudoElementSelector(CssPseudoElement pseudoElement, string name)
        : this(pseudoElement, name, null, false, [])
    {
    }

    public CssPseudoElementSelector(CssPseudoElement pseudoElement, string name, CssSelectorList selectors)
        : this(pseudoElement, name, selectors, false, [])
    {
    }

    public CssPseudoElementSelector(CssPseudoElement pseudoElement, string name, bool isUniversal, ImmutableArray<string> arguments)
        : this(pseudoElement, name, null, isUniversal, arguments)
    {
    }

    private CssPseudoElementSelector(CssPseudoElement pseudoElement, string name, CssSelectorList? selectors, bool isUniversal, ImmutableArray<string> arguments)
    {
        PseudoElement = pseudoElement;
        Name = name;
        Selectors = selectors;
        IsUniversal = isUniversal;
        Arguments = arguments;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        if (PseudoElement is CssPseudoElement.Slotted && Selectors is not null)
        {
            return CssSpecificity.Type + Selectors.GetMaximumSpecificity(parentSpecificity);
        }

        // A button for scrolling counts even with "*".
        return IsUniversal && Arguments.IsEmpty && PseudoElement is not CssPseudoElement.ScrollButton
            ? CssSpecificity.Zero
            : CssSpecificity.Type;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("::");
        CssTextFormat.AppendIdentifier(output, Name);
        if (Selectors is not null)
        {
            output.Append('(');
            Selectors.AppendTo(output);
            output.Append(')');
        }
        else if (IsUniversal || !Arguments.IsEmpty)
        {
            AppendArguments(output);
        }
    }

    private void AppendArguments(StringBuilder output)
    {
        var separator = PseudoElement is CssPseudoElement.Part
            ? ' '
            : '.';
        output.Append('(');
        if (IsUniversal)
        {
            output.Append(Universal);
        }

        for (var i = 0; i < Arguments.Length; i++)
        {
            if (i > 0 || IsUniversal)
            {
                output.Append(separator);
            }

            CssTextFormat.AppendIdentifier(output, Arguments[i]);
        }

        output.Append(')');
    }
}
