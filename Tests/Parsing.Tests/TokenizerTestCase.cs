namespace HyperText.Parsing.Tests;

// One case of the html5lib tokenizer tests in one of its initial states.
internal sealed class TokenizerTestCase
{
    private readonly string _lastStartTag;

    public string Input { get; }

    public string InitialState { get; }

    // The tokens that the test file specifies, as TokenLog describes them.
    public string Expected { get; }

    // Identifies the case within its file.
    public string Key => $"{InitialState}: {TokenLog.Escape(Input)}";

    public TokenizerTestCase(string input, string initialState, string lastStartTag, string expected)
    {
        Input = input;
        InitialState = initialState;
        _lastStartTag = lastStartTag;
        Expected = expected;
    }

    public string Run()
    {
        // The tokenizer remembers the last start tag, so the tag is read in front of the input.
        var hasStartTag = _lastStartTag is not "";
        var text = hasStartTag
            ? $"<{_lastStartTag}>{Input}"
            : Input;
        var tokenizer = new HtmlTokenizer(text, false);
        if (hasStartTag)
        {
            tokenizer.ReadToken();
        }

        tokenizer.State = TokenizerTestFile.GetState(InitialState);

        // The tree builder sets this for the text of elements such as title or script.
        tokenizer.ReplaceNulls = tokenizer.State is not HtmlTokenizerState.Data;
        return TokenLog.Read(tokenizer);
    }
}
