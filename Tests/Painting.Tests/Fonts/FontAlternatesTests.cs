using System.Linq;
using HyperText.Painting.Fonts.Web;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class FontAlternatesTests
{
    private const string Rules = """
        @font-feature-values web, other
        {
            @styleset { many: 1 12; high: 100 }
            @character-variant { form: 3 2; single: 4 }
            @swash { fancy: 2 }
        }

        @font-feature-values WEB
        {
            @stylistic { first: 1 }
            @ornaments { star: 5 }
            @annotation { circle: 7 }
            @swash { fancy: 3 }
        }
        """;

    [Theory]
    [InlineData("web", "styleset(many)", "ss01=1 ss12=1")]
    [InlineData("web", "styleset(high)", "")]
    [InlineData("web", "character-variant(form, single)", "cv03=2 cv04=1")]
    [InlineData("web", "swash(fancy)", "swsh=3 cswh=3")]
    [InlineData("other", "swash(fancy)", "swsh=2 cswh=2")]
    [InlineData("web", "stylistic(first) ornaments(star) annotation(circle)", "salt=1 ornm=5 nalt=7")]
    [InlineData("web", "stylistic(missing) historical-forms", "hist=1")]
    [InlineData("unknown", "historical-forms", "hist=1")]
    [InlineData("web", "normal", "")]
    public void NamesHaveNumbers(string family, string value, string expected)
    {
        using var page = new WebFontPage($"<style>{Rules}</style><p style='font-variant-alternates: {value}'>A</p>");
        page.Render();
        var styles = page.Renderer.Styles;
        var alternates = new FontAlternates(styles.Definitions.FontFeatures);
        var element = styles.Document.QuerySelector("p")!;
        var features = alternates.FindFeatures(family, styles.GetStyle(element).Style.Font.FontVariantAlternates);
        Assert.Equal(expected, string.Join(' ', features.Select(static feature => $"{feature.Tag}={feature.Value}")));
    }
}
