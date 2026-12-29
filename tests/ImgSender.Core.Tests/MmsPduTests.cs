using System.Text;
using ImgSender.Core.Messaging;

namespace ImgSender.Core.Tests;

/// <summary>Reads the encoded message back with a small independent parser.</summary>
public class MmsPduTests
{
    private static readonly byte[] Jpeg = Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7)).ToArray();

    [Fact]
    public void Headers_are_encoded_per_spec()
    {
        var pdu = MmsPdu.Encode("+18015550123", "hi", Jpeg, "T1");

        byte[] expected =
        [
            0x8C, 0x80, 0x98, .. "T1\0"u8, 0x8D, 0x92, 0x89, 0x01, 0x81,
            0x97, .. "+18015550123/TYPE=PLMN\0"u8, 0x8A, 0x80, 0x86, 0x81, 0x90, 0x81,
            0x84, 27, 0xB3, 0x8A, .. "<smil>\0"u8, 0x89, .. "application/smil\0"u8,
        ];
        Assert.Equal(expected, pdu[..expected.Length]);
    }

    [Fact]
    public void Parts_round_trip()
    {
        const string text = "RO# 1234: brake line — leaking 🔧";
        var parts = ReadParts(MmsPdu.Encode("+18015550123", text, Jpeg, "T1"));

        Assert.Equal(3, parts.Count);
        Assert.Contains("application/smil", Encoding.ASCII.GetString(parts[0].Headers));
        Assert.Equal(text, Encoding.UTF8.GetString(parts[1].Data));
        Assert.Equal([13, 0x83, 0x81, 0xEA, 0x85, .. "text.txt\0"u8], parts[1].Headers[..14]);
        Assert.Equal(Jpeg, parts[2].Data);
        Assert.Equal([12, 0x9E, 0x85, .. "photo.jpg\0"u8], parts[2].Headers[..13]);
    }

    [Fact]
    public void Empty_text_has_no_text_part()
    {
        var parts = ReadParts(MmsPdu.Encode("+18015550123", "", Jpeg, "T1"));
        Assert.Equal(2, parts.Count);
        Assert.DoesNotContain("text.txt", Encoding.UTF8.GetString(parts[0].Data));
    }

    [Fact]
    public void Overhead_allowance_covers_everything_but_photo_and_text()
    {
        var pdu = MmsPdu.Encode("+18015550123", "hello", Jpeg, Guid.NewGuid().ToString("N"));
        Assert.True(pdu.Length <= Jpeg.Length + 5 + MmsPdu.Overhead);
    }

    [Theory]
    [InlineData(0u, new byte[] { 0x00 })]
    [InlineData(127u, new byte[] { 0x7F })]
    [InlineData(128u, new byte[] { 0x81, 0x00 })]
    [InlineData(300_000u, new byte[] { 0x92, 0xA7, 0x60 })]
    public void Uintvar(uint value, byte[] expected)
    {
        var stream = new MemoryStream();
        MmsPdu.WriteUintvar(stream, value);
        Assert.Equal(expected, stream.ToArray());
    }

    private static List<(byte[] Headers, byte[] Data)> ReadParts(byte[] pdu)
    {
        byte[] marker = [0x89, .. "application/smil\0"u8];
        var pos = pdu.AsSpan().IndexOf(marker) + marker.Length;
        var parts = new List<(byte[], byte[])>();
        var count = ReadUintvar(pdu, ref pos);
        for (var i = 0; i < count; i++)
        {
            var headers = ReadUintvar(pdu, ref pos);
            var data = ReadUintvar(pdu, ref pos);
            parts.Add((pdu[pos..(pos + headers)], pdu[(pos + headers)..(pos + headers + data)]));
            pos += headers + data;
        }
        Assert.Equal(pdu.Length, pos);
        return parts;
    }

    private static int ReadUintvar(byte[] bytes, ref int pos)
    {
        var value = 0;
        byte b;
        do
        {
            b = bytes[pos++];
            value = (value << 7) | (b & 0x7F);
        } while ((b & 0x80) != 0);
        return value;
    }
}
