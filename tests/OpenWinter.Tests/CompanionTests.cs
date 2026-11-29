using System.Numerics;
using OpenWinter.Aurora.Formats;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Combat;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Spells;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Dragonkith: Sorcerous Knack's one lasting choice, Share Spells, and marks that last until a rest.</summary>
public class CompanionTests
{
    const int MageArmor = 102, MagicMissile = 107, Fireball = 58;

    [DataFact]
    public void TheKnackIsOneSpellForGoodAndNeedsTheCharismaForIt()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Kith");
        var w = f.Server.World; var pc = session.Creature!;
        // the character's final Charisma, whatever its race adds or takes
        void Charisma(int score) => pc.Abilities[NwRules.AbilityCha] += score - CreatureRules.AbilityScore(w, pc, NwRules.AbilityCha);
        Charisma(11);
        int armorLevel = w.Resources.TwoDA("spells").GetInt(MageArmor, "Wiz_Sorc", -1);
        Assert.Equal(1, armorLevel);
        Assert.Null(ForkCompanion.KnackRefusal(w, pc, MageArmor));                          // 11 = 10 + 1
        Assert.Contains("Charisma 13", ForkCompanion.KnackRefusal(w, pc, Fireball));        // a 3rd level spell
        ForkCompanion.KnackChosen(pc, MageArmor);
        Charisma(18);
        Assert.Null(ForkCompanion.KnackRefusal(w, pc, MageArmor));
        Assert.Contains("can't change", ForkCompanion.KnackRefusal(w, pc, MagicMissile));

        var source = new MemorySource("fork knack");
        source.Set(ResKey.Of("fork_knack", ResType.TwoDA), System.Text.Encoding.ASCII.GetBytes(
            $"2DA V2.0\r\n\r\n   Feat Class\r\n0  {ForkCompanion.FeatKnack} 4\r\n"));
        w.Resources.AddFirst(source);
        pc.Classes.Clear();
        pc.Classes.Add(new CreatureClass { Class = 4, Level = 7 });
        pc.Classes.Add(new CreatureClass { Class = 10, Level = 5 });
        Assert.Equal(7, ForkCompanion.KnackCasterLevel(w, pc));                             // that class's level, not the total
    }

    [DataFact]
    public void ASelfSpellReachesTheTouchingDragonAndEndsWhenTheyPart()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Kith");
        var w = f.Server.World; var pc = session.Creature!;
        w.EnableScripts();
        var dragon = w.Creatures.FromBlueprint("x0_wyrmling_red")!;
        w.AddToArea(dragon, pc.Area!, pc.Position + new Vector3(1, 0, 0), 0);
        pc.Locals.Objects[ForkCompanion.DragonLocal] = dragon.Id;
        void CastOnSelf()
        {
            pc.Actions.Clear();
            pc.Actions.Add(new CastSpellAction { Spell = MageArmor, Cheat = true, Instant = true, Target = pc.Id, CasterLevel = 5 });
            for (int i = 0; i < 90; i++) f.Server.Tick(1f / GameServer.TickRate);
        }
        bool Has(Creature c) => c.Effects.Any(e => e.SpellId == MageArmor);

        CastOnSelf();
        Assert.True(Has(pc));
        Assert.False(Has(dragon));                                                          // no Share Spells yet
        pc.Feats.Add(ForkCompanion.FeatShareSpells);
        CastOnSelf();
        Assert.True(Has(dragon));
        ForkCompanion.CheckShared(w, dragon);
        Assert.True(Has(dragon));                                                           // still close
        dragon.Position = pc.Position + new Vector3(40, 0, 0);                              // over 100 feet
        ForkCompanion.CheckShared(w, dragon);
        Assert.False(Has(dragon));
        Assert.True(Has(pc));
        dragon.Position = pc.Position + new Vector3(1, 0, 0);
        ForkCompanion.CheckShared(w, dragon);
        Assert.False(Has(dragon));                                                          // coming back doesn't restore it

        dragon.Position = pc.Position + new Vector3(10, 0, 0);                              // not touching
        CastOnSelf();
        Assert.False(Has(dragon));
    }

    [DataFact]
    public void ARestClearsTheUntilYouRestMarks()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Kith");
        var pc = session.Creature!;
        pc.Locals.Ints["OW_UNTIL_REST_DK"] = 1;
        pc.Locals.Ints["ZH_DK_APP"] = 376;
        CreatureRules.Rest(f.Server.World, pc);
        Assert.False(pc.Locals.Ints.ContainsKey("OW_UNTIL_REST_DK"));
        Assert.Equal(376, pc.Locals.Ints["ZH_DK_APP"]);
    }
}
