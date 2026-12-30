using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// An address such as "url(image.png)", with the options for its request. The parser does not resolve or load it.
internal sealed class CssUrlValue : CssValue
{
    // The address in the source, which can be relative to the style sheet.
    public string Address { get; }

    // The address of the style sheet, or null if the address relates to the document.
    public string? BaseAddress { get; }

    public CssUrlOptions? Options { get; }

    // Whether the address refers to a part of the same document, such as "#gradient".
    public bool IsLocal => Address.StartsWith('#');

    public CssUrlValue(string address, string? baseAddress = null, CssUrlOptions? options = null)
    {
        Address = address;
        BaseAddress = baseAddress;
        Options = options;
    }

    // The computed address is absolute.
    public override CssValue Compute(CssValueContext context)
    {
        return IsLocal || context.FindAddress(this) is not { } address || address == Address
            ? this
            : new CssUrlValue(address, null, Options);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("url(");
        CssTextFormat.AppendString(output, Address);
        Options?.AppendTo(output);
        output.Append(')');
    }
}
