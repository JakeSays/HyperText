namespace HyperText.Css.ObjectModel;

/// <summary>
/// A property with its value, for example <c>color: red</c>. The object does not follow later
/// changes of the rule.
/// </summary>
public sealed class Declaration
{
    /// <summary>
    /// The name in lower case, or the name of a variable such as <c>--Accent</c> as it is.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The value in the form that browsers use. The word <c>!important</c> does not belong to it.
    /// </summary>
    public string Value { get; }

    /// <summary>Whether the word <c>!important</c> follows the value.</summary>
    public bool IsImportant { get; }

    internal Declaration(string name, string value, bool isImportant)
    {
        Name = name;
        Value = value;
        IsImportant = isImportant;
    }

    /// <summary>Returns the declaration as text.</summary>
    /// <returns>The text, for example <c>color: red !important</c>.</returns>
    public override string ToString()
    {
        return Create(Name, Value, IsImportant);
    }

    internal static string Create(string name, string value, bool isImportant)
    {
        // The value of a variable can be empty.
        var text = $"{name}: {value}".TrimEnd();
        return isImportant
            ? $"{text} !important"
            : text;
    }
}
