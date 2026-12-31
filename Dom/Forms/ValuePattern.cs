using System;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace HyperText.Dom.Forms;

// The "pattern" attribute of a form field, which is a regular expression of JavaScript.
internal sealed class ValuePattern
{
    // The same text of an attribute is used again and again while the user types.
    private static readonly ConditionalWeakTable<string, ValuePattern> Patterns = [];

    private readonly Regex? _expression;
    private readonly int _maximumDepth;
    private readonly TimeSpan _maximumTime;

    private ValuePattern(string text, int maximumDepth, TimeSpan maximumTime)
    {
        _maximumDepth = maximumDepth;
        _maximumTime = maximumTime;
        if (PatternTranslator.Translate(text, maximumDepth) is { } translated)
        {
            _expression = new Regex(translated, RegexOptions.CultureInvariant, maximumTime);
        }
    }

    public static ValuePattern GetPattern(string text, DocumentHost? host)
    {
        var maximumDepth = host?.MaximumPatternDepth ?? DocumentHost.DefaultMaximumPatternDepth;
        var maximumTime = host?.MaximumPatternTime ?? DocumentHost.DefaultMaximumPatternTime;
        if (Patterns.TryGetValue(text, out var pattern) && pattern._maximumDepth == maximumDepth && pattern._maximumTime == maximumTime)
        {
            return pattern;
        }

        var newPattern = new ValuePattern(text, maximumDepth, maximumTime);
        Patterns.AddOrUpdate(text, newPattern);
        return newPattern;
    }

    // A pattern that is not valid allows every value, and so does one that is too slow. Some
    // patterns would need years.
    public bool IsMatch(string value)
    {
        try
        {
            return _expression?.IsMatch(value) ?? true;
        }
        catch (RegexMatchTimeoutException)
        {
            return true;
        }
    }
}
