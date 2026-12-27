using System;
using System.Collections.Generic;
using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;

namespace Std.Html.Editing.Formats;

// Finds the formats at the caret or of the selected text.
internal sealed class FormatReader
{
    private readonly ContentTree _tree;
    private readonly Dictionary<CharacterFormat, string?> _pending;

    // The texts of the selection, or empty if only the caret matters.
    private readonly List<Node> _leaves;

    // The element whose formats new text gets
    private readonly Element _container;

    public FormatReader(EditSession session)
    {
        _tree = session.Tree;
        _pending = session.Pending.FindAll(session.Start);
        _leaves = session.IsCollapsed
            ? []
            : session.Paragraphs.FindLeaves(session.Start, session.End);
        _container = session.FindContainer();
    }

    // The value of a format, if all texts have the same one. Otherwise, the format is mixed.
    public string? FindValue(CharacterFormat format, out bool isMixed)
    {
        isMixed = false;
        if (_pending.TryGetValue(format, out var pendingValue))
        {
            return format.Normalize(pendingValue);
        }

        string? value = null;
        var isFirst = true;
        foreach (var leaf in _leaves)
        {
            if (leaf is not Text && !format.IncludesSymbols)
            {
                continue;
            }

            var leafValue = format.FindValue(_tree, leaf);
            if (!isFirst && leafValue != value)
            {
                isMixed = true;
                return null;
            }

            value = leafValue;
            isFirst = false;
        }

        return isFirst
            ? format.FindValueIn(_tree, _container)
            : value;
    }

    // Whether the texts have a format, or for some formats, a certain value of it.
    public FormatState FindState(CharacterFormat format, string? expectedValue = null)
    {
        var value = FindValue(format, out var isMixed);
        if (isMixed)
        {
            return FormatState.Mixed;
        }

        var isOn = expectedValue is null
            ? value is not null
            : string.Equals(value, expectedValue, StringComparison.Ordinal);
        return isOn
            ? FormatState.On
            : FormatState.Off;
    }
}
