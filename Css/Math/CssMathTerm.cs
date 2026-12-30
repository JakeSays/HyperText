namespace HyperText.Css.Math;

// One part of a sum or a product, together with the operator in front of it.
internal readonly struct CssMathTerm
{
    public CssMathOperator Operator { get; }

    public CssMathNode Node { get; }

    public CssMathTerm(CssMathOperator mathOperator, CssMathNode node)
    {
        Operator = mathOperator;
        Node = node;
    }
}
