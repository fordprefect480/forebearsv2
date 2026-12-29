using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using SkiaSharp;

namespace Forebears.Generator.Tests;

public class SmallImageMakerTests
{
    [Theory]
    [InlineData(1200, 800, false)]
    [InlineData(1201, 800, true)]
    [InlineData(800, 1201, true)]
    public void Only_large_images_need_a_copy(int width, int height, bool expected) =>
        Assert.Equal(expected, SmallImageMaker.IsNeeded(width, height, 1200));

    /// <summary>Checks where the red corner lands for every rotation a camera can record.</summary>
    [Theory]
    [InlineData(1, "top left")]
    [InlineData(2, "top right")]
    [InlineData(3, "bottom right")]
    [InlineData(4, "bottom left")]
    [InlineData(5, "top left")]
    [InlineData(6, "top right")]
    [InlineData(7, "bottom right")]
    [InlineData(8, "bottom left")]
    public void Copies_are_small_upright_and_without_hidden_details(int orientation, string expectedCorner)
    {
        var original = AddExif(DrawWithRedTopLeftCorner(3000, 2000, SKEncodedImageFormat.Jpeg), orientation);

        var small = SmallImageMaker.Make(original, 1200)!;

        using var codec = SKCodec.Create(new MemoryStream(small));
        using var picture = SKBitmap.Decode(small);
        Assert.Equal(orientation >= 5 ? (800, 1200) : (1200, 800), (picture.Width, picture.Height));
        Assert.Equal(SKEncodedOrigin.TopLeft, codec.EncodedOrigin);
        Assert.Equal(expectedCorner, FindRedCorner(picture));
        Assert.Equal(-1, small.AsSpan().IndexOf("Exif"u8));
    }

    /// <summary>Keeps the quarter with the red corner, wherever the camera's rotation puts it.</summary>
    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(3, 0.75, 0.75)]
    [InlineData(6, 0.75, 0)]
    [InlineData(8, 0, 0.75)]
    public void Crops_are_measured_on_the_upright_picture(int orientation, double left, double top)
    {
        var original = AddExif(DrawWithRedTopLeftCorner(3000, 2000, SKEncodedImageFormat.Jpeg), orientation);

        using var picture = SKBitmap.Decode(SmallImageMaker.Make(original, 1200, new PhotoCrop(left, top, left + 0.25, top + 0.25)));

        Assert.Equal(orientation >= 5 ? (500, 750) : (750, 500), (picture.Width, picture.Height));
        Assert.All(new[] { (20, 20), (picture.Width - 20, picture.Height - 20) }, point => Assert.True(picture.GetPixel(point.Item1, point.Item2).Red > 200));
    }

    [Fact]
    public void Large_crops_are_made_smaller()
    {
        var crop = new PhotoCrop(0, 0, 0.5, 1);
        using var picture = SKBitmap.Decode(SmallImageMaker.Make(DrawWithRedTopLeftCorner(4000, 3000, SKEncodedImageFormat.Jpeg), 1200, crop));

        Assert.Equal((800, 1200), (picture.Width, picture.Height));
        Assert.Equal((800, 1200), SmallImageMaker.FindSize(4000, 3000, 1200, crop));
    }

    [Fact]
    public void Png_scans_become_small_jpegs()
    {
        var small = SmallImageMaker.Make(DrawWithRedTopLeftCorner(1500, 3000, SKEncodedImageFormat.Png), 1200)!;

        using var picture = SKBitmap.Decode(small);
        Assert.Equal([0xff, 0xd8], small[..2]);
        Assert.Equal((600, 1200), (picture.Width, picture.Height));
        Assert.Equal("top left", FindRedCorner(picture));
    }

    [Fact]
    public void Unreadable_images_give_no_copy() => Assert.Null(SmallImageMaker.Make("not a picture"u8.ToArray(), 1200));

    [Fact]
    public void Slightly_damaged_images_still_give_a_copy()
    {
        var original = DrawWithRedTopLeftCorner(3000, 2000, SKEncodedImageFormat.Jpeg);

        Assert.NotNull(SmallImageMaker.Make(original[..^(original.Length / 4)], 1200));
    }

    private static byte[] DrawWithRedTopLeftCorner(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Blue);
        using var red = new SKPaint { Color = SKColors.Red };
        canvas.DrawRect(0, 0, width / 4, height / 4, red);
        canvas.Flush();
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    private static byte[] AddExif(byte[] jpeg, int orientation) =>
    [
        .. jpeg[..2],
        0xff, 0xe1, 0x00, 0x22, .. "Exif\0\0"u8, .. "MM"u8, 0x00, 0x2a, 0x00, 0x00, 0x00, 0x08,
        0x00, 0x01, 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, (byte)orientation, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00,
        .. jpeg[2..],
    ];

    private static string FindRedCorner(SKBitmap picture)
    {
        var (right, bottom) = (picture.Width - 20, picture.Height - 20);
        var corners = new Dictionary<string, SKColor>
        {
            ["top left"] = picture.GetPixel(20, 20),
            ["top right"] = picture.GetPixel(right, 20),
            ["bottom left"] = picture.GetPixel(20, bottom),
            ["bottom right"] = picture.GetPixel(right, bottom),
        };
        return corners.Single(corner => corner.Value.Red > 200).Key;
    }
}
