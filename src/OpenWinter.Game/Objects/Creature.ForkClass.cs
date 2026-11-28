namespace OpenWinter.Game.Objects;

/// <summary>State the fork's class rules keep on a creature.</summary>
public sealed partial class Creature
{
    /// <summary>When another creature last hurt this one in melee, and who (Opportunistic Strike).</summary>
    public double LastMeleeHitAt = double.NegativeInfinity;
    public uint LastMeleeHitBy = InvalidId;
}
