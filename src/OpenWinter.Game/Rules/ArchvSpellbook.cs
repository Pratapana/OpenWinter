using System.Runtime.CompilerServices;
using OpenWinter.Game.Inventory;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Progression;
using OpenWinter.Game.Skills;

namespace OpenWinter.Game.Rules;

/// <summary>
/// 卷宗学者（Archivist, class 190）的法术书。
///
/// PRC 把「学法术」放在它自制的 NUI 里（升级界面 + 一个「学习法术」能力指向卷轴），
/// 已学法术存在角色的持久数组 <c>Spellbook_Known_190_&lt;环&gt;</c> 里，
/// 而那张数组对 OW 来说只能在存档里读到——学完必须存读档才看得见。
///
/// 这里把这套行为搬进引擎自己的模型：已学法术就是 <see cref="CreatureClass.KnownSpells"/>
/// （跟角色一起存盘，法术书 / 环位 / 施法全部直接读它）。学习入口有两个：
///
/// 1. 升级：走 <see cref="LevelPlanner"/> 的 spellbook 分支（任何等级 2 个，
///    上限由 <c>CLS_SPGN_ARCHV</c> 的 NumSpellLevels 决定）；
/// 2. 抄录卷轴：本类的 <see cref="Scribe"/>，规则逐条对应 PRC 的 <c>prc_archv_lspell.nss</c>。
///
/// 可学目录来自 <c>cls_spell_archv</c>（2721 行，含超魔变体），每行有
/// <c>Level / SpellID / RealSpellID / ReqFeat</c>；本类按<b>真实法术 id</b>（RealSpellID）建索引，
/// 超魔变体塌缩到本体（同一法术取最低环），和 <see cref="PrcSpellLists.SpellsOfLevel"/> 口径一致。
/// </summary>
public static class ArchvSpellbook
{
    public const int ClassArchivist = 190;

    /// <summary>PRC 升级窗口的 id（`prc_nui_consts.nss` 的 `NUI_LEVEL_UP_WINDOW_ID`）。</summary>
    public const string PrcLevelUpWindowId = "prcLevelUpNui";

    /// <summary>PRC 卷宗准备法术窗口的 id（`PRC_ARCHIVIST_PREP_NUI_WINDOW_ID`）。</summary>
    public const string PrcPrepWindowId = "prc_archivist_prep";

