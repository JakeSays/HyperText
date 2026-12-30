namespace HyperText.Parsing;

// The places of an attribute's name and value in the token's attribute text.
internal struct HtmlTokenAttribute
{
    public int NameStart { get; set; }

    public int NameLength { get; set; }

    public int ValueStart { get; set; }

    public int ValueLength { get; set; }
}
