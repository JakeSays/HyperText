using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Tests;

// The behavior of the elements of an ElementRecorder.
internal sealed class RecordingElement : CustomElement
{
    private readonly ElementRecorder _recorder;

    // The name in the definition.
    public string DefinitionName { get; }

    public Document? PreviousDocument { get; private set; }

    public FormFieldValue? RestoredState { get; private set; }

    public RecordingElement(HtmlElement element, ElementRecorder recorder, string definitionName)
        : base(element)
    {
        _recorder = recorder;
        DefinitionName = definitionName;
        recorder.Record(element, "constructed");
    }

    protected internal override void OnConnected()
    {
        _recorder.Record(Element, "connected");
    }

    protected internal override void OnDisconnected()
    {
        _recorder.Record(Element, "disconnected");
    }

    protected internal override void OnMoved()
    {
        if (_recorder.HandlesMoves)
        {
            _recorder.Record(Element, "moved");
        }
        else
        {
            base.OnMoved();
        }
    }

    protected internal override void OnAdopted(Document previousDocument)
    {
        PreviousDocument = previousDocument;
        _recorder.Record(Element, "adopted");
    }

    protected internal override void OnAttributeChanged(AttributeName name, string? oldValue, string? newValue)
    {
        _recorder.Record(Element, $"{name.LocalName}({oldValue ?? "-"}>{newValue ?? "-"})");
    }

    protected internal override void OnFormChanged(FormElement? form)
    {
        _recorder.Record(Element, $"form({form?.Id ?? "-"})");
    }

    protected internal override void OnDisabledChanged(bool isDisabled)
    {
        var state = isDisabled
            ? "disabled"
            : "enabled";
        _recorder.Record(Element, state);
    }

    protected internal override void OnFormReset()
    {
        _recorder.Record(Element, "reset");
    }

    protected internal override void OnFormStateRestored(FormFieldValue state, FormRestoreReason reason)
    {
        RestoredState = state;
        _recorder.Record(Element, $"restored({reason})");
    }
}
