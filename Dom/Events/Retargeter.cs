using System.Collections.Generic;

namespace HyperText.Dom.Events;

// Finds what the listeners in each tree see in place of a node that can be in a shadow tree: the
// node itself if their tree is inside of that tree, and otherwise a host around it. The caller
// reports each tree that the path of an event enters and leaves, so that a single step does not
// have to search the whole way to the document again.
internal sealed class Retargeter
{
    // What each tree around the node sees, by the root of the tree. Null if all trees see the same.
    private readonly Dictionary<Node, EventTarget>? _targetsByRoot;

    // What a tree sees that is not inside of any of these trees.
    private readonly EventTarget? _outermostTarget;

    // The results for the trees that the path is in at the moment, with the innermost one on top.
    private readonly Stack<EventTarget?> _targets = new();

    public EventTarget? Target => _targets.TryPeek(out var target)
        ? target
        : _outermostTarget;

    public Retargeter(EventTarget? target)
    {
        _outermostTarget = target;
        if (target is not Node node || node.GetRoot() is not ShadowRoot root)
        {
            return;
        }

        _targetsByRoot = new Dictionary<Node, EventTarget>
        {
            [root] = node,
        };
        Node currentRoot = root;
        while (currentRoot is ShadowRoot { Host: { } host })
        {
            currentRoot = host.GetRoot();
            _targetsByRoot.Add(currentRoot, host);
            _outermostTarget = host;
        }
    }

    // The new tree is inside of the current one.
    public void EnterTree(Node root)
    {
        var target = _targetsByRoot is not null && _targetsByRoot.TryGetValue(root, out var visible)
            ? visible
            : Target;
        _targets.Push(target);
    }

    public void LeaveTree()
    {
        _targets.Pop();
    }
}
