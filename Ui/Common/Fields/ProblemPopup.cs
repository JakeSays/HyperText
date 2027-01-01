using System;

namespace HyperText.Ui.Common.Fields;

// What is wrong with the value of a field. The user goes on in the meantime, so the popup never
// gets the focus.
internal sealed class ProblemPopup : FieldPopup
{
    public string Text { get; }

    // How long the popup stays. As in Chrome, a long text stays longer.
    public TimeSpan Duration
    {
        get
        {
            const int MinimumMilliseconds = 5000;
            const int MillisecondsPerLetter = 50;
            return TimeSpan.FromMilliseconds(int.Max(MinimumMilliseconds, Text.Length * MillisecondsPerLetter));
        }
    }

    public ProblemPopup(string text)
    {
        Text = text;
    }
}
