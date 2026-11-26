using Godot;
using System.IO;

namespace OpenWinter.Client.UI.Kit;

/// <summary>
/// Interface glyphs: white SVGs in Assets/Icons (from game-icons.net, CC BY 3.0; see CREDITS.md),
/// rasterised on demand at the size asked for and tinted by whoever draws them.
/// </summary>
public static class Icons
{
    static readonly Dictionary<(string, int), Texture2D?> Cache = new();

    static string OverrideDir => Path.Combine(OS.GetExecutablePath().GetBaseDir(), "ui", "icons");

    static Texture2D? LoadOverride(string name, int size)
    {
        foreach (var ext in new[] { ".png", ".tga", ".webp", ".jpg" })
        {
            var path = Path.Combine(OverrideDir, name + ext);
            if (!System.IO.File.Exists(path)) continue;
            var img = new Image();
            if (img.Load(path) != Error.Ok) continue;
            if (size > 0 && (img.GetWidth() > size * 4 || img.GetHeight() > size * 4))
                img.Resize(Math.Min(img.GetWidth(), size * 2), Math.Min(img.GetHeight(), size * 2));
            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }
        return null;
    }

    public static Texture2D? Get(string name, int size = 64)
    {
        if (Cache.TryGetValue((name, size), out var cached)) return cached;
        // 皮肤覆盖：<exe>/ui/icons/<name>.png 优先于内置字形
        Texture2D? tex = LoadOverride(name, size);
        if (tex != null) { Cache[(name, size)] = tex; return tex; }
        var res = "res://Assets/Icons/" + name + ".svg";
        // Exported packs store the imported texture (.ctex), so the .svg source is not on disk
        // and FileAccess cannot read it. Load through the resource system first.
        if (ResourceLoader.Exists(res) && GD.Load(res) is Texture2D imported)
            tex = Sized(imported, size);
        // Editor / loose-file fallback: rasterise the SVG source ourselves.
        else if (Godot.FileAccess.FileExists(res))
        {
            var img = new Image();
            if (img.LoadSvgFromString(Godot.FileAccess.GetFileAsString(res), size / 512f) == Error.Ok)
            {
                img.GenerateMipmaps();
                tex = ImageTexture.CreateFromImage(img);
            }
        }
        if (tex == null) GD.PrintErr($"[ui] icon {name} not found");
        Cache[(name, size)] = tex;
        return tex;
    }

    /// <summary>
    /// The imported texture at the size asked for. It comes at the SVG's own size, and whatever draws an icon at its
    /// native size (a button's or a line edit's icon) would blow it up over the window.
    /// </summary>
    static Texture2D Sized(Texture2D imported, int size)
    {
        if (imported.GetImage() is not { } img || img.IsEmpty() || (img.GetWidth() <= size && img.GetHeight() <= size)) return imported;
        if (img.IsCompressed() && img.Decompress() != Error.Ok) return imported;
        img.ClearMipmaps();
        float scale = (float)size / Math.Max(img.GetWidth(), img.GetHeight());
        img.Resize(Math.Max(1, (int)MathF.Round(img.GetWidth() * scale)), Math.Max(1, (int)MathF.Round(img.GetHeight() * scale)), Image.Interpolation.Lanczos);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>A tinted icon control, centred in its box.</summary>
    public static TextureRect Rect(string name, int size, Color? tint = null) => new()
    {
        Texture = Get(name, Math.Max(32, size * 2)),
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SelfModulate = tint ?? Palette.TextSecondary,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };
}
