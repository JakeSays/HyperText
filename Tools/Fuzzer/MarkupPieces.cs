using System.Collections.Immutable;

namespace HyperText.Fuzzer;

// Markup that has special rules in the decoder, the tokenizer or the tree builder. Each character
// stands for one byte.
internal static class MarkupPieces
{
    private static readonly ImmutableArray<string> All =
    [
        // Elements with rules about what they contain or close.
        "<a href=x>", "</a>", "<b>", "</b>", "<i>", "</i>", "<font color=red>", "</font>", "<nobr>", "</nobr>", "<p>", "</p>", "<div>", "</div>", "<br>", "</br>",
        "<table>", "</table>", "<tbody>", "</tbody>", "<tr>", "</tr>", "<td>", "</td>", "<caption>", "</caption>", "<colgroup>", "</colgroup>", "<col>",
        "<ul>", "</ul>", "<li>", "</li>", "<dd>", "<dt>", "<h1>", "</h2>", "<button>", "</button>", "<form>", "</form>", "<input type=hidden>", "<image>",
        "<select>", "</select>", "<option selected>", "<selectedcontent>", "<object>", "</object>", "<marquee>", "<ruby>", "<rt>", "<hr>", "<frameset>", "<frame>", "</frameset>",
        "<html a=b>", "</html>", "<head>", "</head>", "<body c=d>", "</body>", "<template>", "</template>",

        // Shadow roots, and templates that replace other nodes.
        "<template shadowrootmode=open>", "<template shadowrootmode=closed shadowrootclonable>", "<template for=x>", "<template for=y>", "<my-tag>", "</my-tag>",
        "<?marker name='x'>", "<?marker name='y'>", "<?start name='x'>", "<?start name='y'>", "<?end>",

        // Elements whose content is text.
        "<title>", "</title>", "<textarea>\n", "</textarea>", "<style>", "</style>", "<script>", "</script>", "<script><!--<script>", "<noscript>", "</noscript>", "<xmp>", "<iframe>", "<plaintext>", "<pre>\n",

        // Other namespaces.
        "<svg>", "</svg>", "<foreignObject>", "</foreignObject>", "<desc>", "<path/>", "<math>", "</math>", "<mi>", "<annotation-xml encoding='text/html'>", "<svg><![CDATA[", "]]>",

        // Comments and everything that becomes one.
        "<!--", "-->", "--!>", "<!-->", "<!--[if mso]>", "<![endif]-->", "<![if !mso]>", "<![endif]>", "<?xml version='1.0' encoding='utf-16'?>", "<?", "</", "<!", "</ >",
        "<!DOCTYPE html>", "<!DOCTYPE html PUBLIC '-//W3C//DTD HTML 3.2//EN'>", "<!DOCTYPE",

        // Incomplete tags and unusual attributes.
        "<", ">", "\"", "'", "=", "/", "/>", "<a b='", "<a b=\"", "<a b=c b=d>", "<a =b>", "<a\0b c\0d=\0>", "<a <b>", " style=\"", " class='x y'", "<x-y>", "<o:p>", "</o:p>",

        // Character references.
        "&", "&#", "&#x", "&amp", "&nbsp;", "&notit;", "&#0;", "&#xD800;", "&#x110000;", "&#99999999999;", "&#x80;", "&acE;", "&NotEqualTilde;",

        // Declarations, entities and prefixes of XML.
        "<?xml version='1.0'?>", "<!DOCTYPE a [", "]>", "<!ENTITY a 'b'>", "<!ENTITY a '&b;&b;'>", "<!ENTITY b '&a;<c/>'>", "<!ENTITY % a '", "%a;", "&a;", "&b;", "<!ELEMENT a (b|c)*>", "<!ATTLIST a b CDATA 'c'>",
        "<a>", "<a xmlns='urn:b'>", "<b:a xmlns:b='urn:c' b:d='e'>", "</b:a>", "<c/>",

        // Encodings and unusual characters. The last ones are byte order marks and escape
        // sequences.
        "<meta charset=utf-8>", "<meta charset=gb18030>", "<meta charset=iso-2022-jp>", "<meta charset=x>", "<meta http-equiv=content-type content='text/html; charset=big5'>",
        "\0", "\r", "\r\n", "\n", "\t", "\f", "\u001B", "\u00A0", "\u00ED\u00A0\u0080", "\u00F0\u009F\u0098\u0080", "\u00F0\u009F", "\u0081", "\u008F", "\u00FF",
        "\u00EF\u00BB\u00BF", "\u00FE\u00FF", "\u00FF\u00FE", "\u001B$B", "\u001B(B", "\u001B(I",
    ];

    // The parts are tags.
    public static InputFormat Format { get; } = new(All, "<", ">");
}
