namespace HyperText.CodeGenerator;

// Describes the class that holds the name objects of one definition file.
internal sealed class NameTable
{
    public string DefinitionFile { get; }

    public string ClassName { get; }

    public string NameType { get; }

    // The enum with a value for every definition, or null for a table that only has name objects.
    public string? EnumType { get; }

    public string EnumParameter { get; }

    // The C# arguments that come before the name in the constructor call.
    public string LeadingArguments { get; }

    public NameTable(string definitionFile, string className, string nameType, string? enumType, string enumParameter, string leadingArguments)
    {
        DefinitionFile = definitionFile;
        ClassName = className;
        NameType = nameType;
        EnumType = enumType;
        EnumParameter = enumParameter;
        LeadingArguments = leadingArguments;
    }
}
