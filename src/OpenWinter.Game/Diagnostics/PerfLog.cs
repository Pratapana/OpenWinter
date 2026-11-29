using System.Text;

namespace OpenWinter.Game.Diagnostics;

/// <summary>
/// 性能诊断输出：写到 %APPDATA%\OpenWinter\perf.log（导出版里 Console 不一定进 godot.log）。
/// 开关：环境变量 OW_PERF=0 关闭，不设则开着。
/// </summary>
public static class PerfLog
{
    static readonly object Gate = new();
    static readonly bool Off = Environment.GetEnvironmentVariable("OW_PERF") == "0";
    static string? _path;

    public static void Append(string line)
    {
        if (Off) return;
        try
        {
            lock (Gate)
            {
                _path ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenWinter", "perf.log");
                var dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var info = new FileInfo(_path);
                if (info.Exists && info.Length > 8 * 1024 * 1024) File.Delete(_path);
                File.AppendAllText(_path, DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + "\n", Encoding.UTF8);
            }
        }
        catch { /* 诊断不能影响游戏 */ }
    }
}
