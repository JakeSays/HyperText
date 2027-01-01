using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Style;
using HyperText.Style.Values;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Common.Viewer;

// Choosing files and colors
internal sealed partial class ViewerController
{
    // Whether the dialog box for files is open. Some systems let the user go on in the window in
    // the meantime.
    private bool _isChoosingFiles;

    private ColorPopup? _colorPopup;

    // The document is still working on the click, so the choice has to come later.
    public void OpenPicker(InputElement field)
    {
        switch (field.FieldKind)
        {
            case FieldKind.File:
                _ = ChooseFiles(field);
                break;
            case FieldKind.Color:
                OpenColors(field);
                break;
            default:
                throw new ArgumentException("The field does not have a dialog box.", nameof(field));
        }
    }

    public void ApplyFiles(InputElement field, ImmutableArray<HostFile> files)
    {
        UseField(() =>
        {
            if (files.IsEmpty)
            {
                field.ReportCanceledChoice();
            }
            else
            {
                field.ChooseFilesByUser(files);
            }
        });
    }

    // The suggestions of the message, in the form for the value of the field
    private static ImmutableArray<string> FindSuggestedColors(InputElement field)
    {
        var colors = ImmutableArray.CreateBuilder<string>();
        if (field.DataList is { } list)
        {
            foreach (var element in list.Options)
            {
                if (element is OptionElement { IsActuallyDisabled: false } option && FieldColors.Find(option.Value) is not null)
                {
                    colors.Add(FieldColors.Format(field, option.Value));
                }
            }
        }

        return colors.DrainToImmutable();
    }

    private async Task ChooseFiles(InputElement field)
    {
        if (_isChoosingFiles || LoadedDocument is not { } loadedDocument || !Host.IsInWindow)
        {
            return;
        }

        _isChoosingFiles = true;
        try
        {
            var files = await Host.ChooseFiles(field, FieldLabels, loadedDocument.Lifetime);
            if (LoadedDocument == loadedDocument && CanUseField(field))
            {
                ApplyFiles(field, files);
            }
        }
        catch (OperationCanceledException)
        {
            // The control displays another message now.
        }
        finally
        {
            _isChoosingFiles = false;
        }
    }

    private void OpenColors(InputElement field)
    {
        _colorPopup?.Close();
        if (FindStopBounds(new StyleTarget(field)) is not { } bounds)
        {
            return;
        }

        var initialValue = field.Value;
        var popup = new ColorPopup(initialValue, field.AllowsTransparency, FindSuggestedColors(field), FieldLabels);
        popup.ValueChanged += (_, _) => UseField(() =>
        {
            field.ChangeValueByUser(popup.Value);
            field.ReportInputByUser();
        });
        popup.Closed += (_, _) =>
        {
            if (_colorPopup != popup)
            {
                return;
            }

            _colorPopup = null;
            Host.Focus(false);
            if (field.Value != initialValue)
            {
                UseField(field.ReportCompleteInput);
            }
        };
        _colorPopup = popup;
        _popupField = field;
        Host.OpenColors(popup, bounds);
    }

    private void CloseColors()
    {
        var popup = _colorPopup;
        _colorPopup = null;
        popup?.Close();
    }
}
