namespace Std.Html.TableGenerator;

// The parts of a C# property that shows the value of an attribute.
internal sealed class ReflectedProperty
{
    public string Type { get; }

    public string Name { get; }

    public string Summary { get; }

    public string Getter { get; }

    // Null if the property is read-only.
    public string? Setter { get; }

    public ReflectedProperty(string type, string name, string summary, string getter, string? setter)
    {
        Type = type;
        Name = name;
        Summary = summary;
        Getter = getter;
        Setter = setter;
    }

    public void Append(SourceBuilder source)
    {
        source.AppendSummary(Summary);
        if (Setter is null)
        {
            source.AppendLine($"public {Type} {Name} => {Getter};");
            return;
        }

        source.AppendLine($"public {Type} {Name}");
        source.OpenBlock();
        source.AppendLine($"get => {Getter};");
        source.AppendLine($"set => {Setter};");
        source.CloseBlock();
    }
}
