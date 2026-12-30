using Forebears.Generator.Model;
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

    /// <summary>The size of a copy of the picture, or of part of it. It is never larger than the original.</summary>
    public static (int Width, int Height) FindSize(int width, int height, int longestSide, PhotoCrop? crop = null)
    {
        var (partWidth, partHeight) = FindPartSize(width, height, crop);
        var scale = FindScale(partWidth, partHeight, longestSide);
        return (Math.Max(1, (int)Math.Round(partWidth * scale)), Math.Max(1, (int)Math.Round(partHeight * scale)));
    }

    private static (double Width, double Height) FindPartSize(int width, int height, PhotoCrop? crop) =>
        crop is null ? (width, height) : (width * (crop.Right - crop.Left), height * (crop.Bottom - crop.Top));

    private static double FindScale(double width, double height, int longestSide) => Math.Min(1, longestSide / Math.Max(width, height));

    /// <summary>Returns a JPEG the right way up, or null if the picture cannot be read.</summary>
    /// <param name="crop">The part to keep, or null for the whole picture.</param>
    public static byte[]? Make(byte[] content, int longestSide, PhotoCrop? crop = null)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return null;
        }

        var isSideways = codec.EncodedOrigin >= SKEncodedOrigin.LeftTop;
        var (uprightWidth, uprightHeight) = isSideways ? (codec.Info.Height, codec.Info.Width) : (codec.Info.Width, codec.Info.Height);
        var (partWidth, partHeight) = FindPartSize(uprightWidth, uprightHeight, crop);
        var scale = (float)FindScale(partWidth, partHeight, longestSide);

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
        var wholeSize = isSideways ? new SKSizeI(height, width) : new SKSizeI(width, height);
        var finalSize = FindSize(uprightWidth, uprightHeight, longestSide, crop);

        using var surface = SKSurface.Create(new SKImageInfo(finalSize.Width, finalSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colourSpace));
        surface.Canvas.Clear(SKColors.White);
        if (crop is not null)
        {
            surface.Canvas.Translate(-(float)(crop.Left * wholeSize.Width), -(float)(crop.Top * wholeSize.Height));
        }

        surface.Canvas.Concat(TurnUpright(codec.EncodedOrigin, wholeSize.Width, wholeSize.Height));
        using var image = SKImage.FromBitmap(picture);
        surface.Canvas.DrawImage(image, new SKRect(0, 0, width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        using var result = surface.Snapshot();
        using var jpeg = result.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return jpeg.ToArray();
    }

    /// <summary>Turns and mirrors the picture in the way its camera recorded.</summary>
    internal static SKMatrix TurnUpright(SKEncodedOrigin origin, float width, float height) => origin switch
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
