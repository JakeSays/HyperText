using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Parsing;

// The opposite direction of an EncodingIndex: from a character to its position. A character can have several positions,
// and usually the first one counts.
internal sealed class EncodingPositions
{
    private readonly Dictionary<Rune, int> _positions = [];

    public EncodingPositions(EncodingIndex index, Func<int, bool>? isIncluded = null, string charactersWithLastPosition = "")
    {
        for (var i = 0; i < index.Count; i++)
        {
            if (!index.Find(i, out var character) || isIncluded?.Invoke(i) is false)
            {
                continue;
            }

            if (character.IsBmp && charactersWithLastPosition.Contains((char)character.Value))
            {
                _positions[character] = i;
            }
            else
            {
                _positions.TryAdd(character, i);
            }
        }
    }

    public bool Find(Rune character, out int position)
    {
        return _positions.TryGetValue(character, out position);
    }
}
