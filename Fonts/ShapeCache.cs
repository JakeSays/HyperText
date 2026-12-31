using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Layout;
using HyperText.Layout.Text;

namespace HyperText.Fonts;

// The glyphs of whole lines and paragraphs. After a key press in a long text, only one of its lines
// needs other ones.
internal sealed class ShapeCache
{
    // Enough for the longest messages
    public const int DefaultMaximumCharacterCount = LayoutLimits.DefaultMaximumCachedTextLength;

    private readonly Dictionary<StyledFont, Dictionary<string, CachedShape>> _shapes = new(ReferenceEqualityComparer.Instance);
    private readonly int _maximumCharacterCount;
    private int _characterCount;

    // Beyond the limit, the cache starts again.
    public ShapeCache(int maximumCharacterCount)
    {
        _maximumCharacterCount = maximumCharacterCount;
    }

    // Whether the characters beside a range cannot have any influence on its glyphs. In Arabic for
    // example, letters connect with them. Punctuation marks can also have another width beside a
    // parenthesis or at the edge of a line.
    public static bool IsIndependent(string text, int start, int end, LineEdges edges)
    {
        if (!IsSeparated(text, start - 1, -1) || !IsSeparated(text, end, 1))
        {
            return false;
        }

        var hasNeighbors = (start > 0 && AsianPunctuation.GetKind(text[start - 1]) is not PunctuationKind.Other)
            || (end < text.Length && AsianPunctuation.GetKind(text[end]) is not PunctuationKind.Other);
        var isTrimmed = (edges & (LineEdges.TrimsStart | LineEdges.TrimsEnd)) != 0;
        return (!isTrimmed && !hasNeighbors) || !AsianPunctuation.CanChange(text.AsSpan(start, end - start));
    }

    // The glyphs of the same text from another time, moved to the start. The scripts have to be
    // equal, too, because digits have the script of the letters before them.
    public ShapedText? Find(
        ReadOnlySpan<char> text,
        int start,
        StyledFont font,
        TextOrientation orientation,
        bool isRightToLeft,
        List<TextRun> runs)
    {
        if (!_shapes.TryGetValue(font, out var shapes))
        {
            return null;
        }

        var lookup = shapes.GetAlternateLookup<ReadOnlySpan<char>>();
        if (!lookup.TryGetValue(text, out var entry)
            || entry.Shape.IsRightToLeft != isRightToLeft
            || entry.Orientation != orientation
            || !entry.HasSameRuns(runs, start))
        {
            return null;
        }

        // The next key press probably moves the text again, so the moved glyphs replace the old
        // ones.
        entry.Shape = entry.Shape.Move(start - entry.Shape.Start);
        return entry.Shape;
    }

    public void Add(string text, ShapedText shape, StyledFont font, TextOrientation orientation, List<TextRun> runs)
    {
        if (_characterCount + text.Length > _maximumCharacterCount)
        {
            _shapes.Clear();
            _characterCount = 0;
        }

        if (!_shapes.TryGetValue(font, out var shapes))
        {
            shapes = new Dictionary<string, CachedShape>(StringComparer.Ordinal);
            _shapes.Add(font, shapes);
        }

        _characterCount += text.Length;
        shapes[text] = new CachedShape(shape, orientation, runs);
    }

    // Goes away from the range until a character is visible. HarfBuzz does the same to find out
    // whether a letter connects.
    private static bool IsSeparated(string text, int index, int step)
    {
        const char ObjectReplacement = '\uFFFC';

        // All scripts before this character have separate letters.
        const char FirstConnectedCharacter = '\u0590';
        while (index >= 0 && index < text.Length)
        {
            var isInvisible = CharUnicodeInfo.GetUnicodeCategory(text[index])
                is UnicodeCategory.Format
                or UnicodeCategory.NonSpacingMark
                or UnicodeCategory.EnclosingMark;
            if (!isInvisible)
            {
                return text[index] is < FirstConnectedCharacter or ObjectReplacement;
            }

            index += step;
        }

        return true;
    }

    private sealed class CachedShape
    {
        // Each script or emoji of the text, with places relative to its start
        private readonly List<TextRun> _runs = [];

        public ShapedText Shape { get; set; }

        public TextOrientation Orientation { get; }

        public CachedShape(ShapedText shape, TextOrientation orientation, List<TextRun> runs)
        {
            Shape = shape;
            Orientation = orientation;
            foreach (var run in runs)
            {
                if (run.End > shape.Start && run.Start < shape.End)
                {
                    _runs.Add(CreateRelative(run, shape.Start, shape.Length));
                }
            }
        }

        public bool HasSameRuns(List<TextRun> runs, int start)
        {
            var index = FindFirst(runs, start);
            foreach (var run in _runs)
            {
                if (index == runs.Count)
                {
                    return false;
                }

                var other = CreateRelative(runs[index], start, Shape.Length);
                if (run.Start != other.Start || run.End != other.End || run.Script != other.Script || run.IsEmoji != other.IsEmoji)
                {
                    return false;
                }

                index++;
            }

            return true;
        }

        // The first run that ends after the start. The runs follow each other.
        private static int FindFirst(List<TextRun> runs, int start)
        {
            var low = 0;
            var high = runs.Count;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (runs[middle].End > start)
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            return low;
        }

        private static TextRun CreateRelative(TextRun run, int start, int length)
        {
            return new TextRun(int.Max(run.Start - start, 0), int.Min(run.End - start, length), run.Script, run.IsEmoji);
        }
    }
}
