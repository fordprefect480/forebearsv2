using BitMiracle.LibTiff.Classic;
using SkiaSharp;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Turns TIFF, BMP and GIF images into JPEGs, because browsers cannot show TIFFs and the others are large or old.
/// The JPEG is redrawn from the picture alone, so it holds no hidden details. Only the first page or frame is used.
/// </summary>
public static class ImageConverter
{
    /// <summary>Higher than for the smaller copies, because this takes the place of the original.</summary>
    private const int JpegQuality = 92;

    /// <summary>A damaged file can claim any size, and this is far larger than any scan.</summary>
    private const long MostPixels = 250_000_000;

    static ImageConverter() => Tiff.SetErrorHandler(new SilentErrorHandler());

    public static bool CanRead(ReadOnlySpan<byte> content) => IsTiff(content) || content.StartsWith("BM"u8) || content.StartsWith("GIF8"u8);

    /// <summary>Returns null if the picture cannot be read.</summary>
    public static CleanImage? Convert(byte[] content)
    {
        using var picture = IsTiff(content) ? ReadTiff(content) : ReadOther(content);
        if (picture is null)
        {
            return null;
        }

        using var image = SKImage.FromBitmap(picture);
        using var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return new CleanImage(jpeg.ToArray(), picture.Width, picture.Height, "jpg");
    }

    private static bool IsTiff(ReadOnlySpan<byte> content) => content.StartsWith("II*\0"u8) || content.StartsWith("MM\0*"u8);

    private static SKBitmap? ReadOther(byte[] content)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > MostPixels)
        {
            return null;
        }

        using var colourSpace = SKColorSpace.CreateSrgb();
        using var stored = new SKBitmap(new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colourSpace));
        return codec.GetPixels(stored.Info, stored.GetPixels()) == SKCodecResult.Success ? Draw(stored, SKEncodedOrigin.TopLeft) : null;
    }

    private static SKBitmap? ReadTiff(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var tiff = Tiff.ClientOpen("image", "r", stream, new TiffStream());
        if (tiff is null
            || tiff.GetField(TiffTag.IMAGEWIDTH) is not [var widthField, ..]
            || tiff.GetField(TiffTag.IMAGELENGTH) is not [var heightField, ..])
        {
            return null;
        }

        var (width, height) = (widthField.ToInt(), heightField.ToInt());
        if (width <= 0 || height <= 0 || (long)width * height > MostPixels)
        {
            return null;
        }

        // Asking for the picture the way it is stored leaves all the turning to Draw.
        var orientation = tiff.GetFieldDefaulted(TiffTag.ORIENTATION) is [var field, ..] && field.ToInt() is >= 1 and <= 8 and var value ? value : 1;
        var pixels = new int[width * height];
        if (!tiff.ReadRGBAImageOriented(width, height, pixels, (Orientation)orientation, stopOnError: true))
        {
            return null;
        }

        using var colourSpace = ReadColourSpace(tiff);
        using var stored = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul, colourSpace));
        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, stored.GetPixels(), pixels.Length);
        return Draw(stored, (SKEncodedOrigin)orientation);
    }

    /// <summary>Scanners and photo programs often record which colours they meant. Without it, a scan can look dull.</summary>
    private static SKColorSpace ReadColourSpace(Tiff tiff) =>
        (tiff.GetField(TiffTag.ICCPROFILE) is [_, var profile, ..] ? SKColorSpace.CreateIcc(profile.ToByteArray()) : null) ?? SKColorSpace.CreateSrgb();

    /// <summary>Draws the picture the right way up, on white because a JPEG cannot be see-through.</summary>
    private static SKBitmap Draw(SKBitmap stored, SKEncodedOrigin origin)
    {
        var isSideways = origin >= SKEncodedOrigin.LeftTop;
        var (width, height) = isSideways ? (stored.Height, stored.Width) : (stored.Width, stored.Height);
        using var colourSpace = SKColorSpace.CreateSrgb();
        var picture = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque, colourSpace));
        using var canvas = new SKCanvas(picture);
        canvas.Clear(SKColors.White);
        canvas.Concat(SmallImageMaker.TurnUpright(origin, width, height));
        using var image = SKImage.FromBitmap(stored);
        canvas.DrawImage(image, 0, 0, SKSamplingOptions.Default);
        return picture;
    }

    /// <summary>Scans often have harmless extra labels, which would otherwise fill the screen with warnings.</summary>
    private sealed class SilentErrorHandler : TiffErrorHandler
    {
        public override void WarningHandler(Tiff tif, string method, string format, params object[] args)
        {
        }

        public override void WarningHandlerExt(Tiff tif, object clientData, string method, string format, params object[] args)
        {
        }

        public override void ErrorHandler(Tiff tif, string method, string format, params object[] args)
        {
        }

        public override void ErrorHandlerExt(Tiff tif, object clientData, string method, string format, params object[] args)
        {
        }
    }
}
