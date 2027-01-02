using HyperText.Ui.Avalonia.Editor;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// An editor with the behavior of the application
internal sealed class NoteEditor : HtmlEditor
{
    public new NoteController Controller => (NoteController)base.Controller;

    public NoteEditor()
        : base(static host => new NoteController(host))
    {
        CheckSpelling = false;
    }
}
