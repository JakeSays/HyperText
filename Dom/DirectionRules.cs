using System.Text;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Uris;

namespace HyperText.Dom;

// Finds the direction of a text from the "dir" attributes and, where they say "auto", from the text
// itself.
internal static class DirectionRules
{
    private const string LeftToRight = "ltr";
    private const string RightToLeft = "rtl";
    private const string Automatic = "auto";

    // The first character with a direction in the Unicode table is a Hebrew one.
    private const char FirstRightToLeftCharacter = '\u0590';

    public static bool IsRightToLeft(Element element)
    {
        Node? node = element;
        while (node is not null)
        {
            if (node is HtmlElement current)
            {
                switch (current.TextDirection)
                {
                    case LeftToRight:
                        return false;
                    case RightToLeft:
                        return true;
                    case Automatic:
                        return FindTextDirection(current) ?? false;
                }

                if (current.Tag is HtmlTag.Bdi)
                {
                    return FindTextDirection(current) ?? false;
                }

                // Phone numbers have the same direction everywhere.
                if (current is InputElement { FieldKind: FieldKind.Telephone })
                {
                    return false;
                }
            }

            node = node.ParentOrHost;
        }

        return false;
    }

    // The direction of the first letter, or null if the text does not contain one.
    public static bool? FindDirection(string text)
    {
        foreach (var character in text.EnumerateRunes())
        {
            if (character.Value < FirstRightToLeftCharacter)
            {
                if (Rune.IsLetter(character))
                {
                    return false;
                }

                continue;
            }

            switch (DomainCharacters.Instance.GetBidiClass(character))
            {
                case "R" or "AL":
                    return true;
                case "L":
                    return false;
            }
        }

        return null;
    }

    private static bool? FindTextDirection(HtmlElement element)
    {
        if (GetFieldText(element) is { } text)
        {
            // An empty text does not have a direction, and other neutral ones are from left to
            // right.
            return text is ""
                ? null
                : FindDirection(text) ?? false;
        }

        if (element is SlotElement { HasAssignedNodes: true } slot)
        {
            foreach (var child in slot.ComposedChildren)
            {
                if (FindContainedDirection(child, false) is { } direction)
                {
                    return direction;
                }
            }

            return null;
        }

        return FindContainedDirection(element, true);
    }

    // The text of a field is its value. Null means that the element is not a field with text.
    private static string? GetFieldText(HtmlElement element)
    {
        switch (element)
        {
            case TextAreaElement textArea:
                return textArea.Value;
            case InputElement input:
                var hasText = FieldRules.IsText(input.FieldKind) || input.FieldKind is FieldKind.Hidden or FieldKind.Submit or FieldKind.Reset or FieldKind.Button;
                return hasText
                    ? input.Value
                    : null;
            default:
                return null;
        }
    }

    // Looks at the text in the document order. Some elements have a direction of their own, so
    // their text does not count.
    private static bool? FindContainedDirection(Node root, bool includesRoot)
    {
        var node = root;
        while (node is not null)
        {
            var isSkipped = (node != root || !includesRoot) && node is HtmlElement element && HasOwnDirection(element);
            if (node is Text text && FindDirection(text.Data) is { } direction)
            {
                return direction;
            }

            if (!isSkipped && node is SlotElement && node.GetRoot() is ShadowRoot { Host: { } host })
            {
                return IsRightToLeft(host);
            }

            node = isSkipped
                ? node.GetNextSkippingChildren(root)
                : node.GetNext(root);
        }

        return null;
    }

    private static bool HasOwnDirection(HtmlElement element)
    {
        return element.Tag is HtmlTag.Bdi or HtmlTag.Script or HtmlTag.Style or HtmlTag.Textarea || element.TextDirection is not "";
    }
}
