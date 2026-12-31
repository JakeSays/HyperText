using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Connects form fields with the form that is open when they are created. In broken markup, that
// form is often not an ancestor of the field, for example with <table><form><tr><td><input>.
//
// The connection ends when the field or the form later moves to another place. The parser moves
// nodes when it repairs wrongly nested tags. Instead of searching each moved subtree for fields,
// this class remembers when each node was moved, and compares the times at the end.
internal sealed class FormOwnerTracker
{
    private readonly List<FormConnection> _connections = [];
    private readonly Dictionary<Node, int> _moveTimes = [];

    private int _time;

    public void Connect(Element field, FormElement form)
    {
        var connection = new FormConnection(field, form, _time);
        _connections.Add(connection);
    }

    public void NotifyMoved(Node node)
    {
        if (_connections.Count > 0)
        {
            _time++;
            _moveTimes[node] = _time;
        }
    }

    // Stores the connections that the tree itself does not show.
    public void Finish(Document document)
    {
        foreach (var connection in _connections)
        {
            var field = connection.Field;
            var form = connection.Form;
            if (field.FindFormAncestor() != form && field.GetRoot() == document && form.GetRoot() == document && !IsBroken(connection))
            {
                field.SetParserForm(form);
            }
        }
    }

    // A move of a node that contains both, the field and the form, does not count.
    private bool IsBroken(FormConnection connection)
    {
        if (_moveTimes.Count == 0)
        {
            return false;
        }

        var formAncestors = new HashSet<Node>();
        for (Node? node = connection.Form; node is not null; node = node.Parent)
        {
            formAncestors.Add(node);
        }

        for (Node? node = connection.Field; node is not null; node = node.Parent)
        {
            if (!formAncestors.Remove(node) && WasMovedAfter(node, connection.Time))
            {
                return true;
            }
        }

        foreach (var node in formAncestors)
        {
            if (WasMovedAfter(node, connection.Time))
            {
                return true;
            }
        }

        return false;
    }

    private bool WasMovedAfter(Node node, int time)
    {
        return _moveTimes.TryGetValue(node, out var moveTime) && moveTime > time;
    }
}
