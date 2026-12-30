using Xunit;

namespace HyperText.Layout.Tests;

// Single rules for special elements and values that random documents hardly ever contain
public sealed class BoxRuleTests
{
    [Fact]
    public void PlacesAreThoseOfChrome()
    {
        ElementPlaces.CheckFile("BoxRules.txt", includesTexts: true);
    }

    [Fact]
    public void ChangeOfDetailsHasTheSameResultAsANewPage()
    {
        const string StyleSheet = "details::details-content { padding: 10px; letter-spacing: 5px } details[open]::details-content { display: flow-root }";
        using var page = new UpdatedPage("<details id=first><summary id=title>aa</summary>bb <i id=text>cc</i></details><p>dd</p>", StyleSheet);
        page.Check();
        page.GetElement("first").SetAttribute("open", "");
        page.Update();
        page.Check();
        page.GetElement("text").TextContent = "eeee";
        page.Update();
        page.Check();
        page.GetElement("title").Remove();
        page.Update();
        page.Check();
        page.GetElement("first").RemoveAttribute("open");
        page.Update();
        page.Check();
    }
}
