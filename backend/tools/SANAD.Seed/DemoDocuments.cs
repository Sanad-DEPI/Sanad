using System.Text;

namespace SANAD.Seed;

/// <summary>
/// Small generated DEMO files that pass DocumentService content checks:
/// PDF starts with %PDF, PNG starts with the PNG signature. Each file is
/// marked "DEMO" and carries the document type and a fictional label.
/// </summary>
public static class DemoDocuments
{
    public static (string FileName, byte[] Bytes, string ContentType) For(string documentType, string label)
    {
        return documentType switch
        {
            "ID" => ("demo-id.png", Png(label), "image/png"),
            "BirthCert" => ("demo-birthcert.pdf", Pdf(label), "application/pdf"),
            "Income" => ("demo-income.pdf", Pdf(label), "application/pdf"),
            "Medical" => ("demo-medical.png", Png(label), "image/png"),
            "Housing" => ("demo-housing.png", Png(label), "image/png"),
            _ => ("demo-document.pdf", Pdf(label), "application/pdf"),
        };
    }

    private static byte[] Pdf(string label)
    {
        var text =
            "%PDF-1.4\n" +
            "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n" +
            "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n" +
            "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] " +
            $"/Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >> endobj\n" +
            $"4 0 obj << /Length {StreamLength(label)} >> stream\n" +
            "BT /F1 18 Tf 72 720 Td (SANAD DEMO DOCUMENT) Tj ET\n" +
            $"BT /F1 12 Tf 72 690 Td ({Escape(label)}) Tj ET\n" +
            "BT /F1 12 Tf 72 660 Td (DEMO - not a real document) Tj ET\n" +
            "endstream endobj\n" +
            "5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n" +
            "trailer << /Root 1 0 R >>\n%%EOF\n";
        return Encoding.ASCII.GetBytes(text);
    }

    private static int StreamLength(string label) =>
        ("BT /F1 18 Tf 72 720 Td (SANAD DEMO DOCUMENT) Tj ET\n" +
         $"BT /F1 12 Tf 72 690 Td ({Escape(label)}) Tj ET\n" +
         "BT /F1 12 Tf 72 660 Td (DEMO - not a real document) Tj ET\n").Length;

    private static byte[] Png(string label)
    {
        // Minimal valid PNG: signature + IHDR + IDAT (raw scanlines) + IEND.
        using var ms = new MemoryStream();
        ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var ihdr = new byte[13];
        ihdr[3] = 64; // width 64
        ihdr[7] = 64; // height 64
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 2;  // truecolor
        WriteChunk(ms, "IHDR", ihdr);

        using var raw = new MemoryStream();
        for (var y = 0; y < 64; y++)
        {
            raw.WriteByte(0); // filter none
            for (var x = 0; x < 64; x++)
            {
                raw.Write([220, 230, 240]);
            }
        }

        WriteChunk(ms, "IDAT", raw.ToArray());
        // tEXt chunk carries the DEMO marking for humans opening the file.
        var textBytes = Encoding.Latin1.GetBytes($"Comment\0SANAD DEMO - {label}");
        WriteChunk(ms, "tEXt", textBytes);
        WriteChunk(ms, "IEND", []);
        return ms.ToArray();
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        var header = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header, data.Length);
        stream.Write(header);
        stream.Write(Encoding.ASCII.GetBytes(type));
        stream.Write(data);
        var crcInput = new byte[type.Length + data.Length];
        Encoding.ASCII.GetBytes(type).CopyTo(crcInput, 0);
        data.CopyTo(crcInput, type.Length);
        var crc = Crc32.Compute(crcInput);
        var crcBytes = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        stream.Write(crcBytes);
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("(", "\\(", StringComparison.Ordinal)
             .Replace(")", "\\)", StringComparison.Ordinal);
}

internal static class Crc32
{
    private static readonly uint[] Table = BuildTable();

    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            var c = i;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[i] = c;
        }

        return table;
    }

    public static uint Compute(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }
}
