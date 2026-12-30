namespace HyperText.Dom.XPath;

// A number, or text in quotation marks.
internal sealed class XPathConstant : XPathTerm
{
    private readonly XPathValue _value;

    public override XPathResultKind Kind => _value.Kind;

    public XPathConstant(XPathValue value)
    {
        _value = value;
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        return _value;
    }
}
