namespace HyperText.Layout.Text;

// Compares the glyphs of two texts.
internal sealed partial class ShapedText
{
    // Whether this is the result of the same shaping, perhaps for another place in the block.
    public bool HasSameGlyphs(ShapedText other)
    {
        if (Length != other.Length || Parts.Length != other.Parts.Length)
        {
            return false;
        }

        for (var i = 0; i < Parts.Length; i++)
        {
            if (!Parts[i].HasSameGlyphs(other.Parts[i]))
            {
                return false;
            }
        }

        return true;
    }

    // How many characters at the start or at the end have equal glyphs in the other text.
    public int CountEqualCharacters(ShapedText other, bool isFromEnd)
    {
        if (IsRightToLeft != other.IsRightToLeft)
        {
            return 0;
        }

        var isFromLeft = isFromEnd == IsRightToLeft;
        var glyphs = new GlyphCursor(this, isFromLeft);
        var otherGlyphs = new GlyphCursor(other, isFromLeft);
        return isFromEnd
            ? CountFromEnd(glyphs, otherGlyphs)
            : CountFromStart(glyphs, otherGlyphs);
    }

    private static int CountFromStart(GlyphCursor glyphs, GlyphCursor otherGlyphs)
    {
        while (glyphs.MoveNext() & otherGlyphs.MoveNext())
        {
            if (glyphs.Offset != otherGlyphs.Offset || !glyphs.HasEqualGlyph(otherGlyphs))
            {
                break;
            }
        }

        return int.Min(glyphs.Offset, otherGlyphs.Offset);
    }

    // The glyphs of the same character belong together, so a character only counts after all of
    // them.
    private static int CountFromEnd(GlyphCursor glyphs, GlyphCursor otherGlyphs)
    {
        var count = 0;
        var nextCount = 0;
        while (glyphs.MoveNext() & otherGlyphs.MoveNext())
        {
            if (glyphs.OffsetFromEnd != nextCount && otherGlyphs.OffsetFromEnd != nextCount)
            {
                count = nextCount;
            }

            if (glyphs.OffsetFromEnd != otherGlyphs.OffsetFromEnd || !glyphs.HasEqualGlyph(otherGlyphs))
            {
                return count;
            }

            nextCount = glyphs.OffsetFromEnd;
        }

        // One of the texts does not have any more glyphs.
        return glyphs.OffsetFromEnd != nextCount && otherGlyphs.OffsetFromEnd != nextCount
            ? nextCount
            : count;
    }

    // Goes through the glyphs from one side to the other.
    private struct GlyphCursor
    {
        private readonly ShapedText _text;
        private readonly bool _isFromLeft;
        private int _part;
        private int _glyph;

        private readonly bool IsAtEnd => _part < 0 || _part >= _text.Parts.Length;

        // The number of characters before the current glyph. After the last glyph, this is the
        // length of the text.
        public readonly int Offset => IsAtEnd
            ? _text.Length
            : _text.Parts[_part].GetCharacter(_glyph) - _text.Start;

        // The number of characters from the current glyph to the end. After the last glyph, this is
        // more than the length of the text.
        public readonly int OffsetFromEnd => IsAtEnd
            ? _text.Length + 1
            : _text.Length - Offset;

        public GlyphCursor(ShapedText text, bool isFromLeft)
        {
            _text = text;
            _isFromLeft = isFromLeft;
            _part = isFromLeft
                ? 0
                : text.Parts.Length - 1;
            _glyph = GetGlyphBeforeFirst();
        }

        // Returns false after the last glyph.
        public bool MoveNext()
        {
            if (IsAtEnd)
            {
                return false;
            }

            _glyph += _isFromLeft
                ? 1
                : -1;
            while (_glyph < 0 || _glyph >= _text.Parts[_part].Count)
            {
                _part += _isFromLeft
                    ? 1
                    : -1;
                if (IsAtEnd)
                {
                    return false;
                }

                var step = _isFromLeft
                    ? 1
                    : -1;
                _glyph = GetGlyphBeforeFirst() + step;
            }

            return true;
        }

        public readonly bool HasEqualGlyph(GlyphCursor other)
        {
            return _text.Parts[_part].HasEqualGlyph(_glyph, other._text.Parts[other._part], other._glyph);
        }

        private readonly int GetGlyphBeforeFirst()
        {
            return _isFromLeft || IsAtEnd
                ? -1
                : _text.Parts[_part].Count;
        }
    }
}
