using EyeGotchu;
using SkiaSharp;
using Xunit;

public class PictureTests
{
    // A phone photo: stored lying down, with the note "turn 90° clockwise". Once turned, its right side is the bottom.
    public static byte[] SidewaysPhoto()
    {
        using var bitmap = new SKBitmap(1200, 900);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.SkyBlue);
            canvas.DrawRect(700, 0, 500, 900, new SKPaint { Color = SKColors.ForestGreen });
            canvas.DrawCircle(480, 450, 110, new SKPaint { Color = SKColors.Gold });
        }
        var jpeg = bitmap.Encode(SKEncodedImageFormat.Jpeg, 95).ToArray();
        byte[] exif = [0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. "MM"u8, 0, 42, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }

    [Fact] public void A_phone_photo_comes_out_square_and_upright()
    {
        using var made = SKBitmap.Decode(Picture.Square(new MemoryStream(SidewaysPhoto())));
        Assert.Equal((Picture.Side, Picture.Side), (made.Width, made.Height));
        var (top, bottom) = (made.GetPixel(420, 20), made.GetPixel(420, 820));
        Assert.True(top.Blue > 200, $"sky at the top, got {top}");
        Assert.True(bottom.Green > 100 && bottom.Blue < 80, $"grass at the bottom, got {bottom}");
    }

    [Fact] public void Something_else_is_refused() => Assert.Null(Picture.Square(new MemoryStream([1, 2, 3])));
}
