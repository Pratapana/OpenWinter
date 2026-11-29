// 选装 mod 的开关：可执行文件旁的 mods/<名字>.txt 存在即启用。
using System.Runtime.InteropServices;

namespace OpenWinter.Game;

/// <summary>
/// 「选装 mod」：玩家在游戏目录下放 <c>mods/&lt;名字&gt;.txt</c> 就启用对应的可选规则。
/// 默认（PRC 环境）不启用，避免掷骰 + 强力种族过强。
/// </summary>
public static class Mods
{
    /// <summary>掷骰开卡（4d6 去最低）。默认关闭，属于选装 mod。</summary>
    public const string CharGenRoll = "chargen-roll";
    /// <summary>便利性调整（一小组可选规则，默认关）。装了 mods/convenience.txt 才出现。</summary>
    public const string Convenience = "convenience";

    static readonly Dictionary<string, bool> Cache = [];

    public static bool Enabled(string name)
    {
        if (Cache.TryGetValue(name, out bool on)) return on;
        on = Exists(name);
        Cache[name] = on;
        return on;
    }

    static bool Exists(string name)
    {
        try
        {
            foreach (string dir in new[] { BaseDir(), AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                if (string.IsNullOrEmpty(dir)) continue;
                string mods = Path.Combine(dir, "mods");
                if (File.Exists(Path.Combine(mods, name + ".txt"))) return true;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
        }
        return false;
    }

    static string BaseDir()
    {
        string exe = Environment.ProcessPath ?? "";
        return exe.Length > 0 ? Path.GetDirectoryName(exe) ?? "" : "";
    }
}
