using Xunit;

namespace HyperText.Layout.Tests;

public sealed class MarginTrimTests
{
    [Fact]
    public void PlacesAreThoseOfChrome()
    {
        ElementPlaces.CheckFile("MarginTrims.txt");
    }

    [Fact]
    public void ChangesHaveTheSameResultAsANewPage()
    {
        const string StyleSheet = "section { margin-trim: block; display: flow-root } p { margin: 15px 0 }";
        using var page = new UpdatedPage("<section><p id=first>one</p><p id=second>two</p><p id=third></p></section>", StyleSheet);
        page.Check();

        // The last child with content is another one after each of these changes.
        page.GetElement("second").TextContent = "";
        page.Update();
        page.Check();
        page.GetElement("third").TextContent = "three";
        page.Update();
        page.Check();
        page.GetElement("first").SetAttribute("style", "margin-top: 40px");
        page.Update();
        page.Check();
    }
}
