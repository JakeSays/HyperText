namespace HyperText.CodeGenerator;

// One keyword of an attribute, such as "color-dodge", with the C# identifier for it.
internal sealed class SvgKeyword
{
    public string Text { get; }

    public string Identifier { get; }

    public SvgKeyword(string text, string identifier)
    {
        Text = text;
        Identifier = identifier;
    }
}
