using System;
using HyperText.Editing.Spelling;

namespace HyperText.Ui.Common.Editor;

// Notifies an editor of words that the user has added or ignored. An application can share the
// spelling checker between editors, and it must not keep a closed editor in memory.
internal sealed class AcceptedWordWatcher
{
    private readonly WeakReference<EditorController> _controller;
    private readonly SpellChecker _checker;

    public AcceptedWordWatcher(EditorController controller, SpellChecker checker)
    {
        _controller = new WeakReference<EditorController>(controller);
        _checker = checker;
        _checker.VersionChanged += OnVersionChanged;
    }

    public void Stop()
    {
        _checker.VersionChanged -= OnVersionChanged;
    }

    private void OnVersionChanged(object? sender, EventArgs e)
    {
        if (_controller.TryGetTarget(out var controller))
        {
            controller.RequestMarks();
        }
        else
        {
            Stop();
        }
    }
}
