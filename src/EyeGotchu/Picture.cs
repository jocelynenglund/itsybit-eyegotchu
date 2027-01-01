using SkiaSharp;

namespace EyeGotchu;

/// <summary>Turns any picture into the square the porthole needs: upright, cropped to the middle, not huge.</summary>
public static class Picture
{
    public const int Side = 840;

    /// <summary>PNG bytes, or null when the file isn't a picture we can read.</summary>
    public static byte[]? Square(Stream file)
    {
        using var data = SKData.Create(file);
        using var codec = data is null ? null : SKCodec.Create(data);
        using var source = codec is null ? null : SKBitmap.Decode(codec);
        if (source is null || source.Width == 0 || source.Height == 0) return null;

        using var target = new SKBitmap(Side, Side);
        using var canvas = new SKCanvas(target);
        var scale = Side / (float)Math.Min(source.Width, source.Height);
        canvas.Translate(Side / 2f, Side / 2f);
        // Phones save the photo as the sensor saw it, plus a note on how to turn it.
        var (turn, mirror) = codec!.EncodedOrigin switch
        {
            SKEncodedOrigin.TopRight => (0, true),
            SKEncodedOrigin.BottomRight => (180, false),
            SKEncodedOrigin.BottomLeft => (180, true),
            SKEncodedOrigin.LeftTop => (270, true),
            SKEncodedOrigin.RightTop => (90, false),
            SKEncodedOrigin.RightBottom => (90, true),
            SKEncodedOrigin.LeftBottom => (270, false),
            _ => (0, false),
        };
        canvas.RotateDegrees(turn);
        canvas.Scale(mirror ? -scale : scale, scale);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        canvas.Flush();
        using var png = target.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
