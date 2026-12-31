using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;

namespace HyperText.Style.Anchors;

// A word of the property "position-area" that stands for one side of an anchor. The words "center"
// and "span-all" are not among them.
internal readonly struct AreaWord
{
    private static readonly FrozenDictionary<CssValueKeyword, AreaWord> Words = CreateWords();

    private readonly AreaWordGroup _group;

    // The place in the group: start and end of the horizontal or inline direction, and then of the
    // other one
    private readonly int _index;

    // Whether the word stands for the end, or for the right or bottom side.
    public bool IsEnd => (_index & 1) != 0;

    // Whether the part beside the anchor is included.
    public bool IsSpan => _group.IsSpan;

    // Whether the direction of the box itself decides where the start is, and not that of its
    // container.
    public bool IsSelf => _group.IsSelf;

    // Whether the word stands for a side of the screen, so the direction of the text does not
    // matter.
    public bool IsPhysicalSide => _group.IsPhysicalSide;

    private AreaWord(AreaWordGroup group, int index)
    {
        _group = group;
        _index = index;
    }

    // Finds the meaning of a word. The result is null for "center" and "span-all".
    public static AreaWord? Find(CssValueKeyword keyword)
    {
        return Words.TryGetValue(keyword, out var word)
            ? word
            : null;
    }

    // Whether the word is for the horizontal direction. The result is null if both are possible.
    public bool? IsHorizontal(CssWritingDirection container, CssWritingDirection self)
    {
        const int DirectionBit = 2;
        var isSecond = (_index & DirectionBit) != 0;
        switch (_group.Kind)
        {
            case AreaWordKind.Physical:
                return !isSecond;
            case AreaWordKind.Logical:
                var direction = IsSelf
                    ? self
                    : container;
                return direction.IsHorizontal != isSecond;
            case AreaWordKind.General:
                return null;
            default:
                throw new InvalidOperationException("The kind is not defined.");
        }
    }

    // Finds the word for the same side after a change of the position. The argument is only
    // necessary for a word that lacks a direction.
    public CssValueKeyword Flip(PositionFlip flip, CssWritingDirection direction, bool isInline)
    {
        switch (_group.Kind)
        {
            case AreaWordKind.Physical:
                return _group.Words[AreaWordGroup.PhysicalSides.IndexOf(FindPhysicalSource(flip, direction, AreaWordGroup.PhysicalSides[_index]))];
            case AreaWordKind.Logical:
                return _group.Words[AreaWordGroup.LogicalSides.IndexOf(flip.FindSource(AreaWordGroup.LogicalSides[_index]))];
            case AreaWordKind.General:
                var isMirrored = isInline
                    ? flip.IsInlineMirrored
                    : flip.IsBlockMirrored;
                var index = isMirrored
                    ? _index ^ 1
                    : _index;
                return _group.Words[index];
            default:
                throw new InvalidOperationException("The kind is not defined.");
        }
    }

    // The side of the screen that replaces another one after a change
    public static CssLogicalSide FindPhysicalSource(PositionFlip flip, CssWritingDirection direction, CssLogicalSide side)
    {
        foreach (var logicalSide in AreaWordGroup.LogicalSides)
        {
            if (direction.Resolve(logicalSide) == side)
            {
                return direction.Resolve(flip.FindSource(logicalSide));
            }
        }

        return side;
    }

    private static FrozenDictionary<CssValueKeyword, AreaWord> CreateWords()
    {
        var words = new Dictionary<CssValueKeyword, AreaWord>();
        foreach (var group in AreaWordGroup.All)
        {
            for (var i = 0; i < group.Words.Length; i++)
            {
                words.Add(group.Words[i], new AreaWord(group, i));
            }
        }

        return words.ToFrozenDictionary();
    }
}
