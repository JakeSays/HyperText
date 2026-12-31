using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Formats;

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
            : session.FindSelectedLeaves();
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

    // Whether the texts have a format, or for some formats, a certain value of it. The format is
    // mixed if only a part of the texts has it.
    public FormatState FindState(CharacterFormat format, string? expectedValue = null)
    {
        if (_pending.TryGetValue(format, out var pendingValue))
        {
            return FindState(IsExpected(format.Normalize(pendingValue)));
        }

        var count = 0;
        var expectedCount = 0;
        foreach (var leaf in _leaves)
        {
            if (leaf is not Text && !format.IncludesSymbols)
            {
                continue;
            }

            count++;
            expectedCount += IsExpected(format.FindValue(_tree, leaf))
                ? 1
                : 0;
        }

        if (count == 0)
        {
            return FindState(IsExpected(format.FindValueIn(_tree, _container)));
        }

        return expectedCount > 0 && expectedCount < count
            ? FormatState.Mixed
            : FindState(expectedCount == count);

        bool IsExpected(string? value)
        {
            return expectedValue is null
                ? value is not null
                : string.Equals(value, expectedValue, StringComparison.Ordinal);
        }
    }

    private static FormatState FindState(bool isOn)
    {
        return isOn
            ? FormatState.On
            : FormatState.Off;
    }
}
