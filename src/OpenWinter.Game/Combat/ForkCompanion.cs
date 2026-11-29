using System.Numerics;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Spells;

namespace OpenWinter.Game.Combat;

/// <summary>
/// The parts of a bonded companion (Dragonkith's dragon) the module's scripts can't do: Sorcerous Knack and Share
/// Spells. The scripts keep the bond itself; the character's local object <see cref="DragonLocal"/> names the dragon.
/// </summary>
public static class ForkCompanion
{
    public const int FeatKnack = 27084, FeatShareSpells = 27085;

    /// <summary>On the character: the bonded dragon. On the dragon: who shared a spell with it, and which spells.</summary>
    public const string DragonLocal = "ZH_DK_DRAGON", SharedByLocal = "OW_SHARED_BY", SharedSpellsLocal = "OW_SHARED_SPELLS",
        KnackLocal = "OW_KNACK";

    /// <summary>Sharing a spell takes a touch; a lasting one ends when the two get more than 100 feet apart.</summary>
    public const float Touch = 2.5f, Apart = 30.48f;

    /// <summary>
    /// Why Sorcerous Knack can't cast <paramref name="spell"/>, or null when it can. The first spell ever cast with it
    /// is the choice, for good; the Charisma needed is 10 + the spell's level.
    /// </summary>
    public static string? KnackRefusal(World w, Creature c, int spell)
    {
        int chosen = c.Locals.Ints.GetValueOrDefault(KnackLocal) - 1;
        if (chosen >= 0 && chosen != spell) return "Your Sorcerous Knack is a different spell; that choice can't change.";
        int level = Math.Max(0, w.Resources.TwoDA("spells").GetInt(spell, "Wiz_Sorc", SpellTable.Innate(w, spell)));
        return CreatureRules.AbilityScore(w, c, NwRules.AbilityCha) < 10 + level
            ? $"You need Charisma {10 + level} for that spell." : null;
    }

    public static void KnackChosen(Creature c, int spell) => c.Locals.Ints[KnackLocal] = spell + 1;

    /// <summary>fork_knack.2da (Feat, Class): the class whose level is the knack's caster level.</summary>
    public static int KnackCasterLevel(World w, Creature c)
    {
        var table = w.Resources.TwoDA("fork_knack");
        for (int i = 0; i < table.RowCount; i++)
            if (table.GetInt(i, "Feat", -1) == FeatKnack) return Math.Max(1, CreatureRules.ClassLevel(c, table.GetInt(i, "Class", -1)));
        return c.TotalLevel;
    }

    /// <summary>
    /// Share Spells: a spell the character casts on itself also takes effect on its dragon, when the two are touching.
    /// Called once the spell has gone off on the caster.
    /// </summary>
    public static void Share(World w, Creature caster, SpellCastInfo info, int spell, int feat)
    {
        if (info.Target != caster.Id || feat >= 0 || !CreatureRules.HasFeat(w, caster, FeatShareSpells, ignoreUses: true)) return;
        if (w.Get(caster.Locals.Objects.GetValueOrDefault(DragonLocal, GameObject.InvalidId)) is not Creature dragon
            || dragon.IsDead || dragon.Area == null || dragon.Area != caster.Area || Vector3.Distance(caster.Position, dragon.Position) > Touch) return;
        var again = info.Copy();
        again.Target = dragon.Id;
        again.TargetLocation = dragon.Location;
        w.System<SpellSystem>().RunImpact(caster, again);
        dragon.Locals.Objects[SharedByLocal] = caster.Id;
        var shared = Shared(dragon);
        shared.Add(spell);
        dragon.Locals.Strings[SharedSpellsLocal] = string.Join(",", shared);
    }

    static HashSet<int> Shared(Creature dragon) =>
        dragon.Locals.Strings.GetValueOrDefault(SharedSpellsLocal, "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(int.Parse).ToHashSet();

    /// <summary>Ends what was shared once the two are too far apart; coming back doesn't restore it.</summary>
    public static void CheckShared(World w, Creature dragon)
    {
        if (!dragon.Locals.Objects.TryGetValue(SharedByLocal, out uint id)) return;
        if (w.Get(id) is Creature c && c.Area == dragon.Area && Vector3.Distance(c.Position, dragon.Position) <= Apart) return;
        var spells = Shared(dragon);
        w.System<EffectSystem>().RemoveWhere(dragon, e => e.Creator == id && spells.Contains(e.SpellId));
        dragon.Locals.Objects.Remove(SharedByLocal);
        dragon.Locals.Strings.Remove(SharedSpellsLocal);
    }
}
