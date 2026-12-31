using System;
using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;

namespace HyperText.Css.ObjectModel;

/// <summary>Adds the CSS in a document to its elements.</summary>
public static class StyleSheetExtensions
{
    private const string CssType = "text/css";

    // The objects of an element stay the same, so an application can keep them.
    private static readonly ConditionalWeakTable<Element, StyleSheet> StyleSheets = [];

    extension(Element element)
    {
        /// <summary>
        /// The style sheet in a <c>&lt;style&gt;</c> element. It is null for all other elements,
        /// and if the attribute <c>type</c> contains something other than <c>text/css</c>.
        /// </summary>
        public StyleSheet? StyleSheet => FindStyleSheet(element, null);

        /// <summary>
        /// The declarations in the <c>style</c> attribute. A change creates, changes or removes the
        /// attribute.
        /// </summary>
        public DeclarationBlock InlineStyle => new(new AttributeBlock(element, CreateContext(element.Document, null)));
    }

    // The options only matter if the application did not use the style sheet yet.
    internal static StyleSheet? FindStyleSheet(Element element, CssParserOptions? options)
    {
        if (element is not StyleElement and not SvgStyleElement)
        {
            return null;
        }

        if (element.GetAttribute(HtmlAttribute.Type) is { Length: > 0 } type && !type.Equals(CssType, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!StyleSheets.TryGetValue(element, out var styleSheet))
        {
            styleSheet = new StyleSheet(element.GetChildText(), CreateContext(element.Document, options), new ElementSheetSource(element));
            StyleSheets.Add(element, styleSheet);
        }

        return styleSheet;
    }

    private static CssParserContext CreateContext(Document document, CssParserOptions? options)
    {
        return new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            options ?? CssParserOptions.Default);
    }
}
