using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

/// <summary>How well a creature sees in the dark.</summary>
public enum NightSight { None = 0, LowLight = 1, Dark = 2 }

/// <summary>
/// The racial Darkvision and Low-light Vision feats ("lets the character see in the dark", low-light not as far).
/// The client brightens dark places for the controlled creature by this, and at night such an observer doesn't take
/// the penalty for having no light (<see cref="Skills.SkillSystem.NightModifier"/>).
/// </summary>
public static partial class CreatureRules
{
    public const int FeatDarkvision = 228, FeatLowLightVision = 354;

    public static NightSight NightSightOf(World world, Creature c)
    {
        if (HasFeat(world, c, FeatDarkvision, ignoreUses: true)) return NightSight.Dark;
        // The ultravision effect (the Darkvision spell, true seeing's relatives) sees at least as well.
        if (c.Effects.Any(e => e.Type == Combat.CombatK.EffectUltravision)) return NightSight.Dark;
        return HasFeat(world, c, FeatLowLightVision, ignoreUses: true) ? NightSight.LowLight : NightSight.None;
    }
}
