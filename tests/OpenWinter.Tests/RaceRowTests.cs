using System.Text;
using OpenWinter.Aurora.Formats;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Progression;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// Race rows past 255 (the fork's added races) survive creation and saving, and race cards get a source tag from the
/// racialtypes.2da ForkSource column.
/// </summary>
public class RaceRowTests
{
    const int Human = 6, Fighter = 4, NewRace = 281;

    /// <summary>Stock data plus rows up to 281; the last one is a copy of the human row tagged ZH.</summary>
    static World Make(bool prc = false)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var lines = Encoding.Latin1.GetString(rm.Read("racialtypes", ResType.TwoDA)!).Replace("\r", "").TrimEnd('\n').Split('\n').ToList();
        int head = lines.FindIndex(l => l.Contains("PlayerRace"));
        lines[head] += " ForkSource";
        string human = "";
        int last = 0;
        for (int i = head + 1; i < lines.Count; i++)
        {
            var first = lines[i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0];
            last = int.Parse(first);
            lines[i] = lines[i].TrimEnd() + " ****";
            if (last == Human) human = lines[i][(lines[i].IndexOf(first, StringComparison.Ordinal) + first.Length)..];
        }
        int columns = lines[head].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
        for (int row = last + 1; row < NewRace; row++) lines.Add(row + string.Concat(Enumerable.Repeat(" ****", columns)));
        lines.Add(NewRace + human[..human.LastIndexOf("****", StringComparison.Ordinal)] + "ZH");
        var source = new MemorySource("extended races");
        source.Set(ResKey.Of("racialtypes", ResType.TwoDA), Encoding.Latin1.GetBytes(string.Join("\n", lines) + "\n"));
        if (prc) source.Set(ResKey.Of("prc_onenter", ResType.Ncs), new byte[] { 1 });
        rm.AddFirst(source);
        return new World(rm);
    }

    [DataFact]
    public void ARacePastRow255SurvivesCreationAndSaving()
    {
        var w = Make();
        var n = ProgressionTests.Spec(w, NewRace, Fighter);
        var built = CharacterFactory.Build(w, n);
        Assert.True(built.Ok, string.Join("; ", built.Errors));
        var loaded = w.Creatures.FromTemplate(Gff.Read(Gff.Write(built.Bic!, "BIC ")));
        Assert.Equal(NewRace, (int)loaded.Race);
        // The engine's own serialisation (server vault, saves).
        var again = ObjectSerializer.CreatureGff(w, loaded, 0, asCharacter: true);
        var twice = w.Creatures.FromTemplate(Gff.Read(Gff.Write(again, "BIC ")));
        Assert.Equal(NewRace, (int)twice.Race);
    }

    [DataFact]
    public void StockRacesStayBytes()
    {
        var w = Make();
        var built = CharacterFactory.Build(w, ProgressionTests.Spec(w, Human, Fighter));
        Assert.Equal(GffType.Byte, built.Bic!.Field("Race")!.Type); // files stay as the original writes them
    }

    [DataTheory]
    [InlineData(false, Human, "")]
    [InlineData(true, 0, "")]
    [InlineData(true, Human, "")]
    [InlineData(true, 7, "PRC8")]
    [InlineData(false, 7, "")]
    [InlineData(true, NewRace, "ZH")]
    [InlineData(false, NewRace, "ZH")]
    public void TagsTheRaceSource(bool prc, int race, string tag) => Assert.Equal(tag, ProgressionRules.RaceSource(Make(prc), race));
}
