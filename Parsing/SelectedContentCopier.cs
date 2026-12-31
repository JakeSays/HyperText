using System.Collections.Generic;
using System.Diagnostics;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Copies the selected option of a <select> into its <selectedcontent> element, which stands for the
// closed state of the control. The HTML Standard makes this a part of parsing.
//
// The standard copies each time a selected option ends, and this class copies once, after the last
// token. That way, markup with many options and <selectedcontent> elements cannot multiply the
// work. The copy always replaces what the markup puts into the element. In a browser, such content
// stays if it comes after the option.
internal sealed class SelectedContentCopier
{
    private readonly Document _document;

    private int _remainingNodeCount;

    public SelectedContentCopier(Document document, int remainingNodeCount)
    {
        _document = document;
        _remainingNodeCount = remainingNodeCount;
    }

    // The result is false if the node limit stops the operation. The rest of the elements then stay
    // as they are.
    public bool Copy(List<Element> selectedContents)
    {
        foreach (var selectedContent in selectedContents)
        {
            if (FindSelect(selectedContent)?.SelectedOptions[0] is not { } option)
            {
                continue;
            }

            var copy = _document.CreateFragment();
            copy.BelongsToTemplate = selectedContent.BelongsToTemplate;
            if (!CopyChildren(option, copy))
            {
                return false;
            }

            while (selectedContent.FirstChild is { } child)
            {
                selectedContent.RemoveChildUnchecked(child);
            }

            HtmlConstructionSite.MoveChildren(copy, selectedContent);
        }

        return true;
    }

    // The result is null where copying is disabled: inside of an option or another
    // <selectedcontent>, where the copy would contain itself, and in nested controls.
    private static SelectElement? FindSelect(Element selectedContent)
    {
        SelectElement? select = null;
        for (var ancestor = selectedContent.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor is OptionElement or SelectedContentElement || (ancestor is SelectElement && select is not null))
            {
                return null;
            }

            select ??= ancestor as SelectElement;
        }

        return select is { IsMultiple: true }
            ? null
            : select;
    }

    // A loop instead of recursion, because a tree can be deeper than the usual limit.
    private bool CopyChildren(ContainerNode source, ContainerNode target)
    {
        var sources = new Stack<ContainerNode>();
        var targets = new Stack<ContainerNode>();
        sources.Push(source);
        targets.Push(target);
        while (sources.TryPop(out var currentSource))
        {
            var currentTarget = targets.Pop();
            foreach (var child in currentSource.Children)
            {
                if (_remainingNodeCount <= 0)
                {
                    return false;
                }

                _remainingNodeCount--;
                var copy = CopyNode(child);
                currentTarget.AppendChildUnchecked(copy);
                if (child is Element childElement && copy is Element copyElement)
                {
                    copyElement.Registry = childElement.Registry;
                    sources.Push(childElement);
                    targets.Push(copyElement);
                }

                if (child is Element { ShadowRoot: { Options.IsClonable: true } shadowRoot } && copy is Element copyHost)
                {
                    _remainingNodeCount--;
                    var copyRoot = copyHost.AttachShadowUnchecked(shadowRoot.Options, shadowRoot.IsDeclarative);
                    copyRoot.Registry = shadowRoot.Registry;
                    sources.Push(shadowRoot);
                    targets.Push(copyRoot);
                }

                if (child is TemplateElement childTemplate && copy is TemplateElement copyTemplate)
                {
                    sources.Push(childTemplate.Contents);
                    targets.Push(copyTemplate.Contents);
                }
            }
        }

        return true;
    }

    private Node CopyNode(Node node)
    {
        return node switch
        {
            Element element => _document.CreateElement(element.Name, element.Attributes),
            Text text => _document.CreateText(text.Data),
            Comment comment => _document.CreateComment(comment.Data),
            ProcessingInstruction instruction => new ProcessingInstruction(_document, instruction.Target, instruction.Data),
            _ => throw new UnreachableException(),
        };
    }
}
