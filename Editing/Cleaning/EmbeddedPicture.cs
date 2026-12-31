using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Editing.Cleaning;

// A picture in an "object" or "embed" becomes a usual image in the copy, because most mail programs
// do not display these elements.
internal static class EmbeddedPicture
{
    // They only have a meaning for the original element.
    private static readonly string[] FileAttributes =
    [
        "archive",
        "classid",
        "code",
        "codebase",
        "codetype",
        "data",
        "declare",
        "form",
        "name",
        "pluginspage",
        "pluginurl",
        "src",
        "standby",
        "type",
        "typemustmatch",
    ];

    // The new image still lacks its URI and its style.
    public static Element CreateImage(Element element, bool isDraft)
    {
        var image = element.Document.CreateElement(HtmlTag.Img);
        AttributeCleaner.Copy(element, image, isDraft);
        foreach (var name in FileAttributes)
        {
            image.RemoveAttribute(name);
        }

        if (FindText(element) is { Length: > 0 } text)
        {
            image.SetAttribute(HtmlAttribute.Alt, text);
        }

        return image;
    }

    // The content of the tag is for programs that cannot display the picture, just like the
    // alternative text of an image.
    private static string FindText(Element element)
    {
        const char Space = ' ';
        var words = new List<string>();
        foreach (var node in element.Descendants)
        {
            var text = node switch
            {
                ImageElement image => image.GetAttribute(HtmlAttribute.Alt),
                Text { ParentElement.Tag: not (HtmlTag.Script or HtmlTag.Style) } content => content.Data,
                _ => null,
            };
            words.AddRange((text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        return string.Join(Space, words);
    }
}
