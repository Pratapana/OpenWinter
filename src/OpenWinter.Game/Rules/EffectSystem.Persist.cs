using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

public sealed partial class EffectSystem
{
    /// <summary>The id the next effect will follow (effects put on after this call have a higher UniqueId).</summary>
    public long LastId => _nextId;

    /// <summary>
    /// Makes the temporary effects a spell cast has put on anyone since <paramref name="afterId"/> last <paramref name="seconds"/> (Persistent Spell),
    /// and the area-effect objects that were not in <paramref name="knownAreas"/> before it (their effect ids aren't always numbered when they are made).
    /// </summary>
    public void Persist(long afterId, uint creator, int spell, float seconds, ISet<uint>? knownAreas = null)
    {
        foreach (var target in _tracked.ToList())
            foreach (var e in target.Effects)
                if (e.UniqueId > afterId && e.Creator == creator && e.SpellId == spell && e.DurationType == K.Temporary && e.Duration < seconds)
                {
                    e.Duration = seconds;
                    e.ExpiresAt = e.AppliedAt + seconds;
                }
        // The area-effect objects the spell made (a Fog, a Wall) and the auras it put on someone: they were created with the
        // spell's own duration, so they last a day from now.
        foreach (var aoe in _world.AllObjects.OfType<AreaOfEffect>().ToList())
            if ((knownAreas != null ? !knownAreas.Contains(aoe.Id) : aoe.EffectId > afterId) && aoe.Creator == creator && aoe.SpellId == spell && aoe.ExpiresAt > 0 && aoe.ExpiresAt < _world.Time + seconds)
                aoe.ExpiresAt = _world.Time + seconds;
    }
}
