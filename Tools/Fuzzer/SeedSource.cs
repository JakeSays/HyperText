using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace HyperText.Fuzzer;

// Loads seeds from files, one at a time, because a mail directory can be larger than the memory.
internal sealed class SeedSource
{
    private static readonly string[] BuiltInMarkup =
    [
        """
        <!DOCTYPE html PUBLIC "-//W3C//DTD XHTML 1.0 Transitional//EN" "http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd">
        <html xmlns="http://www.w3.org/1999/xhtml" xmlns:o="urn:schemas-microsoft-com:office:office">
        <head><meta http-equiv="Content-Type" content="text/html; charset=utf-8" /><title>News &amp; offers</title>
        <!--[if mso]><xml><o:OfficeDocumentSettings><o:AllowPNG/></o:OfficeDocumentSettings></xml><![endif]-->
        <style type="text/css">@media (max-width: 600px) { .column { width: 100% !important } } a > b { color: red }</style></head>
        <body bgcolor="#ffffff"><table width="600" cellpadding=0 align="center"><tbody><tr><td class='column'><a href="https://example.com/?a=1&copy=2"><img src="cid:logo" alt="Logo"></a></td>
        <!--[if !mso]><!--><td>Hello &ndash; caf&eacute;</td><!--<![endif]--></tr><tr><td colspan="2"><font size="+1" color=navy>Sale</font><br/>Now</td></tr></tbody></table></body></html>
        """,
        """
        <html><head><style><!-- p.MsoNormal {margin:0in} --></style></head><body lang=EN-US link="#0563C1"><div class=WordSection1>
        <p class=MsoNormal><span style='font-size:11.0pt'>Hello,<o:p></o:p></span></p><p class=MsoNormal><o:p>&nbsp;</o:p></p>
        <ul type=disc><li class=MsoListParagraph>One<ul><li>Two</ul><li><b><i>Three</b></i></ul><![if !supportLists]>1.<![endif]>
        <blockquote style='border-left:solid #CCCCCC 1.0pt'><div><b>From:</b> A &lt;a@example.com&gt;<br><b>Sent:</b> Monday</div><p>Quoted<div>text</blockquote></div></body></html>
        """,
        """
        <div dir="ltr">Text<div><br></div><div><b>bold <i>both</b> italic</i></div><pre>
        a  b</pre><hr><dl><dt>T<dd>D</dl><select><option>1<option selected>2</select><form action=x><input type=hidden><button>Go</button></form>
        <svg viewBox="0 0 1 1"><title>x</title><foreignObject><p>in</p></foreignObject><path d="M0 0"/></svg><math><mi>x</mi><annotation-xml encoding="text/html"><p>y</annotation-xml></math>
        <template><tr><td>cell</template><table><caption>c</caption><colgroup><col span=2></colgroup><tr><th>h<td>text<table>stray</table></table><textarea>
        </textarea><noscript><img src=x></noscript><script>if (a < b && c) { document.write("<b>"); }</script><!-- end --></div>
        """,
    ];

    private readonly List<string> _paths;

    public int FileCount => _paths.Count;

    public SeedSource(ImmutableArray<string> directories)
    {
        _paths = Seed.FindFiles(directories);
    }

    public Seed Load(Random random)
    {
        if (_paths.Count == 0)
        {
            return CreateBuiltInSeed(random);
        }

        var path = _paths[random.Next(_paths.Count)];
        return Seed.Read(path) ?? CreateBuiltInSeed(random);
    }

    private static Seed CreateBuiltInSeed(Random random)
    {
        var markup = BuiltInMarkup[random.Next(BuiltInMarkup.Length)];
        return new Seed(Encoding.UTF8.GetBytes(markup), "utf-8");
    }
}
