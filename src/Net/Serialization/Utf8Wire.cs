using System.Text;
using T1InvRec.Data.Text;

namespace T1InvRec.Net.Serialization;

/// <summary>
///     Length-prefixed UTF-8 strings for lockstep / replay. Same layout as
///     <see cref="BinaryWriter.Write(string)"/> with <see cref="Encoding.UTF8"/>:
///     7-bit encoded byte count, then raw UTF-8 (no BOM, no ANSI/ASCII).
/// </summary>
public static class Utf8Wire {
    public static void Write(BinaryWriter writer, string? text) {
        var bytes = Utf8Text.Utf8.GetBytes(Utf8Text.Sanitize(text));
        if (bytes.Length > Utf8Text.WireMaxUtf8Bytes) {
            var clipped = Utf8Text.ClipUtf8Bytes(Utf8Text.Sanitize(text), Utf8Text.WireMaxUtf8Bytes);
            bytes = Utf8Text.Utf8.GetBytes(clipped);
        }

        writer.Write7BitEncodedInt(bytes.Length);
        writer.Write(bytes);
    }

    public static string Read(BinaryReader reader) {
        var n = reader.Read7BitEncodedInt();
        if (n < 0 || n > Utf8Text.WireMaxUtf8Bytes) {
            throw new InvalidDataException("UTF-8 string length is out of range.");
        }

        if (n == 0) {
            return "";
        }

        var bytes = reader.ReadBytes(n);
        if (bytes.Length != n) {
            throw new EndOfStreamException("Truncated UTF-8 string.");
        }

        return Utf8Text.Sanitize(Utf8Text.Utf8.GetString(bytes));
    }
}
