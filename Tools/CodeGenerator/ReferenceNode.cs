using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// A node of the tree of character references. The characters on the path from the root are the
// beginning of one.
internal sealed class ReferenceNode
{
    public char Character { get; }

    // The children are in ordinal order, because the definitions are.
    public List<ReferenceNode> Children { get; } = [];

    // Empty where the path is only the beginning of a reference.
    public string Text { get; set; } = "";

    // The index of the node's first unit in the packed table.
    public int Position { get; set; }

    // One unit for the header, then the text, then a character and a position for each child.
    public int UnitCount => 1 + Text.Length + (2 * Children.Count);

    private ReferenceNode(char character)
    {
        Character = character;
    }

    public static ReferenceNode CreateTree(List<ReferenceDefinition> definitions)
    {
        var root = new ReferenceNode('&');
        foreach (var definition in definitions)
        {
            var node = root;
            foreach (var character in definition.Name)
            {
                node = node.GetChild(character);
            }

            node.Text = definition.Text;
        }

        return root;
    }

    private ReferenceNode GetChild(char character)
    {
        if (Children is [.., var last] && last.Character == character)
        {
            return last;
        }

        var child = new ReferenceNode(character);
        Children.Add(child);
        return child;
    }
}
