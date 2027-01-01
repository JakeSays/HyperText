/*
 * Copyright (C) 2012, Google Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 *
 * 1.  Redistributions of source code must retain the above copyright
 *     notice, this list of conditions and the following disclaimer.
 * 2.  Redistributions in binary form must reproduce the above copyright
 *     notice, this list of conditions and the following disclaimer in the
 *     documentation and/or other materials provided with the distribution.
 * 3.  Neither the name of Apple Computer, Inc. ("Apple") nor the names of
 *     its contributors may be used to endorse or promote products derived
 *     from this software without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE AND ITS CONTRIBUTORS "AS IS" AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
 * WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
 * DISCLAIMED. IN NO EVENT SHALL APPLE OR ITS CONTRIBUTORS BE LIABLE FOR ANY
 * DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
 * (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES;
 * LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND
 * ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF
 * THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 *
 * Modifications Copyright (c) Jake Helfert.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Svg;
using HyperText.Layout.Forms;
using HyperText.Style;

namespace HyperText.Ui.Common.Accessibility;

// Finds the names and descriptions of elements, as the standard "Accessible Name and Description
// Computation" describes it.
internal static class AccessibleNames
{
    // Whether the author gave the element a name with one of the attributes for this purpose.
    public static bool HasLabel(Element element)
    {
        return FindLabel(element) is not null || element.AriaLabelledByElements is { IsDefaultOrEmpty: false };
    }

    // The value of "aria-label", unless it is empty
    public static string? FindLabel(Element element)
    {
        return FindText(element, HtmlAttribute.AriaLabel);
    }

    // The name that a screen reader announces. It is empty if the element does not have one.
    public static string FindName(AccessibleTree tree, AccessibleElement item)
    {
        if (item.Part is { } part)
        {
            return FindPartName(tree, item, part);
        }

        if (item.Element is not { } element)
        {
            return tree.GetText(item.Content.Characters);
        }

        if (FindOwnName(tree, element) is { } name)
        {
            return name;
        }

        if (HasNameFromContent(item) && tree.GetName(item.Content) is { Length: > 0 } content)
        {
            return content;
        }

        return FindTitle(element) ?? "";
    }

    // Additional information about an element, or null
    public static string? FindDescription(AccessibleTree tree, AccessibleElement item)
    {
        if (item.Hint is not null)
        {
            return item.Hint;
        }

        if (item.Element is not { } element)
        {
            return null;
        }

        if (element.AriaDescribedByElements is { IsDefaultOrEmpty: false } references)
        {
            return Join(references.Select(reference => FindReferencedName(tree, reference)));
        }

        if (FindText(element, HtmlAttribute.AriaDescription) is { } description)
        {
            return description;
        }

        if (item.Headers.Count > 0)
        {
            return string.Join(", ", item.Headers.Select(header => FindName(tree, header)).Where(static text => text.Length > 0));
        }

        return FindTitle(element) is { } title && title != FindName(tree, item)
            ? title
            : null;
    }

    // The name from an attribute or from another element, or null if only the content can supply
    // it.
    public static string? FindOwnName(AccessibleTree tree, Element element)
    {
        if (element.AriaLabelledByElements is { IsDefaultOrEmpty: false } references
            && Join(references.Select(reference => FindReferencedName(tree, reference))) is { Length: > 0 } name)
        {
            return name;
        }

        return FindLabel(element) ?? FindNativeName(tree, element);
    }

    // The alternative text of an image. It is empty if the author marked the image as a decoration,
    // and null if the author forgot it.
    public static string? FindAlternativeText(Element image)
    {
        return FindLabel(image)
            ?? image switch
            {
                SvgRootElement svg => FindSvgTitle(svg),
                _ => image.GetAttribute(HtmlAttribute.Alt) is { } text
                    ? AsciiWhiteSpace.Collapse(text)
                    : null,
            };
    }

    public static string? FindTitle(Element element)
    {
        return FindText(element, HtmlAttribute.Title);
    }

    // The example or explanation in an empty field
    public static string? FindHint(Element element)
    {
        return FindText(element, HtmlAttribute.Placeholder);
    }

    // The first child with a tag, for example the legend of a group
    public static Element? FindChild(Element parent, HtmlTag tag)
    {
        foreach (var child in parent.Children)
        {
            if (child is HtmlElement element && element.Tag == tag)
            {
                return element;
            }
        }

        return null;
    }

    // An empty scroll mark gets the name of the element that it stands for.
    private static string FindPartName(AccessibleTree tree, AccessibleElement item, StyleTarget part)
    {
        if (HasNameFromContent(item) && tree.GetName(item.Content) is { Length: > 0 } content)
        {
            return content;
        }

        return part is { PseudoElement: CssPseudoElement.ScrollMarker, ColumnIndex: null }
            ? FindOwnName(tree, part.Element) ?? ""
            : "";
    }

    private static string? FindText(Element element, HtmlAttribute attribute)
    {
        return element.GetAttribute(attribute) is { } text && !AccessibleTree.IsBlank(text)
            ? AsciiWhiteSpace.Collapse(text)
            : null;
    }

    private static string Join(IEnumerable<string> texts)
    {
        return string.Join(' ', texts.Where(static text => text.Length > 0));
    }

    private static string FindReferencedName(AccessibleTree tree, Element element)
    {
        if (FindLabel(element) is { } label)
        {
            return label;
        }

        return element is ImageElement
            ? FindAlternativeText(element) ?? ""
            : tree.GetReferencedName(element);
    }

    private static string? FindNativeName(AccessibleTree tree, Element element)
    {
        switch (element)
        {
            case ImageElement or AreaElement or SvgRootElement:
                return FindAlternativeText(element) is { Length: > 0 } text
                    ? text
                    : null;
            case InputElement input:
                return FindLabelText(tree, input) ?? FindFieldName(input, tree.Texts);
            case TextAreaElement:
                return FindLabelText(tree, (HtmlElement)element) ?? FindTitle(element) ?? FindHint(element);
            case HtmlElement { IsLabelable: true } field:
                return FindLabelText(tree, field);
            case TableElement table:
                return table.Caption is { } caption
                    ? FindReferencedName(tree, caption)
                    : FindText(table, HtmlAttribute.Summary);
            case OptionGroupElement:
                return FindText(element, HtmlAttribute.Label);
            case FieldSetElement:
                return FindChild(element, HtmlTag.Legend) is { } legend && FindReferencedName(tree, legend) is { Length: > 0 } title
                    ? title
                    : null;
            default:
                return null;
        }
    }

    // The text of all labels that belong to a field
    private static string? FindLabelText(AccessibleTree tree, HtmlElement field)
    {
        var texts = field.GetLabels().Cast<Element>().Select(label => tree.GetLabelText(label, field));
        return Join(texts) is { Length: > 0 } text
            ? text
            : null;
    }

    private static string? FindFieldName(InputElement input, FieldTexts texts)
    {
        switch (input.FieldKind)
        {
            case FieldKind.Button:
                return input.Value;
            case FieldKind.Submit:
                return FindText(input, HtmlAttribute.Value) ?? texts.Submit;
            case FieldKind.Reset:
                return FindText(input, HtmlAttribute.Value) ?? texts.Reset;
            case FieldKind.Image:
                return FindText(input, HtmlAttribute.Alt)
                    ?? FindText(input, HtmlAttribute.Value)
                    ?? FindTitle(input)
                    ?? texts.Submit;
            case FieldKind.File:
                return input.IsMultiple
                    ? texts.ChooseFiles
                    : texts.ChooseFile;
            case FieldKind.Hidden:
            case FieldKind.CheckBox:
            case FieldKind.RadioButton:
            case FieldKind.Range:
            case FieldKind.Color:
                return null;
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.Uri:
            case FieldKind.MailAddress:
            case FieldKind.Password:
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
            case FieldKind.LocalDateTime:
            case FieldKind.Number:
                return FindTitle(input) ?? FindHint(input);
            default:
                throw new InvalidOperationException($"The kind {input.FieldKind} is not defined.");
        }
    }

    // The title of the image, or else its texts
    private static string? FindSvgTitle(SvgRootElement image)
    {
        foreach (var child in image.Children)
        {
            if (child is SvgElement { Name.LocalName: "title", TextContent: { } title } && !AccessibleTree.IsBlank(title))
            {
                return AsciiWhiteSpace.Collapse(title);
            }
        }

        var texts = new List<string>();
        foreach (var node in image.Descendants)
        {
            if (node is SvgElement { Name.LocalName: "text", TextContent: { } text } && !AccessibleTree.IsBlank(text))
            {
                texts.Add(AsciiWhiteSpace.Collapse(text));
            }
        }

        return texts.Count == 0
            ? null
            : string.Join(' ', texts);
    }

    private static bool HasNameFromContent(AccessibleElement item)
    {
        switch (item.Role)
        {
            case ElementRole.Text:
            case ElementRole.Heading:
            case ElementRole.Link:
            case ElementRole.Button:
            case ElementRole.Summary:
            case ElementRole.CheckBox:
            case ElementRole.RadioButton:
            case ElementRole.Option:
            case ElementRole.Tab:
                return true;
            case ElementRole.ListItem:
            case ElementRole.Cell:
            case ElementRole.HeaderCell:
                // Otherwise, a listener would hear the content two times.
                return item.Children.Count == 0;
            case ElementRole.Document:
            case ElementRole.Image:
            case ElementRole.List:
            case ElementRole.Table:
            case ElementRole.Row:
            case ElementRole.Quote:
            case ElementRole.Group:
            case ElementRole.Separator:
            case ElementRole.TextField:
            case ElementRole.ComboBox:
            case ElementRole.ListBox:
            case ElementRole.Slider:
            case ElementRole.SpinButton:
            case ElementRole.ProgressBar:
            case ElementRole.TabList:
                return false;
            default:
                throw new InvalidOperationException($"The role {item.Role} is not defined.");
        }
    }
}
