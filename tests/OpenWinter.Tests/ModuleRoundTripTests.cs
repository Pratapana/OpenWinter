using System.Numerics;
using OpenWinter.Aurora.Formats;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// What survives going from one module to another and back with StartNewModule (the class-quest design leans on it):
/// the character and the locals on its items do, everything the module itself held does not.
/// </summary>
public class ModuleRoundTripTests
{
    [DataFact]
    public void CharacterAndItemLocalsSurviveThereAndBackButTheOldModuleStartsOver()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Traveller");
        var w = f.Server.World;
        var pc = session.Creature!;
        // A character with a high class row, feats, skill ranks, XP and gold.
        pc.Classes.Clear(); pc.Classes.Add(new CreatureClass { Class = 536, Level = 3 });
        pc.Classes.Add(new CreatureClass { Class = 4, Level = 2 });
        pc.Experience = 12345; pc.Gold = 777;
        pc.Feats.Add(27000); pc.Skills[5] = 7;
        // The quest record the design would keep: locals on a carried item, one on a container's child, one on worn gear.
        var book = w.Items.FromTemplate(new GffStruct().SetInt("BaseItem", 49).SetString("Tag", "class_journal"));
        w.Register(book); book.Possessor = pc.Id; pc.Inventory.Add(book);
        book.Locals.Ints["quest_stage"] = 3; book.Locals.Strings["return_module"] = "source"; book.Locals.Floats["score"] = 1.5f;
        var bag = w.Items.FromTemplate(new GffStruct().SetInt("BaseItem", 73).SetString("Tag", "bag"));
        w.Register(bag); bag.Possessor = pc.Id; pc.Inventory.Add(bag);
        var note = w.Items.FromTemplate(new GffStruct().SetInt("BaseItem", 49).SetString("Tag", "note"));
        w.Register(note); note.Possessor = bag.Id; bag.Inventory.Add(note); note.Locals.Ints["in_bag"] = 5;
        // What the host module itself holds: module and area locals, where the character stood.
        w.Module.Locals.Ints["campaign_chapter"] = 4;
        pc.Area!.Locals.Ints["area_state"] = 2;
        pc.Locals.Ints["pc_local"] = 1;
        pc.Position = new Vector3(5, 5, 0);

        f.Request("destination"); f.Server.Tick(.01f);
        var there = session.Creature!;
        Assert.Equal("new_area", there.Area!.ResRef);
        Assert.Equal(12345, there.Experience);
        Assert.Contains(there.Classes, c => c.Class == 536 && c.Level == 3);
        Assert.Contains(27000, there.Feats);
        Assert.Equal(7, there.Skills[5]);
        var journal = Assert.Single(there.Inventory, i => i.Tag == "class_journal");
        Assert.Equal(3, journal.Locals.Ints["quest_stage"]);
        Assert.Equal("source", journal.Locals.Strings["return_module"]);
        Assert.Equal(1.5f, journal.Locals.Floats["score"]);
        var bagThere = Assert.Single(there.Inventory, i => i.Tag == "bag");
        Assert.Equal(5, Assert.Single(bagThere.Inventory, i => i.Tag == "note").Locals.Ints["in_bag"]);
        Assert.Empty(there.Locals.Ints);                                  // the character's own locals are cleared
        Assert.DoesNotContain("campaign_chapter", f.Server.World.Module.Locals.Ints.Keys);

        // The quest module does its work, then sends the player back where the journal says.
        there.Experience += 500;
        journal.Locals.Ints["quest_stage"] = 9; journal.Locals.Ints["class_unlocked"] = 1;
        f.Request(journal.Locals.Strings["return_module"]); f.Server.Tick(.01f);

        var back = session.Creature!;
        Assert.NotSame(w, f.Server.World);
        Assert.Equal("old_area", back.Area!.ResRef);
        Assert.InRange(Vector3.Distance(back.Position, new Vector3(8, 8, 0)), 0, 1);   // the entry point, not (5,5)
        Assert.Equal(12845, back.Experience);
        Assert.Equal(777, back.Gold);
        var returned = Assert.Single(back.Inventory, i => i.Tag == "class_journal");
        Assert.Equal(9, returned.Locals.Ints["quest_stage"]);
        Assert.Equal(1, returned.Locals.Ints["class_unlocked"]);
        Assert.Equal(5, Assert.Single(Assert.Single(back.Inventory, i => i.Tag == "bag").Inventory).Locals.Ints["in_bag"]);
        Assert.DoesNotContain("campaign_chapter", f.Server.World.Module.Locals.Ints.Keys);   // the host module's progress is gone
        Assert.DoesNotContain("area_state", back.Area.Locals.Ints.Keys);
        Assert.Empty(back.Locals.Ints);
    }
}
