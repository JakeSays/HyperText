using System.Collections.Generic;
using Avalonia.Automation;
using Avalonia.Automation.Peers;

namespace HyperText.Ui.Avalonia.Accessibility;

// An invisible element. Its name is a text that a screen reader speaks at once.
internal sealed class AnnouncementPeer : ControlAutomationPeer
{
    private readonly AutomationPeer _parent;
    private string _text = "";

    public AnnouncementPeer(PeerOwner owner, AutomationPeer parent)
        : base(owner)
    {
        _parent = parent;
    }

    // The same text can be necessary several times in a row.
    public void Speak(string text)
    {
        var previousText = _text;
        _text = text;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previousText, text);
    }

    protected override string GetNameCore()
    {
        return _text;
    }

    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        return AutomationLiveSetting.Assertive;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Text;
    }

    protected override AutomationPeer? GetParentCore()
    {
        return _parent;
    }

    protected override IReadOnlyList<AutomationPeer> GetChildrenCore()
    {
        return [];
    }

    // A user who goes through the elements does not find this one.
    protected override bool IsControlElementCore()
    {
        return false;
    }

    protected override bool IsContentElementCore()
    {
        return false;
    }

    protected override bool IsKeyboardFocusableCore()
    {
        return false;
    }
}
