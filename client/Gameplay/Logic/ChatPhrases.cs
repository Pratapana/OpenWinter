using System.Text.RegularExpressions;

namespace OpenWinter.Client.Gameplay;

/// <summary>
/// The server's English chat lines in the interface language: whole lines from the translation table, and the lines
/// built around names (damage, kills, saved games) from their templates. Names are never rewritten.
/// </summary>
public static class ChatPhrases
{
    static readonly Regex Damage = new(@"^(.+?) damages (.+): (-?\d+) \(((?:-?\d+ [A-Za-z]+ ?)+)\)$");
    static readonly Regex Part = new(@"(-?\d+) ([A-Za-z]+)");
    static readonly Regex Kill = new(@"^(.+?) killed (.+)$");
    static readonly Regex SavedGame = new(@"^(Loaded|Game saved|Saving failed|Loading failed): (.+)$");

    /// <param name="t">The table's translation of a text, or the text itself.</param>
    public static string Line(string text, Func<string, string> t)
    {
        var line = text.Trim();
        if (line.Length == 0) return text;
        if (t(line) is var whole && whole != line) return whole;
        if (Damage.Match(line) is { Success: true } d)
        {
            var parts = Part.Replace(d.Groups[4].Value.Trim(), p => p.Groups[1].Value + " " + t(p.Groups[2].Value));
            return string.Format(t("{0} damages {1}: {2} ({3})"), d.Groups[1].Value, d.Groups[2].Value, d.Groups[3].Value, parts);
        }
        if (SavedGame.Match(line) is { Success: true } s)
            return string.Format(t(s.Groups[1].Value + ": {0}"), t(s.Groups[2].Value));
        // "X killed Y" only where the table has it: an unchanged template gives the line back as it was.
        if (Kill.Match(line) is { Success: true } k && t("{0} killed {1}") is var template && template != "{0} killed {1}")
            return string.Format(template, k.Groups[1].Value, k.Groups[2].Value);
        return text;
    }
}
