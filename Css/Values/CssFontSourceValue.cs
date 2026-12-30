using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// Where the data of a font is: "url(font.woff2) format('woff2')" or "local('Arial')".
internal sealed class CssFontSourceValue : CssValue
{
    // The name of an installed font, or null if there is an address.
    public string? LocalName { get; }

    public CssUrlValue? Address { get; }

    // The empty string if the format is not known.
    public string Format { get; }

    // What the font needs, such as "variations".
    public ImmutableArray<CssValueKeyword> Technologies { get; }

    public CssFontSourceValue(string localName)
    {
        LocalName = localName;
        Format = "";
        Technologies = [];
    }

    public CssFontSourceValue(CssUrlValue address, string format, ImmutableArray<CssValueKeyword> technologies)
    {
        Address = address;
        Format = format;
        Technologies = technologies;
    }

    public override void AppendTo(StringBuilder output)
    {
        if (LocalName is not null)
        {
            output.Append("local(");
            CssTextFormat.AppendString(output, LocalName);
            output.Append(')');
        }

        Address?.AppendTo(output);
        if (Format.Length > 0)
        {
            output.Append(" format(");
            CssTextFormat.AppendString(output, Format);
            output.Append(')');
        }

        if (Technologies.IsEmpty)
        {
            return;
        }

        output.Append(" tech(");
        for (var i = 0; i < Technologies.Length; i++)
        {
            if (i > 0)
            {
                output.Append(", ");
            }

            output.Append(CssValueKeywords.GetText(Technologies[i]).ToLowerInvariant());
        }

        output.Append(')');
    }
}
