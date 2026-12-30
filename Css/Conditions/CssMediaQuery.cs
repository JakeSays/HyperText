using System;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// A media type with a condition, such as "only screen and (max-width: 600px)".
internal sealed class CssMediaQuery
{
    private const string AllMedia = "all";

    // The query for an error in the text. It is never true.
    public static readonly CssMediaQuery Never = new(CssMediaQueryKind.Not, AllMedia, null);

    public CssMediaQueryKind Kind { get; }

    // The type in lower case, or "all" if the query does not have one.
    public string MediaType { get; }

    public CssCondition? Condition { get; }

    public CssMediaQuery(CssMediaQueryKind kind, string mediaType, CssCondition? condition)
    {
        Kind = kind;
        MediaType = mediaType;
        Condition = condition;
    }

    public CssMediaQuery(CssCondition condition)
        : this(CssMediaQueryKind.None, AllMedia, condition)
    {
    }

    public void AppendTo(StringBuilder output)
    {
        var word = Kind switch
        {
            CssMediaQueryKind.None => "",
            CssMediaQueryKind.Not => "not ",
            CssMediaQueryKind.Only => "only ",
            _ => throw new InvalidOperationException("The kind is not defined."),
        };
        output.Append(word);
        if (Condition is null)
        {
            CssTextFormat.AppendIdentifier(output, MediaType);
            return;
        }

        if (MediaType is not AllMedia || Kind is not CssMediaQueryKind.None)
        {
            CssTextFormat.AppendIdentifier(output, MediaType);
            output.Append(" and ");
        }

        Condition.AppendTo(output);
    }
}
