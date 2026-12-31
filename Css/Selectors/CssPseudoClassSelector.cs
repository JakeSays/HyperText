using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A selector for a state or the place of an element, such as ":hover", ":nth-child(2n)" or
// ":not(.a)".
internal sealed class CssPseudoClassSelector : CssSimpleSelector
{
    public CssPseudoClass PseudoClass { get; }

    // The name in lowercase. It can differ from the usual name, for example ":-webkit-any-link".
    public string Name { get; }

    // The selectors in the argument, or null if the pseudo-class does not have any. For
    // ":nth-child(2n of .a)", these are the ones after "of".
    public CssSelectorList? Selectors { get; }

    // The argument of ":nth-child()" and its relatives.
    public CssPositionFormula? Formula { get; }

    // All other arguments, for example the language of ":lang()".
    public ImmutableArray<string> Arguments { get; }

    public override CssNestingKind NestingKind
    {
        get
        {
            var kind = Selectors?.NestingKind ?? CssNestingKind.None;
            return PseudoClass is CssPseudoClass.Scope
                ? CssNestingKind.Scope
                : kind;
        }
    }

    public CssPseudoClassSelector(CssPseudoClass pseudoClass, string name)
        : this(pseudoClass, name, null, null, [])
    {
    }

    public CssPseudoClassSelector(CssPseudoClass pseudoClass, string name, CssSelectorList selectors)
        : this(pseudoClass, name, selectors, null, [])
    {
    }

    public CssPseudoClassSelector(CssPseudoClass pseudoClass, string name, CssPositionFormula formula, CssSelectorList? selectors)
        : this(pseudoClass, name, selectors, formula, [])
    {
    }

    public CssPseudoClassSelector(CssPseudoClass pseudoClass, string name, ImmutableArray<string> arguments)
        : this(pseudoClass, name, null, null, arguments)
    {
    }

    private CssPseudoClassSelector(CssPseudoClass pseudoClass, string name, CssSelectorList? selectors, CssPositionFormula? formula, ImmutableArray<string> arguments)
    {
        PseudoClass = pseudoClass;
        Name = name;
        Selectors = selectors;
        Formula = formula;
        Arguments = arguments;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        if (PseudoClass is CssPseudoClass.Where)
        {
            return CssSpecificity.Zero;
        }

        // Chromium does not count the argument of ":-webkit-any()".
        var argumentSpecificity = PseudoClass is CssPseudoClass.Any
            ? CssSpecificity.Zero
            : Selectors?.GetMaximumSpecificity(parentSpecificity) ?? CssSpecificity.Zero;
        return PseudoClass is CssPseudoClass.Is or CssPseudoClass.Not or CssPseudoClass.Has
            ? argumentSpecificity
            : CssSpecificity.Class + argumentSpecificity;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(':').Append(Name);
        if (Formula is { } formula)
        {
            output.Append('(');
            formula.AppendTo(output);
            if (Selectors is not null)
            {
                output.Append(" of ");
                Selectors.AppendTo(output);
            }

            output.Append(')');
        }
        else if (Selectors is not null)
        {
            output.Append('(');
            Selectors.AppendTo(output);
            output.Append(')');
        }
        else if (!Arguments.IsEmpty)
        {
            AppendArguments(output);
        }
    }

    private void AppendArguments(StringBuilder output)
    {
        output.Append('(');
        for (var i = 0; i < Arguments.Length; i++)
        {
            if (i > 0)
            {
                output.Append(", ");
            }

            // Only ":lang()" can have an empty argument.
            if (Arguments[i].Length == 0)
            {
                output.Append("\"\"");
            }
            else
            {
                CssTextFormat.AppendIdentifier(output, Arguments[i]);
            }
        }

        output.Append(')');
    }
}
