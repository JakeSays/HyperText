using System.Globalization;
using System.Linq;
using HyperText.Painting.Fonts.Web;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class FontMatcherTests
{
    private static readonly FontRange NormalWeight = new(400, false);
    private static readonly FontRange NormalWidth = new(100, false);
    private static readonly FontRange NoSlant = new(0, false);

    // The examples are those of the specification.
    [Theory]
    [InlineData(400, "100 400 900", "400")]
    [InlineData(400, "300 500 600", "500")]
    [InlineData(400, "300 600", "300")]
    [InlineData(450, "400 500", "500")]
    [InlineData(500, "400 600", "400")]
    [InlineData(500, "600 700", "600")]
    [InlineData(300, "200 400", "200")]
    [InlineData(300, "400 500", "400")]
    [InlineData(600, "500 700", "700")]
    [InlineData(900, "100 800", "800")]
    [InlineData(650, "100-500 600-700", "600-700")]
    [InlineData(420, "100-410 430-900", "430-900")]
    public void ClosestWeightWins(float wish, string weights, string expected)
    {
        var request = new FontRequest(wish, 100, 0, false);
        Assert.Equal(expected, FindBest(request, weights, static range => new FontCapabilities(range, NormalWidth, NoSlant)));
    }

    [Theory]
    [InlineData(100, "75 125", "75")]
    [InlineData(110, "100 125", "125")]
    [InlineData(80, "75 100", "75")]
    [InlineData(150, "50 125", "125")]
    public void ClosestWidthWins(float wish, string widths, string expected)
    {
        var request = new FontRequest(400, wish, 0, false);
        Assert.Equal(expected, FindBest(request, widths, static range => new FontCapabilities(NormalWeight, range, NoSlant)));
    }

    [Theory]
    [InlineData(14, "0 14", "14")]
    [InlineData(14, "0 20", "20")]
    [InlineData(14, "0 10", "10")]
    [InlineData(10, "0 14", "0")]
    [InlineData(10, "5 14", "5")]
    [InlineData(0, "10 14", "10")]
    public void ClosestSlantWins(float wish, string slants, string expected)
    {
        var request = new FontRequest(400, 100, wish, false);
        Assert.Equal(expected, FindBest(request, slants, static range => new FontCapabilities(NormalWeight, NormalWidth, range)));
    }

    // The width counts more than the slant, and the slant more than the weight.
    [Fact]
    public void WidthIsMostImportant()
    {
        var request = new FontRequest(700, 75, 14, false);
        var narrow = new FontCapabilities(NormalWeight, new FontRange(75, false), NoSlant);
        var slanted = new FontCapabilities(NormalWeight, NormalWidth, new FontRange(14, false));
        var bold = new FontCapabilities(new FontRange(700, false), NormalWidth, NoSlant);
        var matcher = new FontMatcher(request, narrow.Unite(slanted).Unite(bold));
        Assert.True(matcher.IsBetter(narrow, slanted));
        Assert.True(matcher.IsBetter(slanted, bold));
        Assert.False(matcher.IsBetter(bold, narrow));
    }

    // The fonts are separated by spaces. Each one is a number or a range.
    private static string FindBest(FontRequest request, string fonts, System.Func<FontRange, FontCapabilities> create)
    {
        var names = fonts.Split(' ');
        var capabilities = names.Select(name => create(Parse(name))).ToArray();
        var bounds = capabilities.Aggregate(static (first, second) => first.Unite(second));
        var matcher = new FontMatcher(request, bounds);
        var best = 0;
        for (var i = 1; i < names.Length; i++)
        {
            if (matcher.IsBetter(capabilities[i], capabilities[best]))
            {
                best = i;
            }
        }

        return names[best];
    }

    private static FontRange Parse(string text)
    {
        var ends = text.Split('-').Select(static end => float.Parse(end, CultureInfo.InvariantCulture)).ToArray();
        return new FontRange(ends[0], ends[^1]);
    }
}
