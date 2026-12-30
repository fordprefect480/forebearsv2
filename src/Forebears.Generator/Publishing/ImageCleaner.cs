using System.Buffers.Binary;

namespace Forebears.Generator.Publishing;

/// <param name="Content">The image without its hidden details.</param>
public sealed record CleanImage(byte[] Content, int Width, int Height, string Extension);

/// <summary>
/// Removes the details that cameras and photo programs hide inside images, such as names, dates and GPS
/// positions. A JPEG or PNG keeps its picture exactly. A TIFF, BMP or GIF becomes a JPEG.
/// </summary>
public static class ImageCleaner
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
    private static readonly string[] PngChunksToKeep = ["IHDR", "PLTE", "tRNS", "gAMA", "cHRM", "sRGB", "iCCP", "pHYs", "IDAT", "IEND"];

    /// <summary>Returns null if the content is not an image that can be cleaned safely.</summary>
    public static CleanImage? Clean(byte[] content)
    {
        try
        {
            return content.AsSpan().StartsWith(PngSignature) ? CleanPng(content)
                : content is [0xff, 0xd8, ..] ? CleanJpeg(content)
                : ImageConverter.CanRead(content) ? ImageConverter.Convert(content)
                : null;
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IndexOutOfRangeException)
        {
            // The file ends too early, so it is damaged.
            return null;
        }
    }

    private static CleanImage? CleanJpeg(byte[] content)
    {
        var output = new MemoryStream();
        output.Write([0xff, 0xd8]);
        var (width, height, orientation) = (0, 0, 1);
        var position = 2;

        while (true)
        {
            if (content[position] != 0xff)
            {
                return null;
            }

            var marker = content[position + 1];
            if (marker == 0xff)
            {
                position++;
                continue;
            }

            if (marker == 0xd9)
            {
                break;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(content.AsSpan(position + 2, 2));
            var segment = content.AsSpan(position, length + 2);
            var data = segment[4..];
            position += segment.Length;

            var isFrameHeader = marker is >= 0xc0 and <= 0xcf and not (0xc4 or 0xc8 or 0xcc);
            if (isFrameHeader)
            {
                height = BinaryPrimitives.ReadUInt16BigEndian(data[1..]);
                width = BinaryPrimitives.ReadUInt16BigEndian(data[3..]);
            }

            if (marker == 0xe1 && data.StartsWith("Exif\0\0"u8))
            {
                orientation = ReadOrientation(data[6..]);
            }

            // APP0 is the basic header, APP2 holds colour profiles and APP14 says how colours are stored.
            var isApplicationData = marker is >= 0xe0 and <= 0xef;
            var isColourProfile = marker == 0xe2 && data.StartsWith("ICC_PROFILE\0"u8);
            var isAdobeColour = marker == 0xee && data.StartsWith("Adobe"u8);
            var isBasicHeader = marker == 0xe0 && data.StartsWith("JFIF\0"u8);
            var isComment = marker == 0xfe;
            if (isBasicHeader)
            {
                // This header can end with a small preview, which may show parts that were later cropped out.
                output.Write([0xff, 0xe0, 0x00, 0x10, .. data[..12], 0x00, 0x00]);
            }

            if (!isComment && (!isApplicationData || isColourProfile || isAdobeColour))
            {
                output.Write(segment);
            }

            if (marker == 0xda)
            {
                position = CopyScan(content, position, output);
            }
        }

        output.Write([0xff, 0xd9]);
        if (width == 0 || height == 0)
        {
            return null;
        }

        var cleaned = orientation == 1 ? output.ToArray() : InsertOrientation(output.ToArray(), orientation);
        var isSideways = orientation >= 5;
        return new CleanImage(cleaned, isSideways ? height : width, isSideways ? width : height, "jpg");
    }

    /// <summary>Copies compressed picture data up to the next marker, and returns that marker's position.</summary>
    private static int CopyScan(byte[] content, int start, MemoryStream output)
    {
        var position = start;
        while (content[position] != 0xff || content[position + 1] is 0x00 or (>= 0xd0 and <= 0xd7))
        {
            position++;
        }

        output.Write(content, start, position - start);
        return position;
    }

    /// <summary>Reads which way up the picture goes. Without it, many phone photos would appear on their side.</summary>
    private static int ReadOrientation(ReadOnlySpan<byte> tiff)
    {
        var isLittleEndian = tiff[0] == 'I';
        var directory = (int)ReadNumber(tiff[4..], 4);
        var entryCount = (int)ReadNumber(tiff[directory..], 2);
        for (var index = 0; index < entryCount; index++)
        {
            var entry = tiff[(directory + 2 + index * 12)..];
            if (ReadNumber(entry, 2) == 0x0112)
            {
                var orientation = (int)ReadNumber(entry[8..], 2);
                return orientation is >= 1 and <= 8 ? orientation : 1;
            }
        }

        return 1;

        uint ReadNumber(ReadOnlySpan<byte> bytes, int size) => (size, isLittleEndian) switch
        {
            (2, true) => BinaryPrimitives.ReadUInt16LittleEndian(bytes),
            (2, false) => BinaryPrimitives.ReadUInt16BigEndian(bytes),
            (_, true) => BinaryPrimitives.ReadUInt32LittleEndian(bytes),
            _ => BinaryPrimitives.ReadUInt32BigEndian(bytes),
        };
    }

    private static byte[] InsertOrientation(byte[] jpeg, int orientation)
    {
        byte[] segment =
        [
            0xff, 0xe1, 0x00, 0x22, .. "Exif\0\0"u8,
            .. "MM"u8, 0x00, 0x2a, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01, 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];
        return [.. jpeg[..2], .. segment, .. jpeg[2..]];
    }

    private static CleanImage? CleanPng(byte[] content)
    {
        var output = new MemoryStream();
        output.Write(PngSignature);
        var (width, height) = (0, 0);
        var position = PngSignature.Length;
        while (true)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(position, 4));
            var type = System.Text.Encoding.ASCII.GetString(content, position + 4, 4);
            var chunk = content.AsSpan(position, checked(length + 12));
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(chunk[8..]);
                height = BinaryPrimitives.ReadInt32BigEndian(chunk[12..]);
            }

            if (PngChunksToKeep.Contains(type))
            {
                output.Write(chunk);
            }

            if (type == "IEND")
            {
                return width > 0 && height > 0 ? new CleanImage(output.ToArray(), width, height, "png") : null;
            }

            position += chunk.Length;
        }
    }
}
