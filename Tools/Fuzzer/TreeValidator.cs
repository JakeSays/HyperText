using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Fuzzer;

// Checks that the links between the nodes of a tree are consistent, and that every node occurs once. An instance is for
// a single tree.
internal sealed class TreeValidator
{
    private readonly HashSet<Node> _seen = [];

    // Two stacks instead of recursion, because templates can be nested deeper than the depth limit.
    private readonly Stack<ContainerNode> _containers = new();
    private readonly Stack<int> _depths = new();

    private readonly SanitizerValidator? _sanitizerValidator;

    // Includes the root and the contents of templates.
    public int NodeCount => _seen.Count;

    // The level of the deepest node that can have children. The contents of a template are a tree of their own, so they
    // start at zero again.
    public int MaximumDepth { get; private set; }

    // The argument is null for a tree that contains everything from the markup.
    public TreeValidator(SanitizerValidator? sanitizerValidator)
    {
        _sanitizerValidator = sanitizerValidator;
    }

    // Returns the first problem, or null for a valid tree.
    public string? FindProblem(ContainerNode root)
    {
        _seen.Add(root);
        Push(root, 0);
        while (_containers.TryPop(out var container))
        {
            var depth = _depths.Pop();
            MaximumDepth = Math.Max(MaximumDepth, depth);
            if (CheckChildren(container, depth) is { } problem)
            {
                return $"{problem} The parent is {container}.";
            }
        }

        return null;
    }

    private string? CheckChildren(ContainerNode parent, int depth)
    {
        Node? previous = null;
        for (var child = parent.FirstChild; child is not null; child = child.NextSibling)
        {
            if (!_seen.Add(child))
            {
                return "A node occurs twice.";
            }

            if (child.Parent != parent)
            {
                return "A node has another parent.";
            }

            if (child.PreviousSibling != previous)
            {
                return "A node has another previous sibling.";
            }

            if (child.Document != parent.Document)
            {
                return "A node belongs to another document.";
            }

            if (_sanitizerValidator?.FindProblem(child) is { } problem)
            {
                return problem;
            }

            if (child is ContainerNode container)
            {
                Push(container, depth + 1);
            }

            if (child is Element { ShadowRoot: { } shadowRoot })
            {
                if (shadowRoot.Host != child || !_seen.Add(shadowRoot))
                {
                    return "A shadow root belongs to another element.";
                }

                Push(shadowRoot, 0);
            }

            if (child is TemplateElement template)
            {
                if (template.Contents.Host != template || !_seen.Add(template.Contents))
                {
                    return "The contents of a template belong to another one.";
                }

                Push(template.Contents, 0);
            }

            previous = child;
        }

        return parent.LastChild == previous
            ? null
            : "The last child is not at the end.";
    }

    private void Push(ContainerNode container, int depth)
    {
        _containers.Push(container);
        _depths.Push(depth);
    }
}
