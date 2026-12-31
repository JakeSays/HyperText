using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the packed trie of the character references. Every unit of the table is a char, and a
// node consists of:
//
// 1. a header with the number of children in the low byte and the length of the text above it
// 2. the text that replaces the reference, if one ends at this node
// 3. the characters that lead to the children
// 4. the positions of the children, in the same order
internal sealed class ReferenceTrieGenerator
{
    private const string OutputPath = "Parsing/Generated/CharacterReferenceTrie.cs";
    private const int TextLengthShift = 8;
    private const int MaximumChildCount = (1 << TextLengthShift) - 1;
    private const int UnitsPerLine = 12;

    private readonly string _definitionFile;
    private readonly ReferenceNode _root;
    private readonly List<ReferenceNode> _nodes = [];

    public ReferenceTrieGenerator(string definitionFile, List<ReferenceDefinition> definitions)
    {
        _definitionFile = definitionFile;
        _root = ReferenceNode.CreateTree(definitions);
    }

    public GeneratedFile CreateClass()
    {
        AddNodes(_root);
        AssignPositions();
        var units = CreateUnits();
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {_definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("using System;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Parsing;");
        source.AppendEmptyLine();
        source.AppendLine("internal static class CharacterReferenceTrie");
        source.OpenBlock();
        source.AppendLine("public static ReadOnlySpan<char> Units =>");
        source.AppendLine("[");
        source.Indent();
        foreach (var line in units.Chunk(UnitsPerLine))
        {
            var literals = line.Select(unit => $"'\\u{(int)unit:X4}',");
            source.AppendLine(string.Join(' ', literals));
        }

        source.Outdent();
        source.AppendLine("];");
        source.CloseBlock();
        return new GeneratedFile(OutputPath, source.ToString());
    }

    // A child directly follows its parent where possible, so a lookup mostly reads neighboring
    // memory.
    private void AddNodes(ReferenceNode node)
    {
        _nodes.Add(node);
        foreach (var child in node.Children)
        {
            AddNodes(child);
        }
    }

    private void AssignPositions()
    {
        var position = 0;
        foreach (var node in _nodes)
        {
            node.Position = position;
            position += node.UnitCount;
        }

        if (position > char.MaxValue)
        {
            throw new InvalidDataException($"The character references need {position} units, and a position only has 16 bits");
        }
    }

    private List<char> CreateUnits()
    {
        var units = new List<char>();
        foreach (var node in _nodes)
        {
            if (node.Children.Count > MaximumChildCount)
            {
                throw new InvalidDataException($"A character reference has {node.Children.Count} continuations, and the limit is {MaximumChildCount}");
            }

            var header = (node.Text.Length << TextLengthShift) | node.Children.Count;
            units.Add((char)header);
            units.AddRange(node.Text);
            units.AddRange(node.Children.Select(child => child.Character));
            units.AddRange(node.Children.Select(child => (char)child.Position));
        }

        return units;
    }
}
