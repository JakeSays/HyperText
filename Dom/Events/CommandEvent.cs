namespace HyperText.Dom.Events;

/// <summary>The user pressed a button that has a command for another element.</summary>
public class CommandEvent : Event
{
    private Element? _source;

    /// <summary>
    /// The button with the command, or null. A listener outside of a shadow tree sees the host in
    /// place of a node inside.
    /// </summary>
    public Element? Source => EventRetargeting.GetVisibleElement(_source, CurrentTarget);

    /// <summary>
    /// The command, such as <c>show-modal</c>. Commands of the host start with two hyphens.
    /// </summary>
    public string Command { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public CommandEvent(string type, CommandEventOptions? options = null)
        : base(type, options)
    {
        _source = options?.Source;
        Command = options?.Command ?? "";
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is CommandEventOptions values)
        {
            _source = values.Source;
            Command = values.Command;
        }
    }
}
