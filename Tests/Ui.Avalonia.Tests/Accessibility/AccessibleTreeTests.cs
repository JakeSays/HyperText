using System.Threading.Tasks;
using HyperText.Ui.Avalonia.Tests.Viewer;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Accessibility;

public sealed class AccessibleTreeTests
{
    [Theory]
    [InlineData("<p>one <b>two</b> <i>th</i>ree</p>four", "Text:one two three Text:four")]
    [InlineData("a<br>b<br><br>c", "Text:a Text:b Text:c")]
    [InlineData("<pre>a\n  b\n</pre>", "Text:a Text:b")]
    [InlineData("<div><div><span> </span></div></div>&nbsp;&zwnj;&nbsp;", "")]
    [InlineData("Sale&nbsp;&zwnj;&#847; &nbsp;&zwnj;", "Text:Sale")]
    [InlineData("in&shy;visible", "Text:invisible")]
    [InlineData("<p style='text-transform: uppercase'>loud</p>", "Text:LOUD")]
    // Boxes in a line and floating boxes are elements of their own.
    [InlineData("a<span style='display: inline-block'>b</span>c", "Text:a Text:b Text:c")]
    [InlineData("a <abbr title='World Wide Web Consortium'>W3C</abbr> b", "Text:a Text:W3C(World Wide Web Consortium) Text:b")]
    // A formula is a single text, unless it contains links.
    [InlineData("a <math><mfrac><mn>1</mn><mi>x</mi></mfrac></math> b", "Text:a Text:1/x Text:b")]
    [InlineData("<math alttext='x squared'><msup><mi>x</mi><mn>2</mn></msup></math>", "Text:x squared")]
    [InlineData("<math><mn>2</mn><mtext><a href='#x'>a</a></mtext></math>", "Text:2 Link:a")]
    // Hidden content
    [InlineData("a<p style='display: none'>b</p><p style='visibility: hidden'>c<i style='visibility: visible'>d</i></p>", "Text:a Text:d")]
    [InlineData("a<p aria-hidden='true'>b</p><p inert>c</p>", "Text:a")]
    // Texts of the style
    [InlineData("<style>p::before { content: 'Note: ' } p::after { content: url(x.png) / 'end' }</style><p>text", "Text:Note: text end")]
    public Task TextsFormLines(string markup, string expected)
    {
        return Check(markup, expected);
    }

    [Theory]
    [InlineData("<h1>Title</h1><h3>Part <b>2</b></h3>", "Heading1:Title Heading3:Part 2")]
    [InlineData("<h2>a <a href='#x'>b</a> c</h2>", "Heading2:a b c[Text:a Link:b Text:c]")]
    [InlineData("<div role=heading aria-level=4>a</div><div role=heading>b</div>", "Heading4:a Heading2:b")]
    [InlineData("<h1></h1><h2><img src=x alt='Logo'></h2>", "Heading2:Logo")]
    [InlineData("see <a href='#x'>this <b>page</b></a>, please", "Text:see Link:this page Text:, please")]
    [InlineData("<a href='#x'><img src=x alt='Shop now'></a>", "Link:Shop now")]
    [InlineData("<a href='#x' aria-label='Home'>H</a>", "Link:Home")]
    [InlineData("<a name=x>a</a>", "Text:a")]
    // A label inside the heading only changes the name, because the text alone is not an element
    // with a meaning.
    [InlineData("<h1>Hotel <span aria-label='5 stars'>*****</span></h1><p><span aria-label='5 stars'>*****</span>", "Heading1:Hotel 5 stars Text:*****")]
    // The label also counts for the text around the link.
    [InlineData("<h1><a href='#x' aria-label='Home'>H</a> page</h1>", "Heading1:Home page[Link:Home Text:page]")]
    [InlineData("<a href='#x' title='more'>a</a><a href='#x' title='a'>a</a>", "Link:a(more) Link:a")]
    [InlineData("<a href='#x'><i title='Search'></i></a>", "Link:Search")]
    public Task HeadingsAndLinksHaveNames(string markup, string expected)
    {
        return Check(markup, expected);
    }

