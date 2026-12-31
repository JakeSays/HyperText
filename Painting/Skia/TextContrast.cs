using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Changes the strength of letters to that in Chrome. Skia makes the soft edges of letters stronger
// or weaker, depending on the brightness of the text. Chrome on Linux uses settings that nearly
// leave the edges as they are, and Chrome on Windows twice the contrast, but SkiaSharp does not
// have access to these settings. With SkiaSharp alone, dark text would be much thinner.
//
// Skia finds the brightness of a gradient from the average of its colors, even if some of them are
// never visible. So the text gets a gradient that only shows the color of the text, with a second
// color far outside. The average is always one for which the edges hardly change.
internal sealed class TextContrast : IDisposable
{
    // The averages for dark and for light channels of a color. Skia distinguishes eight levels, and
    // these are in the middle of two of them. Their curves are the closest ones to those of Chrome.
    private const float DarkAverage = 0.44f;
    private const float LightAverage = 0.5647f;
    private const float LightChannel = 0.75f;

    // On Windows, only the three darkest levels need another curve.
    private const float UnchangedChannel = 0.375f;

    // A place that is outside of all pages
    private const float Outside = 1e8f;

    private readonly Dictionary<PaintColor, SKShader> _shaders = [];
    private readonly SKColorSpace _colorSpace;

    // Whether the correction is necessary. On macOS, Chrome uses the settings of the system.
    public static bool IsNecessary => OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

    public TextContrast(SKColorSpace colorSpace)
    {
        _colorSpace = colorSpace;
    }

    // The transparency comes from the color of the paint, so the shader does not have any. The
    // result is null if the color does not need a correction.
    public SKShader? GetShader(PaintColor textColor)
    {
        var color = textColor.WithAlpha(1);
        if (_shaders.TryGetValue(color, out var shader))
        {
            return shader;
        }

        var channels = Vector3.Clamp(color.Channels, Vector3.Zero, Vector3.One);
        var other = new Vector3(FindOther(channels.X), FindOther(channels.Y), FindOther(channels.Z));
        if (other == channels)
        {
            return null;
        }

        shader = SKShader.CreateLinearGradient(
            new SKPoint(Outside, 0),
            new SKPoint(2 * Outside, 0),
            [color.ToSkia(), new PaintColor(other, 1).ToSkia()],
            _colorSpace,
            [0, 1],
            SKShaderTileMode.Clamp);
        _shaders.Add(color, shader);
        return shader;
    }

    public void Dispose()
    {
        foreach (var shader in _shaders.Values)
        {
            shader.Dispose();
        }

        _shaders.Clear();
    }

    private static float FindOther(float channel)
    {
        if (OperatingSystem.IsWindows() && channel >= UnchangedChannel)
        {
            return channel;
        }

        var average = channel < LightChannel
            ? DarkAverage
            : LightAverage;
        return float.Clamp((2 * average) - channel, 0, 1);
    }
}
