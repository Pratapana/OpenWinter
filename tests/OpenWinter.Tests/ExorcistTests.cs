using System.Text;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Sacred Exorcist: Resist Possession's save bonus against mind-affecting spells cast by undead or outsiders (fork_class_magic.2da).</summary>
public class ExorcistTests
{
    const int ResistPossession = 27049, Charm = 5, Fireball = 6;

    [DataFact]
    public void ResistPossessionAddsTwoAgainstMindAffectingSpellsFromUndeadAndOutsidersOnly()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Exorcist");
        var w = f.Server.World; var pc = session.Creature!;
        var source = new MemorySource("fork class magic");
        source.Set(ResKey.Of("fork_class_magic", ResType.TwoDA), Encoding.ASCII.GetBytes(
            "2DA V2.0\r\n\r\n   Feat Kind Descriptor CasterRace Bonus\r\n0  27049 SAVE 0x10000 24 2\r\n1  27049 SAVE 0x10000 20 2\r\n"));
        source.Set(ResKey.Of("prc_spells", ResType.TwoDA), Encoding.ASCII.GetBytes(
            "2DA V2.0\r\n\r\n   Descriptor Subschool\r\n0 **** ****\r\n1 **** ****\r\n2 **** ****\r\n3 **** ****\r\n4 **** ****\r\n5 0x10000 ****\r\n6 0x1 ****\r\n"));
        w.Resources.AddFirst(source);
        var undead = w.Creatures.FromBlueprint("nw_goblina")!; undead.Race = 24;
        var beast = w.Creatures.FromBlueprint("nw_goblina")!; beast.Race = 8;
        Assert.Equal(0, CreatureRules.SpellSaveBonus(w, pc, Charm, undead));        // not an exorcist yet
        pc.Feats.Add(ResistPossession);
        Assert.Equal(2, CreatureRules.SpellSaveBonus(w, pc, Charm, undead));
        Assert.Equal(0, CreatureRules.SpellSaveBonus(w, pc, Charm, beast));
        Assert.Equal(0, CreatureRules.SpellSaveBonus(w, pc, Fireball, undead));
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.Equal(0, CreatureRules.SpellSaveBonus(w, pc, Charm, undead));
    }
}