    /// <summary>
    /// 卷宗的选择/准备已经由 OW 自己的界面接管，所以这些 **PRC 自制 NUI 不再弹出**：
    /// <list type="bullet">
    /// <item><c>prcLevelUpNui</c>：升级选法术/招式；</item>
    /// <item><c>prc_archivist_prep</c>：卷宗「准备法术」窗口（进游戏时会自己弹出来）。</item>
    /// </list>
    /// 其它职业不受影响。
    /// </summary>
    public static bool SuppressesNui(Creature c, string windowId)
    {
        if (windowId.Length == 0 || ClassIndex(c) < 0) return false;
        return string.Equals(windowId, PrcLevelUpWindowId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(windowId, PrcPrepWindowId, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>一个可学条目。</summary>
    public readonly record struct Learnable(int Row, int Spell, int Level, int RequiredFeat);

    // Weak key: a world replaced by loading a save must stay collectable.
    static readonly ConditionalWeakTable<World, Dictionary<int, Learnable>> Catalogs = [];

    /// <summary>可学目录：真实法术 id → 条目（超魔变体塌缩到最低环）。</summary>
    public static Dictionary<int, Learnable> Catalog(World w)
    {
        if (Catalogs.TryGetValue(w, out var cached)) return cached;
        var map = new Dictionary<int, Learnable>();
        var name = PrcSpellLists.TableName(w, ClassArchivist);
        if (name.Length > 0)
        {
            var t = w.Resources.TwoDA(name);
            bool hasRequired = t.ColumnIndex("ReqFeat") >= 0;
            for (int row = 0; row < t.RowCount; row++)
            {
                int level = t.GetInt(row, "Level", -1);
                int spell = t.GetInt(row, "RealSpellID", -1);
                if (spell < 0) spell = t.GetInt(row, "SpellID", -1);
                if (level < 0 || level > 9 || spell < 0) continue;
                int required = hasRequired ? t.GetInt(row, "ReqFeat", -1) : -1;
                var entry = new Learnable(row, spell, level, required);
                // 同一法术有本体 + 超魔变体：留环位最低、且不需要前置的那一条
                if (!map.TryGetValue(spell, out var old) ||
                    level < old.Level || (level == old.Level && old.RequiredFeat >= 0 && required < 0))
                    map[spell] = entry;
            }
        }
        Catalogs.AddOrUpdate(w, map);
        return map;
    }

    public static bool Exists(World w) => Catalog(w).Count > 0;

    public static Learnable? Find(World w, int spell) =>
        Catalog(w).TryGetValue(spell, out var entry) ? entry : null;

    /// <summary>卷宗学者能学到这个法术的根本前提：它在这张神术目录里。</summary>
    public static bool IsDivineForArchivist(World w, int spell) => Find(w, spell) is not null;

    /// <summary>某职业等级下能学的最高环（CLS_SPGN_ARCHV 的 NumSpellLevels − 1）。</summary>
    public static int MaxSpellLevel(World w, int classLevel) =>
        classLevel <= 0 ? 0 : ProgressionRules.MaxSpellLevel(w, ClassArchivist, classLevel);

    static int ClassIndex(Creature c) => c.Classes.FindIndex(x => x.Class == ClassArchivist);

    public static int ClassLevel(Creature c) =>
        ClassIndex(c) is var i && i >= 0 ? c.Classes[i].Level : 0;

    /// <summary>原生法术书里有没有这个法术（任一环的列表）。</summary>
    public static bool Knows(Creature c, int spell)
    {
        int ci = ClassIndex(c);
        if (ci < 0) return false;
        var cc = c.Classes[ci];
        for (int lvl = 0; lvl < 10; lvl++)
            if (cc.KnownSpells[lvl].Contains(spell)) return true;
        return false;
    }

    /// <summary>
    /// 把法术加进原生法术书，环位取目录里的环（PRC 也是按目录环存进对应数组）。
    /// false 表示没有卷宗职业、法术不在目录里、或已经会了。
    /// </summary>
    public static bool Learn(World w, Creature c, int spell)
    {
        int ci = ClassIndex(c);
        if (ci < 0) return false;
        if (Find(w, spell) is not { } entry) return false;
        if (Knows(c, spell)) return false;
        c.Classes[ci].KnownSpells[Math.Clamp(entry.Level, 0, 9)].Add(spell);
        return true;
    }

    /// <summary>
    /// 抄录的 Lore 检定难度：PRC 是 <c>DC = 15 + 卷宗目录里的环</c>
    /// （<c>prc_archv_lspell.nss:102-107</c> 用的是 <c>cls_spell_archv.Level</c>，只有该环为 0 时才改用 <c>spells.Innate</c>），
    /// 不是牧师表里的环——领域法术在卷宗目录里往往比牧师表高，用错了 DC 会偏低。
    /// </summary>
    public static int LoreDc(World w, int spell)
    {
        int level = Find(w, spell) is { } entry ? entry.Level : 0;
        if (level == 0) level = w.Resources.TwoDA("spells").GetInt(spell, "Innate", 0);
        return 15 + Math.Max(0, level);
    }

    static string FailVar(int spell) => $"PRC_Archivist_Fail_{spell}";

    /// <summary>抄录检查的结论；<see cref="Reason"/> 是给玩家看的失败原因（成功时为 null）。</summary>
    public readonly record struct ScribeCheck(bool Ok, string? Reason, int Spell, int Level, bool NeedsLoreCheck);

    /// <summary>
    /// 逐条对应 PRC 的 <c>prc_archv_lspell.nss</c>：
    /// 是卷轴 → 找出它施放的法术 → 在卷宗目录里（= 神术）→ 环不超过这个施法者等级的上限
    /// → 环不超过 智力−10 → 有前置专长的要满足 → 不能重复
    /// → 之前 Lore 失败过且 Lore 没长进就不给再试。Lore 检定本身在 <see cref="Scribe"/> 里掷。
    /// </summary>
    public static ScribeCheck Check(World w, Creature c, Item item) => Check(w, c, item, ClassArchivist);

    /// <summary>同上，但指定「学进哪个职业的法术书」——将来加别的抄录职业时用它区分。</summary>
    public static ScribeCheck Check(World w, Creature c, Item item, int classId)
    {
        var none = new ScribeCheck(false, null, -1, -1, false);
        if (c.IsDead || !c.Commandable) return none;
        int ci = c.Classes.FindIndex(x => x.Class == classId);
        if (ci < 0 || classId != ClassArchivist) return none;
        if (w.Inventory.Owner(item) != c || !IsScrollLike(item))
            return new(false, UiString(w, 53309, "You cannot learn anything from that item."), -1, -1, false);

        int spell = ScrollSpell(w, item);
        if (spell < 0)
            return new(false, UiString(w, 53309, "You cannot learn anything from that item."), -1, -1, false);

        if (Find(w, spell) is not { } entry)
            return new(false, UiString(w, 16789885, "You can only learn Divine spells."), spell, -1, false);

        if (entry.Level > MaxSpellLevel(w, c.Classes[ci].Level))
            return new(false, UiString(w, 68612, "You have not achieved the required level to learn that spell."), spell, entry.Level, false);

        int intScore = CreatureRules.AbilityScore(w, c, NwRules.AbilityInt);
        if (entry.Level > intScore - 10)
            return new(false, UiString(w, 68613, "You do not have the minimum attribute required to learn this spell."), spell, entry.Level, false);

        if (entry.RequiredFeat >= 0 && !CreatureRules.HasFeat(w, c, entry.RequiredFeat, ignoreUses: true))
            return new(false, null, spell, entry.Level, false);

        if (Knows(c, spell))
            return new(false, UiString(w, 53308, "You already have that spell in your spellbook."), spell, entry.Level, false);

        // 之前失败过、之后 Lore 没提升：不许再试（PRC 的行为）
        int failedAt = c.Locals.Ints.GetValueOrDefault(FailVar(spell));
        int lore = CreatureRules.SkillRank(w, c, SkillIds.Lore);
        if (failedAt > 0 && lore <= failedAt)
            return new(false, "You must improve your Lore skill before you can try again.", spell, entry.Level, false);

        return new(true, null, spell, entry.Level, true);
    }

    /// <summary>真正抄录：Lore 检定 → 消耗一张 → 记进原生法术书。返回 (成功, 给玩家的提示)。</summary>
    public static (bool Ok, string Message) Scribe(World w, Creature c, Item item) => Scribe(w, c, item, ClassArchivist);

    /// <summary>同上，指定抄进哪个职业的书。</summary>
    public static (bool Ok, string Message) Scribe(World w, Creature c, Item item, int classId)
    {
        var check = Check(w, c, item, classId);
        if (!check.Ok) return (false, check.Reason ?? "");

        int spell = check.Spell;
        int lore = CreatureRules.SkillRank(w, c, SkillIds.Lore);
        int dc = LoreDc(w, spell);
        if (!CreatureRules.SkillCheck(w, c, SkillIds.Lore, dc))
        {
            c.Locals.Ints[FailVar(spell)] = lore;   // 记住失败时的 Lore 等级
            return (false, $"Lore check failed (DC {dc}); you cannot learn this spell yet.");
        }

        ConsumeOne(w, item);
        c.Locals.Ints.Remove(FailVar(spell));
        Learn(w, c, spell);
        return (true, $"{SpellName(w, spell)} has been scribed into the {ClassName(w, classId)} spellbook.");
    }

    /// <summary>
    /// 这张卷轴现在能抄进哪些职业的书：≥2 个职业时客户端出二级菜单让你选，
    /// 只有 1 个就直接抄（对应「只有卷宗或只有法师时不显示二级菜单」）。
    /// 今天只有卷宗有抄录规则（PRC 的 <c>prc_archv_lspell.nss</c>；NWN1 从未实现法师抄卷）。
    /// </summary>
    public static List<(int Class, string Name)> Candidates(World w, Creature c, Item item)
    {
        var list = new List<(int, string)>();
        if (Check(w, c, item, ClassArchivist).Ok) list.Add((ClassArchivist, ClassName(w, ClassArchivist)));
        return list;
    }

    /// <summary>classes.2da 里的职业名（本地化后）。</summary>
    public static string ClassName(World w, int classId)
    {
        var classes = w.Resources.TwoDA("classes");
        int strref = classes.GetInt(classId, "Name", -1);
        return strref >= 0
            ? ProgressionRules.StripColors(w.Resources.TlkString(unchecked((uint)strref)))
            : classes.Get(classId, "Label");
    }

    /// <summary>卷轴类物品：base item 是卷轴（75）或造物卷轴（105）。</summary>
    public static bool IsScrollLike(Item item) =>
        ItemRules.SpellStyle(item.BaseItem) is ItemRules.SpellItemStyle.Scroll or ItemRules.SpellItemStyle.CraftedScroll;

    /// <summary>卷轴施放的法术（第一个 Cast Spell 属性 → iprp_spells.SpellIndex），没有就是 −1。</summary>
    public static int ScrollSpell(World w, Item item)
    {
        var ipSpells = w.Resources.TwoDA("iprp_spells");
        foreach (var p in item.Properties)
            if (p.Valid && p.Type == ItemRules.PropCastSpell)
                return ipSpells.GetInt(p.SubType, "SpellIndex", -1);
        return -1;
    }

    static void ConsumeOne(World w, Item item)
    {
        if (item.StackSize > 1) item.StackSize--;
        else w.Inventory.DestroyItem(item);
    }

    static string SpellName(World w, int spell)
    {
        var t = w.Resources.TwoDA("spells");
        int strref = t.GetInt(spell, "Name", -1);
        return strref >= 0
            ? ProgressionRules.StripColors(w.Resources.TlkString(unchecked((uint)strref)))
            : t.Get(spell, "Label");
    }

    /// <summary>TLK 里的提示串（PRC 用的那几个 strref），取不到就用英文兜底。</summary>
    static string UiString(World w, uint strref, string fallback)
    {
        var text = w.Resources.TlkString(strref);
        return string.IsNullOrWhiteSpace(text) ? fallback : ProgressionRules.StripColors(text);
    }
}
