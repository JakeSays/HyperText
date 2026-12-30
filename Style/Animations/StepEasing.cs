using System;
using HyperText.Css;

namespace HyperText.Style.Animations;

// Jumps in equal distances instead of a continuous change: "steps(3, jump-start)".
internal sealed class StepEasing : EasingFunction
{
    private readonly double _intervalCount;
    private readonly double _jumpCount;
    private readonly bool _startsWithJump;

    public StepEasing(double intervalCount, CssValueKeyword jump)
    {
        _intervalCount = intervalCount;
        _startsWithJump = jump is CssValueKeyword.Start or CssValueKeyword.JumpStart or CssValueKeyword.JumpBoth;
        _jumpCount = jump switch
        {
            CssValueKeyword.Start or CssValueKeyword.JumpStart or CssValueKeyword.End or CssValueKeyword.JumpEnd => intervalCount,
            CssValueKeyword.JumpBoth => intervalCount + 1,
            CssValueKeyword.JumpNone => intervalCount - 1,
            _ => throw new ArgumentOutOfRangeException(nameof(jump), jump, "The word does not describe a jump."),
        };
    }

    public override double Evaluate(double progress, bool isBefore = false)
    {
        var place = progress * _intervalCount;
        var step = Math.Floor(place);
        if (_startsWithJump)
        {
            step++;
        }

        if (isBefore && place == Math.Floor(place))
        {
            step--;
        }

        if (progress >= 0)
        {
            step = double.Max(step, 0);
        }

        if (progress <= 1)
        {
            step = double.Min(step, _jumpCount);
        }

        return step / _jumpCount;
    }
}
