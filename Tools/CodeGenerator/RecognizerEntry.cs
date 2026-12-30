namespace HyperText.CodeGenerator;

// A text that a generated method recognizes, with the C# expression that the method returns for it.
internal sealed class RecognizerEntry
{
    public string Text { get; }

    public string Result { get; }

    public RecognizerEntry(string text, string result)
    {
        Text = text;
        Result = result;
    }
}
