using Godot;
using OpenWinter.Content;

namespace OpenWinter.Client.UI.Kit;

/// <summary>
/// Translates OpenWinter's own interface text through Godot's TranslationServer: a Label or Button whose whole text is
/// in the table shows the translation by itself. Text drawn with DrawString or built with a format string is not
/// covered and has to call <c>TranslationServer.Translate</c> where it is made.
/// </summary>
public static class UiLanguage
{
    /// <summary>Loads localization/&lt;language&gt;.tsv from beside the program (or the repository, in development).</summary>
    public static void Install(string language)
    {
        var roots = new[] { System.IO.Path.GetDirectoryName(OS.GetExecutablePath()), ProjectSettings.GlobalizePath("res://") + "/.." };
        var file = roots.Where(r => !string.IsNullOrEmpty(r))
            .Select(r => System.IO.Path.Combine(r!, "localization", language + ".tsv"))
            .FirstOrDefault(System.IO.File.Exists);
        if (file == null) return; // no table: the interface stays English
        // "cn" is the game's folder name for Simplified Chinese; Godot wants a locale.
        string locale = language == "cn" ? "zh_CN" : language;
        var translation = new Translation { Locale = locale };
        foreach (var (source, text) in UiStrings.Parse(System.IO.File.ReadLines(file))) translation.AddMessage(source, text);
        TranslationServer.AddTranslation(translation);
        TranslationServer.SetLocale(locale);
    }
}
