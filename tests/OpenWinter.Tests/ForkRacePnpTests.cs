using System.Text;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Progression;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Skills;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Race data that differs between the classic and the tabletop rules: the ForkPnp columns of racialtypes.2da and fork_race_pnp.2da.</summary>
public class ForkRacePnpTests
{
    const int Elf = 1, Fighter = 4, Rogue = 8, Wizard = 10, Toughness = 40;
    static readonly string[] Columns = { "ForkSwim", "ForkPnpSwim", "ForkPnpStrAdjust", "ForkPnpConAdjust", "ForkPnpIntAdjust", "ForkPnpFavored" };

    static ResMan Base()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        return rm;
    }

    /// <summary>The stock racialtypes.2da with the fork's columns added; only the elf's row has values.</summary>
    static byte[] RaceTable(ResMan rm, string[] elf)
    {
        var lines = Encoding.Latin1.GetString(rm.Read("racialtypes", ResType.TwoDA)!).Replace("\r", "").Split('\n').ToList();
        int header = lines.FindIndex(1, l => l.Trim().Length > 0);
        lines[header] = lines[header].TrimEnd() + " " + string.Join(" ", Columns);
        for (int i = header + 1; i < lines.Count; i++)
        {
            if (lines[i].Trim().Length == 0) continue;
            bool isElf = lines[i].TrimStart().Split(' ', '\t')[0] == Elf.ToString();
            lines[i] = lines[i].TrimEnd() + " " + string.Join(" ", isElf ? elf : Columns.Select(_ => "****"));
        }
        return Encoding.Latin1.GetBytes(string.Join("\r\n", lines));
    }

    static World Make(bool classic, string? raceFeats = null)
    {
        var rm = Base();
        var source = new MemorySource("fork race pnp");
        //                                   swim  pnpSwim  pnpStr  pnpCon  pnpInt  pnpFavored
        source.Set(ResKey.Of("racialtypes", ResType.TwoDA), RaceTable(rm, new[] { "20", "0", "****", "0", "-2", Fighter.ToString() }));
        if (raceFeats != null)
            source.Set(ResKey.Of("fork_race_pnp", ResType.TwoDA), Encoding.ASCII.GetBytes("2DA V2.0\r\n\r\n    Race Feat Op\r\n" + raceFeats));
        rm.AddFirst(source);
        var w = new World(rm);
        if (classic) w.Module.Locals.Ints[SkillSystem.ClassicRulesVariable] = 1;
        return w;
    }

    [DataTheory]
    [InlineData(false, NwRules.AbilityStr, 0)]      // blank column: the same as classic
    [InlineData(false, NwRules.AbilityCon, 0)]      // an explicit 0 replaces the elf's -2
    [InlineData(false, NwRules.AbilityInt, -2)]
    [InlineData(false, NwRules.AbilityDex, 2)]      // no tabletop column at all
    [InlineData(true, NwRules.AbilityCon, -2)]
    [InlineData(true, NwRules.AbilityInt, 0)]
    public void RacialAbilityAdjustmentFollowsTheRules(bool classic, int ability, int expected)
    {
        var w = Make(classic);
        Assert.Equal(expected, ProgressionRules.RacialAdjustment(w, Elf, ability));
        var c = new Creature { Race = Elf };
        c.Abilities[ability] = 10;
        Assert.Equal(10 + expected, CreatureRules.BaseAbility(w, c, ability));
    }

    [DataTheory]
    [InlineData(false, "1.0")]      // tabletop: the fighter is favoured, the two level 1 classes are level with each other
    [InlineData(true, "0.8")]       // classic: the wizard is favoured, the rogue lags the fighter
    public void FavoredClassFollowsTheRules(bool classic, string factor)
    {
        var w = Make(classic);
        var c = new Creature { Race = Elf };
        c.Classes.Add(new CreatureClass { Class = Fighter, Level = 3 });
        c.Classes.Add(new CreatureClass { Class = Rogue, Level = 1 });
        c.Classes.Add(new CreatureClass { Class = Wizard, Level = 1 });
        Assert.Equal(decimal.Parse(factor, System.Globalization.CultureInfo.InvariantCulture), CreatureRules.MulticlassXPFactor(w, c));
    }

    [DataTheory]
    [InlineData(false, 0)]
    [InlineData(true, 20)]
    public void SwimSpeedFollowsTheRules(bool classic, int feet) =>
        Assert.Equal(feet, CreatureRules.SwimSpeed(Make(classic), new Creature { Race = Elf }));

    [DataFact]
    public void RaceFeatsAreRemovedAndAddedOnlyUnderTabletopRules()
    {
        var plain = ProgressionRules.GrantedFeats(Make(false), Elf, Fighter, 1, true);
        var raceOnly = plain.Except(ProgressionRules.GrantedFeats(Make(false), Elf, Fighter, 1, false)).ToList();
        int removed = raceOnly[0];
        Assert.DoesNotContain(Toughness, plain);
        string table = $"0 {Elf} {removed} remove\r\n1 {Elf} {Toughness} add\r\n2 0 {raceOnly[1]} remove\r\n";   // row 2 is another race's

        var tabletop = ProgressionRules.GrantedFeats(Make(false, table), Elf, Fighter, 1, true);
        Assert.DoesNotContain(removed, tabletop);
        Assert.Contains(Toughness, tabletop);
        Assert.Contains(raceOnly[1], tabletop);
        Assert.Equal(plain.Count, tabletop.Count);

        Assert.Equal(plain, ProgressionRules.GrantedFeats(Make(true, table), Elf, Fighter, 1, true));
        Assert.DoesNotContain(Toughness, ProgressionRules.GrantedFeats(Make(false, table), Elf, Fighter, 2, false));
    }
}
