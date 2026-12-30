using HyperText.Dom.Events;
using HyperText.Dom.Forms;
using HyperText.Dom.Popovers;

namespace HyperText.Dom.Elements;

// What a click does.
public sealed partial class InputElement
{
    // The state before the click, for the case that a listener prevents it.
    private bool _previousIsChecked;
    private bool _previousIsIndeterminate;
    private InputElement? _previousCheckedButton;

    // Where the user clicked an image. The form submits this.
    internal int ClickX { get; private set; }

    internal int ClickY { get; private set; }

    internal override bool HasActivationBehavior => FieldKind is FieldKind.CheckBox or FieldKind.RadioButton or FieldKind.Submit or FieldKind.Image
        or FieldKind.Reset or FieldKind.Button or FieldKind.File or FieldKind.Color;

    internal override void PrepareActivation()
    {
        switch (FieldKind)
        {
            case FieldKind.CheckBox:
                _previousIsChecked = IsChecked;
                _previousIsIndeterminate = IsIndeterminate;
                IsChecked = !IsChecked;
                IsIndeterminate = false;
                break;
            case FieldKind.RadioButton:
                _previousCheckedButton = RadioGroups.FindChecked(this);
                IsChecked = true;
                break;
        }
    }

    internal override void CancelActivation()
    {
        switch (FieldKind)
        {
            case FieldKind.CheckBox:
                IsChecked = _previousIsChecked;
                IsIndeterminate = _previousIsIndeterminate;
                break;
            case FieldKind.RadioButton:
                // A listener can have moved the former button to another group.
                IsChecked = false;
                if (_previousCheckedButton is { FieldKind: FieldKind.RadioButton } former && new RadioGroupKey(former).Equals(new RadioGroupKey(this)))
                {
                    former.IsChecked = true;
                }

                _previousCheckedButton = null;
                break;
        }
    }

    internal override void Activate(Event activatingEvent)
    {
        var kind = FieldKind;
        if (kind is FieldKind.CheckBox or FieldKind.RadioButton)
        {
            var isSameButton = _previousCheckedButton == this;
            _previousCheckedButton = null;
            if (IsConnected && !isSameButton)
            {
                WasChangedByUser = true;
                ReportChangeByUser();
            }

            return;
        }

        if (IsActuallyDisabled)
        {
            return;
        }

        switch (kind)
        {
            case FieldKind.Submit or FieldKind.Image:
                var click = activatingEvent as MouseEvent;
                ClickX = (int)(click?.OffsetX ?? 0);
                ClickY = (int)(click?.OffsetY ?? 0);
                Form?.Submit(this);
                break;
            case FieldKind.Reset:
                Form?.ResetFields();
                break;
            case FieldKind.File or FieldKind.Color:
                Document.Host?.OpenPicker(this);
                break;
        }

        PopoverRules.ActivateButton(this, PopoverTargetElement, PopoverTargetAction, activatingEvent);
    }
}
