using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// How to request an address. The host decides whether it considers them.
internal sealed class CssUrlOptions
{
    // The keyword "anonymous" or "use-credentials".
    public CssValueKeyword? CrossOrigin { get; }

    // The hash of the expected content.
    public string? Integrity { get; }

    public CssValueKeyword? ReferrerPolicy { get; }

    public CssUrlOptions(CssValueKeyword? crossOrigin, string? integrity, CssValueKeyword? referrerPolicy)
    {
        CrossOrigin = crossOrigin;
        Integrity = integrity;
        ReferrerPolicy = referrerPolicy;
    }

    // Appends all options with a space in front of each.
    public void AppendTo(StringBuilder output)
    {
        if (CrossOrigin is { } crossOrigin)
        {
            output.Append(" cross-origin(").Append(CssValueKeywords.GetText(crossOrigin)).Append(')');
        }

        if (Integrity is not null)
        {
            output.Append(" integrity(");
            CssTextFormat.AppendString(output, Integrity);
            output.Append(')');
        }

        if (ReferrerPolicy is { } referrerPolicy)
        {
            output.Append(" referrer-policy(").Append(CssValueKeywords.GetText(referrerPolicy)).Append(')');
        }
    }
}
