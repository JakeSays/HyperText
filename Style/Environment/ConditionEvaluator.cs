using System;
using HyperText.Css.Conditions;

namespace HyperText.Style.Environment;

// Combines the results of several tests with "and", "or" and "not". The result is null if it
// depends on something unknown.
internal static class ConditionEvaluator
{
    // The function decides about a single test.
    public static bool? Evaluate(CssCondition condition, Func<CssCondition, bool?> evaluateTest)
    {
        return condition switch
        {
            CssKnownCondition known => known.IsTrue,
            CssNotCondition not => !Evaluate(not.Operand, evaluateTest),
            CssNestedCondition nested => Evaluate(nested.Operand, evaluateTest),
            CssCombinedCondition combined => EvaluateAll(combined, evaluateTest),
            _ => evaluateTest(condition),
        };
    }

    // One false operand decides "and", even if another one is unknown. For "or", one true operand
    // does.
    private static bool? EvaluateAll(CssCombinedCondition condition, Func<CssCondition, bool?> evaluateTest)
    {
        bool? result = condition.RequiresAll;
        foreach (var operand in condition.Operands)
        {
            var value = Evaluate(operand, evaluateTest);
            if (value is { } known && known != condition.RequiresAll)
            {
                return known;
            }

            result = value is null
                ? null
                : result;
        }

        return result;
    }
}
