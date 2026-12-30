using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;

namespace HyperText.Editing.Images;

// Finds the addresses of all pictures in the content of a message: in elements, in old attributes, and in styles.
internal static class ImageAddresses
{
    private const string UrlFunction = "url";

    // Each address appears only once.
    public static HashSet<string> FindAll(ContainerNode content)
    {
        var addresses = new HashSet<string>(StringComparer.Ordinal);
        Replace(content, address =>
        {
            addresses.Add(address);
            return null;
        });
        return addresses;
    }

    // Replaces addresses. The function returns null for those that stay as they are.
    public static void Replace(ContainerNode content, Func<string, string?> findReplacement)
    {
        foreach (var node in content.Descendants)
        {
            if (node is Element { HasAttributes: true } element)
            {
                Replace(element, findReplacement);
            }
            else if (node is Text { ParentElement.Tag: HtmlTag.Style } sheet)
            {
                var text = ReplaceInStyle(sheet.Data, findReplacement);
                if (text != sheet.Data)
                {
                    sheet.Data = text;
                }
            }
        }
    }

    private static void Replace(Element element, Func<string, string?> findReplacement)
    {
        foreach (var attribute in element.Attributes.Entries)
        {
            var isAddress = attribute.Name.Attribute switch
            {
                HtmlAttribute.Src => element is ImageElement or InputElement or EmbedElement,
                HtmlAttribute.Data => element is ObjectElement,
                HtmlAttribute.Href => element is SvgImageElement,
                HtmlAttribute.Background => true,
                HtmlAttribute.Poster => true,
                _ => false,
            };
            if (isAddress)
            {
                if (findReplacement(attribute.Value) is { } address)
                {
                    element.SetAttribute(attribute.Name, address);
                    ReplaceInSourceSet(element, attribute.Value, address);
                }
            }
            else if (attribute.Name.Attribute is HtmlAttribute.Style)
            {
                var text = ReplaceInStyle(attribute.Value, findReplacement);
                if (text != attribute.Value)
                {
                    element.SetAttribute(attribute.Name, text);
                }
            }
        }
    }

    // In a clean copy, the attribute only contains the same address with the number of pixels.
    private static void ReplaceInSourceSet(Element element, string oldAddress, string newAddress)
    {
        const char Separator = ' ';
        if (element.GetAttribute(HtmlAttribute.Srcset) is { } sources && sources.StartsWith(oldAddress + Separator, StringComparison.Ordinal))
        {
            element.SetAttribute(HtmlAttribute.Srcset, newAddress + sources[oldAddress.Length..]);
        }
    }

    // Everything else in the text stays exactly as it is, also properties that only other programs understand.
    private static string ReplaceInStyle(string text, Func<string, string?> findReplacement)
    {
        if (!text.Contains(UrlFunction, StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        var output = new StringBuilder();
        var copiedLength = 0;
        var tokens = new CssTokenizer(text);
        var isInFunction = false;
        while (tokens.ReadToken() is { Kind: not CssTokenKind.EndOfFile } token)
        {
            var isAddress = token.Kind is CssTokenKind.Url || (token.Kind is CssTokenKind.String && isInFunction);
            if (isAddress && findReplacement(token.Text.ToString()) is { } address)
            {
                output.Append(text, copiedLength, tokens.TokenStart - copiedLength);
                if (token.Kind is CssTokenKind.Url)
                {
                    output.Append(UrlFunction).Append('(');
                }

                CssTextFormat.AppendString(output, address);
                if (token.Kind is CssTokenKind.Url)
                {
                    output.Append(')');
                }

                copiedLength = tokens.Position;
            }

            isInFunction = (token.Kind is CssTokenKind.Function && token.Text.ToString().Equals(UrlFunction, StringComparison.OrdinalIgnoreCase))
                || (isInFunction && token.Kind is CssTokenKind.WhiteSpace);
        }

        return output.Append(text, copiedLength, text.Length - copiedLength).ToString();
    }
}
