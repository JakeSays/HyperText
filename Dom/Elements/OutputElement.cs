namespace HyperText.Dom.Elements;

public sealed partial class OutputElement
{
    // The text before code set the value. Null if that has not happened yet.
    private string? _defaultValue;

    /// <summary>Always <c>output</c>.</summary>
    public string Type { get; } = "output";

    /// <summary>The text that is there after a reset of the form.</summary>
    public string DefaultValue
    {
        get => _defaultValue ?? Value;
        set
        {
            if (_defaultValue is null)
            {
                TextContent = value;
            }
            else
            {
                _defaultValue = value;
            }
        }
    }

    /// <summary>The text inside of the element.</summary>
    public string Value
    {
        get => TextContent ?? "";
        set
        {
            _defaultValue = DefaultValue;
            TextContent = value;
        }
    }

    /// <summary>A live list of the labels.</summary>
    public NodeList Labels => GetLabels();

    private protected override bool CanValidate => false;

    internal override void Reset()
    {
        TextContent = DefaultValue;
        _defaultValue = null;
    }
}
