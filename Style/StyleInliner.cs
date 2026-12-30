using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Values;

namespace HyperText.Style;

// Moves the declarations of style sheets into "style" attributes, so that elements look the same in another document.
internal sealed class StyleInliner
{
    private readonly StyleEngine _engine;

    public StyleInliner(StyleEngine engine)
    {
        _engine = engine;
    }

    // The inherited look of a text as declarations, for a copy that does not contain the elements around it. Usual values are left out.
    public static string? FindInheritedStyleText(ComputedStyle style, ImmutableArray<CssPropertyId> properties)
    {
        var declarations = new List<CssDeclaration>();
        foreach (var property in properties)
        {
            var value = style.GetResolvedValue(property);
            if (!CssValue.AreEqual(value, ComputedStyle.Initial.GetResolvedValue(property)))
            {
                declarations.Add(new CssDeclaration(property, value, false));
            }
        }

        return Write(declarations);
    }

    // The text for the "style" attribute of an element, or null if it does not need one. This is the existing text if possible, because
    // that can contain properties for other applications.
    public string? FindStyleText(Element element)
    {
        const string VariableFunction = "var(";
        var text = element.GetAttribute(HtmlAttribute.Style);
        var declarations = FindDeclarations(element);

        // A variable can come from a style sheet, even if the element itself does not have a rule there.
        var isIndependent = !_engine.HasDocumentRules(element)
            && text?.Contains(VariableFunction, StringComparison.OrdinalIgnoreCase) is not true
            && HasSameValues(_engine.FindDeclarations(element), declarations);
        return isIndependent
            ? text
            : Write(declarations);
    }

    private static bool HasSameValues(List<CssDeclaration> first, List<CssDeclaration> second)
    {
        for (var i = 0; i < first.Count; i++)
        {
            if (!first[i].IsImplicit && !CssValue.AreEqual(first[i].Value, second[i].Value))
            {
                return false;
            }
        }

        return true;
    }

    // The declarations for an element, with values that do not depend on the document. A copy with another kind of element also needs
    // the effect of attributes such as "bgcolor".
    public List<CssDeclaration> FindDeclarations(Element element, bool includesAttributes = false)
    {
        var declarations = _engine.FindDeclarations(element, includesAttributes);
        MakeIndependent(element, _engine.GetStyle(element).Style, declarations);
        return declarations;
    }

    // The same for a part such as "::before"
    public List<CssDeclaration> FindDeclarations(Element element, CssPseudoElement pseudoElement)
    {
        if (_engine.GetStyle(element).FindPseudoElement(pseudoElement) is not { } style)
        {
            return [];
        }

        var declarations = _engine.FindDeclarations(element, pseudoElement);
        MakeIndependent(element, style, declarations);
        return declarations;
    }

    // The result is null if the text would be empty.
    public static string? Write(List<CssDeclaration> declarations)
    {
        var text = CssDeclarationWriter.Write(declarations);
        return text.Length == 0
            ? null
            : text;
    }

    private void MakeIndependent(Element element, ComputedStyle style, List<CssDeclaration> declarations)
    {
        for (var i = 0; i < declarations.Count; i++)
        {
            var declaration = declarations[i];
            if (!declaration.IsImplicit)
            {
                declarations[i] = new CssDeclaration(declaration.Property, MakeIndependent(element, style, declaration), false);
            }
        }
    }

    // The value in a form that has the same meaning in every document.
    private CssValue MakeIndependent(Element element, ComputedStyle style, CssDeclaration declaration)
    {
        var property = declaration.Property;
        if (property is CssPropertyId.BackgroundOrigin or CssPropertyId.BackgroundClip or CssPropertyId.MaskOrigin or CssPropertyId.MaskClip)
        {
            return NormalizeBoxes(declaration.Value);
        }

        // The font of the system has a single word for all of its properties, and is another one on other computers.
        if (declaration.Value is CssSystemFontValue)
        {
            return style.GetResolvedValue(property);
        }

        var value = _engine.RemoveDocumentUnits(element, style, declaration.Value);
        if (value != declaration.Value && property is CssPropertyId.FontSize)
        {
            return style.GetResolvedValue(property);
        }

        // Some mail programs do not understand calculations.
        return value is CssMathValue calculation
            ? calculation.FindResult() ?? value
            : CompleteAddresses(value);
    }

    // The properties with a prefix use shorter words for the boxes of a background.
    private static CssValue NormalizeBoxes(CssValue value)
    {
        return value switch
        {
            CssKeywordValue word => CssKeywordValue.Create(KeywordAliases.NormalizeBox(word.Keyword)),
            CssListValue list => new CssListValue(list.Separator, ImmutableArray.CreateRange(list.Values, NormalizeBoxes)),
            _ => value,
        };
    }

    // An address relates to the style sheet, which the other document does not have.
    private CssValue CompleteAddresses(CssValue value)
    {
        switch (value)
        {
            case CssUrlValue { IsLocal: false } url:
                return StyleAddresses.Resolve(_engine.Document, url) is { } address && address != url.Address
                    ? new CssUrlValue(address, null, url.Options)
                    : value;
            case CssListValue list:
                var values = ImmutableArray.CreateRange(list.Values, CompleteAddresses);
                for (var i = 0; i < values.Length; i++)
                {
                    if (values[i] != list.Values[i])
                    {
                        return new CssListValue(list.Separator, values);
                    }
                }

                return value;
            default:
                return value;
        }
    }
}
