using System.Text;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style;

namespace HyperText.TestApp.Tree;

// The computed values of all properties of an element and of its parts, as text
internal static class StyleDescription
{
    // Most properties have their initial value, so a list with all of them is long.
    public static string Create(Element element, bool includesInitialValues)
    {
        if (element.RenderingData is not ElementStyle styles)
        {
            return "This element is not displayed, so it does not have a style.";
        }

        var text = new StringBuilder();
        AppendStyle(text, element.Name.LocalName, styles.Style, includesInitialValues);
        foreach (var part in styles.PseudoElements)
        {
            text.AppendLine();
            AppendStyle(text, FindPartName(styles, part), part.Style, includesInitialValues);
        }

        return text.ToString();
    }

    private static string FindPartName(ElementStyle styles, PseudoElementStyle part)
    {
        return part.Owner is { } owner && styles.FindPart(null, owner) is { } outerPart
            ? $"::{outerPart.Name}::{part.Name}"
            : $"::{part.Name}";
    }

    private static void AppendStyle(StringBuilder text, string name, ComputedStyle style, bool includesInitialValues)
    {
        text.Append(name).AppendLine(" {");
        for (var property = CssProperties.FirstLonghand; (int)property < CssProperties.Count; property++)
        {
            if (CssProperties.IsShorthand(property) || !StyleProperties.HasField(property))
            {
                continue;
            }

            var value = style.GetResolvedValue(property);
            if (includesInitialValues || !CssValue.AreEqual(value, ComputedStyle.Initial.GetResolvedValue(property)))
            {
                text.Append("    ").Append(CssProperties.GetName(property)).Append(": ").Append(value).AppendLine(";");
            }
        }

        text.AppendLine("}");
    }
}
