using System.Numerics;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Scripting;

namespace OpenWinter.Game.Spells;

/// <summary>
/// The metamagic that changes what a cast does rather than what slot it takes (Complete Arcane, a fork addition; off under the classic rules):
/// Chain, Twin, Repeat, Split Ray, Delay and Energy Substitution. The spell's own script is run once for each time the spell takes effect;
/// what is different each time is who it is aimed at, when it runs and how the damage it deals is changed (<see cref="AdjustDamage"/>).
/// </summary>
public sealed partial class SpellSystem
{
    const float ThirtyFeet = 9.144f, RoundSeconds = 6f;

    /// <summary>The damage type Energy Substitution puts in place of an energy type while an impact script runs (0: none).</summary>
    public int EnergyOverride;
    /// <summary>A chained spell's secondary target is being hit: damage is halved, and halved again if it saves. <see cref="ChainDc"/> is the save DC.</summary>
    public bool ChainSecondary;
    public int ChainDc;
    /// <summary>The impact script just run dealt damage (a chained spell's secondaries save against the same DC then, four less otherwise).</summary>
    public bool DamageSeen;
    readonly Dictionary<uint, bool> _chainSaves = new();

    /// <summary>Called for each damage effect a script applies: Energy Substitution changes the energy type, a chained secondary takes half.</summary>
    public Effect AdjustDamage(Effect e, GameObject target)
    {
        DamageSeen = true;
        bool swap = EnergyOverride != 0 && ForkMetaMagic.IsEnergyDamage(e.Ints[1]) && e.Ints[1] != EnergyOverride;
        if (!swap && !ChainSecondary) return e;
        var copy = e.Clone();
        if (swap) copy.Ints[1] = EnergyOverride;
        if (ChainSecondary)
        {
            copy.Ints[0] /= 2;
            // One Reflex save for the whole spell on each secondary target: a success halves it again.
            if (!_chainSaves.TryGetValue(target.Id, out bool saved))
            {
                var caster = _world.Get(e.Creator);
                int result = CreatureRules.RollSpellSave(_world, target, NwRules.SaveReflex, ChainDc, NwRules.SaveTypeAll, caster, e.SpellId);
                _chainSaves[target.Id] = saved = result != CreatureRules.SaveFailed;
                if (result == CreatureRules.SaveImmune) _chainSaves[target.Id] = true;
            }
            if (saved) copy.Ints[0] /= 2;
        }
        return copy;
    }

    /// <summary>Runs the spell, once for each time its metamagic makes it take effect (see the class summary).</summary>
    public void RunImpact(GameObject caster, SpellCastInfo info, Item? item = null, string? impactScript = null)
    {
        int meta = info.MetaMagic;
        if (item != null || impactScript != null || info.FeatId >= 0 || caster is not Creature || !ForkMetaMagic.IsStaged(meta) || ForkMetaMagic.Classic(_world))
        {
            RunImpactOnce(caster, info, item, impactScript);
            return;
        }
        int baseMeta = ForkMetaMagic.Base(meta);
        var origin = _world.Get(info.Target)?.Position ?? info.TargetLocation.Position;
        void Go()
        {
            if (_world.Get(caster.Id) is not Creature { IsDestroyed: false } c) return;
            int outerEnergy = EnergyOverride;
            if (baseMeta == ForkMetaMagic.EnergySub) EnergyOverride = ForkMetaMagic.EnergyDamageType(ForkMetaMagic.EnergyOf(meta));
            try
            {
                DamageSeen = false;
                RunImpactOnce(c, info.Copy(), null, null);
                bool damaging = DamageSeen;
                switch (baseMeta)
                {
                    case ForkMetaMagic.Twin:
                        RunImpactOnce(c, info.Copy(), null, null);
                        break;
                    case ForkMetaMagic.Chain:
                        Chain(c, info, damaging);
                        break;
                    case ForkMetaMagic.SplitRay:
                        RunImpactOnce(c, Retarget(c, info, OtherTarget(c, info)), null, null);
                        break;
                    case ForkMetaMagic.Repeat:
                        _world.After(RoundSeconds, () =>
                        {
                            // Aimed at the same spot, and at the same target only if it is still within 30 feet of where it was.
                            if (_world.Get(caster.Id) is not { IsDestroyed: false } again) return;
                            var t = _world.Get(info.Target);
                            if (info.Target != GameObject.InvalidId && (t == null || t.IsDestroyed || Vector3.Distance(t.Position, origin) > ThirtyFeet)) return;
                            RunImpactOnce(again, info.Copy(), null, null);
                        });
                        break;
                }
            }
            finally { EnergyOverride = outerEnergy; }
        }
        if (baseMeta == ForkMetaMagic.Delay) _world.After(ForkMetaMagic.DelayBy(meta) * RoundSeconds, Go);
        else Go();
    }

    /// <summary>The creatures a chained spell arcs to: within 30 feet of the first target, up to the caster's level (20 at most), enemies for a harmful spell and the rest for a helpful one.</summary>
    void Chain(Creature caster, SpellCastInfo info, bool damaging)
    {
        if (_world.Get(info.Target) is not Creature primary || primary.Area == null) return;
        bool hostile = SpellTable.Hostile(_world, info.SpellId);
        var next = primary.Area.Objects.OfType<Creature>()
            .Where(o => o != caster && o != primary && !o.IsDead && Vector3.Distance(o.Position, primary.Position) <= ThirtyFeet && _world.Factions.IsEnemyOf(o, caster) == hostile)
            .OrderBy(o => Vector3.Distance(o.Position, primary.Position)).Take(Math.Clamp(info.CasterLevel, 1, 20)).ToList();
        if (next.Count == 0) return;
        caster.LastSpell = info;
        int dc = CreatureRules.SpellSaveDC(_world, caster);
        ChainSecondary = true;
        try
        {
            foreach (var target in next)
            {
                _chainSaves.Remove(target.Id);
                var copy = Retarget(caster, info, target);
                copy.SaveDC = damaging ? dc : dc - 4;        // without damage the arcs are harder to resist by four less
                ChainDc = copy.SaveDC;
                RunImpactOnce(caster, copy, null, null);
            }
        }
        finally { ChainSecondary = false; _chainSaves.Clear(); }
    }

    SpellCastInfo Retarget(GameObject caster, SpellCastInfo info, GameObject? target)
    {
        var copy = info.Copy();
        if (target != null) { copy.Target = target.Id; copy.TargetLocation = TargetLocationOf(target); }
        return copy;
    }

    /// <summary>The other ray of Split Ray: someone else within 30 feet of the first target (an enemy if the spell is harmful), else the same one.</summary>
    GameObject? OtherTarget(Creature caster, SpellCastInfo info)
    {
        if (_world.Get(info.Target) is not Creature first || first.Area == null) return _world.Get(info.Target);
        bool hostile = SpellTable.Hostile(_world, info.SpellId);
        return first.Area.Objects.OfType<Creature>()
            .Where(o => o != caster && o != first && !o.IsDead && Vector3.Distance(o.Position, first.Position) <= ThirtyFeet && _world.Factions.IsEnemyOf(o, caster) == hostile)
            .OrderBy(o => Vector3.Distance(o.Position, first.Position)).FirstOrDefault() ?? first;
    }
}
