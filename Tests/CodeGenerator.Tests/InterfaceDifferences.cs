using System;
using System.Collections.Generic;

namespace HyperText.CodeGenerator.Tests;

// The list of intended differences between the published interfaces and the classes of this
// repository. A line with "=" means that another member of a class does the same.
internal sealed class InterfaceDifferences
{
    private const char SectionStart = '[';
    private const char Wildcard = '*';
    private const string ReplacementSign = " = ";

    private readonly Dictionary<string, string?> _entries = [];

    // Entries that do not have an effect. They are either wrong or outdated.
    public HashSet<string> UnusedEntries { get; } = [];

    public static InterfaceDifferences Read(string path)
    {
        var differences = new InterfaceDifferences();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            if (line.Text.StartsWith(SectionStart))
            {
                continue;
            }

            var parts = line.Text.Split(ReplacementSign);
            var replacement = parts.Length > 1
                ? parts[1]
                : null;
            if (!differences._entries.TryAdd(parts[0], replacement))
            {
                throw line.CreateException($"The entry '{parts[0]}' is there already");
            }

            differences.UnusedEntries.Add(parts[0]);
        }

        return differences;
    }

    // The replacement is null if the interface or member is left out.
    public bool Find(string name, out string? replacement)
    {
        var separator = name.IndexOf('.', StringComparison.Ordinal);
        var anyInterface = separator < 0
            ? name
            : Wildcard + name[separator..];
        foreach (var entry in _entries)
        {
            if (entry.Key == name || entry.Key == anyInterface || (entry.Key.EndsWith(Wildcard) && name.StartsWith(entry.Key[..^1], StringComparison.Ordinal)))
            {
                UnusedEntries.Remove(entry.Key);
                replacement = entry.Value;
                return true;
            }
        }

        replacement = null;
        return false;
    }
}
