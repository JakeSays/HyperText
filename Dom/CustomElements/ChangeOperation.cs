using System;

namespace HyperText.Dom.CustomElements;

// An operation that can change several nodes. Custom elements learn about the changes at its end, when the tree is in order
// again.
internal readonly struct ChangeOperation : IDisposable
{
    private readonly CustomElementReactions _reactions;

    private ChangeOperation(CustomElementReactions reactions)
    {
        _reactions = reactions;
    }

    public static ChangeOperation Begin()
    {
        var reactions = CustomElementReactions.Current;
        reactions.Begin();
        return new ChangeOperation(reactions);
    }

    public void Dispose()
    {
        _reactions.End();
    }
}
