using OpenWinter.Game.Rules;
using OpenWinter.Game.Scripting;
using System.Text.Json.Nodes;

namespace OpenWinter.Game.Requests;

/// <summary>
/// The player's active spells for the status window ("active-effects", polled by the client): the spell that
/// caused each effect, its icon, how long it still lasts, and whether this player cast it.
/// </summary>
public static class EffectRequests
{
    [ClientRequest("active-effects")]
    static void Active(Request r)
    {
        if (r.World.Output is not { } output) return;
        var pc = r.Player;
        var k = EffectConstants.Of(r.World);
        var effects = r.World.System<EffectSystem>();
        double now = r.World.Time;
        var list = new JsonArray();
        foreach (var e in pc.Effects)
        {
            if (e.Hidden) continue;
            double remaining = e.DurationType == k.Permanent ? -1 : Math.Max(0, e.ExpiresAt - now);
            list.Add(new JsonObject
            {
                ["icon"] = effects.IconFor(e),
                ["spell"] = e.SpellId,
                ["remaining"] = Math.Round(remaining, 1),
                ["self"] = e.Creator == pc.Id,
            });
        }
        var payload = new JsonObject { ["effects"] = list };
        output.Notify("active-effects", pc, payload, pc);
    }
}
