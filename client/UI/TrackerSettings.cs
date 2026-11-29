using Godot;

namespace OpenWinter.Client.UI;

/// <summary>
/// 小地图下面的任务追踪（<see cref="UI.HudParts.QuestTracker"/>）的偏好：折叠状态、追踪哪些任务、
/// 以及玩家手动取消过的任务（这些不会再被自动加回）。
/// 存在 user://interface.cfg 的 [tracker] 段，和背包视图那套一个做法。
/// </summary>
public static class TrackerSettings
{
    const string File = "user://interface.cfg", Section = "tracker";
    const string KeyCollapsed = "collapsed", KeyTracked = "tracked", KeyHidden = "hidden";

    static bool? _collapsed;
    static string[]? _tracked, _hidden;

    public static event Action? Changed;

    /// <summary>折叠时只留标题行。</summary>
    public static bool Collapsed
    {
        get => _collapsed ??= LoadBool(KeyCollapsed, false);
        set
        {
            if ((_collapsed ?? LoadBool(KeyCollapsed, false)) == value) return;
            _collapsed = value;
            Save(KeyCollapsed, value);
            Changed?.Invoke();
        }
    }

    /// <summary>正在追踪的任务 tag，按添加顺序（最多 10 个）。</summary>
    public static IReadOnlyList<string> Tracked
    {
        get => _tracked ??= LoadList(KeyTracked);
        set
        {
            _tracked = value.ToArray();
            Save(KeyTracked, string.Join('|', _tracked));
            Changed?.Invoke();
        }
    }

    /// <summary>玩家手动取消追踪的任务：不会因为任务更新又被自动加回来。</summary>
    public static IReadOnlyList<string> Hidden
    {
        get => _hidden ??= LoadList(KeyHidden);
        set
        {
            _hidden = value.ToArray();
            Save(KeyHidden, string.Join('|', _hidden));
        }
    }

    static string[] LoadList(string key) =>
        LoadString(key, "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    static bool LoadBool(string key, bool fallback) =>
        Configured(cfg => cfg.GetValue(Section, key, fallback).AsBool(), fallback);

    static string LoadString(string key, string fallback) =>
        Configured(cfg => cfg.GetValue(Section, key, fallback).AsString(), fallback);

    static T Configured<T>(Func<ConfigFile, T> read, T fallback)
    {
        try
        {
            var cfg = new ConfigFile();
            return cfg.Load(File) == Error.Ok ? read(cfg) : fallback;
        }
        catch (Exception e)
        {
            GD.PrintErr($"[ui] reading {File}: {e.Message}");
            return fallback;
        }
    }

    static void Save(string key, Variant value)
    {
        try
        {
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue(Section, key, value);
            cfg.Save(File);
        }
        catch (Exception e) { GD.PrintErr($"[ui] saving {File}: {e.Message}"); }
    }
}
