namespace HyperText.Editing.Spelling;

// How unlikely the usual mistakes are. The values are the result of a search for the best order of
// suggestions for about 1,200 typos from public lists, except for those of missing spaces and
// hyphens, which these lists hardly contain.
internal sealed class MistakeCosts
{
    // How much the frequency of a word counts in comparison with the mistakes
    public double FrequencyWeight { get; set; } = 0.51;

    // A letter is missing, for example "Ths" for "This".
    public double Missing { get; set; } = 0.96;

    // One of two equal letters is missing, for example "realy".
    public double MissingDouble { get; set; } = 0.44;

    public double MissingApostrophe { get; set; } = 1.16;

    public double Extra { get; set; } = 1.98;

    // A letter appears twice, for example "untill".
    public double ExtraDouble { get; set; } = 0.55;

    // Two letters are in the wrong order, for example "teh".
    public double Swapped { get; set; } = 1.25;

    public double Wrong { get; set; } = 6;

    // The right letter is beside the wrong one on the keyboard.
    public double WrongNeighbor { get; set; } = 2.37;

    public double WrongVowel { get; set; } = 1.54;

    // Both letters sound the same in some words, for example "s" and "z".
    public double WrongSound { get; set; } = 1.25;

    // The letter only has another accent, or none.
    public double WrongAccent { get; set; } = 0.5;

    // Mistakes at the start of a word are rare, because everybody sees them at once.
    public double FirstLetter { get; set; } = 0.65;

    // Only capital letters, accents and apostrophes are different, for example "im" for "I'm".
    public double SameLetters { get; set; } = 0.2;

    public double Capital { get; set; } = 1.29;

    public double AllCapitals { get; set; } = 2.06;

    // Two words are written as one, for example "alot".
    public double MissingSpace { get; set; } = 1;

    // Two words that are rarely beside each other, in addition to the missing space
    public double RarePair { get; set; } = 4;

    public double MissingHyphen { get; set; } = 5;

    // The advantage of the first suggestion of Hunspell. The second one has half of it, and so on.
    public double HunspellOrder { get; set; } = 0.2;

    // The same if the frequencies of the words are not known
    public double HunspellOrderAlone { get; set; } = 3;
}
