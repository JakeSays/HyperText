using System;
using System.Diagnostics;
using HyperText.Dom;

namespace HyperText.Parsing;

// Maps every tag to what an insertion mode does with it. A tag that is not added has the first action of the enum,
// which always stands for any other tag.
internal sealed class TagActions<TAction>
    where TAction : struct, Enum
{
    private readonly TAction[] _actions = new TAction[Enum.GetValues<HtmlTag>().Length];

    public TAction GetAction(HtmlTag tag)
    {
        return _actions[(int)tag];
    }

    public TagActions<TAction> Add(TAction action, params ReadOnlySpan<HtmlTag> tags)
    {
        foreach (var tag in tags)
        {
            Debug.Assert(_actions[(int)tag].Equals(default(TAction)), "The tag already has an action.");
            _actions[(int)tag] = action;
        }

        return this;
    }
}
