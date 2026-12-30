using System.Text;
using BitMiracle.LibTiff.Classic;
using Forebears.Generator.Publishing;
using SkiaSharp;

namespace Forebears.Generator.Tests;

public class ImageConverterTests
{
    /// <summary>The stored picture is 40 by 20 with a red top left corner. Each orientation puts that corner somewhere else.</summary>
    [Theory]
    [InlineData(1, 40, 20, 2, 2)]
    [InlineData(2, 40, 20, 37, 2)]
    [InlineData(3, 40, 20, 37, 17)]
    [InlineData(4, 40, 20, 2, 17)]
    [InlineData(5, 20, 40, 2, 2)]
    [InlineData(6, 20, 40, 17, 2)]
    [InlineData(7, 20, 40, 17, 37)]
    [InlineData(8, 20, 40, 2, 37)]
    public void Tiffs_become_upright_jpegs(int orientation, int width, int height, int redX, int redY)
    {
        var image = ImageCleaner.Clean(MakeTiff(orientation, Compression.LZW))!;

        Assert.Equal((width, height, "jpg"), (image.Width, image.Height, image.Extension));
        using var picture = SKBitmap.Decode(image.Content);
        Assert.Equal((width, height), (picture.Width, picture.Height));
        AssertColour(SKColors.Red, picture.GetPixel(redX, redY));
        AssertColour(SKColors.Blue, picture.GetPixel(width - 1 - redX, height - 1 - redY));
    }

    [Theory]
    [InlineData(Compression.NONE)]
    [InlineData(Compression.LZW)]
    [InlineData(Compression.ADOBE_DEFLATE)]
    public void Tiffs_lose_their_hidden_details(Compression compression)
    {
        var original = MakeTiff(1, compression);
        Assert.Contains("Zoe Quick", Encoding.Latin1.GetString(original));

        Assert.DoesNotContain("Zoe Quick", Encoding.Latin1.GetString(ImageCleaner.Clean(original)!.Content));
    }

    [Fact]
    public void See_through_parts_become_white()
    {
        using var picture = SKBitmap.Decode(ImageCleaner.Clean(MakeTiff(1, Compression.LZW, isSeeThrough: true))!.Content);

        AssertColour(SKColors.White, picture.GetPixel(30, 15));
        AssertColour(SKColors.Red, picture.GetPixel(2, 2));
    }

    [Fact]
    public void Bmps_and_gifs_become_jpegs()
    {
        // One blue pixel each.
        byte[] bmp = [.. "BM"u8, 58, 0, 0, 0, 0, 0, 0, 0, 54, 0, 0, 0, 40, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 24, 0, .. new byte[24], 255, 0, 0, 0];
        byte[] gif = [.. "GIF89a"u8, 1, 0, 1, 0, 0x80, 0, 0, 0, 0, 255, 0, 0, 0, 0x2c, 0, 0, 0, 0, 1, 0, 1, 0, 0, 2, 2, 0x44, 1, 0, 0x3b];

        foreach (var original in new[] { bmp, gif })
        {
            var image = ImageCleaner.Clean(original)!;
            Assert.Equal((1, 1, "jpg"), (image.Width, image.Height, image.Extension));
            using var picture = SKBitmap.Decode(image.Content);
            AssertColour(SKColors.Blue, picture.GetPixel(0, 0));
        }
    }

    [Fact]
    public void Damaged_images_are_left_out()
    {
        var tiff = MakeTiff(1, Compression.LZW);

        Assert.Null(ImageCleaner.Clean(tiff[..20]));
        Assert.Null(ImageCleaner.Clean("II*\0 nothing more"u8.ToArray()));
        Assert.Null(ImageCleaner.Clean("BM, the initials of Beth Moss"u8.ToArray()));
    }

    private static byte[] MakeTiff(int orientation, Compression compression, bool isSeeThrough = false)
    {
        const int width = 40;
        const int height = 20;
        var samples = isSeeThrough ? 4 : 3;
        using var stream = new MemoryStream();
        using (var tiff = Tiff.ClientOpen("image", "w", stream, new KeepOpenStream()))
        {
            tiff.SetField(TiffTag.IMAGEWIDTH, width);
            tiff.SetField(TiffTag.IMAGELENGTH, height);
            tiff.SetField(TiffTag.BITSPERSAMPLE, 8);
            tiff.SetField(TiffTag.SAMPLESPERPIXEL, samples);
            tiff.SetField(TiffTag.PHOTOMETRIC, Photometric.RGB);
            tiff.SetField(TiffTag.PLANARCONFIG, PlanarConfig.CONTIG);
            tiff.SetField(TiffTag.ROWSPERSTRIP, height);
            tiff.SetField(TiffTag.COMPRESSION, compression);
            tiff.SetField(TiffTag.ORIENTATION, (Orientation)orientation);
            tiff.SetField(TiffTag.ARTIST, "Zoe Quick");
            if (isSeeThrough)
            {
                tiff.SetField(TiffTag.EXTRASAMPLES, 1, new[] { (short)ExtraSample.UNASSALPHA });
            }

            for (var y = 0; y < height; y++)
            {
                var row = new byte[width * samples];
                for (var x = 0; x < width; x++)
                {
                    var isCorner = x < width / 2 && y < height / 2;
                    row[x * samples + (isCorner ? 0 : 2)] = 255;
                    if (isSeeThrough)
                    {
                        row[x * samples + 3] = (byte)(isCorner ? 255 : 0);
                    }
                }

                tiff.WriteScanline(row, y);
            }
        }

        return stream.ToArray();
    }

    private static void AssertColour(SKColor expected, SKColor actual) => Assert.True(
        Math.Abs(expected.Red - actual.Red) < 12 && Math.Abs(expected.Green - actual.Green) < 12 && Math.Abs(expected.Blue - actual.Blue) < 12,
        $"Expected {expected}, but was {actual}.");

    private sealed class KeepOpenStream : TiffStream
    {
        public override void Close(object clientData)
        {
        }
    }
}
