using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.ObjectModel;

/// <summary>The declarations of a rule or of a <c>style</c> attribute.</summary>
/// <remarks>
/// <para>
/// All values have the form that browsers use: <c>RED</c> becomes <c>red</c>, and
/// <c>margin: 0 0</c> becomes <c>0px</c>. The text in the document stays as it is until the
/// application changes the value.
/// </para>
/// <para>
/// The names can be those of properties such as <c>margin-left</c>, of shorthands such as
/// <c>margin</c>, or of variables such as <c>--accent</c>. In rules such as <c>@font-face</c>, they
/// are the names of descriptors such as <c>src</c>.
/// </para>
/// </remarks>
public sealed class DeclarationBlock
{
    private readonly BlockPlace _place;

    /// <summary>
    /// The valid declarations in the order of the text. If there are several for the same property,
    /// the last one counts, unless only an earlier one is important.
    /// </summary>
    public ImmutableArray<Declaration> Declarations
    {
        get
        {
            var text = _place.Text;
            var sources = _place.FindDeclarations();
            var declarations = ImmutableArray.CreateBuilder<Declaration>(sources.Count);
            foreach (var source in sources)
            {
                declarations.Add(DeclaredValues.Describe(text, source));
            }

            return declarations.MoveToImmutable();
        }
    }

    internal DeclarationBlock(BlockPlace place)
    {
        _place = place;
    }

    /// <summary>Finds a value.</summary>
    /// <remarks>
    /// The method also finds <c>margin-left</c> if the block only contains <c>margin</c>, and
    /// <c>margin</c> if the block contains all four sides.
    /// </remarks>
    /// <param name="name">The name of a property, a shorthand, a variable or a descriptor.</param>
    /// <returns>
    /// The value, or null if the block does not define it. The result is also null for a shorthand
    /// that cannot express the values of its parts, and for a part of a shorthand that contains
    /// <c>var()</c>.
    /// </returns>
    public string? FindValue(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new DeclaredValues(_place.FindDeclarations()).FindText(name);
    }

    /// <summary>Finds out whether a value is important.</summary>
    /// <param name="name">The name of a property, a shorthand or a variable.</param>
    /// <returns>
    /// True if the block defines the value with <c>!important</c>. For a shorthand, this must be
    /// the case for all parts.
    /// </returns>
    public bool IsImportant(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new DeclaredValues(_place.FindDeclarations()).IsImportant(name);
    }

    /// <summary>
    /// Sets a value. It replaces all other declarations of the block for the same property.
    /// </summary>
    /// <param name="name">The name of a property, a shorthand, a variable or a descriptor.</param>
    /// <param name="value">The value, for example <c>1px solid red</c>.</param>
    /// <param name="isImportant">
    /// Whether the value has priority over normal ones, as with <c>!important</c>.
    /// </param>
    /// <returns>
    /// False if the property does not exist, if the value is not valid for it, or if the rule is
    /// not in a style sheet anymore. The block then stays as it is.
    /// </returns>
    public bool SetValue(string name, string value, bool isImportant = false)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(value);
        if (PropertySet.Find(name, _place.Kind) is not { } properties || InsertedText.Complete(value) is not { } usedValue)
        {
            return false;
        }

        // The word "!important" in the value itself is not possible, because the parameter would
        // contradict it.
        var usedName = CreateName(name);
        if (Parse($"{usedName}: {usedValue}") is not { IsImportant: false } || InsertedText.Contains(usedValue, CssTokenKind.Semicolon))
        {
            return false;
        }

        var declaration = Declaration.Create(usedName, usedValue, isImportant);
        if (isImportant && Parse(declaration) is not { IsImportant: true })
        {
            return false;
        }

        var editor = new DeclarationEditor(_place);
        return editor.CreateReplacement(properties, declaration, isImportant) is { } edits && _place.Change(edits, false);
    }

    /// <summary>Removes a value.</summary>
    /// <remarks>
    /// The other parts of a shorthand stay: after the removal of <c>margin-left</c> from
    /// <c>margin: 5px</c>, there are declarations for the other three sides.
    /// </remarks>
    /// <param name="name">The name of a property, a shorthand, a variable or a descriptor.</param>
    /// <returns>
    /// False if the block does not define the value, if it is a part of a shorthand with
    /// <c>var()</c>, or if the rule is not in a style sheet anymore. A rule such as
    /// <c>@property</c> also needs some of its descriptors.
    /// </returns>
    public bool RemoveValue(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (PropertySet.Find(name, _place.Kind) is not { } properties)
        {
            return false;
        }

        var editor = new DeclarationEditor(_place);
        return editor.CreateRemoval(properties) is { } edits && _place.Change(edits, editor.IsEmpty);
    }

    /// <summary>Returns all declarations as text.</summary>
    /// <returns>The text, for example <c>color: red; margin: 0px</c>.</returns>
    public override string ToString()
    {
        return string.Join("; ", Declarations);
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

    // The result is null if the text is anything else than one valid declaration for this block.
    private CssDeclarationSource? Parse(string declaration)
    {
        var sources = new List<CssDeclarationSource>();
        new CssRuleParser(declaration, _place.Context, sources).ReadDeclarations(_place.Kind);
        return sources is [{ Range.Start: 0 } source] && TextScanner.FindSpaceEnd(declaration, source.Range.End) == declaration.Length
            ? source
            : null;
    }
}
