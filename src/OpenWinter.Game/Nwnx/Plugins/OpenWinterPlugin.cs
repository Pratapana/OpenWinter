using System.Numerics;
using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Nwnx.Plugins;

/// <summary>
/// OpenWinter's own script functions (NWNXCall "NWNX_OpenWinter"). An engine without them pushes nothing, so a script
/// that pops 0 falls back to what it did before.
/// </summary>
static class OpenWinterPlugin
{
    /// <summary>
    /// JumpArc (push the destination location, then the creature; pops the flight time in seconds, 0 if refused):
    /// clients draw the creature flying there in an arc, and it moves there when the flight ends. The creature's
    /// position for the rules changes only then. The destination must be in the creature's area.
    /// </summary>
    [NwnxFunc("OpenWinter", "JumpArc")]
    static void JumpArc(NwnxCall n)
    {
        var o = n.PopObject();
        var dest = n.PopLocation();
        var w = n.World;
        if (o is not Creature { Area: { } area } c || dest.Area != area.Id) { n.Push(0f); return; }
        var from = c.Position;
        var to = dest.Position;
        var flat = new Vector2(to.X - from.X, to.Y - from.Y);
        float distance = flat.Length();
        float duration = Math.Clamp(0.4f + distance * 0.05f, 0.5f, 1.2f);
        float height = Math.Clamp(0.6f + distance * 0.12f, 0.8f, 2.5f);
        float facing = distance > 0.01f ? MathF.Atan2(flat.Y, flat.X) * 180f / MathF.PI : c.FacingDegrees;
        c.FacingDegrees = facing < 0 ? facing + 360f : facing;
        w.Output?.Notify("jump-arc", c, new { to = new[] { to.X, to.Y, to.Z }, duration, height });
        uint id = c.Id;
        var landing = new Location(dest.Area, to, c.FacingDegrees);
        w.After(duration, () =>
        {
            // Gone, dead or taken elsewhere in flight: it does not land.
            if (w.Get(id) is Creature { IsDead: false } flyer && flyer.Area == area) w.Jump(flyer, landing);
        });
        n.Push(duration);
    }
}
