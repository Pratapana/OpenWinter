using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

public sealed partial class EffectSystem
{
    /// <summary>The id the next effect will follow (effects put on after this call have a higher UniqueId).</summary>
    public long LastId => _nextId;

    /// <summary>Makes the temporary effects a spell cast has put on anyone since <paramref name="afterId"/> last <paramref name="seconds"/> (Persistent Spell).</summary>
    public void Persist(long afterId, uint creator, int spell, float seconds)
    {
        foreach (var target in _tracked.ToList())
            foreach (var e in target.Effects)
                if (e.UniqueId > afterId && e.Creator == creator && e.SpellId == spell && e.DurationType == K.Temporary && e.Duration < seconds)
                {
                    e.Duration = seconds;
                    e.ExpiresAt = e.AppliedAt + seconds;
                }
    }
}
