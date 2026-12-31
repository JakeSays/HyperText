using System;
using System.Collections.Generic;

namespace HyperText.Dom.CustomElements;

// The calls to custom elements that wait for the end of the current operation. The HTML Standard
// has one stack of queues for all documents that belong together. Here, all documents of a thread
// share this object.
internal sealed class CustomElementReactions
{
    [ThreadStatic]
    private static CustomElementReactions? _current;

    // The number of operations that contain each other. Only the end of the outermost one makes the
    // calls.
    private int _depth;

    private List<Element>? _queue;

    public static CustomElementReactions Current => _current ??= new CustomElementReactions();

    public void Begin()
    {
        _depth++;
    }

    public void End()
    {
        _depth--;
        if (_depth == 0 && _queue is { } queue)
        {
            // The called methods can start operations of their own, which then make their calls at
            // once.
            _queue = null;
            foreach (var element in queue)
            {
                Run(element);
            }
        }
    }

    public void Enqueue(Element element, Action reaction)
    {
        element.CreateCustomData().Reactions.Enqueue(reaction);
        if (_depth > 0)
        {
            _queue ??= [];
            _queue.Add(element);
            return;
        }

        // This change is not a part of an operation of the DOM, for example because an editor makes
        // it.
        element.Document.Microtasks.Enqueue(() => Run(element));
    }

    // Runs code of the host in the middle of an operation. The operations of that code make their
    // own calls, and do not wait for the end of the outer one.
    public void RunSeparately(Action action)
    {
        if (_depth == 0)
        {
            action();
            return;
        }

        var depth = _depth;
        var queue = _queue;
        _depth = 0;
        _queue = null;
        try
        {
            action();
        }
        finally
        {
            _depth = depth;
            _queue = queue;
        }
    }

    // One error does not stop the other calls.
    public static void Run(Element element)
    {
        var reactions = element.CreateCustomData().Reactions;
        while (reactions.TryDequeue(out var reaction))
        {
            try
            {
                reaction();
            }
            catch (Exception exception)
            {
                element.Document.Microtasks.ReportError(exception);
            }
        }
    }
}
