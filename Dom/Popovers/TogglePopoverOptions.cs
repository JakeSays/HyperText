namespace HyperText.Dom.Popovers;

/// <summary>How to open or close a popover.</summary>
public sealed class TogglePopoverOptions : ShowPopoverOptions
{
    /// <summary>Whether the popover is open at the end, or null for the opposite of now.</summary>
    public bool? Force { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public TogglePopoverOptions()
    {
    }
}
