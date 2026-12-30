using HyperText.Dom;
using HyperText.Dom.MathMl;

namespace HyperText.Layout.Formulas;

// Finds out what an element in a formula displays.
internal static class FormulaKinds
{
    // The node is null for an anonymous row. Unknown elements are rows as well.
    public static FormulaKind Find(Node? source)
    {
        if (source is not MathMlElement element)
        {
            return FormulaKind.Row;
        }

        return element.Name.LocalName switch
        {
            "annotation" or "annotation-xml" or "malignmark" or "mglyph" or "mtable" or "mtd" or "mtr" => FormulaKind.OtherRow,
            "mi" or "mn" or "ms" => FormulaKind.Token,
            "mtext" => FormulaKind.Text,
            "mo" => FormulaKind.Operator,
            "mspace" => FormulaKind.Space,
            "mfrac" => FormulaKind.Fraction,
            "msqrt" => FormulaKind.SquareRoot,
            "mroot" => FormulaKind.Root,
            "mpadded" => FormulaKind.Padded,
            "msub" => FormulaKind.Subscript,
            "msup" => FormulaKind.Superscript,
            "msubsup" => FormulaKind.SubscriptAndSuperscript,
            "mmultiscripts" => FormulaKind.Multiscripts,
            "munder" => FormulaKind.Underscript,
            "mover" => FormulaKind.Overscript,
            "munderover" => FormulaKind.UnderscriptAndOverscript,
            _ => FormulaKind.Row,
        };
    }

    // Whether the content is text and not other parts of the formula.
    public static bool IsText(FormulaKind kind)
    {
        return kind is FormulaKind.Token or FormulaKind.Text or FormulaKind.Operator;
    }

    public static bool HasScripts(FormulaKind kind)
    {
        return kind is FormulaKind.Subscript or FormulaKind.Superscript or FormulaKind.SubscriptAndSuperscript or FormulaKind.Multiscripts
            || HasLimits(kind);
    }

    // Whether the additional parts are below and above the base.
    public static bool HasLimits(FormulaKind kind)
    {
        return kind is FormulaKind.Underscript or FormulaKind.Overscript or FormulaKind.UnderscriptAndOverscript;
    }
}
