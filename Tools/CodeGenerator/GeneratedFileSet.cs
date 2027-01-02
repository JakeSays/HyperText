using System.Collections.Generic;
using System.IO;

namespace HyperText.CodeGenerator;

// Lists every table and creates all generated files from the definitions of a repository.
internal static class GeneratedFileSet
{
    public const string DefinitionDirectory = "Tools/CodeGenerator/Definitions";

    private const string ReferenceFile = "CharacterReferences.txt";
    private const string EncodingFile = "EncodingLabels.txt";
    private const string SingleByteFile = "SingleByteIndexes.txt";
    private const string ColorFile = "NamedColors.txt";
    private const string TagFile = "HtmlElements.txt";
    private const string AttributeFile = "HtmlAttributes.txt";
    private const string MemberFile = "MemberNames.txt";
    private const string KeywordFile = "AttributeKeywords.txt";
    private const string TokenFile = "SupportedTokens.txt";
    private const string SvgKeywordFile = "SvgKeywords.txt";
    private const string SvgMemberFile = "SvgMembers.txt";
    private const string InterfaceDirectory = "Interfaces";

    private static readonly NameTable[] NameTables =
    [
        new(TagFile, "HtmlElementNames", "ElementName", "HtmlTag", "tag", "MarkupNamespace.Html, "),
        new(AttributeFile, "HtmlAttributeNames", "AttributeName", "HtmlAttribute", "attribute", ""),
        new("SvgElements.txt", "SvgElementNames", "ElementName", null, "", "MarkupNamespace.Svg, "),
        new("MathMlElements.txt", "MathMlElementNames", "ElementName", null, "", "MarkupNamespace.MathMl, "),
    ];

    private static readonly CaseTable[] CaseTables =
    [
        new("SvgElements.txt", "SvgElementCase"),
        new("SvgAttributes.txt", "SvgAttributeCase"),
    ];

    public static List<GeneratedOutput> Create(string repositoryDirectory)
    {
        var files = new List<GeneratedOutput>();
        foreach (var table in NameTables)
        {
            var path = Path.Combine(repositoryDirectory, DefinitionDirectory, table.DefinitionFile);
            var definitions = NameDefinitionReader.Read(path);
            var generator = new NameTableGenerator(table, definitions);
            if (table.EnumType is not null)
            {
                var enumFile = generator.CreateEnum(table.EnumType);
                files.Add(enumFile);
            }

            var classFile = generator.CreateClass();
            files.Add(classFile);
        }

        foreach (var table in CaseTables)
        {
            var path = Path.Combine(repositoryDirectory, DefinitionDirectory, table.DefinitionFile);
            var definitions = NameDefinitionReader.Read(path);
            var generator = new CaseTableGenerator(table, definitions);
            var classFile = generator.CreateClass();
            files.Add(classFile);
        }

        var trieFile = CreateReferenceTrie(repositoryDirectory);
        files.Add(trieFile);
        AddEncodingTables(files, repositoryDirectory);
        var colors = NamedColorReader.Read(Path.Combine(repositoryDirectory, DefinitionDirectory, ColorFile));
        var colorFile = new NamedColorGenerator(ColorFile, colors).CreateClass();
        files.Add(colorFile);
        AddElementClasses(files, repositoryDirectory);
        var propertyTable = CssPropertyTable.Read(Path.Combine(repositoryDirectory, DefinitionDirectory));
        files.AddRange(new CssPropertyGenerator(propertyTable, ColorFile, colors).CreateFiles());
        files.AddRange(new StyleGenerator(propertyTable).CreateFiles());
        return files;
    }

    private static void AddElementClasses(List<GeneratedOutput> files, string repositoryDirectory)
    {
        var directory = Path.Combine(repositoryDirectory, DefinitionDirectory);
        var keywordSets = KeywordSetReader.Read(Path.Combine(directory, KeywordFile));
        var keywordFile = KeywordSetGenerator.CreateClass(KeywordFile, keywordSets);
        files.Add(keywordFile);
        var tokenSets = TokenSetReader.Read(Path.Combine(directory, TokenFile));
        var tokenFile = TokenSetGenerator.CreateClass(TokenFile, tokenSets);
        files.Add(tokenFile);
        var svgKeywordSets = SvgKeywordReader.Read(Path.Combine(directory, SvgKeywordFile));
        files.AddRange(SvgKeywordGenerator.CreateEnums(SvgKeywordFile, svgKeywordSets));
        var svgKeywordFile = SvgKeywordGenerator.CreateClass(SvgKeywordFile, svgKeywordSets);
        files.Add(svgKeywordFile);

        var attributes = NameDefinitionReader.Read(Path.Combine(directory, AttributeFile));
        var classes = ElementClassReader.Read(directory);
        var interfaces = InterfaceSet.Read(Path.Combine(directory, InterfaceDirectory));
        var names = MemberNameMap.Read(Path.Combine(directory, MemberFile));
        var svgMembers = SvgMemberReader.Read(Path.Combine(directory, SvgMemberFile));
        var svgFactory = new SvgPropertyFactory(svgKeywordSets, svgMembers);
        var propertyFactory = new ReflectedPropertyFactory(names, keywordSets, tokenSets, attributes, svgFactory);
        var generator = new ElementClassGenerator(classes, interfaces, propertyFactory);
        files.AddRange(generator.CreateClasses());
        var factoryFile = generator.CreateFactory();
        files.Add(factoryFile);
    }

    private static void AddEncodingTables(List<GeneratedOutput> files, string repositoryDirectory)
    {
        var labelPath = Path.Combine(repositoryDirectory, DefinitionDirectory, EncodingFile);
        var encodings = EncodingDefinitionReader.Read(labelPath);
        var labelGenerator = new EncodingLabelGenerator(EncodingFile, encodings);
        var enumFile = labelGenerator.CreateEnum();
        files.Add(enumFile);
        var labelFile = labelGenerator.CreateClass();
        files.Add(labelFile);

        var indexPath = Path.Combine(repositoryDirectory, DefinitionDirectory, SingleByteFile);
        var indexes = SingleByteIndexReader.Read(indexPath);
        var indexGenerator = new SingleByteIndexGenerator(SingleByteFile, indexes);
        var indexFile = indexGenerator.CreateClass();
        files.Add(indexFile);
    }

    private static GeneratedFile CreateReferenceTrie(string repositoryDirectory)
    {
        var path = Path.Combine(repositoryDirectory, DefinitionDirectory, ReferenceFile);
        var definitions = ReferenceDefinitionReader.Read(path);
        var generator = new ReferenceTrieGenerator(ReferenceFile, definitions);
        return generator.CreateClass();
    }
}
