using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using HyperText.Editing.Commands;
using HyperText.Ui.Avalonia.Editor;

namespace HyperText.TestApp.Editor;

// Inserts a picture from a file, or changes the selected one.
internal sealed class PictureForm : FlyoutForm
{
    private const double MaximumSize = 10_000;

    private readonly HtmlEditor _editor;
    private readonly TextBox _description;
    private readonly NumericUpDown _width;
    private readonly NumericUpDown _height;
    private readonly Button _applyButton;

    public PictureForm(HtmlEditor editor)
    {
        _editor = editor;
        _description = AddField("Description", Apply);
        _width = CreateNumber("Width", MaximumSize);
        _height = CreateNumber("Height", MaximumSize);
        AddRow(_width, _height);
        _applyButton = CreateButton("Change picture", Apply);
        AddRow(CreateButton("Insert file…", async () => await Insert()), _applyButton);
    }

    protected override void Update()
    {
        var picture = _editor.State?.Image;
        _description.Text = picture?.AlternativeText ?? "";
        _width.Value = (decimal?)picture?.Width;
        _height.Value = (decimal?)picture?.Height;
        _width.IsEnabled = picture is not null;
        _height.IsEnabled = picture is not null;
        _applyButton.IsEnabled = picture is not null;
    }

    private void Apply()
    {
        if (_editor.State?.Image is not { } picture)
        {
            return;
        }

        Hide();
        if (_description.Text != picture.AlternativeText)
        {
            _editor.Execute(EditCommands.SetAlternativeText(_description.Text ?? ""));
        }

        var width = (double?)_width.Value;
        var height = (double?)_height.Value;
        if (width != picture.Width || height != picture.Height)
        {
            _editor.Execute(EditCommands.SetImageSize(width, height));
        }

        _editor.Focus();
    }

    private async Task Insert()
    {
        // The form disappears together with its field when the other window opens.
        var description = _description.Text;
        var window = TopLevel.GetTopLevel(_editor)!;
        Hide();
        var options = new FilePickerOpenOptions { Title = "Insert pictures", AllowMultiple = true, FileTypeFilter = [FilePickerFileTypes.ImageAll] };
        foreach (var file in await window.StorageProvider.OpenFilePickerAsync(options))
        {
            await using var stream = await file.OpenReadAsync();
            using var content = new MemoryStream();
            await stream.CopyToAsync(content);
            await _editor.InsertImage(content.ToArray(), file.Name, description);
        }

        _editor.Focus();
    }
}
