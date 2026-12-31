using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;

namespace HyperText.Dom.XPath;

// Values with "=" and "!=" between them, or with the operators for less and greater. A comparison
// with a list of nodes is true if it is true for any of the nodes.
internal sealed class XPathComparison : XPathOperation
{
    public override XPathResultKind Kind => XPathResultKind.Boolean;

    public XPathComparison(ImmutableArray<XPathTerm> operands, ImmutableArray<XPathOperator> operators)
        : base(operands, operators)
    {
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        return new XPathValue(EvaluateBoolean(context));
    }

    public override bool EvaluateBoolean(in XPathContext context)
    {
        var result = Compare(Operators[0], EvaluateOperand(Operands[0], Operands[1].Kind, context), EvaluateOperand(Operands[1], Operands[0].Kind, context));
        for (var i = 1; i < Operators.Length; i++)
        {
            result = Compare(Operators[i], new XPathValue(result), EvaluateOperand(Operands[i + 1], XPathResultKind.Boolean, context));
        }

        return result;
    }

    private static XPathValue EvaluateOperand(XPathTerm operand, XPathResultKind otherKind, in XPathContext context)
    {
        // For a truth value, it only matters whether there are any nodes.
        if (operand.Kind is XPathResultKind.Nodes && otherKind is XPathResultKind.Boolean)
        {
            return new XPathValue(operand.EvaluateBoolean(context));
        }

        if (operand is not XPathPath { IsAttribute: true } path)
        {
            return operand.Evaluate(context);
        }

        // Most comparisons are those of an attribute. Its value is enough then, and a node for the
        // attribute is unnecessary.
        return path.FindAttributeValue(context.Node) is { } value
            ? new XPathValue(value)
            : new XPathValue([]);
    }

    private static bool Compare(XPathOperator operation, XPathValue left, XPathValue right)
    {
        var isEquality = operation is XPathOperator.Equal or XPathOperator.NotEqual;
        if (left.Kind is not XPathResultKind.Nodes && right.Kind is not XPathResultKind.Nodes)
        {
            return isEquality
                ? AreEqual(left, right) == operation is XPathOperator.Equal
                : CompareNumbers(operation, left.ConvertToNumber(), right.ConvertToNumber());
        }

        if (!isEquality)
        {
            return CompareExtremes(operation, GetNumbers(left), GetNumbers(right));
        }

        return left.Kind is XPathResultKind.Number || right.Kind is XPathResultKind.Number
            ? CompareLists(operation, GetNumbers(left), GetNumbers(right))
            : CompareLists(operation, GetTexts(left), GetTexts(right));
    }

    private static bool AreEqual(XPathValue left, XPathValue right)
    {
        if (left.Kind is XPathResultKind.Boolean || right.Kind is XPathResultKind.Boolean)
        {
            return left.ConvertToBoolean() == right.ConvertToBoolean();
        }

        return left.Kind is XPathResultKind.Number || right.Kind is XPathResultKind.Number
            ? left.ConvertToNumber() == right.ConvertToNumber()
            : left.ConvertToText() == right.ConvertToText();
    }

    private static bool CompareNumbers(XPathOperator operation, double left, double right)
    {
        switch (operation)
        {
            case XPathOperator.Less:
                return left < right;
            case XPathOperator.LessOrEqual:
                return left <= right;
            case XPathOperator.Greater:
                return left > right;
            case XPathOperator.GreaterOrEqual:
                return left >= right;
            default:
                throw new UnreachableException();
        }
    }

    // Some number on the left is less than one on the right if the smallest one is less than the
    // greatest one.
    private static bool CompareExtremes(XPathOperator operation, List<double> left, List<double> right)
    {
        left.RemoveAll(double.IsNaN);
        right.RemoveAll(double.IsNaN);
        if (left.Count == 0 || right.Count == 0)
        {
            return false;
        }

        return operation is XPathOperator.Less or XPathOperator.LessOrEqual
            ? CompareNumbers(operation, left.Min(), right.Max())
            : CompareNumbers(operation, left.Max(), right.Min());
    }

    private static bool CompareLists(XPathOperator operation, List<double> left, List<double> right)
    {
        // Not a number is different from everything, also from itself.
        var hasDifference = left.Exists(double.IsNaN) || right.Exists(double.IsNaN);
        if (operation is XPathOperator.NotEqual && hasDifference && left.Count > 0 && right.Count > 0)
        {
            return true;
        }

        left.RemoveAll(double.IsNaN);
        right.RemoveAll(double.IsNaN);
        return CompareLists<double>(operation, left, right);
    }

    // The duration is proportional to the sum of both lengths, and not to their product.
    private static bool CompareLists<TValue>(XPathOperator operation, List<TValue> left, List<TValue> right)
        where TValue : IEquatable<TValue>
    {
        if (left.Count == 0 || right.Count == 0)
        {
            return false;
        }

        if (operation is XPathOperator.Equal)
        {
            var values = new HashSet<TValue>(left);
            return right.Exists(values.Contains);
        }

        // There is a difference unless all values of both lists are the same.
        var first = left[0];
        return left.Exists(value => !value.Equals(first)) || right.Exists(value => !value.Equals(first));
    }

    private static List<double> GetNumbers(XPathValue value)
    {
        return value.Kind is XPathResultKind.Nodes
            ? value.Nodes.ConvertAll(node => XPathNumbers.Parse(XPathValue.GetText(node)))
            : [value.ConvertToNumber()];
    }

    private static List<string> GetTexts(XPathValue value)
    {
        return value.Kind is XPathResultKind.Nodes
            ? value.Nodes.ConvertAll(XPathValue.GetText)
            : [value.ConvertToText()];
    }
}
