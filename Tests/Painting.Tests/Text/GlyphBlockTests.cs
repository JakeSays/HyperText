using HyperText.Fonts;
using HyperText.Fonts.Glyphs;
using HyperText.Style;
using Xunit;

namespace HyperText.Painting.Tests.Text;

public sealed class GlyphBlockTests
{
    [Fact]
    public void KeptDrawingMovesWithText()
    {
        var fonts = new SkiaFontProvider();
        fonts.KeepShapes();
        var first = fonts.Shape("one", 0, 3, ComputedStyle.Initial, false);
        var blocks = GlyphBlock.GetBlocks(first);
        var second = fonts.Shape("a\none", 2, 5, ComputedStyle.Initial, false);
        Assert.NotEmpty(blocks);
        Assert.True(blocks == GlyphBlock.GetBlocks(second));
    }
}
