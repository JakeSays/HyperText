namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="CommandEvent" />.</summary>
public sealed class CommandEventOptions : EventOptions
{
    /// <summary>The button with the command, or null.</summary>
    public Element? Source { get; set; }

    /// <summary>
    /// The command, such as <c>show-modal</c>. Commands of the host start with two hyphens.
    /// </summary>
    public string Command { get; set; } = "";

    /// <summary>Creates options with the default values.</summary>
    public CommandEventOptions()
    {
    }
}
