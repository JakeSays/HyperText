using System.Collections.Generic;
using HyperText.Dom.Popovers;

namespace HyperText.Dom.Elements;

// Details with the same name are a group, and only one of them can be open.
public sealed partial class DetailsElement
{
    private readonly ToggleReporter _reporter;

    // Whether the document contains a title. Otherwise, browsers display one of their own.
    internal bool HasSummary => FindChild(HtmlTag.Summary) is not null;

    internal DetailsElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
        _reporter = new ToggleReporter(this);
        document.HasDetails = true;
    }

    // Finds the new elements whose group has an open one already. One pass over the tree is enough
    // for all groups together.
    internal static List<DetailsElement> FindSurplus(List<DetailsElement> added)
    {
        var surplus = new List<DetailsElement>();
        var candidates = new HashSet<DetailsElement>();
        var roots = new HashSet<Node>();
        foreach (var element in added)
        {
            if (element is { IsOpen: true, NameAttribute: not "" })
            {
                candidates.Add(element);
                roots.Add(element.GetRoot());
            }
        }

        foreach (var root in roots)
        {
            var openNames = new HashSet<string>();
            for (var node = root; node is not null; node = node.GetNext(root))
            {
                if (node is DetailsElement { IsOpen: true, NameAttribute: not "" } element && !candidates.Contains(element))
                {
                    openNames.Add(element.NameAttribute);
                }
            }

            foreach (var element in added)
            {
                if (candidates.Contains(element) && element.GetRoot() == root && !openNames.Add(element.NameAttribute))
                {
                    surplus.Add(element);
                }
            }
        }

        return surplus;
    }

    private protected override void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        base.UpdateAfterAttributeChange(name, oldValue);
        if (name.Attribute is HtmlAttribute.Name && FindSurplus([this]).Count > 0)
        {
            IsOpen = false;
        }

        if (name.Attribute is not HtmlAttribute.Open || IsOpen == oldValue is not null)
        {
            return;
        }

        _reporter.Queue(IsOpen, null);
        if (IsOpen)
        {
            CloseOthers();
        }
    }

    private void CloseOthers()
    {
        if (NameAttribute is "")
        {
            return;
        }

        var root = GetRoot();
        for (var node = root; node is not null; node = node.GetNext(root))
        {
            if (node != this && node is DetailsElement { IsOpen: true } other && other.NameAttribute == NameAttribute)
            {
                other.IsOpen = false;
                return;
            }
        }
    }
}
