using System.IO;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace HyperText.Ui.Avalonia.Transfer;

// Converts pictures from the clipboard to files.
internal static class PictureEncoder
{
    // Runs in the background, because a large picture needs a while. The bitmap is not usable
    // anymore after this.
    public static Task<byte[]> Encode(Bitmap bitmap)
    {
        return Task.Run(() =>
        {
            using (bitmap)
            {
                using var content = new MemoryStream();
                bitmap.Save(content, PngBitmapEncoderOptions.Default);
                return content.ToArray();
            }
        });
    }
}
