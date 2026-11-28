using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Skills;

/// <summary>
/// Decipher Script and Forgery on carried items (a fork addition, tabletop rules). Module authors mark items with item locals:
/// OW_FOREIGN_DC (int &gt; 0): the text is in a strange tongue or cipher with this DC; OW_DOC (int &gt; 0): a document that can be forged.
/// Nothing in the engine hides an undeciphered item's text; scripts read <see cref="Deciphered"/> (the creature local
/// OW_DECIPHERED_&lt;item tag&gt;) and a forged copy's item locals OW_FORGED and OW_FORGERY_CHECK (the forger's check, for the reader's
/// Forgery check to be compared with: the reader wins ties).
/// </summary>
public sealed partial class SkillSystem
{
    public const string SkillDecipher = "DecipherScript", SkillForgery = "Forgery",
        ForeignLocal = "OW_FOREIGN_DC", DocLocal = "OW_DOC", ForgedLocal = "OW_FORGED", ForgeCheckLocal = "OW_FORGERY_CHECK",
        DecipheredPrefix = "OW_DECIPHERED_", DecipherRanksPrefix = "OW_DECIPHER_RANKS_";

    public static bool Deciphered(Creature c, Item item) => c.Locals.Ints.GetValueOrDefault(DecipheredPrefix + item.Tag) != 0;

    /// <summary>
    /// Reads a strange script: a check against the item's DC. A failed try can't be repeated until the reader has more ranks
    /// in the skill; the result is remembered on the reader for items with the same tag.
    /// </summary>
    bool Decipher(Creature c, Item item, int skill)
    {
        if (_world.Inventory.Owner(item) != c) { Tell(c, "文书要拿在手上才能解读。"); return false; }
        int dc = item.Locals.Ints.GetValueOrDefault(ForeignLocal);
        if (dc <= 0 || Deciphered(c, item)) { Tell(c, "这份文字你已经看得懂。"); return false; }
        string retry = DecipherRanksPrefix + item.Tag;
        int ranks = Ranks(c, skill);
        if (c.Locals.Ints.TryGetValue(retry, out int failedAt) && ranks <= failedAt) { Tell(c, "你已经试过了，要等技能再长进才能再读。"); return false; }
        if (!Check(c, skill, dc).Success) { c.Locals.Ints[retry] = ranks; Tell(c, "你读不懂这份文字。"); return false; }
        c.Locals.Ints[DecipheredPrefix + item.Tag] = 1;
        c.Locals.Ints.Remove(retry);
        Tell(c, "你读懂了这份文字。");
        return true;
    }

    /// <summary>Copies a carried document by hand: the copy is marked forged and keeps the forger's check for scripts to compare.</summary>
    bool Forge(Creature c, Item doc, int skill)
    {
        if (_world.Inventory.Owner(doc) != c) { Tell(c, "文书要拿在手上才能仿造。"); return false; }
        if (doc.Locals.Ints.GetValueOrDefault(DocLocal) <= 0 || doc.Locals.Ints.GetValueOrDefault(ForgedLocal) != 0) { Tell(c, "这不是能仿造的文书。"); return false; }
        var roll = Check(c, skill, 0, feedback: false);
        var copy = _world.Inventory.CopyItem(doc, c, copyVars: true);
        if (copy == null) return false;
        copy.Locals.Ints[ForgedLocal] = 1;
        copy.Locals.Ints[ForgeCheckLocal] = roll.Total;
        Tell(c, $"你仿造了一份文书（伪造检定 {roll.Total}）。");
        return true;
    }
}
