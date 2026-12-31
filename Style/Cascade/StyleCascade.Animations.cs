using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Animations;
using HyperText.Style.CustomProperties;
using HyperText.Style.Values;

namespace HyperText.Style.Cascade;

// The effects of animations and transitions. They come after all declarations, but important ones
// win over animations.
internal sealed partial class StyleCascade
{
    // The effects for the current element, or null if there are none.
    private AnimationEffects? _effects;

    // Changes a property that has its final value apart from the animations.
    private void ApplyEffects(CssPropertyId property)
    {
        if (_effects?.Find(new PropertyKey(property)) is not { } effects)
        {
            return;
        }

        var hasImportantValue = _winners[(int)property] is { IsImportant: true };
        var zoom = _builder.EffectiveZoom;
        var allowsKeywordSizes = _builder.User.InterpolateSize is CssValueKeyword.AllowKeywords;
        var automaticInset = property is CssPropertyId.TextDecorationInset
            ? TextDecoration.CreateAutomaticInset(_builder.Decoration.TextDecorationThickness, _builder.Font.FontSize)
            : null;
        var interpolator = new PropertyInterpolator(
            property,
            _options.MaximumInterpolatedPartCount,
            zoom,
            allowsKeywordSizes,
            _builder.TextColor,
            automaticInset);
        foreach (var effect in effects)
        {
            switch (effect)
            {
                case TransitionEffect { First: { } first, Second: { } second }:
                    _builder.SetComputed(property, interpolator.Interpolate(first.GetValue(property, zoom), second.GetValue(property, zoom), effect.Progress));
                    break;
                case KeyframeEffect frames when !hasImportantValue:
                    var underlying = _builder.GetComputed(property);
                    var start = ComputeKeyframe(property, frames.First, frames.Tree, underlying, interpolator);
                    var end = ComputeKeyframe(property, frames.Second, frames.Tree, underlying, interpolator);
                    _builder.SetComputed(property, interpolator.Interpolate(start, end, effect.Progress));
                    break;
                default:
                    // An important declaration wins.
                    break;
            }
        }
    }

    // An animation also changes properties that lack a declaration.
    private void ApplyRemainingEffects()
    {
        if (_effects is null)
        {
            return;
        }

        foreach (var key in _effects.Properties)
        {
            var isMissing = key.CustomName is null && _winners[(int)key.Property] is null && !IsEarly(key.Property);
            if (isMissing && StyleProperties.HasField(key.Property))
            {
                ApplyEffects(key.Property);
            }
        }
    }

    private CssValue ComputeKeyframe(CssPropertyId property, PropertyKeyframe frame, ContainerNode? tree, CssValue underlying, PropertyInterpolator interpolator)
    {
        if (frame.Declaration is null)
        {
            return underlying;
        }

        _tree = tree;
        var value = Substitute(frame.Declaration, property);
        switch ((value as CssKeywordValue)?.Keyword)
        {
            case CssValueKeyword.Inherit:
                _builder.Inherit(property);
                break;
            case CssValueKeyword.Initial:
                _builder.Reset(property);
                break;
            case CssValueKeyword.Unset when (CssProperties.GetTraits(property) & CssPropertyTraits.Inherited) != 0:
                _builder.Inherit(property);
                break;
            case CssValueKeyword.Unset:
                _builder.Reset(property);
                break;
            case CssValueKeyword.Revert:
            case CssValueKeyword.RevertLayer:
            case CssValueKeyword.RevertRule:
                return underlying;
            default:
                if (property is CssPropertyId.Color)
                {
                    _builder.SetTextColor(value);
                }
                else
                {
                    // The names in the value belong to the tree with the "@keyframes" rule.
                    _valueFlip = null;
                    SetValue(property, value);
                }

                break;
        }

        var computed = _builder.GetComputed(property);
        return frame.Composition is CssValueKeyword.Replace
            ? computed
            : interpolator.Combine(underlying, computed, frame.Composition);
    }

    // The same for a custom property
    private SubstitutedText? ApplyEffects(string name, SubstitutedText? value)
    {
        if (_effects?.Find(new PropertyKey(name)) is not { } effects)
        {
            return value;
        }

        var hasImportantValue = _customWinners.TryGetValue(name, out var winner) && winner.Declaration.IsImportant;
        var type = _definitions.FindProperty(name)?.Syntax ?? CssSyntax.Universal;
        var interpolator = new CustomPropertyInterpolator(type, _parserContext, _options.MaximumInterpolatedPartCount);
        foreach (var effect in effects)
        {
            switch (effect)
            {
                case TransitionEffect transition:
                    value = interpolator.Interpolate(transition.FirstText, transition.SecondText, effect.Progress);
                    break;
                case KeyframeEffect frames when !hasImportantValue:
                    var start = ComputeKeyframe(name, frames.First, frames.Tree, value, interpolator);
                    var end = ComputeKeyframe(name, frames.Second, frames.Tree, value, interpolator);
                    value = interpolator.Interpolate(start, end, effect.Progress);
                    break;
                default:
                    // An important declaration wins.
                    break;
            }
        }

        return value;
    }

    private SubstitutedText? ComputeKeyframe(
        string name,
        PropertyKeyframe frame,
        ContainerNode? tree,
        SubstitutedText? underlying,
        CustomPropertyInterpolator interpolator)
    {
        if (frame.Declaration is null)
        {
            return underlying;
        }

        _tree = tree;
        var text = SubstituteVariable(frame.Declaration.Value, out var keyword);
        var computed = keyword switch
        {
            null => FinishVariable(name, text),
            CssValueKeyword.Initial => FindInitialVariable(name),
            CssValueKeyword.Inherit => _parent.CustomProperties.Find(name) ?? FindInitialVariable(name),
            CssValueKeyword.Unset => FindDefault(name),
            _ => underlying,
        };
        return frame.Composition is CssValueKeyword.Replace || computed is null || underlying is null
            ? computed
            : interpolator.Combine(underlying, computed, frame.Composition);
    }

    // The names of all custom properties that the element changes
    private IEnumerable<string> FindCustomNames()
    {
        foreach (var name in _customWinners.Keys)
        {
            yield return name;
        }

        if (_effects is null)
        {
            yield break;
        }

        foreach (var key in _effects.Properties)
        {
            if (key.CustomName is { } name && !_customWinners.ContainsKey(name))
            {
                yield return name;
            }
        }
    }
}
