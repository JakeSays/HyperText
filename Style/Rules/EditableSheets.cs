using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.ObjectModel;
using HyperText.Css.Rules;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// The style sheets of a document as objects that an application can change
internal sealed class EditableSheets
{
    private readonly StyleEngine _engine;

    // The files that the application already used, by address. An object stays the same as long as the engine exists.
    private readonly Dictionary<string, ExternalSheet> _externalSheets = new(StringComparer.Ordinal);

    public EditableSheets(StyleEngine engine)
    {
        _engine = engine;
    }

    // An imported style sheet is in front of the one that imports it, because its rules have less weight.
    public ImmutableArray<StyleSheet> FindAll()
    {
        var styleSheets = ImmutableArray.CreateBuilder<StyleSheet>();
        var addresses = new HashSet<string>(StringComparer.Ordinal);
        foreach (var documentSheet in _engine.FindSheets())
        {
            if (documentSheet.Sheet.BaseAddress is { } address)
            {
                AddExternal(address, documentSheet.Sheet, documentSheet.Owner, 0);
            }
            else if (StyleSheetExtensions.FindStyleSheet(documentSheet.Owner, _engine.ParserContext.Options) is { } styleSheet)
            {
                AddImports(documentSheet.Sheet, 0);
                styleSheets.Add(styleSheet);
            }
        }

        return styleSheets.DrainToImmutable();

        void AddExternal(string address, CssStyleSheet sheet, Element? element, int importDepth)
        {
            // Several elements can refer to the same file, and style sheets can import each other in a circle.
            if (!addresses.Add(address))
            {
                return;
            }

            AddImports(sheet, importDepth);
            if (!_externalSheets.TryGetValue(address, out var externalSheet))
            {
                externalSheet = CreateExternal(address, sheet.Text);
                _externalSheets.Add(address, externalSheet);
            }

            externalSheet.Source.ChangeElement(element);
            styleSheets.Add(externalSheet.StyleSheet);
        }

        void AddImports(CssStyleSheet sheet, int importDepth)
        {
            if (importDepth >= _engine.Options.MaximumImportDepth)
            {
                return;
            }

            foreach (var rule in sheet.Rules)
            {
                if (rule is CssImportRule { IsSupported: true } import
                    && StyleAddresses.Resolve(_engine.Document, import.Address) is { } address
                    && _engine.ExternalSheets.Find(address) is { } importedSheet)
                {
                    AddExternal(address, importedSheet, null, importDepth + 1);
                }
            }
        }
    }

    private ExternalSheet CreateExternal(string address, string text)
    {
        var source = new ExternalSheetSource(_engine, address);
        return new ExternalSheet(source, new StyleSheet(text, _engine.ParserContext.WithBaseAddress(address), source));
    }

    private sealed class ExternalSheet
    {
        public ExternalSheetSource Source { get; }

        public StyleSheet StyleSheet { get; }

        public ExternalSheet(ExternalSheetSource source, StyleSheet styleSheet)
        {
            Source = source;
            StyleSheet = styleSheet;
        }
    }
}
