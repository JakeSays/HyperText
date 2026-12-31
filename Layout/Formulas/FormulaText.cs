using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.MathMl;

namespace HyperText.Layout.Formulas;

// Writes a formula in a single line, for example "(a+b)/2" or "x^2", for plain text and for screen
// readers. The characters alone would be wrong, because one half would become "12".
internal sealed class FormulaText
{
    private const char SubscriptSign = '_';
    private const char SuperscriptSign = '^';
    private const string RootSign = "\u221A";

    private readonly StringBuilder _output = new();

    private FormulaText()
    {
    }

    public static string Create(Element formula)
    {
        // Many programs describe the formula in this attribute.
        if (formula.GetAttribute("alttext") is { } description && !string.IsNullOrWhiteSpace(description))
        {
            return AsciiWhiteSpace.Collapse(description);
        }

        var text = new FormulaText();
        text.AddRow(formula);
        return text._output.ToString();
    }

    private static List<Element> FindParts(Element element)
    {
        var parts = new List<Element>();
        for (var child = element.FirstElementChild; child is not null; child = child.NextElementSibling)
        {
            // An annotation contains the same formula in another language, and is not visible.
            if (child is not MathMlElement { Name.LocalName: "annotation" or "annotation-xml" })
            {
                parts.Add(child);
            }
        }

        return parts;
    }

    // Whether an element only consists of a single name, number or sign
    private static bool IsSingle(Element element)
    {
        var current = element;
        while (!FormulaKinds.IsText(FormulaKinds.Find(current)))
        {
            if (FormulaKinds.Find(current) is not FormulaKind.Row || FindParts(current) is not [var part])
            {
                return false;
            }

            current = part;
        }

        return true;
    }

    private static bool IsNamed(Element element, string name)
    {
        return element is MathMlElement && element.Name.LocalName == name;
    }

    // Signs that only show a program how neighbors belong together
    private static bool IsInvisible(char character)
    {
        const char FirstSign = '\u2061';
        const char LastSign = '\u2064';
        return character is >= FirstSign and <= LastSign;
    }

    private void AddRow(Element element)
    {
        foreach (var part in FindParts(element))
        {
            Add(part);
        }
    }

    private void Add(Element element)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (IsNamed(element, "mtable"))
        {
            AddTable(element);
            return;
        }

        var kind = FormulaKinds.Find(element);
        var parts = FindParts(element);
        switch (kind)
        {
            case FormulaKind.Token:
            case FormulaKind.Text:
            case FormulaKind.Operator:
                AddToken(element.TextContent ?? "");
                break;
            case FormulaKind.Space:
                break;
            case FormulaKind.Fraction when parts.Count == 2:
                AddGroup(parts[0]);
                _output.Append('/');
                AddGroup(parts[1]);
                break;
            case FormulaKind.SquareRoot:
                AddToken(RootSign);
                _output.Append('(');
                AddRow(element);
                _output.Append(')');
                break;
            case FormulaKind.Root when parts.Count == 2:
                AddToken(RootSign);
                _output.Append('[');
                Add(parts[1]);
                _output.Append("](");
                Add(parts[0]);
                _output.Append(')');
                break;
            case FormulaKind.Subscript when parts.Count == 2:
            case FormulaKind.Underscript when parts.Count == 2:
                AddGroup(parts[0]);
                AddScript(SubscriptSign, parts[1]);
                break;
            case FormulaKind.Superscript when parts.Count == 2:
            case FormulaKind.Overscript when parts.Count == 2:
                AddGroup(parts[0]);
                AddScript(SuperscriptSign, parts[1]);
                break;
            case FormulaKind.SubscriptAndSuperscript when parts.Count == 3:
            case FormulaKind.UnderscriptAndOverscript when parts.Count == 3:
                AddGroup(parts[0]);
                AddScript(SubscriptSign, parts[1]);
                AddScript(SuperscriptSign, parts[2]);
                break;
            case FormulaKind.Multiscripts when parts.Count > 0:
                AddMultiscripts(parts);
                break;
            case FormulaKind.Row:
            case FormulaKind.OtherRow:
            case FormulaKind.Padded:
            case FormulaKind.Fraction:
            case FormulaKind.Root:
            case FormulaKind.Subscript:
            case FormulaKind.Superscript:
            case FormulaKind.SubscriptAndSuperscript:
            case FormulaKind.Multiscripts:
            case FormulaKind.Underscript:
            case FormulaKind.Overscript:
            case FormulaKind.UnderscriptAndOverscript:
                AddRow(element);
                break;
            default:
                throw new InvalidOperationException($"The kind {kind} is not defined.");
        }
    }

    // A part of a fraction, or something with an exponent. It needs parentheses if it consists of
    // several signs.
    private void AddGroup(Element element)
    {
        if (IsSingle(element))
        {
            Add(element);
            return;
        }

        _output.Append('(');
        Add(element);
        _output.Append(')');
    }

    private void AddScript(char sign, Element element)
    {
        var start = _output.Length;
        _output.Append(sign);
        AddGroup(element);
        if (_output.Length == start + 1 || _output.ToString(start + 1, _output.Length - start - 1) == "()")
        {
            // An empty element only fills the place for a script.
            _output.Length = start;
        }
    }

    // The scripts before the base come first, as in the formula.
    private void AddMultiscripts(List<Element> parts)
    {
        var separator = parts.FindIndex(static part => IsNamed(part, "mprescripts"));
        if (separator >= 0)
        {
            AddPairs(parts, separator + 1, parts.Count);
        }

        AddGroup(parts[0]);
        var scriptEnd = separator < 0
            ? parts.Count
            : separator;
        AddPairs(parts, 1, scriptEnd);
    }

    private void AddPairs(List<Element> parts, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            var isSubscript = (i - start) % 2 == 0;
            var sign = isSubscript
                ? SubscriptSign
                : SuperscriptSign;
            AddScript(sign, parts[i]);
        }
    }

    // For example "[1, 0; 0, 1]"
    private void AddTable(Element table)
    {
        _output.Append('[');
        var rowSeparator = "";
        foreach (var row in FindParts(table))
        {
            _output.Append(rowSeparator);
            rowSeparator = "; ";
            var cellSeparator = "";
            foreach (var cell in FindParts(row))
            {
                _output.Append(cellSeparator);
                cellSeparator = ", ";
                AddRow(cell);
            }
        }

        _output.Append(']');
    }

    // Neighbors are close to each other, unless they would look like a single name or number.
    private void AddToken(string text)
    {
        var token = AsciiWhiteSpace.Collapse(text);
        var isFirst = true;
        foreach (var character in token)
        {
            if (IsInvisible(character))
            {
                continue;
            }

            if (isFirst && NeedsSpace(token, character))
            {
                _output.Append(' ');
            }

            isFirst = false;
            _output.Append(character);
        }
    }

    private bool NeedsSpace(string token, char character)
    {
        if (_output.Length == 0 || !char.IsLetterOrDigit(_output[^1]) || !char.IsLetterOrDigit(character))
        {
            return false;
        }

        var isAfterName = _output.Length > 1 && char.IsLetter(_output[^1]) && char.IsLetter(_output[^2]);
        return char.IsDigit(character) || (char.IsLetter(_output[^1]) && token.Length > 1) || isAfterName;
    }
}
