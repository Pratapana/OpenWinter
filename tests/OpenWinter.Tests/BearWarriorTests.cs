using OpenWinter.Game;
using OpenWinter.Game.Combat;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Skills;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Bear Warrior: Rage +1/Day (an extra use of the barbarian rage) and Scent.</summary>
public class BearWarriorTests
{
    const int Rage = 293, RagePlus = 27028, Scent = 4795;

    [DataFact]
    public void RagePlusOneAddsAUseOfTheBarbarianRage()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Bear");
        var w = f.Server.World; var pc = session.Creature!;
        pc.Feats.Add(Rage);
        int before = CreatureRules.MaxFeatUses(w, pc, Rage);
        Assert.True(before > 0);
        pc.Feats.Add(RagePlus);
        Assert.Equal(before + 1, CreatureRules.MaxFeatUses(w, pc, Rage));
    }

    [DataFact]
    public void ScentFindsAHiderWithin30FeetOnly()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Bear");
        var w = f.Server.World; var pc = session.Creature!;
        var hider = w.Creatures.FromBlueprint("nw_goblina")!;
        hider.Skills[SkillIds.MoveSilently] = 100;                       // nobody hears this one
        var skills = w.System<SkillSystem>();
        Assert.False(skills.ListenSucceeds(pc, hider, 5f));
        pc.Feats.Add(Scent);
        Assert.True(skills.ListenSucceeds(pc, hider, 5f));               // inside 30 feet (9.1 m)
        Assert.False(skills.ListenSucceeds(pc, hider, 15f));
    }
}
