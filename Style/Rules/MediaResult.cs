using HyperText.Css.Conditions;

namespace HyperText.Style.Rules;

// A media query with its result for the current device.
internal sealed class MediaResult
{
    public CssMediaQueryList Queries { get; }

    public bool IsMatch { get; }

    public MediaResult(CssMediaQueryList queries, bool isMatch)
    {
        Queries = queries;
        IsMatch = isMatch;
    }
}
