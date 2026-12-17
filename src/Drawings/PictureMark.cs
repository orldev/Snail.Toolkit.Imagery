using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>What a drawn PNG says of itself: which drawing it is of, and which picture of that drawing.</summary>
/// <remarks>
/// The file names its drawing and nothing more, so a picture handed on gives away no words; a program that keeps
/// a history finds them there by the id, <see cref="HistoryEntry.Id"/>. A program that writes the picture anew, as a JPEG or without its metadata, loses the mark.
/// </remarks>
/// <param name="Drawing">The id of the drawing.</param>
/// <param name="Number">The picture's number within it, from 1.</param>
public sealed record PictureMark(Guid Drawing, int Number)
{
    /// <summary>The keyword of the text chunk, and the zero that ends it.</summary>
    private static ReadOnlySpan<byte> Keyword => "Snail Imagery\0"u8;

    private static ReadOnlySpan<byte> Signature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static ReadOnlySpan<byte> Header => "IHDR"u8;

    private static ReadOnlySpan<byte> Text => "tEXt"u8;

    /// <summary>Where the type of a chunk begins, after its length.</summary>
    private const int TypeOffset = 4;

    /// <summary>The length and the type before the contents of a chunk.</summary>
    private const int Prefix = 8;

    /// <summary>The checksum after them.</summary>
    private const int Checksum = 4;

    private const int HeaderLength = 13;

    /// <summary>The mark of a picture; null when the file has none or is no PNG.</summary>
    /// <param name="picture">The bytes of the file.</param>
    public static PictureMark? Find(ReadOnlySpan<byte> picture)
    {
        if (!picture.StartsWith(Signature))
            return null;

        ReadOnlySpan<byte> rest = picture[Signature.Length..];

        while (rest.Length >= Prefix + Checksum)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(rest);

            if (length > rest.Length - Prefix - Checksum)
                return null;

            ReadOnlySpan<byte> contents = rest.Slice(Prefix, (int)length);

            if (rest[TypeOffset..].StartsWith(Text) && contents.StartsWith(Keyword))
                return Read(contents[Keyword.Length..]);

            rest = rest[(Prefix + contents.Length + Checksum)..];
        }

        return null;
    }

    /// <summary>A copy of a picture that carries this mark.</summary>
    /// <param name="picture">The bytes of a PNG file.</param>
    /// <exception cref="ArgumentException">The file is no PNG.</exception>
    /// <exception cref="InvalidOperationException">The <see cref="Number"/> is none of a picture, so nobody could find the mark again.</exception>
    public byte[] WriteTo(ReadOnlySpan<byte> picture)
    {
        if (Number < 1)
            throw new InvalidOperationException($"Pictures are numbered from 1, and this mark has {Number}.");

        int start = Signature.Length + Prefix + HeaderLength + Checksum;

        if (picture.Length < start || !picture.StartsWith(Signature) || !picture[(Signature.Length + TypeOffset)..].StartsWith(Header))
            throw new ArgumentException("The picture is no PNG.", nameof(picture));

        byte[] chunk = Chunk();
        byte[] marked = new byte[picture.Length + chunk.Length];

        picture[..start].CopyTo(marked);
        chunk.CopyTo(marked, start);
        picture[start..].CopyTo(marked.AsSpan(start + chunk.Length));

        return marked;
    }

    private static PictureMark? Read(ReadOnlySpan<byte> text)
    {
        int slash = text.IndexOf((byte)'/');

        if (slash < 0
            || !Guid.TryParseExact(Encoding.ASCII.GetString(text[..slash]), "D", out Guid drawing)
            || !int.TryParse(text[(slash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            || number < 1)
            return null;

        return new PictureMark(drawing, number);
    }

    private byte[] Chunk()
    {
        byte[] value = Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{Drawing:D}/{Number}"));
        int length = Keyword.Length + value.Length;
        byte[] chunk = new byte[Prefix + length + Checksum];
        Span<byte> contents = chunk.AsSpan(Prefix, length);

        BinaryPrimitives.WriteInt32BigEndian(chunk, length);
        Text.CopyTo(chunk.AsSpan(TypeOffset));
        Keyword.CopyTo(contents);
        value.CopyTo(contents[Keyword.Length..]);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(Prefix + length), ChecksumOf(chunk.AsSpan(TypeOffset, Text.Length + length)));

        return chunk;
    }

    /// <remarks>CRC-32 as PNG defines it, a bit at a time: the mark is too short for a table to be worth its place.</remarks>
    private static uint ChecksumOf(ReadOnlySpan<byte> bytes)
    {
        uint sum = uint.MaxValue;

        foreach (byte value in bytes)
        {
            sum ^= value;

            for (int bit = 0; bit < 8; bit++)
                sum = (sum & 1) == 0 ? sum >> 1 : (sum >> 1) ^ 0xEDB88320;
        }

        return ~sum;
    }
}
