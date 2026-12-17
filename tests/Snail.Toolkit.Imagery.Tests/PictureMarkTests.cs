using System.Buffers.Binary;
using System.Text;
using Snail.Toolkit.Imagery.Drawings;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What a drawn file says of itself, and files that say something else.</summary>
public sealed class PictureMarkTests
{
    /// <summary>One transparent pixel.</summary>
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private static readonly PictureMark Mark = new(Guid.Parse("0193b1f0-0000-7000-8000-000000000001"), 3);

    /// <summary>The place of the mark: after the signature and the header.</summary>
    private const int Place = 33;

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(int.MaxValue)]
    public void Write_IntoAPicture_IsFoundAndChangesNothingElse(int number)
    {
        PictureMark mark = Mark with { Number = number };
        byte[] marked = mark.WriteTo(Png);
        int length = marked.Length - Png.Length;
        byte[] unmarked = [.. marked[..Place], .. marked[(Place + length)..]];

        Assert.Equal(mark, PictureMark.Find(marked));
        Assert.Equal(Png, unmarked);
    }

    /// <summary>The checksum of the chunk that ends every PNG is known, so the same sum over ours has to hold too.</summary>
    [Fact]
    public void Write_IntoAPicture_EndsTheChunkWithTheChecksumOfPng()
    {
        byte[] marked = Mark.WriteTo(Png);
        int length = BinaryPrimitives.ReadInt32BigEndian(marked.AsSpan(Place));
        ReadOnlySpan<byte> summed = marked.AsSpan(Place + 4, 4 + length);

        Assert.Equal(0xAE426082, SumOf("IEND"u8));
        Assert.Equal(SumOf(summed), BinaryPrimitives.ReadUInt32BigEndian(marked.AsSpan(Place + 8 + length)));
    }

    [Fact]
    public void Find_InAPictureWithoutOne_IsNull() => Assert.Null(PictureMark.Find(Png));

    /// <summary>A file cut off by a broken download ends in the middle of a chunk.</summary>
    [Fact]
    public void Find_InAFileCutAnywhere_NeverThrows()
    {
        byte[] marked = Mark.WriteTo(Png);

        for (int length = 0; length < marked.Length; length++)
            Assert.True(PictureMark.Find(marked.AsSpan(0, length)) is null || length > Place);
    }

    [Theory]
    [InlineData(0xFFFFFFFF)]
    [InlineData(0x7FFFFFFF)]
    [InlineData(0x80000000)]
    public void Find_WhereAChunkClaimsMoreThanTheFileHas_IsNull(uint length)
    {
        byte[] marked = Mark.WriteTo(Png);
        BinaryPrimitives.WriteUInt32BigEndian(marked.AsSpan(8), length);

        Assert.Null(PictureMark.Find(marked));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("0193b1f0-0000-7000-8000-000000000001")]
    [InlineData("0193b1f0-0000-7000-8000-000000000001/-1")]
    [InlineData("0193b1f0-0000-7000-8000-000000000001/0")]
    [InlineData("0193b1f0-0000-7000-8000-000000000001/99999999999")]
    [InlineData("somebody else's words/1")]
    public void Find_OfTextThatIsNoMark_IsNull(string text)
    {
        byte[] value = Encoding.ASCII.GetBytes($"Snail Imagery\0{text}");
        byte[] chunk = new byte[12 + value.Length];
        BinaryPrimitives.WriteInt32BigEndian(chunk, value.Length);
        "tEXt"u8.CopyTo(chunk.AsSpan(4));
        value.CopyTo(chunk, 8);

        Assert.Null(PictureMark.Find([.. Png[..Place], .. chunk, .. Png[Place..]]));
    }

    /// <summary>Written, such a mark would never be found again.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Write_OfANumberNoPictureHas_Throws(int number) =>
        Assert.Throws<InvalidOperationException>(() => (Mark with { Number = number }).WriteTo(Png));

    [Theory]
    [InlineData("")]
    [InlineData("no picture at all, only words that go on long enough")]
    public void Write_IntoWhatIsNoPng_Throws(string text) =>
        Assert.Throws<ArgumentException>(() => Mark.WriteTo(Encoding.ASCII.GetBytes(text)));

    private static uint SumOf(ReadOnlySpan<byte> bytes)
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
