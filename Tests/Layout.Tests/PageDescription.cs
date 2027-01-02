using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;

namespace HyperText.Layout.Tests;

// Describes everything in a finished layout, one line for each part. Two equal layouts have equal
// descriptions.
internal sealed class PageDescription
{
    // So small that usual pages consist of many sections
    private const int SectionSize = 8;

    private readonly Dictionary<Node, int> _numbers = [];

    public List<string> Lines { get; } = [];

    public PageDescription(LayoutTree tree, BoxFragment page)
    {
        _numbers.Add(tree.Document, 0);
        foreach (var node in tree.Document.Descendants)
        {
            _numbers.Add(node, _numbers.Count);
        }

        AddNode(tree.Root, 0);
        AddBox(page, default, 0);
        AddText(PageText.Create(tree, page, maximumSectionSize: SectionSize), tree.Document);
    }

    // The index has to be the same, no matter how it is divided.
    private void AddText(PageText text, Document document)
    {
        foreach (var part in text.Parts)
        {
            Lines.Add(string.Create(CultureInfo.InvariantCulture, $"part {Describe(part.Node)} {part.Length} {part.NodeEnd} {part.Box.GetType().Name}"));
        }

        foreach (var node in document.DocumentElement!.Descendants)
        {
            var range = text.FindParts(node);
            var box = text.FindBox(node);
            var position = text.FindPosition(DomPosition.Create(node, 0));
            var letter = text.FindLetter(node);
            Lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"text {Describe(node)} {range.Start}-{range.End} {box?.GetType().Name} {position?.Part} {position?.Offset} {letter?.Length}"));
        }
    }

    private string Describe(Node? node)
    {
        if (node is null)
        {
            return "-";
        }

        var name = node is Element element
            ? element.Name.LocalName
            : node.Kind.ToString();
        return string.Create(CultureInfo.InvariantCulture, $"{name}{_numbers.GetValueOrDefault(node, -1)}");
    }

    private void AddNode(LayoutNode node, int depth)
    {
        var parent = Describe(node.Parent?.Source);
        var text = (node as LayoutText)?.Text;
        Lines.Add($"{new string(' ', depth)}{node.GetType().Name} {Describe(node.Source)} {node.PseudoElement} in {parent} {text}");
        if (node is not LayoutContainer container)
        {
            return;
        }

        foreach (var child in container.Children)
        {
            if (child.Parent != container)
            {
                Lines.Add("The parent of the next node is wrong.");
            }

            AddNode(child, depth + 1);
        }
    }

    private void AddBox(BoxFragment box, PhysicalOffset offset, int depth)
    {
        var indent = new string(' ', depth);
        var place = string.Create(CultureInfo.InvariantCulture, $"{offset} {box.Size} {box.Borders} {box.Padding}");
        Lines.Add(string.Create(CultureInfo.InvariantCulture, $"{indent}box {Describe(box.Node.Source)} {place} {box.FirstBaseline} {box.LastBaseline}"));
        foreach (var child in box.Children)
        {
            AddBox(child.Fragment, offset + child.Offset, depth + 1);
        }

        foreach (var item in box.Lines)
        {
            // The place of an empty line depends on the floating boxes beside it, and nobody needs
            // it.
            var rect = item.IsEmptyLine
                ? default
                : item.Rect;
            var text = string.Create(CultureInfo.InvariantCulture, $"{item.Characters.Start}-{item.Characters.End} {item.Shape?.Advance} {item.GeneratedText}");
            var state = string.Create(CultureInfo.InvariantCulture, $"{item.BidiLevel} {item.Baseline} {item.DescendantCount} {item.IsHidden}");
            Lines.Add($"{indent} {item.Kind} {Describe(item.Node.Source)} {rect} {text} {state}");
            if (item.Box is { } inner)
            {
                AddBox(inner, offset + item.Rect.Offset, depth + 1);
            }
        }
    }
}
