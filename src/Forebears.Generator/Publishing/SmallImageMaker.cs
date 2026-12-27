using SkiaSharp;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Makes the smaller copies used on ordinary pages, so that they load quickly on phones. A copy is redrawn from
/// the picture alone, so it holds no hidden details. Sizes are for the longest side, in pixels.
/// </summary>
public static class SmallImageMaker
{
    /// <summary>Sharp enough for the largest size shown on ordinary pages, even on phones with dense screens.</summary>
    public const int SmallSize = 1200;

    /// <summary>For rows of photos, and for scans beside the text of their source.</summary>
    public const int ThumbnailSize = 480;

    private const int JpegQuality = 82;

    public static bool IsNeeded(int width, int height, int longestSide) => Math.Max(width, height) > longestSide;

    /// <summary>Returns a JPEG the right way up, or null if the picture cannot be read.</summary>
    public static byte[]? Make(byte[] content, int longestSide)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return null;
        }

        var scale = Math.Min(1f, (float)longestSide / Math.Max(codec.Info.Width, codec.Info.Height));

        // Large JPEGs can be read at a reduced size, which is much faster and never smaller than asked for.
        var readSize = codec.GetScaledDimensions(scale);
        if (readSize.Width < codec.Info.Width * scale || readSize.Height < codec.Info.Height * scale)
        {
            readSize = codec.Info.Size;
        }

        using var colourSpace = SKColorSpace.CreateSrgb();
        using var picture = new SKBitmap(new SKImageInfo(readSize.Width, readSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colourSpace));

        // Like a browser, this accepts a slightly damaged picture and shows the part that can be read.
        var outcome = codec.GetPixels(picture.Info, picture.GetPixels());
        if (outcome is not (SKCodecResult.Success or SKCodecResult.IncompleteInput or SKCodecResult.ErrorInInput))
        {
            return null;
        }

        var width = Math.Max(1, (int)MathF.Round(codec.Info.Width * scale));
        var height = Math.Max(1, (int)MathF.Round(codec.Info.Height * scale));
        var isSideways = codec.EncodedOrigin >= SKEncodedOrigin.LeftTop;
        var finalSize = isSideways ? new SKSizeI(height, width) : new SKSizeI(width, height);

        using var surface = SKSurface.Create(new SKImageInfo(finalSize.Width, finalSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colourSpace));
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.Concat(TurnUpright(codec.EncodedOrigin, finalSize.Width, finalSize.Height));
        using var image = SKImage.FromBitmap(picture);
        surface.Canvas.DrawImage(image, new SKRect(0, 0, width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        using var result = surface.Snapshot();
        using var jpeg = result.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return jpeg.ToArray();
    }

    /// <summary>Turns and mirrors the picture in the way its camera recorded.</summary>
    private static SKMatrix TurnUpright(SKEncodedOrigin origin, float width, float height) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, width, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, width, -1, 0, height, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, height, 0, 0, 1),
        _ => SKMatrix.Identity,
    };
}
