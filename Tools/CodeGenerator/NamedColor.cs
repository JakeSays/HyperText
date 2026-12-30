namespace HyperText.CodeGenerator;

internal sealed class NamedColor
{
    public string Name { get; }

    // Six hexadecimal digits: red, green and blue.
    public string Digits { get; }

    public NamedColor(string name, string digits)
    {
        Name = name;
        Digits = digits;
    }
}
