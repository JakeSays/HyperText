namespace HyperText.Dom;

// The keywords of an attribute that only allows certain ones, and what counts in all other cases.
// Null means nothing.
internal sealed class KeywordRules
{
    private readonly string? _missing;
    private readonly string? _invalid;
    private readonly string? _empty;
    private readonly string[] _keywords;

    public KeywordRules(string? missing, string? invalid, string? empty, params string[] keywords)
    {
        _missing = missing;
        _invalid = invalid;
        _empty = empty;
        _keywords = keywords;
    }

    // The value null stands for an attribute that is missing. The case of the letters does not
    // matter.
    public string? Find(string? value)
    {
        if (value is null or "")
        {
            return value is null
                ? _missing
                : _empty;
        }

        foreach (var keyword in _keywords)
        {
            if (AsciiLetters.AreEqualIgnoringCase(keyword, value))
            {
                return keyword;
            }
        }

        return _invalid;
    }
}
