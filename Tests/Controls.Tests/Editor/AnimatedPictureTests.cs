using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using HyperText.Painting.Tests.Images;
using Xunit;

namespace HyperText.Controls.Tests.Editor;

public sealed class AnimatedPictureTests
{
    private const int FrameTime = 30;
    private const int Size = 40;

    // A point inside of the picture
    private const int X = 25;
    private const int Y = 25;

    // A normal click selects the picture, so only a click with the Shift key can stop it.
    [Theory]
    [InlineData("{0}")]
    [InlineData("<a href='https://a.example/'>{0}</a>")]
    public Task ShiftClickStopsPicture(string markup)
    {
        var file = new GifBuilder(Size, Size, 0).Add(1, FrameTime).Add(3, FrameTime).Build();
        var picture = $"<img src='data:image/gif;base64,{Convert.ToBase64String(file)}' style='display: block'>";
        return EditorWindow.Run(markup.Replace("{0}", picture, StringComparison.Ordinal), static async window =>
        {
            const int FrameCount = 2;
            Assert.Equal(FrameCount, (await CollectColors(window)).Count);
            window.Click(X, Y, KeyModifiers.Shift);
            Assert.Single(await CollectColors(window));
            Assert.False(window.Editor.HasSelection);
            window.Click(X, Y, KeyModifiers.Shift);
            Assert.Equal(FrameCount, (await CollectColors(window)).Count);
        });
    }

    // The colors of the picture during the next frames
    private static async Task<HashSet<Color>> CollectColors(EditorWindow window)
    {
        const int FrameCount = 10;
        var colors = new HashSet<Color>();
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < FrameCount * FrameTime)
        {
            window.Update();
            colors.Add(window.FindPixel(X, Y));
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        return colors;
    }
}
