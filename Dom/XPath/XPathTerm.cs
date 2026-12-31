namespace HyperText.Dom.XPath;

// A part of an expression. The kind of its value is known before the evaluation, because
// expressions do not have variables.
internal abstract class XPathTerm
{
    public abstract XPathResultKind Kind { get; }

    // Whether the value depends on the place of the context node in its list, and not only on the
    // node itself.
    public virtual bool DependsOnPosition => false;

    public abstract XPathValue Evaluate(in XPathContext context);

    // The other methods convert the value. A term can override them if there is a faster way to the
    // converted value.
    public virtual bool EvaluateBoolean(in XPathContext context)
    {
        return Evaluate(context).ConvertToBoolean();
    }

    public virtual double EvaluateNumber(in XPathContext context)
    {
        return Evaluate(context).ConvertToNumber();
    }

    public virtual string EvaluateText(in XPathContext context)
    {
        return Evaluate(context).ConvertToText();
    }
}
