using System.Collections.Generic;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Changes the behavior of the editor as an application can do it.
internal sealed class NoteController : EditorController
{
    public List<KeyInput> Keys { get; } = [];

    public List<string> DroppedTexts { get; } = [];

    // The places to which the user has moved the selection, with its HTML
    public Dictionary<string, DomPosition> Movements { get; } = [];

    public NoteController(ControllerHost host)
        : base(host)
    {
    }

    protected override bool ProcessKey(KeyInput keyInput)
    {
        if (keyInput.Key is InputKey.F4)
        {
            Keys.Add(keyInput);
            return true;
        }

        return base.ProcessKey(keyInput);
    }

    protected override Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        AddLinkEntries(menu, element);
        menu.StartGroup();
        menu.AddMenu("Notes").Add("New note", static () => { }, true, ShortcutKind.Copy);
        return Task.FromResult<string?>(null);
    }

    protected override async Task<bool> InsertIntoSource(TransferSource source)
    {
        if (!source.Contains(TransferFormat.Text) || await source.ReadText() is not { } text)
        {
            return false;
        }

        DroppedTexts.Add(text);
        return true;
    }

    protected override Task MoveSelection(string markup, DomPosition position)
    {
        Movements.Add(markup, position);
        return Task.CompletedTask;
    }
}
