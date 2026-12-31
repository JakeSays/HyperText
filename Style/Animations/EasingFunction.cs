using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style.Animations;

// The speed of a change: which part of it is finished after a part of the time. Both are numbers
// from 0 to 1, but the result can go beyond.
internal abstract class EasingFunction
{
    public static readonly EasingFunction Linear = new LinearEasing();
    public static readonly EasingFunction Ease = new CurveEasing(0.25, 0.1, 0.25, 1);

    private static readonly EasingFunction EaseIn = new CurveEasing(0.42, 0, 1, 1);
    private static readonly EasingFunction EaseOut = new CurveEasing(0, 0, 0.58, 1);
    private static readonly EasingFunction EaseInOut = new CurveEasing(0.42, 0, 0.58, 1);
    private static readonly EasingFunction StepStart = new StepEasing(1, CssValueKeyword.JumpStart);
    private static readonly EasingFunction StepEnd = new StepEasing(1, CssValueKeyword.JumpEnd);

    // The value is a single one of "animation-timing-function". The usual function is "ease".
    public static EasingFunction Create(CssValue value)
    {
        return value switch
        {
            CssKeywordValue { Keyword: var keyword } => keyword switch
            {
                CssValueKeyword.Linear => Linear,
                CssValueKeyword.EaseIn => EaseIn,
                CssValueKeyword.EaseOut => EaseOut,
                CssValueKeyword.EaseInOut => EaseInOut,
                CssValueKeyword.StepStart => StepStart,
                CssValueKeyword.StepEnd => StepEnd,
                _ => Ease,
            },
            CssFunctionValue function => CreateFunction(function),
            _ => Ease,
        };
    }

    // The function jumps to its next value at the start or at the end of a step. Before the first
    // moment, it still has the value before the jump.
    public abstract double Evaluate(double progress, bool isBefore = false);

    private static EasingFunction CreateFunction(CssFunctionValue function)
    {
        var arguments = function.Arguments;
        switch (function.Name)
        {
            case CssValueKeyword.CubicBezier:
                return new CurveEasing(GetNumber(arguments[0]), GetNumber(arguments[1]), GetNumber(arguments[2]), GetNumber(arguments[3]));
            case CssValueKeyword.Steps:
                var jump = arguments.Length > 1
                    ? ((CssKeywordValue)arguments[1]).Keyword
                    : CssValueKeyword.JumpEnd;
                return new StepEasing(GetNumber(arguments[0]), jump);
            case CssValueKeyword.Linear:
                return new PointEasing(ImmutableArray.CreateRange(arguments, static point => GetNumber(((CssPairValue)point).First)),
                    ImmutableArray.CreateRange(arguments, static point => GetNumber(((CssPairValue)point).Second)));
            default:
                throw new ArgumentException($"The value '{function}' is not a function of time.", nameof(function));
        }
    }

    private static double GetNumber(CssValue value)
    {
        return value switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.FindKnownNumber() ?? 0,
            _ => 0,
        };
    }
}
