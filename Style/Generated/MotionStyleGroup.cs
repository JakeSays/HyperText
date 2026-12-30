// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class MotionStyleGroup
{
    public CssValue AnimationComposition { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationDelay { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationDirection { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationDuration { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationFillMode { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationIterationCount { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationPlayState { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationRangeEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationRangeStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationTimeline { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationTimingFunction { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnimationTrigger { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineScope { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineTriggerActivationRangeEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineTriggerActivationRangeStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineTriggerActiveRangeEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineTriggerActiveRangeStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineTriggerName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TimelineTriggerSource { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TransitionBehavior { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TransitionDelay { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TransitionDuration { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TransitionProperty { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TransitionTimingFunction { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ViewTimelineAxis { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ViewTimelineInset { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ViewTimelineName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ViewTransitionClass { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ViewTransitionGroup { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ViewTransitionName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ViewTransitionScope { get; set; }

    public MotionStyleGroup Clone()
    {
        return (MotionStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(MotionStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (!CssValue.AreEqual(AnimationComposition, other.AnimationComposition)
            || !CssValue.AreEqual(AnimationDelay, other.AnimationDelay)
            || !CssValue.AreEqual(AnimationDirection, other.AnimationDirection)
            || !CssValue.AreEqual(AnimationDuration, other.AnimationDuration)
            || !CssValue.AreEqual(AnimationFillMode, other.AnimationFillMode)
            || !CssValue.AreEqual(AnimationIterationCount, other.AnimationIterationCount)
            || !CssValue.AreEqual(AnimationName, other.AnimationName)
            || !CssValue.AreEqual(AnimationPlayState, other.AnimationPlayState)
            || !CssValue.AreEqual(AnimationRangeEnd, other.AnimationRangeEnd)
            || !CssValue.AreEqual(AnimationRangeStart, other.AnimationRangeStart)
            || !CssValue.AreEqual(AnimationTimeline, other.AnimationTimeline)
            || !CssValue.AreEqual(AnimationTimingFunction, other.AnimationTimingFunction)
            || !CssValue.AreEqual(AnimationTrigger, other.AnimationTrigger)
            || !CssValue.AreEqual(TimelineScope, other.TimelineScope)
            || !CssValue.AreEqual(TimelineTriggerActivationRangeEnd, other.TimelineTriggerActivationRangeEnd)
            || !CssValue.AreEqual(TimelineTriggerActivationRangeStart, other.TimelineTriggerActivationRangeStart)
            || !CssValue.AreEqual(TimelineTriggerActiveRangeEnd, other.TimelineTriggerActiveRangeEnd)
            || !CssValue.AreEqual(TimelineTriggerActiveRangeStart, other.TimelineTriggerActiveRangeStart)
            || !CssValue.AreEqual(TimelineTriggerName, other.TimelineTriggerName)
            || !CssValue.AreEqual(TimelineTriggerSource, other.TimelineTriggerSource)
            || !CssValue.AreEqual(TransitionBehavior, other.TransitionBehavior)
            || !CssValue.AreEqual(TransitionDelay, other.TransitionDelay)
            || !CssValue.AreEqual(TransitionDuration, other.TransitionDuration)
            || !CssValue.AreEqual(TransitionProperty, other.TransitionProperty)
            || !CssValue.AreEqual(TransitionTimingFunction, other.TransitionTimingFunction)
            || !CssValue.AreEqual(ViewTimelineAxis, other.ViewTimelineAxis)
            || !CssValue.AreEqual(ViewTimelineInset, other.ViewTimelineInset)
            || !CssValue.AreEqual(ViewTimelineName, other.ViewTimelineName)
            || !CssValue.AreEqual(ViewTransitionClass, other.ViewTransitionClass)
            || !CssValue.AreEqual(ViewTransitionGroup, other.ViewTransitionGroup)
            || !CssValue.AreEqual(ViewTransitionName, other.ViewTransitionName)
            || ViewTransitionScope != other.ViewTransitionScope)
        {
            return StyleChange.Invisible;
        }

        return StyleChange.None;
    }
}
