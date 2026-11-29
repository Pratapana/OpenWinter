using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace OpenWinter.Content;

/// <summary>
/// Installs a release of this fork beside the running one. The running program is never written to: the new version
/// goes into a folder of its own with a copy of the saves and settings, so a failed or bad update leaves the old one
/// as it was.
/// </summary>
public static class ForkUpdate
{
    /// <summary>The largest download accepted (the release is about 80 MB).</summary>
    public const long MaxBytes = 600L * 1024 * 1024;

    const string FolderPrefix = "OpenWinter-ZH-";

    public sealed record Asset(string Tag, string Url, string Sha256, long Size);

    /// <summary>The Windows package of <paramref name="tag"/>, as make-release names it.</summary>
    public static string AssetName(string tag) => $"{FolderPrefix}{tag.TrimStart('v')}-windows-x64.zip";

    /// <summary>
    /// The package in GitHub's reply, or null if it has none with a SHA-256 to check it against. The address is built
    /// here from the tag; nothing in the reply decides where the download comes from.
    /// </summary>
    public static Asset? AssetOf(string json, bool allowDev = false)
    {
        if (ForkRelease.TagOf(json, allowDev) is not { } tag) return null;
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (var a in assets.EnumerateArray())
        {
            if (!a.TryGetProperty("name", out var n) || n.GetString() != AssetName(tag)) continue;
            string digest = a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString()! : "";
            long size = a.TryGetProperty("size", out var s) && s.TryGetInt64(out var v) ? v : 0;
            if (!digest.StartsWith("sha256:", StringComparison.Ordinal) || digest.Length != 71 || size <= 0 || size > MaxBytes) return null;
            return new Asset(tag, $"https://github.com/owenKu1010/OpenWinter/releases/download/{tag}/{AssetName(tag)}", digest[7..], size);
        }
        return null;
    }

    /// <summary>
    /// Where <paramref name="tag"/> goes: a folder beside the running one. When the running copy already sits in a
    /// version folder, the new one is its sibling, so updates don't nest.
    /// </summary>
    public static string TargetFolder(string appFolder, string tag)
    {
        var parent = Directory.GetParent(Path.TrimEndingDirectorySeparator(appFolder))
            ?? throw new IOException("The program folder has no parent folder to put the new version in.");
        if (parent.Name.StartsWith(FolderPrefix, StringComparison.OrdinalIgnoreCase) && parent.Parent != null) parent = parent.Parent;
        return Path.Combine(parent.FullName, FolderPrefix + tag.TrimStart('v'));
    }

    /// <summary>
    /// Checks the package, unpacks it and copies the saves and settings over. Returns the new program's path. Nothing
    /// is left behind unless it all worked, and an existing folder is never touched.
    /// </summary>
    public static string Install(string zip, Asset asset, string appFolder)
    {
        using (var stream = File.OpenRead(zip))
            if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The download doesn't match its SHA-256.");
        string target = TargetFolder(appFolder, asset.Tag);
        if (Directory.Exists(target) || File.Exists(target)) throw new IOException($"{target} already exists.");
        string staging = target + ".partial-" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            ZipFile.ExtractToDirectory(zip, staging); // refuses entries that would land outside the folder
            string app = Path.Combine(staging, "OpenWinter");
            if (!File.Exists(Path.Combine(app, "OpenWinter.exe"))) throw new InvalidDataException("The package has no OpenWinter.exe.");
            CopyFolder(Path.Combine(appFolder, "userdata"), Path.Combine(app, "userdata"));
            // The player's settings (a game folder, say) replace the packaged ones.
            string config = Path.Combine(appFolder, "config", "local.json");
            if (File.Exists(config))
            {
                Directory.CreateDirectory(Path.Combine(app, "config"));
                File.Copy(config, Path.Combine(app, "config", "local.json"), overwrite: true);
            }
            Directory.Move(staging, target);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); // only ever the folder made above
        }
        return Path.Combine(target, "OpenWinter", "OpenWinter.exe");
    }

    static void CopyFolder(string from, string to)
    {
        if (!Directory.Exists(from)) return;
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            // Shared read: a database the running game still holds open must not stop the update.
            using var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var copy = new FileStream(Path.Combine(to, Path.GetFileName(file)), FileMode.CreateNew, FileAccess.Write);
            source.CopyTo(copy);
        }
        foreach (var folder in Directory.EnumerateDirectories(from))
            if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) == 0) // don't follow links out of the saves
                CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
    }
}
