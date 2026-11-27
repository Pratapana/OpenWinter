using System.Numerics;

namespace OpenWinter.Client.Gameplay.Logic;

/// <summary>
/// The client's drawing of a jump the server announced ("jump-arc"): a parabola from where the creature is shown to
/// the destination, in area coordinates (Z up). The server moves the creature only when the flight ends.
/// </summary>
public sealed class JumpArcMotion
{
    /// <summary>How long the creature waits at the destination for the server's landing before giving up.</summary>
    const float Patience = 1f;
    /// <summary>The server finds free standing room near the destination; a position this close is the landing.</summary>
    const float LandingReach = 4f;

    public bool Active { get; private set; }
    /// <summary>How far above the straight line the arc is; the camera stays below by this much, or the arc can't be seen.</summary>
    public float Lift { get; private set; }
    Vector3 _from, _to, _serverOrigin;
    float _elapsed, _duration, _height;
    bool _landed;

    public void Begin(Vector3 shown, Vector3 serverOrigin, Vector3 destination, float duration, float height)
    {
        _from = shown;
        _serverOrigin = serverOrigin;
        _to = destination;
        _duration = Math.Max(0.01f, duration);
        _height = height;
        _elapsed = 0;
        _landed = false;
        Lift = 0;
        Active = true;
    }

    public Vector3 Step(float delta)
    {
        _elapsed += Math.Max(0, delta);
        float t = Math.Min(1f, _elapsed / _duration);
        if (t >= 1f && (_landed || _elapsed >= _duration + Patience)) Active = false;
        var p = Vector3.Lerp(_from, _to, t);
        Lift = _height * 4f * t * (1f - t);
        p.Z += Lift;
        return p;
    }

    /// <summary>A position from the server: still the start, the landing, or something else that ends the flight.</summary>
    public void Reconcile(Vector3 position, bool dead)
    {
        if (!Active) return;
        if (dead) { Stop(); return; }
        if (Vector3.DistanceSquared(position, _serverOrigin) < 0.01f) return;
        if (Vector3.Distance(position, _to) > LandingReach) { Stop(); return; }
        _to = position;
        _landed = true;
    }

    void Stop()
    {
        Active = false;
        Lift = 0;
    }
}
