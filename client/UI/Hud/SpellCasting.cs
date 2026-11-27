using System.Text.Json;
using OpenWinter.Client.Gameplay;
using OpenWinter.Net;
using Godot;

namespace OpenWinter.Client.UI;

/// <summary>A castable spell as the spellbook and quickbar know it.</summary>
public sealed record SpellInfo(int Spell, string Name, string Icon, int TargetType, bool Hostile);

/// <summary>
/// Casting from the client: self-only spells go off at once; others enter targeting mode and the
/// next click picks a creature/object or a point on the ground.
/// </summary>
public sealed class SpellCasting
{
    public required ClientSession Session;
    public required Interaction Interaction;
    public readonly Dictionary<int, SpellInfo> Info = new();

    /// <summary>Shows the spell's ground area (if it has one); the spellbook, quickbar and radial reuse this.</summary>
    public void ShowAoeFor(int spell)
    {
        if (AoeShape(spell) is not { } aoe) return;
        Interaction.ShowAoe(aoe.Mode, aoe.Length, aoe.Width, aoe.AtSelf, TintFor(spell), SuppressOnCreature(spell));
    }

    int TargetFlags(int spell) =>
        Session.Content is { } c ? c.Resources.TwoDA("spells").GetInt(spell, "TargetFlags", 0) : 0;

    /// <summary>
    /// 圈的颜色按 spells.2da 的 TargetFlags 来：会误伤队友 = 红，只伤敌 = 蓝，帮队友 = 绿，没标注 = 白。
    /// （原版也按这几个位着色，具体色板略有出入，这里按"对玩家意味着什么"取色。）
    /// </summary>
    Color TintFor(int spell)
    {
        int flags = TargetFlags(spell);
        bool harmAlly = (flags & 2) != 0, harmEnemy = (flags & 1) != 0, helpAlly = (flags & 4) != 0;
        Color tint = harmAlly ? new Color("ff5f4d") : harmEnemy ? new Color("5aa8ff")
                   : helpAlly ? new Color("57d564") : new Color("c8d8ff");
        tint.A = 0.9f;
        return tint;
    }

    /// <summary>TargetFlags bit32（SUPPRESS_WITH_TARGET）：光标悬停在生物身上时原版不画圈。</summary>
    bool SuppressOnCreature(int spell) => (TargetFlags(spell) & 32) != 0;

    readonly record struct AoeInfo(int Mode, float Length, float Width, bool AtSelf = false);

    /// <summary>
    /// 该法术瞄准时是否要画范围模板。原版对「有作用范围的法术」都会画，跟是否点地面无关
    /// （锥形/直线是从施法者朝鼠标方向伸出的）；只对自己生效的法术不画。
    /// </summary>
    public bool ShowsAoeCursor(int spell)
    {
        if (AoeShape(spell) is null) return false;
        if (Session.Content is not { } content) return true;
        int targetType = content.Resources.TwoDA("spells").GetInt(spell, "TargetType", 0);
        return (targetType & (2 | 4)) != 0;   // 目标里含生物(2) 或地面(4)
    }

    /// <summary>
    /// 法术的作用范围。顺序：PRC 脚本挖出来的真值（AoeScriptShapes）→ spells.2da 通用规则。
    /// spells.2da 的口径对齐 NWN:EE 的瞄准圈（spells.2da 的 TargetShape/TargetSizeX/Y/TargetFlags 就是给它用的）：
    ///   sphere  → X = 半径
    ///   hsphere → 圆环，X = 内半径、Y = 外半径
    ///   cone    → X = 轴向长度，全角恒 60°，顶点在施法者
    ///   rectangle → X 沿「施法者→落点」方向、Y 横向；
    ///               TargetFlags 含 16(ORIGIN_ON_SELF) 时从施法者向前伸出，否则以落点为中心
    /// </summary>
    AoeInfo? AoeShape(int spell)
    {
        if (Session.Content is not { } content) return null;
        var t = content.Resources.TwoDA("spells");
        if (AoeScriptShapes.Table.TryGetValue(spell, out var scripted))
            return new AoeInfo(scripted.Mode, scripted.Length, scripted.Width, scripted.AtSelf);
        string shape = t.Get(spell, "TargetShape").ToLowerInvariant();
        float x = t.GetFloat(spell, "TargetSizeX", 0f), y = t.GetFloat(spell, "TargetSizeY", 0f);
        int flags = t.GetInt(spell, "TargetFlags", 0);
        bool originOnSelf = (flags & 16) != 0;
        return shape switch
        {
            // flags 含 ORIGIN_ON_SELF 的球形/环形法术（反魔场、驱散亡灵、各种灵气）原点在施法者脚下
            "sphere" when x > 0 => new AoeInfo(0, x, x, originOnSelf),
            "hsphere" when x > 0 && y > x => new AoeInfo(6, x, y, originOnSelf),   // 内半径 X、外半径 Y
            "cone" when x > 0 => new AoeInfo(1, x, 0),
            // 从施法者向前的直线/走廊：沿向 = X，横向 = Y（闪电束 30×3）
            "rectangle" when x > 0 && originOnSelf => new AoeInfo(2, x, y > 0 ? y : 3f),
            // 落点居中的墙：横向 = Y（墙的长边）、沿向 = X（墙的厚度），火墙术 2×10
            "rectangle" when x > 0 => new AoeInfo(4, y > 0 ? y : x, x),
            _ => null,
        };
    }

    public void Cast(int spell, int cls = -1, int meta = 255)
    {
        Info.TryGetValue(spell, out var info);
        // TargetType bits: 1 self, 2 creature, 4 ground, 8 item, 16 door, 32 placeable, 64 trigger.
        if (info == null || info.TargetType is 0 or 1)
        {
            Session.Request("cast-spell", new { spell, @class = cls, meta });
            return;
        }
        // 范围法术：在地上画作用范围（形状/尺寸见 AoeShape）
        if (ShowsAoeCursor(spell)) ShowAoeFor(spell);
        Interaction.Targeting = (target, ground) =>
        {
            Interaction.Targeting = null;
            if (target != null) Session.Request("cast-spell", new { spell, @class = cls, meta, target = target.ObjectId });
            else if (ground is { } g && (info.TargetType & 4) != 0) Session.Request("cast-spell", new { spell, @class = cls, meta, pos = new[] { g.X, g.Y, g.Z } });
        };
        if ((info.TargetType & 8) != 0)
            Interaction.ItemTargeting = item => Session.Request("cast-spell", new { spell, @class = cls, meta, target = item });
    }
}
