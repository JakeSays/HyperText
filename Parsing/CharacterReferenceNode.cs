using System;

namespace HyperText.Parsing;

// A position in the packed trie. ReferenceTrieGenerator describes the layout of a node.
internal readonly struct CharacterReferenceNode
{
    private const int ChildCountMask = 0xFF;
    private const int TextLengthShift = 8;

    private readonly int _position;

    public static CharacterReferenceNode Root => default;

    // Empty where the path to this node is only the beginning of a reference.
    public ReadOnlySpan<char> Text
    {
        get
        {
            var header = CharacterReferenceTrie.Units[_position];
            return CharacterReferenceTrie.Units.Slice(_position + 1, header >> TextLengthShift);
        }
    }

    private CharacterReferenceNode(int position)
    {
        _position = position;
    }

    public bool FindChild(char character, out CharacterReferenceNode child)
    {
        var units = CharacterReferenceTrie.Units;
        var header = units[_position];
        var childCount = header & ChildCountMask;
        var firstChild = _position + 1 + (header >> TextLengthShift);
        var index = units.Slice(firstChild, childCount).IndexOf(character);
        if (index < 0)
        {
            child = default;
            return false;
        }

        child = new CharacterReferenceNode(units[firstChild + childCount + index]);
        return true;
    }
}
