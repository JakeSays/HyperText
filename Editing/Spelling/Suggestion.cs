namespace HyperText.Editing.Spelling;

// A word that the user can have meant
internal readonly struct Suggestion
{
    public string Word { get; }

    // How likely this is. Only the comparison with others has a meaning.
    public double Score { get; }

    public Suggestion(string word, double score)
    {
        Word = word;
        Score = score;
    }
}
