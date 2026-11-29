using System.Text;
using Godot;

namespace OpenWinter.Client.Diag;

/// <summary>
/// 帧时间采样：超过阈值的帧写一行到 %APPDATA%\OpenWinter\perf.log，
/// 带上当时的窗口/场景状态，方便定位卡在哪。
/// 开关：环境变量 OW_PERF=0 关闭。
/// </summary>
public static class FrameLog
{
    const double ThresholdMs = 40;
    static readonly object Gate = new();
    static readonly bool Off = System.Environment.GetEnvironmentVariable("OW_PERF") == "0";
    static string? _path;
    static double _lastMs;
    static int _burst;
    static double _window;

    public static void Sample(double delta)
    {
        if (Off) return;
        double ms = delta * 1000.0;
        _window += delta;
        if (_window >= 1.0) { _window = 0; _burst = 0; }
        if (ms < ThresholdMs) return;
        if (_burst >= 8) return;          // 每秒最多 8 条，避免卡顿时刷屏
        _burst++;
        if (ms <= _lastMs * 0.9) return;  // 只记录更慢的
        _lastMs = ms;
        Append($"{ms:0} ms {State()}");
    }

    static string State()
    {
        try
        {
            var tree = Engine.GetMainLoop() as SceneTree;
            var node = tree?.CurrentScene;
            int windows = 0;
            string names = "";
            foreach (var n in node?.GetChildren() ?? new Godot.Collections.Array<Node>())
                if (n is Control { Visible: true } c && c.Size.X > 300) { windows++; names += n.Name + ","; }
            return $"fps={Engine.GetFramesPerSecond()} scene={node?.Name} ui={windows}[{names}]";
        }
        catch { return ""; }
    }

    static void Append(string line)
    {
        try
        {
            lock (Gate)
            {
                _path ??= System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "OpenWinter", "perf.log");
                var dir = System.IO.Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(_path, DateTime.Now.ToString("HH:mm:ss.fff") + " [frame] " + line + "\n", Encoding.UTF8);
            }
        }
        catch { }
    }
}
