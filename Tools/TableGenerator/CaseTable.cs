namespace Std.Html.TableGenerator;

// Describes the class that restores the case of the names in one definition file.
internal sealed class CaseTable
{
    public string DefinitionFile { get; }

    public string ClassName { get; }

    public CaseTable(string definitionFile, string className)
    {
        DefinitionFile = definitionFile;
        ClassName = className;
    }
}
