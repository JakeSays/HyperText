namespace HyperText.Dom.XPath;

// One or more minus signs in front of a value, which becomes a number.
internal sealed class XPathNegation : XPathTerm
{
    private readonly XPathTerm _operand;
    private readonly bool _changesSign;

    public override XPathResultKind Kind => XPathResultKind.Number;

    public override bool DependsOnPosition => _operand.DependsOnPosition;

    public XPathNegation(XPathTerm operand, bool changesSign)
    {
        _operand = operand;
        _changesSign = changesSign;
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        var number = _operand.EvaluateNumber(context);
        var result = _changesSign
            ? -number
            : number;
        return new XPathValue(result);
    }
}
