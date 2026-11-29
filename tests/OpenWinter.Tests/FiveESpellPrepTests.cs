using System.Text;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Requests;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Spells;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// 5 版风格准备：准备的是法术种类，施放时按环位扣法术位。测试用最小 classes/spells/CLS_SPGN_WIZ
/// 数据，不依赖游戏安装。
/// </summary>
public class FiveESpellPrepTests
{
    const int Wizard = 10;
    const int MagicMissile = 1, Light = 2;

    static World Make()
    {
        var rm = new ResMan(new GamePaths("", ""));
        var src = new MemorySource("5e prep");
        src.Set(ResKey.Of("classes", ResType.TwoDA), Encoding.UTF8.GetBytes("""
2DA V2.0

    MemorizesSpells SpellbookRestricted SpellCaster SpellGainTable SpellcastingAbil SpellTableColumn SpellKnownTable CanCastSpontaneously
0   **** **** **** **** **** **** **** ****
1   **** **** **** **** **** **** **** ****
2   **** **** **** **** **** **** **** ****
3   **** **** **** **** **** **** **** ****
4   **** **** **** **** **** **** **** ****
5   **** **** **** **** **** **** **** ****
6   **** **** **** **** **** **** **** ****
7   **** **** **** **** **** **** **** ****
8   **** **** **** **** **** **** **** ****
9   **** **** **** **** **** **** **** ****
10  1 1 1 cls_spgn_wiz INT Wiz_Sorc **** 0
"""));
        src.Set(ResKey.Of("cls_spgn_wiz", ResType.TwoDA), Encoding.UTF8.GetBytes("""
2DA V2.0

    SpellLevel0 SpellLevel1 SpellLevel2
0   0 2 0
"""));
        src.Set(ResKey.Of("spells", ResType.TwoDA), Encoding.UTF8.GetBytes("""
2DA V2.0

    Name Label Wiz_Sorc Innate MetaMagic
0   0 **** 0 0 ****
1   0 MagicMissile 1 1 ****
2   0 Light 1 0 ****
"""));
        rm.Add(src);
        return new World(rm);
    }

    static Creature Wizard3(World w)
    {
        var c = new Creature();
        c.Abilities[NwRules.AbilityInt] = 11;
        var cc = new CreatureClass { Class = Wizard, Level = 3 };
        cc.KnownSpells[1].Add(MagicMissile);
        cc.KnownSpells[1].Add(Light);
        c.Classes.Add(cc);
        return c;
    }

    [Fact]
    public void PreparesKindsAndSpendsSlotsByLevel()
    {
        var w = Make();
        var c = Wizard3(w);
        w.FiveESpellPrep = true;
        Assert.Equal(2, CreatureRules.SpellSlots(w, c, Wizard, 1));

        Assert.Null(SpellbookRequests.Memorize(w, c, Wizard, 1, 0, MagicMissile, 0));
        // The same spell is a duplicate kind even in another slot.
        Assert.NotNull(SpellbookRequests.Memorize(w, c, Wizard, 1, 1, MagicMissile, 0));
        Assert.Null(SpellbookRequests.Memorize(w, c, Wizard, 1, 1, Light, 0));
        CreatureRules.RestoreSpells(w, c);

        var slot = SpellSlots.Find(w, c, MagicMissile, 0, Wizard, 0, false);
        Assert.NotNull(slot);
        Assert.True(slot.FiveE);
        SpellSlots.Spend(w, c, slot);
        Assert.Equal(1, CreatureRules.SlotsLeft(w, c, 0, 1));

        // A different prepared kind still casts from the remaining slot.
        var light = SpellSlots.Find(w, c, Light, 0, Wizard, 0, false);
        Assert.NotNull(light);
        SpellSlots.Spend(w, c, light);
        Assert.Equal(0, CreatureRules.SlotsLeft(w, c, 0, 1));
        Assert.Null(SpellSlots.Find(w, c, MagicMissile, 0, Wizard, 0, false));

        SpellSlots.Restore(w, c, slot);
        Assert.Equal(1, CreatureRules.SlotsLeft(w, c, 0, 1));
    }

    [Fact]
    public void OffKeepsTheOldPerSlotModel()
    {
        var w = Make();
        var c = Wizard3(w);
        Assert.Null(SpellbookRequests.Memorize(w, c, Wizard, 1, 0, MagicMissile, 0));
        Assert.Null(SpellbookRequests.Memorize(w, c, Wizard, 1, 1, MagicMissile, 0));
        CreatureRules.RestoreSpells(w, c);
        Assert.False(SpellSlots.Find(w, c, MagicMissile, 0, Wizard, 0, false)!.FiveE);
    }
}
