using System;
using System.Buffers.Binary;
using HyperText.Painting.Fonts.Files;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class FontFileTests
{
    private const long MaximumSize = 1_000_000;

    [Theory]
    [InlineData(TestFonts.MarkA, 5)]
    [InlineData(TestFonts.Pass, 4)]
    [InlineData(TestFonts.Water, 4)]
    public void AllFormatsAreUnpacked(string name, int glyphCount)
    {
        var tables = FontUnpacker.Read(TestFonts.Load(name), MaximumSize)!;
        Assert.True(FontChecker.Prepare(tables));
        Assert.Equal(glyphCount, FontChecker.FindGlyphCount(tables));

        // The result is a plain file with the same tables.
        var file = tables.CreateFile();
        var copy = FontUnpacker.Read(file, MaximumSize)!;
        foreach (var kind in Enum.GetValues<FontTableKind>())
        {
            Assert.Equal(tables.Contains(kind), copy.Contains(kind));
            if (kind is not FontTableKind.Header)
            {
                Assert.True(tables.GetTable(kind).SequenceEqual(copy.GetTable(kind)));
            }
        }
    }

    // An end at any place must not lead to an exception.
    [Theory]
    [InlineData(TestFonts.MarkA)]
    [InlineData(TestFonts.Pass)]
    [InlineData(TestFonts.Water)]
    public void IncompleteFileIsDamaged(string name)
    {
        var file = TestFonts.Load(name);
        for (var length = 0; length < file.Length - sizeof(uint); length++)
        {
            var tables = FontUnpacker.Read(file.AsMemory(0, length), MaximumSize);
            Assert.False(tables is not null && FontChecker.Prepare(tables), $"{length} bytes were enough.");
        }
    }

    [Theory]
    [InlineData(TestFonts.Pass)]
    [InlineData(TestFonts.Water)]
    public void SizeIsLimited(string name)
    {
        Assert.Null(FontUnpacker.Read(TestFonts.Load(name), 500));
    }

    [Theory]
    [InlineData(FontTableKind.WindowsMetrics)]
    [InlineData(FontTableKind.CharacterMap)]
    [InlineData(FontTableKind.Header)]
    [InlineData(FontTableKind.HorizontalHeader)]
    [InlineData(FontTableKind.HorizontalMetrics)]
    [InlineData(FontTableKind.MaximumProfile)]
    [InlineData(FontTableKind.Names)]
    [InlineData(FontTableKind.PostScript)]
    [InlineData(FontTableKind.Outlines)]
    internal void FontNeedsTables(FontTableKind kind)
    {
        var tables = FontUnpacker.Read(TestFonts.Load(TestFonts.MarkA), MaximumSize)!;
        tables.Remove(kind);
        Assert.False(FontChecker.Prepare(tables));
    }

    // Some fonts contain the part below the baseline as a positive number.
    [Fact]
    public void DescentGetsRightSign()
    {
        const int DescentOffset = 6;
        var tables = FontUnpacker.Read(TestFonts.Load(TestFonts.MarkA), MaximumSize)!;
        var header = tables.GetTable(FontTableKind.HorizontalHeader).ToArray();
        var descent = BinaryPrimitives.ReadInt16BigEndian(header.AsSpan(DescentOffset));
        Assert.True(descent < 0);
        BinaryPrimitives.WriteInt16BigEndian(header.AsSpan(DescentOffset), (short)-descent);
        tables.SetTable(FontTableKind.HorizontalHeader, header);
        Assert.True(FontChecker.Prepare(tables));
        Assert.Equal(descent, BinaryPrimitives.ReadInt16BigEndian(tables.GetTable(FontTableKind.HorizontalHeader)[DescentOffset..]));
    }

    [Fact]
    public void AxesAreKnown()
    {
        var tables = FontUnpacker.Read(TestFonts.Load(TestFonts.Axes), MaximumSize)!;
        var axes = FontAxis.ReadAll(tables);
        Assert.Equal(3, axes.Length);
        Assert.Equal((100f, 400f, 900f), (axes[0].Minimum, axes[0].Default, axes[0].Maximum));
        Assert.Empty(FontAxis.ReadAll(FontUnpacker.Read(TestFonts.Load(TestFonts.MarkA), MaximumSize)!));
    }
}
