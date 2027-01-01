using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using HyperText.Css.ObjectModel;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Changes;

// Finds the smallest change of the text that sets or removes a value. Comments, the format and
// everything that the parser does not understand stay.
internal sealed class DeclarationEditor
{
    // The shorthands that can replace parts of others, those with the most parts first. A shorthand
    // with a single part is only another name for it.
    private static readonly ImmutableArray<CssPropertyId> PartialShorthands = FindPartialShorthands();

    private readonly BlockPlace _place;
    private readonly string _text;
    private readonly CssSourceRange _range;
    private readonly List<CssDeclarationSource> _declarations;
    private readonly TextEdits _edits = new();

    // The end of the removed text at the start of the block, or null if the first declaration stays
    private int? _removedStartEnd;

    // Whether the block does not have declarations after the change.
    private bool _isEmpty;

    public DeclarationEditor(BlockPlace place)
    {
        _place = place;
        _text = place.Text;
        _range = place.Range;
        _declarations = place.FindDeclarations();
    }

    // The result is false if the block stays as it is, because the value is not valid or cannot
    // replace the others.
    public bool SetValue(string name, string value, bool isImportant)
    {
        if (PropertySet.Find(name, _place.Kind) is not { } properties || InsertedText.Complete(value) is not { } usedValue)
        {
            return false;
        }

        // The word "!important" in the value itself is not possible, because the parameter would
        // contradict it.
        var usedName = CreateName(name);
        if (_place.Parser.ParseDeclaration($"{usedName}: {usedValue}", _place.Kind) is not { IsImportant: false }
            || InsertedText.Contains(usedValue, CssTokenKind.Semicolon))
        {
            return false;
        }

        var declaration = Declaration.Create(usedName, usedValue, isImportant);
        if (isImportant && _place.Parser.ParseDeclaration(declaration, _place.Kind) is not { IsImportant: true })
        {
            return false;
        }

        return CreateReplacement(properties, declaration, isImportant) is { } edits && _place.Change(edits, false);
    }

    // The result is false if the block does not contain the value, or if a declaration cannot be
    // divided.
    public bool RemoveValue(string name)
    {
        return PropertySet.Find(name, _place.Kind) is { } properties
            && CreateRemoval(properties) is { } edits
            && _place.Change(edits, _isEmpty);
    }

    private static string CreateName(string name)
    {
        if (!CssIdentifierRules.IsCustomProperty(name))
        {
            return CssCharacters.ToLowercase(name);
        }

        var output = new StringBuilder();
        CssTextFormat.AppendIdentifier(output, name);
        return output.ToString();
    }

    // Sets the properties with a new declaration. The result is null if an important declaration
    // has priority and cannot be divided.
    private TextEdits? CreateReplacement(PropertySet properties, string declaration, bool isImportant)
    {
        // The new declaration replaces the last one that sets the same properties, unless a later
        // one would have priority over it.
        CssDeclarationSource? replaced = null;
        foreach (var source in _declarations)
        {
            if (properties.ContainsAll(source))
            {
                replaced = source;
            }
            else if (properties.ContainsAny(source) || properties.DependsOnOrder(source))
            {
                replaced = null;
            }
        }

        foreach (var source in _declarations)
        {
            if (properties.ContainsAll(source))
            {
                if (source != replaced)
                {
                    Remove(source);
                }
            }
            else if (source.IsImportant && !isImportant && properties.ContainsAny(source) && !Divide(source, properties))
            {
                return null;
            }
        }

        if (replaced is not null)
        {
            _edits.Replace(FindContent(replaced), declaration);
        }
        else if (_declarations.Count > 0)
        {
            Append(_declarations[^1], declaration);
        }
        else
        {
            AddFirst(declaration);
        }

        return _edits;
    }

    // The result is null if the block does not contain the properties, or if a declaration cannot
    // be divided.
    private TextEdits? CreateRemoval(PropertySet properties)
    {
        var removedCount = 0;
        var isDivided = false;
        foreach (var source in _declarations)
        {
            if (properties.ContainsAll(source))
            {
                Remove(source);
                removedCount++;
            }
            else if (properties.ContainsAny(source))
            {
                if (!Divide(source, properties))
                {
                    return null;
                }

                isDivided = true;
            }
        }

        _isEmpty = removedCount == _declarations.Count;
        return removedCount > 0 || isDivided
            ? _edits
            : null;
    }