    [Theory]
    [InlineData("<img src=x alt='A cat'>", "Image:A cat")]
    [InlineData("<img src=x alt=''>", "")]
    [InlineData("<img src=x alt='' title='A cat'>", "")]
    [InlineData("<img src=x title='A cat'>", "Image:A cat")]
    [InlineData("<img src=x width=50 height=50>", "Image")]
    // Such an image only counts the readers.
    [InlineData("<img src=x width=1 height=1>", "")]
    [InlineData("<div role=img aria-label='3 of 5 stars'>***</div>", "Image:3 of 5 stars")]
    [InlineData("<object data='data:image/svg+xml,<svg xmlns=\"http://www.w3.org/2000/svg\"/>' title='A cat'>text</object>", "Image:A cat")]
    [InlineData("<object data=x.html title='A cat'>text</object>", "Text:text")]
    [InlineData("<embed src=x.png width=50 height=50><embed src=x.html>", "Image")]
    [InlineData("<video poster='data:image/svg+xml,<svg xmlns=\"http://www.w3.org/2000/svg\"/>'>text</video>", "Image")]
    [InlineData("<svg width=9 height=9><title>Logo</title><rect width=9 height=9 /></svg>", "Image:Logo")]
    [InlineData("<svg width=9 height=9><rect width=9 height=9 /></svg>", "")]
    [InlineData("<img src=x alt='Map' width=50 height=50 usemap='#m'><map name=m><area href='#a' alt='North' coords='0,0,9,9'></map>", "Image:Map[Link:North]")]
    public Task ImagesHaveAlternativeTexts(string markup, string expected)
    {
        return Check(markup, expected);
    }

    // The style sheet decides whether the group of the marks is before or after the box. With tabs,
    // the rest of the content is missing.
    [Theory]
    [InlineData("scroll-marker-group: after", "Text:a Text:b Group/Navigation[Link:1 Link:two]")]
    [InlineData("scroll-marker-group: before", "Group/Navigation[Link:1 Link:two] Text:a Text:b")]
    [InlineData("scroll-marker-group: after tabs", "Text:a TabList[Tab:1 Tab:two]")]
    [InlineData("scroll-marker-group: none", "Text:a Text:b")]
    public Task ScrollMarksAreLinksOrTabs(string style, string expected)
    {
        const string StyleSheet = "<style>.s { overflow: hidden; height: 20px } .s > div { height: 20px } .m::scroll-marker { content: '1' } .n::scroll-marker { content: '' }</style>";
        return Check($"{StyleSheet}<div class=s style='{style}'><div class=m>a</div><div class=n aria-label=two>b</div></div>", expected);
    }

    [Theory]
    [InlineData("content: '>'", "Text:a Button:>")]
    [InlineData("content: '>' / 'next'", "Text:a Button:next")]
    [InlineData("content: none", "Text:a")]
    public Task ScrollButtonsHaveNames(string style, string expected)
    {
        return Check($"<style>div {{ overflow: hidden; height: 20px }} div::scroll-button(down) {{ {style} }}</style><div>a</div>", expected);
    }

    // The mark of a column only leaves the content of this column.
    [Fact]
    public Task TabsOfColumnsHideOtherColumns()
    {
        const string Markup = "<style>.s { columns: 1; height: 20px; width: 100px; overflow: hidden; scroll-marker-group: after tabs } .s::column::scroll-marker { content: '*' }</style>"
            + "<div class=s><p style='margin: 0'>a</p><p style='margin: 0'>b</p><p style='margin: 0'>c</p></div>";
        return Check(Markup, "Text:a TabList[Tab:* Tab:* Tab:*]");
    }

    [Theory]
    [InlineData("<ul><li>a<li>b</ul>", "List[ListItem:a ListItem:b]")]
    [InlineData("<ol start=3><li>a<li>b</ol>", "List[ListItem:3. a ListItem:4. b]")]
    [InlineData("<ul><li>a<ul><li>b</ul></ul>", "List[ListItem[Text:a List[ListItem:b]]]")]
    [InlineData("<ul role=presentation><li>a<li>b</ul>", "Text:a Text:b")]
    [InlineData("<dl><dt>a<dd>b</dl>", "List[ListItem:a ListItem:b]")]
    [InlineData("a<blockquote>b<blockquote>c</blockquote></blockquote>", "Text:a Quote[Text:b Quote[Text:c]]")]
    [InlineData("a<hr>b", "Text:a Separator Text:b")]
    [InlineData("<nav>a</nav><section>b</section><section aria-label=News>c</section>", "Group/Navigation[Text:a] Text:b Group/Region:News[Text:c]")]
    [InlineData("<header>a</header><article><header>b</header></article>", "Group/Banner[Text:a] Text:b")]
    [InlineData("<figure><img src=x alt=Cat><figcaption>Tom</figcaption></figure>", "Image:Cat Text:Tom")]
    [InlineData("<div style='display: contents' role=list><div role=listitem>a</div></div>", "List[ListItem:a]")]
    [InlineData("<h1 style='display: contents'>a <em>b</em></h1>", "Heading1:a b")]
    // An item outside a list
    [InlineData("<div role=listitem>a</div>", "Text:a")]
    public Task StructureIsVisible(string markup, string expected)
    {
        return Check(markup, expected);
    }

