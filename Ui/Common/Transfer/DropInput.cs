using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Transfer;

// The user drags something over the control, or drops it there.
internal sealed class DropInput
{
    // The place in the control
    public ViewPoint Position { get; }

    public InputModifiers Modifiers { get; }

    // What the other place allows
    public TransferEffects AllowedEffects { get; }

    // Some toolkits only supply the forms of the content while the user still moves the mouse.
    public TransferSource Source { get; }

    public DropInput(ViewPoint position, InputModifiers modifiers, TransferEffects allowedEffects, TransferSource source)
    {
        Position = position;
        Modifiers = modifiers;
        AllowedEffects = allowedEffects;
        Source = source;
    }
}
