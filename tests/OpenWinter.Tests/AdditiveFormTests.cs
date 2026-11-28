using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Scripting;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// A polymorph normally gives the form's own Strength, Constitution and Dexterity. With the creature local OW_FORM_ADD = 1 (the
/// Bear Warrior's Bear Form) the form's bonuses add to the creature's own scores and replace the Barbarian Rage's.
/// </summary>
public class AdditiveFormTests
{
    static Effect Fx(int type, int spell, params int[] ints)
    {
        var e = new Effect { Type = type, DurationType = 1, SpellId = spell };
        for (int i = 0; i < ints.Length; i++) e.Ints[i] = ints[i];
        return e;
    }

    [DataFact]
    public void AnAddingFormAddsItsBonusesAndTakesOverFromTheRage()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Bear");
        var w = f.Server.World;
        var pc = session.Creature!;
        pc.Abilities[NwRules.AbilityStr] = 16; pc.Abilities[NwRules.AbilityCon] = 14; pc.Abilities[NwRules.AbilityDex] = 12;
        int Str() => CreatureRules.AbilityScore(w, pc, NwRules.AbilityStr);
        int Con() => CreatureRules.AbilityScore(w, pc, NwRules.AbilityCon);
        int Dex() => CreatureRules.AbilityScore(w, pc, NwRules.AbilityDex);
        int s0 = Str(), c0 = Con(), d0 = Dex();                         // with the racial adjustments
        pc.Effects.Add(Fx(NwRules.EffectAbilityIncrease, CreatureRules.BarbarianRageSpell, NwRules.AbilityStr, 4));
        pc.Effects.Add(Fx(NwRules.EffectAbilityIncrease, CreatureRules.BarbarianRageSpell, NwRules.AbilityCon, 4));
        Assert.Equal(s0 + 4, Str());                                    // the rage alone
        Assert.Equal(c0 + 4, Con());

        pc.PolymorphForm = new PolymorphState { Row = 21, Str = 27, Con = 19, Dex = 13 };
        Assert.Equal(27, CreatureRules.BaseAbility(w, pc, NwRules.AbilityStr));   // an ordinary polymorph replaces the scores

        pc.Locals.Ints[CreatureRules.FormAddLocal] = 1;                 // Bear Form: the black bear's +8 / +2 / +4
        pc.Locals.Ints["OW_FORM_STR"] = 8; pc.Locals.Ints["OW_FORM_DEX"] = 2; pc.Locals.Ints["OW_FORM_CON"] = 4;
        Assert.Equal(s0 + 8, Str());                                    // own score + 8, the rage's +4 is gone
        Assert.Equal(c0 + 4, Con());
        Assert.Equal(d0 + 2, Dex());

        pc.Locals.Ints["OW_FORM_STR"] = 20;                             // the dire bear's +20
        Assert.Equal(s0 + 20, Str());
        pc.PolymorphForm = null;                                        // back to the own shape: the rage's bonus counts again
        Assert.Equal(s0 + 4, Str());
    }
}
