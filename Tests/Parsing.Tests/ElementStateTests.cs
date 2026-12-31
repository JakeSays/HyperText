using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

// States that depend on several elements. The expected ones are those of Chrome.
public sealed class ElementStateTests
{
    [Theory]
    [InlineData("<details name=n open></details><details name=n open></details>", "open closed")]
    [InlineData("<details name=n></details><details name=n open><details name=n open></details></details>", "closed open closed")]
    [InlineData("<details name=n open></details><template><details name=n open></details></template>", "open")]
    [InlineData("<table><details name=n open></details><tr><td><details name=n open></details></table>", "open closed")]
    [InlineData("<details open></details><details open></details>", "open open")]
    [InlineData("<input type=radio name=n checked><input type=radio name=n checked>", "off on")]
    [InlineData("<form><input type=radio name=n checked></form><input type=radio name=n checked>", "on on")]
    [InlineData("<table><input type=radio name=n checked><tr><td><input type=radio name=n checked></table>", "off on")]
    [InlineData("<select><option>a<option selected>b<option selected>c</select>", "c/3")]
    [InlineData("<select><option disabled>a<optgroup disabled><option>b</optgroup><option>c</select>", "c/3")]
    [InlineData("<select><button><selectedcontent></selectedcontent></button><option>a<option selected>b</select>", "b/2")]
    [InlineData("<select><div><option>a</div><optgroup><div><option selected>b</div></optgroup></select>", "b/2")]
    public void TheStatesFitTogether(string markup, string expected)
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var document = parser.ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        Assert.Equal(expected, Describe(document));
        var context = new Document().CreateElement(HtmlTag.Div);
        var fragment = parser.ParseFragment(markup, context, TestContext.Current.CancellationToken).Fragment;
        Assert.Equal(expected, Describe(fragment));
    }

    // The template is separate, but its own elements belong together. The same is true for a shadow
    // tree.
    [Fact]
    public void EachTreeHasItsOwnStates()
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        const string Markup = "<div><template shadowrootmode=open><details name=n open></details><details name=n open></details></template></div><details name=n open></details>";
        var document = parser.ParseDocument(Markup, TestContext.Current.CancellationToken).Document;
        Assert.Equal("open", Describe(document));
        Assert.Equal("open closed", Describe(document.Body!.FirstElementChild!.ShadowRoot!));
    }

    private static string Describe(ContainerNode root)
    {
        var states = new List<string>();
        foreach (var node in root.Descendants)
        {
            switch (node)
            {
                case DetailsElement details:
                    var visibility = details.IsOpen
                        ? "open"
                        : "closed";
                    states.Add(visibility);
                    break;
                case InputElement input:
                    var choice = input.IsChecked
                        ? "on"
                        : "off";
                    states.Add(choice);
                    break;
                case SelectElement select:
                    var chosen = string.Join(',', select.SelectedOptions.Select(option => ((OptionElement)option).Text));
                    states.Add($"{chosen}/{select.Options.Count}");
                    break;
            }
        }

        return string.Join(' ', states);
    }
}
