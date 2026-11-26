using System.Text.Json;
using System.Text.RegularExpressions;

namespace OpenWinter.Content;

/// <summary>Which release of this fork is running, and how it compares with the latest one on GitHub.</summary>
public static class ForkRelease
{
    /// <summary>This build's release tag. Bump it in the commit that gets tagged.</summary>
    public const string Current = "v0.2.0-zh.2";

    public const string LatestApi = "https://api.github.com/repos/owenKu1010/OpenWinter/releases/latest";

    /// <summary>Fixed on purpose: the page opened never comes from the reply.</summary>
    public const string DownloadPage = "https://github.com/owenKu1010/OpenWinter/releases/latest";

    static readonly Regex Shape = new(@"^v\d{1,6}\.\d{1,6}\.\d{1,6}-zh\.\d{1,6}$", RegexOptions.CultureInvariant);

    /// <summary>The release tag in GitHub's reply, or null if the reply isn't one of this fork's releases.</summary>
    public static string? TagOf(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("tag_name", out var tag) && tag.ValueKind == JsonValueKind.String
                && tag.GetString() is { } s && Shape.IsMatch(s) ? s : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Compares the numbers in two tags in order, so zh.10 is newer than zh.9.</summary>
    public static bool IsNewer(string tag, string than)
    {
        static int[] Numbers(string s) => Regex.Matches(s, @"\d+").Select(m => int.Parse(m.Value)).ToArray();
        var (a, b) = (Numbers(tag), Numbers(than));
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
            if (a[i] != b[i]) return a[i] > b[i];
        return a.Length > b.Length;
    }
}
