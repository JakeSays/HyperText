using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Style.Environment;

namespace HyperText.Style.Rules;

// The sorted rules of the default style sheets. They are equal for all documents of the same kind,
// so the whole process shares them.
internal sealed class DefaultRuleIndex
{
    private static ImmutableArray<DefaultRuleIndex> _knownIndexes = [];

    private readonly RuleIndex _index;
    private readonly bool _isQuirksMode;
    private readonly bool _inputEnabled;

    // The conditions in the style sheets with their results, for example whether the document is
    // for paper
    public ImmutableArray<MediaResult> MediaResults { get; }

    public DefaultRuleIndex(RuleIndex index, bool isQuirksMode, bool inputEnabled, List<MediaResult> mediaResults)
    {
        _index = index;
        _isQuirksMode = isQuirksMode;
        _inputEnabled = inputEnabled;
        MediaResults = [.. mediaResults];
    }

    // The result is null for the first document of its kind.
    public static DefaultRuleIndex? Find(bool isQuirksMode, bool inputEnabled, MediaEvaluator evaluator)
    {
        foreach (var index in _knownIndexes)
        {
            if (index._isQuirksMode == isQuirksMode && index._inputEnabled == inputEnabled && index.HasSameResults(evaluator))
            {
                return index;
            }
        }

        return null;
    }

    // If two threads add an equal index at the same time, both stay, which does not matter.
    public void Share()
    {
        ImmutableInterlocked.Update(ref _knownIndexes, static (indexes, index) => indexes.Add(index), this);
    }

    // The index for a document, which remembers the rules for each kind of element.
    public RuleIndex CreateIndex()
    {
        return new RuleIndex(_index);
    }

    private bool HasSameResults(MediaEvaluator evaluator)
    {
        foreach (var result in MediaResults)
        {
            if (evaluator.Matches(result.Queries) != result.IsMatch)
            {
                return false;
            }
        }

        return true;
    }
}
