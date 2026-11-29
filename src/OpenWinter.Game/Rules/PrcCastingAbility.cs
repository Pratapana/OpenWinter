using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

/// <summary>
/// PRC 职业在 classes.2da 里大多没填 <c>SpellcastingAbil</c>（原版只给 11 个基础职业填了），
/// 于是 OW 算「高属性奖励法术位」时会查不到施法属性、直接不给奖励位。
///
/// 这里按 PRC 自己的 <c>inc_newspellbook.nss: GetAbilityScoreForClass()</c> 的分组补上映射，
/// 并且对卷宗学者按 PRC 的 <c>GetSlotCount()</c> 特判：**奖励法术位按感知**（ABILITY_WISDOM），
/// 这也是 PnP 的规则（卷宗是神术施法者，感知决定奖励位与 DC）。
/// </summary>
public static class PrcCastingAbility
{
    static readonly int[] Wis = [2, 3, 6, 7, 31, 42, 64, 118, 167, 218, 221, 233, 246, 247];
    static readonly int[] Int = [10, 30, 62, 74, 79, 102, 136, 145, 190];
    static readonly int[] Cha = [1, 9, 15, 17, 25, 28, 61, 73, 93, 148, 187, 224, 225, 237];

    /// <summary>这个职业的施法属性（ABILITY_*），查不到返回 -1。</summary>
    public static int Of(int cls) =>
        Wis.Contains(cls) ? NwRules.AbilityWis
        : Int.Contains(cls) ? NwRules.AbilityInt
        : Cha.Contains(cls) ? NwRules.AbilityCha
        : -1;

    /// <summary>算「每日奖励法术位」用的属性：卷宗按感知（PRC 的 GetSlotCount 特判），其余同施法属性。</summary>
    public static int ForBonusSlots(int cls) =>
        cls == ArchvSpellbook.ClassArchivist ? NwRules.AbilityWis : Of(cls);
}
