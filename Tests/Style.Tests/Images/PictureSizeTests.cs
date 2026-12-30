using HyperText.Dom;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Style.Tests.Images;

// The size of an image in a "picture", which the element "source" can define
public sealed class PictureSizeTests
{
    [Theory]
    [InlineData("<source srcset=a width=120 height=50>", "120px", "50px")]
    [InlineData("<source srcset=a width=120>", "120px", "auto")]
    [InlineData("<source srcset=a height=50>", "auto", "50px")]
    [InlineData("<source srcset=a width=50%>", "50%", "auto")]
    [InlineData("<source srcset=a>", "30px", "20px")]
    [InlineData("<source width=120 height=50>", "30px", "20px")]
    [InlineData("<source srcset='' width=120 height=50>", "30px", "20px")]
    [InlineData("<source srcset=a media='(max-width: 10px)' width=1><source srcset=b width=2>", "2px", "auto")]
    [InlineData("<source srcset=a type=image/unknown width=1><source srcset=b width=2>", "2px", "auto")]
    public void SourceDefinesSize(string sources, string width, string height)
    {
        using var document = new StyledDocument($"<picture>{sources}<img id=i width=30 height=20 src=c></picture>");

        Assert.Equal(width, document.GetValue("i", "width"));
        Assert.Equal(height, document.GetValue("i", "height"));
    }

    // The style sheet is more important than all attributes.
    [Fact]
    public void StyleSheetReplacesSize()
    {
        using var document = new StyledDocument("<style>img { width: 5px }</style><picture><source srcset=a width=120 height=50><img id=i src=c></picture>");

        Assert.Equal("5px", document.GetValue("i", "width"));
        Assert.Equal("50px", document.GetValue("i", "height"));
    }

    [Fact]
    public void ChangeOfSourceUpdatesImage()
    {
        using var document = new StyledDocument("<picture><source id=s srcset=a width=120><img id=i src=c width=30></picture>");
        document.Find("s").SetAttribute(HtmlAttribute.Width, "60");
        document.Update();
        Assert.Equal("60px", document.GetValue("i", "width"));

        document.Find("s").Remove();
        document.Update();
        Assert.Equal("30px", document.GetValue("i", "width"));
    }

    [Fact]
    public void WindowDecidesAboutSource()
    {
        using var document = new StyledDocument("<picture><source srcset=a media='(max-width: 500px)' width=120><img id=i src=c width=30></picture>");
        Assert.Equal("30px", document.GetValue("i", "width"));

        document.Engine.ChangeEnvironment(new StyleEnvironment(new MediaEnvironment(400, 300)));
        document.Update();
        Assert.Equal("120px", document.GetValue("i", "width"));
    }
}
