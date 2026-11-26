using System.IO.Compression;
using System.Security.Cryptography;
using OpenWinter.Content;
using Xunit;

namespace OpenWinter.Tests;

public sealed class ForkUpdateTests : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("ow-update-test-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    string Write(string relative, string text)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    (string Zip, ForkUpdate.Asset Asset) Package(params string[] entries)
    {
        var zip = Path.Combine(_root, Guid.NewGuid().ToString("N") + ".zip");
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            foreach (var name in entries)
            {
                using var w = new StreamWriter(z.CreateEntry(name).Open());
                w.Write(name.EndsWith("local.json") ? "packaged" : "new");
            }
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip)));
        return (zip, new ForkUpdate.Asset("v0.2.0-zh.3", "", hash, new FileInfo(zip).Length));
    }

    string OldApp()
    {
        Write("game/OpenWinter-ZH-0.2.0-zh.2/OpenWinter/OpenWinter.exe", "old");
        Write("game/OpenWinter-ZH-0.2.0-zh.2/OpenWinter/userdata/saves/001/savegame.sav", "my save");
        Write("game/OpenWinter-ZH-0.2.0-zh.2/OpenWinter/config/local.json", "mine");
        return Path.Combine(_root, "game", "OpenWinter-ZH-0.2.0-zh.2", "OpenWinter");
    }

    [Fact]
    public void InstallsBesideTheOldVersionWithItsSavesAndSettings()
    {
        var old = OldApp();
        var (zip, asset) = Package("OpenWinter/OpenWinter.exe", "OpenWinter/config/local.json");
        var exe = ForkUpdate.Install(zip, asset, old + Path.DirectorySeparatorChar);

        var app = Path.Combine(_root, "game", "OpenWinter-ZH-0.2.0-zh.3", "OpenWinter"); // a sibling, not nested
        Assert.Equal(Path.Combine(app, "OpenWinter.exe"), exe);
        Assert.Equal("my save", File.ReadAllText(Path.Combine(app, "userdata", "saves", "001", "savegame.sav")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(app, "config", "local.json")));
        Assert.Equal("old", File.ReadAllText(Path.Combine(old, "OpenWinter.exe")));
    }

    [Fact]
    public void LeavesNothingBehindWhenThePackageIsWrong()
    {
        var old = OldApp();
        var (zip, asset) = Package("OpenWinter/OpenWinter.exe");
        Assert.Throws<InvalidDataException>(() => ForkUpdate.Install(zip, asset with { Sha256 = new string('0', 64) }, old));
        var (empty, emptyAsset) = Package("OpenWinter/readme.txt");
        Assert.Throws<InvalidDataException>(() => ForkUpdate.Install(empty, emptyAsset, old));
        var (escaping, escapingAsset) = Package("OpenWinter/OpenWinter.exe", "../../escaped.txt");
        Assert.Throws<IOException>(() => ForkUpdate.Install(escaping, escapingAsset, old));

        Assert.Equal(["OpenWinter-ZH-0.2.0-zh.2"], Directory.GetDirectories(Path.Combine(_root, "game")).Select(Path.GetFileName));
        Assert.False(File.Exists(Path.Combine(_root, "escaped.txt")));
    }

    [Fact]
    public void NeverWritesIntoAFolderThatExists()
    {
        var old = OldApp();
        var keep = Write("game/OpenWinter-ZH-0.2.0-zh.3/keep.txt", "keep");
        var (zip, asset) = Package("OpenWinter/OpenWinter.exe");
        Assert.Throws<IOException>(() => ForkUpdate.Install(zip, asset, old));
        Assert.Equal("keep", File.ReadAllText(keep));
    }

    [Fact]
    public void TakesTheAddressFromTheTagAndNeedsADigest()
    {
        string hash = new('a', 64);
        string Reply(string digest) => $$"""{"tag_name":"v0.2.0-zh.3","assets":[{"name":"OpenWinter-ZH-0.2.0-zh.3-windows-x64.zip","size":5,{{digest}}"browser_download_url":"https://example.invalid/x.zip"}]}""";
        var asset = ForkUpdate.AssetOf(Reply($"\"digest\":\"sha256:{hash}\","));
        Assert.Equal("https://github.com/owenKu1010/OpenWinter/releases/download/v0.2.0-zh.3/OpenWinter-ZH-0.2.0-zh.3-windows-x64.zip", asset!.Url);
        Assert.Equal(hash, asset.Sha256);
        Assert.Null(ForkUpdate.AssetOf(Reply("")));
        Assert.Null(ForkUpdate.AssetOf("""{"tag_name":"v0.2.0-zh.3","assets":[]}"""));
    }
}
