using System.Text;

namespace OpenWinter.Aurora;

/// <summary>Text encodings used by Aurora data.</summary>
public static class Text
{
    /// <summary>
    /// The encoding of strings in Aurora files and compiled scripts. Historically Windows-1252; translated
    /// content (e.g. Chinese TLKs, modules and scripts) stores UTF-8 in the same byte strings. See <see cref="MixedText"/>.
    /// </summary>
    public static Encoding Windows1252 => Bin.Text;
}

/// <summary>
/// Windows-1252 with UTF-8 runs. Decoding: every well-formed UTF-8 multi-byte sequence becomes its character,
/// every other byte is read as Windows-1252, and the three raw bytes of a colour token (&lt;cRGB&gt;) are always
/// Windows-1252. Encoding: characters Windows-1252 can hold are written as one byte (so all existing data round-trips
/// byte for byte); anything else is written as UTF-8.
/// </summary>
public sealed class MixedText : Encoding
{
    static readonly char[] Decode1252 = new char[256];
    static readonly Dictionary<char, byte> Encode1252 = new();

    static MixedText()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var cp = Encoding.GetEncoding(1252);
        var one = new byte[1];
        for (int b = 0; b < 256; b++)
        {
            one[0] = (byte)b;
            char c = cp.GetString(one)[0];
            Decode1252[b] = c;
            if (b >= 0x80) Encode1252.TryAdd(c, (byte)b);
        }
    }

    public override string EncodingName => "Windows-1252 with UTF-8";

    // ---- decoding ----

    /// <summary>Length of a well-formed UTF-8 multi-byte sequence starting at i, or 0.</summary>
    static int Utf8Length(byte[] b, int i, int end)
    {
        byte lead = b[i];
        int n = lead >= 0xF0 && lead <= 0xF4 ? 4 : lead >= 0xE0 ? (lead <= 0xEF ? 3 : 0) : lead >= 0xC2 && lead <= 0xDF ? 2 : 0;
        if (n == 0 || i + n > end) return 0;
        for (int k = 1; k < n; k++) if ((b[i + k] & 0xC0) != 0x80) return 0;
        // Reject overlongs, surrogates and > U+10FFFF.
        if (n == 3 && ((lead == 0xE0 && b[i + 1] < 0xA0) || (lead == 0xED && b[i + 1] >= 0xA0))) return 0;
        if (n == 4 && ((lead == 0xF0 && b[i + 1] < 0x90) || (lead == 0xF4 && b[i + 1] >= 0x90))) return 0;
        return n;
    }

    static bool ColourToken(byte[] b, int i, int end) =>
        i + 5 < end && b[i] == (byte)'<' && (b[i + 1] == (byte)'c' || b[i + 1] == (byte)'C') && b[i + 5] == (byte)'>';

    int Walk(byte[] bytes, int index, int count, char[]? chars, int charIndex)
    {
        int end = index + count, o = charIndex;
        for (int i = index; i < end;)
        {
            if (ColourToken(bytes, i, end))
            {
                for (int k = 0; k < 6; k++) { if (chars != null) chars[o] = Decode1252[bytes[i + k]]; o++; }
                i += 6;
                continue;
            }
            byte b = bytes[i];
            if (b < 0x80) { if (chars != null) chars[o] = (char)b; o++; i++; continue; }
            int n = Utf8Length(bytes, i, end);
            if (n == 0) { if (chars != null) chars[o] = Decode1252[b]; o++; i++; continue; }
            if (chars != null) o += UTF8.GetChars(bytes, i, n, chars, o); else o += UTF8.GetCharCount(bytes, i, n);
            i += n;
        }
        return o - charIndex;
    }

    public override int GetCharCount(byte[] bytes, int index, int count) => Walk(bytes, index, count, null, 0);
    public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex) => Walk(bytes, byteIndex, byteCount, chars, charIndex);
    public override int GetMaxCharCount(int byteCount) => byteCount;

    // ---- encoding ----

    int Emit(char[] chars, int index, int count, byte[]? bytes, int byteIndex)
    {
        int end = index + count, o = byteIndex;
        Span<byte> tmp = stackalloc byte[4];
        for (int i = index; i < end; i++)
        {
            char c = chars[i];
            if (c < 0x80) { if (bytes != null) bytes[o] = (byte)c; o++; continue; }
            if (Encode1252.TryGetValue(c, out var one)) { if (bytes != null) bytes[o] = one; o++; continue; }
            int n;
            if (char.IsHighSurrogate(c) && i + 1 < end && char.IsLowSurrogate(chars[i + 1]))
            {
                n = new Rune(c, chars[i + 1]).EncodeToUtf8(tmp);
                i++;
            }
            else n = Rune.TryCreate(c, out var r) ? r.EncodeToUtf8(tmp) : 0;
            if (n == 0) { tmp[0] = (byte)'?'; n = 1; }
            if (bytes != null) tmp[..n].CopyTo(bytes.AsSpan(o));
            o += n;
        }
        return o - byteIndex;
    }

    public override int GetByteCount(char[] chars, int index, int count) => Emit(chars, index, count, null, 0);
    public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex) => Emit(chars, charIndex, charCount, bytes, byteIndex);
    public override int GetMaxByteCount(int charCount) => charCount * 3 + 3;

    /// <summary>True when every character of <paramref name="s"/> fits in Windows-1252 (one byte each).</summary>
    public static bool Fits1252(string s)
    {
        foreach (var c in s) if (c >= 0x80 && !Encode1252.ContainsKey(c)) return false;
        return true;
    }
}
