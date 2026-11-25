using System.Text;
using OpenWinter.Aurora;
using OpenWinter.Aurora.Formats;
using Xunit;

public class MixedTextTests
{
    static readonly Encoding T = Text.Windows1252;

    [Fact]
    public void Utf8ChineseDecodes()
    {
        var bytes = Encoding.UTF8.GetBytes("俄拉萨沃之预言者 (Prophet)");
        Assert.Equal("俄拉萨沃之预言者 (Prophet)", T.GetString(bytes));
    }

    [Fact]
    public void Cp1252StillDecodes()
    {
        var bytes = new byte[] { (byte)'C', 0xE9, (byte)'s', (byte)'a', (byte)'r', 0x20, 0x93, (byte)'q', 0x94, 0x20, 0x80 };
        Assert.Equal("César “q” €", T.GetString(bytes));
    }

    [Fact]
    public void ColourTokenBytesStayRaw()
    {
        // <c + C3 A9 00 + > would be "é" as UTF-8; inside a token it must stay three Windows-1252 characters.
        var bytes = new List<byte> { (byte)'<', (byte)'c', 0xC3, 0xA9, 0x00, (byte)'>' };
        bytes.AddRange(Encoding.UTF8.GetBytes("中文</c>"));
        var s = T.GetString(bytes.ToArray());
        Assert.Equal("<cÃ©\0>中文</c>", s);
    }

    [Theory]
    [InlineData("plain ascii")]
    [InlineData("César “q” €")]
    [InlineData("转位者 Elocater")]
    [InlineData("<cþ\u0001\u0001>红色</c>")]
    public void RoundTrips(string s) => Assert.Equal(s, T.GetString(T.GetBytes(s)));

    [Theory]
    [InlineData(10, GffType.Byte)]
    [InlineData(255, GffType.Byte)]
    [InlineData(256, GffType.Word)]
    [InlineData(506, GffType.Word)]
    public void RowIdsBeyond255SurviveAGffRoundTrip(int row, GffType expected)
    {
        var s = new GffStruct().SetRowId("LvlStatClass", row);
        var back = Gff.Read(Gff.Write(s, "BIC "));
        Assert.Equal(row, back.GetInt("LvlStatClass"));
        Assert.Equal(expected, back.Field("LvlStatClass")!.Type);
    }

    [Fact]
    public void ChineseStringsSurviveAGffRoundTrip()
    {
        var s = new GffStruct().SetString("FirstName", "转位者").SetString("LastName", "César");
        var back = Gff.Read(Gff.Write(s, "BIC "));
        Assert.Equal("转位者", back.GetString("FirstName"));
        Assert.Equal("César", back.GetString("LastName"));
    }

    [Fact]
    public void Cp1252TextKeepsItsBytes()
    {
        var bytes = new byte[] { (byte)'C', 0xE9, (byte)'s', 0x93, 0x80 };
        Assert.Equal(bytes, T.GetBytes(T.GetString(bytes)));
    }
}
