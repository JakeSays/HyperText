using System.Collections.Immutable;
using HyperText.Css.Changes;
using HyperText.Dom;

namespace HyperText.Css.ObjectModel;

/// <summary>A style sheet whose rules an application can read and change.</summary>
/// <remarks>
/// <para>
/// There are three ways to get one: the property <c>StyleSheet</c> of a <c>&lt;style&gt;</c>
/// element, the method <c>FindStyleSheets</c> of the classes for styles and rendering, and
/// <see cref="CssStyleSheetParser" /> for a text of the application.
/// </para>
/// <para>
/// Each change only affects a small part of the text. Comments, the format and rules that the
/// parser does not understand stay as they are. In a document, the new text is directly in the
/// <c>&lt;style&gt;</c> element, so it is also there when the application saves the document. If
/// the application changes the text of the element instead, the rules follow that.
/// </para>
/// <para>Like the document, a style sheet is for a single thread.</para>
/// </remarks>
public sealed class StyleSheet : RuleContainer
{
    private readonly SheetEditor _editor;

    /// <summary>
    /// The URI of the file, or null for a <c>&lt;style&gt;</c> element and for a text of the
    /// application.
    /// </summary>
    public string? Uri => _editor.Uri;

    /// <summary>
    /// The <c>&lt;style&gt;</c> element that contains the style sheet, or the <c>&lt;link&gt;</c>
    /// element that refers to it. It is null for a style sheet that another one imports, and for a
    /// text of the application.
    /// </summary>
    public Element? OwnerElement => _editor.Element;

    private protected override bool CanContainRules => true;

    internal StyleSheet(SheetEditor editor)
    {
        _editor = editor;
    }

    /// <summary>Returns the text of the style sheet with all changes.</summary>
    /// <returns>The CSS.</returns>
    public override string ToString()
    {
        Refresh();
        return _editor.OriginalText;
    }

    internal override StyleSheet FindStyleSheet()
    {
        return this;
    }

    internal override void Refresh()
    {
        if (_editor.Refresh())
        {
            UpdateRules(_editor.Rules, 0, null, null);
        }
    }

    // Changes a rule directly in this style sheet, or something in it. The result is false if the
    // change is not possible.
    internal bool ChangeRule(StyleSheetRule rule, TextEdits edits, StructureChange change)
    {
        return ApplyChange(_editor.ChangeRule(Rules.IndexOf(rule), edits, change));
    }

    private protected override ImmutableArray<ParsedRule> FindChildren()
    {
        return _editor.Rules;
    }

    private protected override bool Insert(int index, string text)
    {
        return ApplyChange(_editor.InsertRule(index, text));
    }

    private protected override bool Remove(int index)
    {
        return ApplyChange(_editor.RemoveRule(index));
    }

    private bool ApplyChange(SheetChange? result)
    {
        if (result is not { } change)
        {
            return false;
        }

        // The rules must be up to date before observers of the document get the new text.
        UpdateRules(change.ParsedRules, change.Start, null, change.Structure);
        _editor.UpdateSource();
        return true;
    }
}
