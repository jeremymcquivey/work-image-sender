using System.Text;

namespace ImgSender.Core.Messaging;

/// <summary>
/// Encodes an MMS "send request" (OMA-TS-MMS-ENC, WAP-230-WSP). Android will transmit an MMS
/// for any app, but expects the app to supply the encoded message.
/// </summary>
public static class MmsPdu
{
    /// <summary>Generous allowance for everything in the message besides the photo and the text.</summary>
    public const int Overhead = 2048;

    public static byte[] Encode(string phoneNumber, string text, byte[] jpeg, string transactionId)
    {
        var pdu = new MemoryStream();
        pdu.Write([0x8C, 0x80]);             // X-Mms-Message-Type: m-send-req
        pdu.WriteByte(0x98);                 // X-Mms-Transaction-Id
        WriteString(pdu, transactionId);
        pdu.Write([0x8D, 0x92]);             // X-Mms-MMS-Version: 1.2
        pdu.Write([0x89, 0x01, 0x81]);       // From: filled in by the carrier
        pdu.WriteByte(0x97);                 // To
        WriteString(pdu, phoneNumber + "/TYPE=PLMN");
        pdu.Write([0x8A, 0x80]);             // X-Mms-Message-Class: personal
        pdu.Write([0x86, 0x81]);             // X-Mms-Delivery-Report: no
        pdu.Write([0x90, 0x81]);             // X-Mms-Read-Report: no

        pdu.WriteByte(0x84);                 // Content-Type; must be the last header
        var type = new MemoryStream();
        type.WriteByte(0xB3);                // application/vnd.wap.multipart.related
        type.WriteByte(0x8A);                // start parameter
        WriteString(type, "<smil>");
        type.WriteByte(0x89);                // type parameter
        WriteString(type, "application/smil");
        WriteValueLength(pdu, (int)type.Length);
        type.WriteTo(pdu);

        var hasText = text.Length > 0;
        WriteUintvar(pdu, hasText ? 3u : 2u);
        WritePart(pdu, SmilType(), "smil", "smil.xml", Encoding.UTF8.GetBytes(Smil(hasText)));
        if (hasText)
            WritePart(pdu, [0x83, 0x81, 0xEA], "text", "text.txt", Encoding.UTF8.GetBytes(text)); // text/plain; charset=utf-8
        WritePart(pdu, [0x9E], "photo", "photo.jpg", jpeg);                                       // image/jpeg
        return pdu.ToArray();
    }

    private static string Smil(bool hasText) =>
        "<smil><head><layout><root-layout/>" +
        "<region id=\"Image\" top=\"0\" left=\"0\" height=\"80%\" width=\"100%\" fit=\"meet\"/>" +
        "<region id=\"Text\" top=\"80%\" left=\"0\" height=\"20%\" width=\"100%\" fit=\"scroll\"/>" +
        "</layout></head><body><par dur=\"5000ms\"><img src=\"photo.jpg\" region=\"Image\"/>" +
        (hasText ? "<text src=\"text.txt\" region=\"Text\"/>" : "") +
        "</par></body></smil>";

    private static byte[] SmilType()
    {
        var value = new MemoryStream();
        WriteString(value, "application/smil");
        return value.ToArray();
    }

    private static void WritePart(Stream pdu, byte[] contentType, string id, string fileName, byte[] data)
    {
        // Content-Type value, with the file name as its "name" parameter.
        var value = new MemoryStream();
        value.Write(contentType);
        value.WriteByte(0x85);
        WriteString(value, fileName);

        var headers = new MemoryStream();
        WriteValueLength(headers, (int)value.Length);
        value.WriteTo(headers);
        headers.WriteByte(0xC0);             // Content-ID, a quoted string: opening quote only
        WriteString(headers, $"\"<{id}>");
        headers.WriteByte(0x8E);             // Content-Location
        WriteString(headers, fileName);

        WriteUintvar(pdu, (uint)headers.Length);
        WriteUintvar(pdu, (uint)data.Length);
        headers.WriteTo(pdu);
        pdu.Write(data);
    }

    private static void WriteString(Stream stream, string ascii)
    {
        stream.Write(Encoding.ASCII.GetBytes(ascii));
        stream.WriteByte(0);
    }

    private static void WriteValueLength(Stream stream, int length)
    {
        if (length <= 30)
        {
            stream.WriteByte((byte)length);
            return;
        }

        stream.WriteByte(31);
        WriteUintvar(stream, (uint)length);
    }

    /// <summary>Big-endian, 7 bits per byte, high bit set on all but the last.</summary>
    internal static void WriteUintvar(Stream stream, uint value)
    {
        for (var shift = 28; shift > 0; shift -= 7)
            if (value >> shift != 0)
                stream.WriteByte((byte)(0x80 | ((value >> shift) & 0x7F)));
        stream.WriteByte((byte)(value & 0x7F));
    }
}