    [Theory]
    // Tables for the layout
    [InlineData("<table><tr><td>a<td>b<tr><td>c<td>d</table>", "Text:a Text:b Text:c Text:d")]
    [InlineData("<table role=presentation border=1><tr><td>a<td>b</table>", "Text:a Text:b")]
    // Tables with data
    [InlineData("<table border=1><tr><td>a<td>b</table>", "Table[Row[Cell:a Cell:b]]")]
    [InlineData("<table><tr><th>Item<th>Price<tr><td>Tea<td>3</table>", "Table[Row[HeaderCell:Item HeaderCell:Price] Row[Cell:Tea(Item) Cell:3(Price)]]")]
    [InlineData("<table><tr><td><th>Q1<tr><th>North<td>7</table>", "Table[Row[Cell HeaderCell:Q1] Row[HeaderCell:North Cell:7(Q1, North)]]")]
    [InlineData("<table><caption>Sales</caption><tr><td>a</table>", "Table:Sales[Text:Sales Row[Cell:a]]")]
    [InlineData("<table><tr><th colspan=2>Both<tr><td>a<td>b</table>", "Table[Row[HeaderCell:Both] Row[Cell:a(Both) Cell:b(Both)]]")]
    [InlineData("<table><tr><th rowspan=2 scope=row>x<td>a<tr><td>b</table>", "Table[Row[HeaderCell:x Cell:a(x)] Row[Cell:b]]")]
    // The table inside does not count, but its content does.
    [InlineData("<table border=1><tr><td>a<td><table><tr><td>b<td>c</table></table>", "Table[Row[Cell:a Cell[Text:b Text:c]]]")]
    public Task OnlyDataIsATable(string markup, string expected)
    {
        return Check(markup, expected);
    }

    [Theory]
    [InlineData("<label>Name <input></label>", "Text:Name TextField:Name")]
    [InlineData("<label for=n>Name</label><input id=n placeholder=x>", "Text:Name TextField:Name")]
    // The value belongs to the text around the field, but not to its own name.
    [InlineData("<label>In <input value=3> days</label>", "Text:In TextField:In days Text:days")]
    [InlineData("<h1>In <input value=3> days</h1>", "Heading1:In 3 days[Text:In TextField Text:days]")]
    [InlineData("<input placeholder='Your name'>", "TextField:Your name")]
    [InlineData("<label><input type=checkbox> Agree</label>", "CheckBox:Agree")]
    [InlineData("<input type=radio aria-label=Yes>", "RadioButton:Yes")]
    [InlineData("<input type=submit><input type=button value=Go><button>Send <b>now</b></button>", "Button:Submit Button:Go Button:Send now")]
    [InlineData("<select aria-label=Color><option>red<option>blue</select>", "ComboBox:Color")]
    [InlineData("<fieldset><legend>Address</legend><input title=Street></fieldset>", "Group:Address[Text:Address TextField:Street]")]
    [InlineData("<progress value=1 max=4 aria-label=Done></progress>", "ProgressBar:Done")]
    [InlineData("<label>Done <progress value=1></progress></label>", "Text:Done ProgressBar:Done")]
    [InlineData("<details open><summary>More</summary>text</details>", "Summary:More Text:text")]
    public Task FieldsHaveLabels(string markup, string expected)
    {
        return Check(markup, expected);
    }

    [Theory]
    [InlineData("<p id=a hidden>one</p><p id=b>two</p><a href='#x' aria-labelledby='b a'>x</a>", "Text:two Link:two one")]
    [InlineData("<a href='#x' aria-describedby=d>x</a><p id=d>more</p>", "Link:x(more) Text:more")]
    [InlineData("<a href='#x' aria-description=more>x</a>", "Link:x(more)")]
    [InlineData("<div role=region>a</div><div role='region' aria-label=b>c</div>", "Text:a Group/Region:b[Text:c]")]
    [InlineData("<a href='#x' role=presentation>x</a>", "Link:x")]
    [InlineData("<div role='unknown button'>x</div>", "Button:x")]
    public Task AttributesChangeNames(string markup, string expected)
    {
        return Check(markup, expected);
    }

    private static Task Check(string markup, string expected)
    {
        return ViewerWindow.Run(markup, window => Assert.Equal(expected, TreeDescription.Create(window.Viewer)));
    }
}
