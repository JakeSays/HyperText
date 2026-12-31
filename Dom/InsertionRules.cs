using System;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The rules of the DOM Standard for which node may be at which place.
internal static class InsertionRules
{
    // Either the reference or the replaced node is null. The new node goes in front of the first or
    // in place of the second.
    public static InsertionError? FindError(ContainerNode parent, Node node, Node? reference, Node? replaced)
    {
        if (ContainsWithHosts(node, parent))
        {
            return InsertionError.ContainsParent;
        }

        if ((reference ?? replaced) is { } child && child.Parent != parent)
        {
            return InsertionError.ReferenceIsNotAChild;
        }

        switch (node.Kind)
        {
            case NodeKind.Document:
            case NodeKind.Attribute:
                return InsertionError.NotInsertable;
            case NodeKind.Text:
            case NodeKind.CDataSection:
                return parent is Document
                    ? InsertionError.TextInDocument
                    : null;
            case NodeKind.DocumentType:
                return parent is Document
                    ? FindDoctypeError(parent, reference, replaced)
                    : InsertionError.DoctypeOutsideDocument;
            case NodeKind.Element:
                return parent is Document
                    ? FindElementError(parent, reference, replaced)
                    : null;
            case NodeKind.DocumentFragment:
                return parent is Document
                    ? FindFragmentError(parent, node, reference, replaced)
                    : null;
            case NodeKind.Comment:
            case NodeKind.ProcessingInstruction:
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(node), node.Kind, "The kind of node is not defined.");
        }
    }

    // For several nodes at the same place. None of them is a fragment.
    public static InsertionError? FindError(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? reference, Node? replaced)
    {
        var hasElement = false;
        var hasDoctype = false;
        foreach (var node in nodes)
        {
            if (FindError(parent, node, reference, replaced) is { } error)
            {
                return error;
            }

            if (parent is not Document)
            {
                continue;
            }

            if (node is DocumentType)
            {
                if (hasElement)
                {
                    return InsertionError.DoctypeAfterElement;
                }

                if (hasDoctype)
                {
                    return InsertionError.SecondDoctype;
                }

                hasDoctype = true;
            }

            if (node is Element)
            {
                if (hasElement)
                {
                    return InsertionError.SecondRootElement;
                }

                hasElement = true;
            }
        }

        return null;
    }

    // For moving a node together with its state, such as the focus.
    public static InsertionError? FindMoveError(ContainerNode parent, Node node, Node? reference)
    {
        if (node.GetRootWithHosts() != parent.GetRootWithHosts())
        {
            return InsertionError.OtherTree;
        }

        if (ContainsWithHosts(node, parent))
        {
            return InsertionError.ContainsParent;
        }

        if (reference is not null && reference.Parent != parent)
        {
            return InsertionError.ReferenceIsNotAChild;
        }

        if (node is not Element and not CharacterData)
        {
            return InsertionError.NotMovable;
        }

        if (parent is not Document)
        {
            return null;
        }

        return node switch
        {
            Text => InsertionError.TextInDocument,
            Element => FindElementError(parent, reference, null),
            _ => null,
        };
    }

    public static DomException CreateException(InsertionError error)
    {
        return error switch
        {
            InsertionError.NotInsertable => Create("A document or an attribute cannot be a child."),
            InsertionError.ContainsParent => Create("A node cannot contain itself."),
            InsertionError.ReferenceIsNotAChild => new DomException(DomErrorKind.NotFound, "The node at the place of the change is not a child of this node."),
            InsertionError.TextInDocument => Create("A document cannot contain text outside of its root element."),
            InsertionError.DoctypeOutsideDocument => Create("Only a document can contain a doctype."),
            InsertionError.SecondRootElement => Create("A document can only have one root element."),
            InsertionError.SecondDoctype => Create("A document can only have one doctype."),
            InsertionError.ElementBeforeDoctype => Create("The root element cannot be in front of the doctype."),
            InsertionError.DoctypeAfterElement => Create("The doctype cannot be after the root element."),
            InsertionError.OtherTree => Create("The node is in another tree, so it cannot be moved with its state."),
            InsertionError.NotMovable => Create("Only elements, text, comments and processing instructions can be moved with their state."),
            _ => throw new ArgumentOutOfRangeException(nameof(error), error, "The error is not defined."),
        };
    }

    private static DomException Create(string message)
    {
        return new DomException(DomErrorKind.HierarchyRequest, message);
    }

    // The contents of a template and a shadow tree count as parts of their element here.
    private static bool ContainsWithHosts(Node node, ContainerNode parent)
    {
        if (node == parent)
        {
            return true;
        }

        // An ordinary leaf cannot contain anything. This keeps the building of a deep tree linear.
        if (node.FirstChild is null && node is not TemplateElement and not Element { ShadowRoot: not null })
        {
            return false;
        }

        Node? current = parent;
        while (current is not null && current != node)
        {
            current = current.Parent ?? (current as DocumentFragment)?.Host;
        }

        return current is not null;
    }

    private static InsertionError? FindElementError(ContainerNode document, Node? reference, Node? replaced)
    {
        foreach (var child in document.Children)
        {
            if (child is Element && child != replaced)
            {
                return InsertionError.SecondRootElement;
            }
        }

        var next = replaced is null
            ? reference
            : replaced.NextSibling;
        while (next is not null)
        {
            if (next is DocumentType)
            {
                return InsertionError.ElementBeforeDoctype;
            }

            next = next.NextSibling;
        }

        return null;
    }

    private static InsertionError? FindDoctypeError(ContainerNode document, Node? reference, Node? replaced)
    {
        var next = replaced is null
            ? reference
            : replaced.NextSibling;
        var isBefore = true;
        foreach (var child in document.Children)
        {
            isBefore &= child != next;
            if (child == replaced)
            {
                continue;
            }

            if (child is DocumentType)
            {
                return InsertionError.SecondDoctype;
            }

            if (child is Element && isBefore)
            {
                return InsertionError.DoctypeAfterElement;
            }
        }

        return null;
    }

    private static InsertionError? FindFragmentError(ContainerNode document, Node fragment, Node? reference, Node? replaced)
    {
        var elementCount = 0;
        var child = fragment.FirstChild;
        while (child is not null)
        {
            if (child is Text)
            {
                return InsertionError.TextInDocument;
            }

            if (child is Element)
            {
                elementCount++;
            }

            child = child.NextSibling;
        }

        return elementCount switch
        {
            0 => null,
            1 => FindElementError(document, reference, replaced),
            _ => InsertionError.SecondRootElement,
        };
    }
}
