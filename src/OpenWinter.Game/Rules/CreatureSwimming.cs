using OpenWinter.Game.Areas;
using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

/// <summary>
/// Swimming (a fork addition; the original engine has none). A race with a swim speed in the racialtypes.2da column
/// ForkSwim (feet per round) may cross water too deep to walk in, at that speed against a walker's 30.
///
/// Tabletop rules (the module local OW_RULES_CLASSIC turns this off, leaving swimming to those races): a player of any
/// race may go into deep water. Without a swim speed, a Swim check (DC 10, the skill's modifier, or Strength without the
/// skill) is rolled each round of 6 seconds: a pass moves at half speed that round, a fail makes no headway. Drowning,
/// armour and load are not modelled.
/// </summary>
public static partial class CreatureRules
{
    const float WalkerFeet = 30f;

    /// <summary>Swim speed in feet; 0 for creatures that can't swim (every race without the column).</summary>
    public static int SwimSpeed(World world, Creature c) => Math.Max(0, world.Resources.TwoDA("racialtypes").GetInt(c.Race, "ForkSwim", 0));

    public const string LocalSwimRound = "OW_SWIM_ROUND", LocalSwimPass = "OW_SWIM_OK";
    public const int SwimDc = 10;
    const double RoundSeconds = 6.0;

    /// <summary>May the creature go into deep water: a race with a swim speed, and under tabletop rules any player.</summary>
    public static bool CanSwim(World world, Creature c) => SwimSpeed(world, c) > 0 || (c.IsPC && Tabletop(world));

    /// <summary>The Swim check against <see cref="SwimDc"/>.</summary>
    public static bool SwimPasses(int roll, int bonus) => roll + bonus >= SwimDc;

    /// <summary>Whether the creature has made this round's Swim check, rolling it at the round's first use.</summary>
    static bool SwimmingThisRound(World world, Creature c)
    {
        int round = (int)(world.Time / RoundSeconds);
        var ints = c.Locals.Ints;
        if (ints.GetValueOrDefault(LocalSwimRound, -1) == round) return ints.GetValueOrDefault(LocalSwimPass) != 0;
        var skills = world.System<Skills.SkillSystem>();
        int skill = skills.Added("Swim");
        int bonus = skill >= 0 ? skills.Bonus(c, skill) : Modifier(c.Abilities[NwRules.AbilityStr]);
        bool pass = SwimPasses(Random.Shared.Next(1, 21), bonus);
        ints[LocalSwimRound] = round;
        ints[LocalSwimPass] = pass ? 1 : 0;
        if (!pass) world.Output?.SendMessage(c, "You struggle against the water.");
        return pass;
    }

    /// <summary>The ground of the creature's area as it can move over it.</summary>
    public static Walkmesh GroundFor(World world, Creature c) =>
        CanSwim(world, c) ? c.Area!.Walkmesh.Swimming : c.Area!.Walkmesh;

    /// <summary>The creature is a swimmer and has deep water, not walkable ground, under it.</summary>
    public static bool IsSwimming(World world, Creature c) =>
        c.Area is { } area && CanSwim(world, c)
        && area.Walkmesh.GroundHeight(c.Position.X, c.Position.Y, c.Position.Z) == null
        && area.Walkmesh.Swimming.GroundHeight(c.Position.X, c.Position.Y, c.Position.Z) != null;

    /// <summary>What the water does to the creature's movement rate (1 out of the water).</summary>
    public static float SwimSpeedFactor(World world, Creature c) =>
        !IsSwimming(world, c) ? 1f : SwimSpeed(world, c) is > 0 and var feet ? feet / WalkerFeet : SwimmingThisRound(world, c) ? 0.5f : 0f;
}
