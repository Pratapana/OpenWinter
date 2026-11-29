using Godot;

namespace OpenWinter.Client.UI.Classic;

/// <summary>
/// 让**现代界面**也用原版（NWN:EE）的右键轮盘：只给 <see cref="HudParts"/> 里的 RadialMenu 挂上
/// <see cref="ClassicRadialSkin"/>，其余部件（窗口、快捷栏、聊天）保持 OpenDragonUI 的样子。
///
/// 界面风格本来就是 Classic 时由 <see cref="ClassicHud.Attach"/> 统一接管（它自己会装同一个皮肤），
/// 这里只管 Modern 的情况；风格在游戏里切换时由 <c>Main.FrontEnd.ApplyInterfaceStyle</c> 重新调用。
/// </summary>
public static partial class ClassicHud
{
    static ClassicRadialSkin? _modernRadial;

    /// <summary>Modern 界面下是否用原版轮盘（Options → Interface → 原版轮盘）。</summary>
    public static void ApplyModernRadial(ClassicContext ctx)
    {
        // Classic 整体界面由 ClassicHud 自己管，别抢。
        if (Settings.Current.Interface.Classic) return;

        bool wanted = Settings.Current.Interface.ClassicRadial;
        var skin = wanted ? _modernRadial ??= ClassicRadialSkin.Install(ctx) : null;
        foreach (var radial in ctx.Hud.GetChildren().OfType<RadialMenu>())
            radial.Skin = skin;
    }
}
