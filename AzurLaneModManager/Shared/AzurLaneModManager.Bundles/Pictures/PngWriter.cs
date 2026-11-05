using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;
using System.Text;

namespace AzurLaneModManager.Bundles.Pictures;

/// <summary>
/// Writes a <see cref="UnityPicture"/> as a PNG file, with its transparency: 8-bit RGBA, each row filtered against the
/// row above it, compressed with .NET's own zlib (several times faster than a managed encoder at a painting's size, and
/// smaller).
/// </summary>
public sealed class PngWriter
{
    private const byte BitDepth = 8;
    private const byte RedGreenBlueAlphaColorType = 6;
    private const byte UpFilter = 2;
    private const int BytesPerPixel = 4;

    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    public void Write(UnityPicture picture, Stream stream)
    {
        stream.Write(Signature);
        WriteChunk(stream, "IHDR", HeaderOf(picture));
        WriteChunk(stream, "IDAT", CompressRows(picture));
        WriteChunk(stream, "IEND", []);
    }

    private static byte[] HeaderOf(UnityPicture picture)
    {
        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, picture.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), picture.Height);
        header[8] = BitDepth;
        header[9] = RedGreenBlueAlphaColorType;
        return header;
    }

    // Each row starts with its filter byte; the Up filter stores each byte's difference to the byte above it, which
    // compresses a painting's smooth areas and empty margins well.
    private static byte[] CompressRows(UnityPicture picture)
    {
        int stride = picture.Width * BytesPerPixel;
        byte[] filteredRow = new byte[stride + 1];
        filteredRow[0] = UpFilter;
        byte[] rowAbove = new byte[stride];
        using MemoryStream compressed = new MemoryStream();
        using (ZLibStream zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (int y = 0; y < picture.Height; y++)
            {
                ReadOnlySpan<byte> row = picture.Pixels.AsSpan(y * stride, stride);
                for (int index = 0; index < stride; index++)
                    filteredRow[index + 1] = (byte)(row[index] - rowAbove[index]);

                row.CopyTo(rowAbove);
                zlib.Write(filteredRow);
            }
        }

        return compressed.ToArray();
    }

    // Length, type, data, and the CRC of type and data.
    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        byte[] typeBytes = Encoding.ASCII.GetBytes(type);
        Crc32 crc = new Crc32();
        crc.Append(typeBytes);
        crc.Append(data);

        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        stream.Write(number);
        stream.Write(typeBytes);
        stream.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, crc.GetCurrentHashAsUInt32());
        stream.Write(number);
    }
}