    private static ImmutableArray<CssPropertyId> FindPartialShorthands()
    {
        var shorthands = new List<CssPropertyId>();
        for (var i = (int)CssProperties.FirstShorthand; i < CssProperties.Count; i++)
        {
            var shorthand = (CssPropertyId)i;
            if (CssProperties.GetLonghands(shorthand).Length > 1 && !CssProperties.GetName(shorthand).StartsWith('-'))
            {
                shorthands.Add(shorthand);
            }
        }

        return [.. shorthands.OrderByDescending(static shorthand => CssProperties.GetLonghands(shorthand).Length)];
    }

    // From the name to the end of the value. White space, comments and the semicolon after it do
    // not count.
    private CssSourceRange FindContent(CssDeclarationSource source)
    {
        return new CssSourceRange(source.Range.Start, TextScanner.FindContentEnd(_text, source.Range));
    }

    private void Remove(CssDeclarationSource source)
    {
        var content = FindContent(source);
        var end = TextScanner.FindSemicolonEnd(_text, content.End) ?? content.End;
        var start = int.Max(_range.Start, TextScanner.FindSpaceStart(_text, content.Start));
        if (start == content.Start || content.Start == _removedStartEnd)
        {
            // The next declaration then is the first one in the block, where the author does not
            // use any space.
            start = content.Start;
            end = TextScanner.FindSpaceEnd(_text, end);
            _removedStartEnd = end;
        }

        _edits.Remove(new CssSourceRange(start, end));
    }

    // Replaces a shorthand by declarations for those of its parts that stay.
    private bool Divide(CssDeclarationSource source, PropertySet removedProperties)
    {
        var values = new DeclaredValues([source]);
        var properties = new List<CssPropertyId>();
        foreach (var declaration in source.Properties)
        {
            // A value with "var()" only fits the complete shorthand, and "all" would need several
            // hundred declarations.
            if (declaration.Property is CssPropertyId.All || declaration.Value is CssPendingValue or CssSystemFontValue)
            {
                return false;
            }

            if (!removedProperties.Contains(declaration))
            {
                properties.Add(declaration.Property);
            }
        }

        var texts = new List<string>();
        foreach (var shorthand in PartialShorthands)
        {
            var parts = CssProperties.GetLonghands(shorthand);
            if (parts.Length <= properties.Count && parts.All(properties.Contains) && values.FindText(shorthand) is { } value)
            {
                texts.Add(Declaration.Create(CssProperties.GetName(shorthand), value, source.IsImportant));
                properties.RemoveAll(parts.Contains);
            }
        }

        foreach (var property in properties)
        {
            texts.Add(Declaration.Create(CssProperties.GetName(property), values.FindText(property)!, source.IsImportant));
        }

        var space = TextScanner.GetSpaceBefore(_text, source.Range.Start) is { Length: > 0 } usedSpace
            ? usedSpace
            : " ";
        _edits.Replace(FindContent(source), string.Join($";{space}", texts));
        return true;
    }

    private void Append(CssDeclarationSource last, string declaration)
    {
        var space = TextScanner.GetSpaceBefore(_text, last.Range.Start);
        if (space.Length == 0)
        {
            space = _place.UsualSpace;
        }

        var end = FindContent(last).End;
        if (TextScanner.FindSemicolonEnd(_text, end) is { } semicolonEnd)
        {
            _edits.Insert(semicolonEnd, $"{space}{declaration};");
        }
        else
        {
            _edits.Insert(end, $";{space}{declaration}");
        }
    }

    private void AddFirst(string declaration)
    {
        if (_place.IsWholeBlock && TextScanner.IsBlank(_text, _range))
        {
            var separator = TextScanner.HasLineBreak(_text[_range.Start.._range.End])
                ? ";"
                : "";
            _edits.Replace(_range, _place.CreateContent($"{declaration}{separator}"));
            return;
        }

        // Something else follows, such as a rule or a declaration with an error.
        var space = _text[_range.Start..TextScanner.FindSpaceEnd(_text, _range.Start)];
        var nextSpace = space.Length == 0
            ? " "
            : "";
        _edits.Insert(_range.Start, $"{space}{declaration};{nextSpace}");
    }
}
