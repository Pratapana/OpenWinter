using System.Text.Json;
using Godot;

namespace OpenWinter.Client.UI.FrontEnd;

/// <summary>Starred local modules (user://module-favorites.json): they sit at the top of the New Game list.</summary>
public static class ModuleFavorites
{
    const string FilePath = "user://module-favorites.json";

    static HashSet<string>? _set;

    static HashSet<string> Set_ => _set ??= Load();

    static HashSet<string> Load()
    {
        try
        {
            if (Godot.FileAccess.FileExists(FilePath)
                && JsonSerializer.Deserialize<List<string>>(Godot.FileAccess.GetFileAsString(FilePath)) is { } read)
                return new HashSet<string>(read);
        }
        catch (JsonException) { GD.PrintErr("[ui] module-favorites.json is not valid; ignoring it"); }
        return new(StringComparer.OrdinalIgnoreCase);
    }

    static void Save()
    {
        using var f = Godot.FileAccess.Open(FilePath, Godot.FileAccess.ModeFlags.Write);
        f?.StoreString(JsonSerializer.Serialize(Set_.ToList()));
    }

    public static bool Has(string modulePath) => Set_.Contains(modulePath);

    public static void Toggle(string modulePath)
    {
        if (!Set_.Remove(modulePath)) Set_.Add(modulePath);
        Save();
    }
}
