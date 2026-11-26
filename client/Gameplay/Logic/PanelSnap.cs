namespace OpenWinter.Client.Gameplay;

/// <summary>A panel's rectangle on screen.</summary>
public readonly record struct PanelBox(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;
}

/// <summary>Where a dragged panel lands, and the lines it snapped to (null: that axis is free).</summary>
public readonly record struct SnapResult(float X, float Y, float? GuideX, float? GuideY);

/// <summary>
/// Snapping for dragged windows and HUD pieces. A panel snaps to the screen's edges (flush or at the margin) and
/// centre line, lines up with another panel's edges, and docks beside one (with a small gap) when they are level.
/// Each axis takes the nearest line within the threshold; the panel always stays on screen.
/// </summary>
public static class PanelSnap
{
    public const float Threshold = 12, Margin = 16, Gap = 8;

    public static SnapResult Move(PanelBox moving, IReadOnlyList<PanelBox> others, float screenWidth, float screenHeight, bool snap = true)
    {
        var (x, gx) = (moving.X, (float?)null);
        var (y, gy) = (moving.Y, (float?)null);
        if (snap)
        {
            (x, gx) = Axis(moving.X, moving.Width, screenWidth, others.Select(o =>
                (o.X, o.Right, Level: moving.Y < o.Bottom + Threshold && moving.Bottom > o.Y - Threshold)));
            (y, gy) = Axis(moving.Y, moving.Height, screenHeight, others.Select(o =>
                (o.Y, o.Bottom, Level: moving.X < o.Right + Threshold && moving.Right > o.X - Threshold)));
        }
        float cx = OnScreen(x, moving.Width, screenWidth), cy = OnScreen(y, moving.Height, screenHeight);
        return new SnapResult(cx, cy, cx == x ? gx : null, cy == y ? gy : null);
    }

    /// <summary>A position pulled back so the panel is on screen (its start stays visible when it is larger).</summary>
    public static float OnScreen(float position, float size, float screen) => Math.Clamp(position, 0, Math.Max(0, screen - size));

    static (float, float?) Axis(float position, float size, float screen, IEnumerable<(float Start, float End, bool Level)> others)
    {
        float best = position, distance = Threshold;
        float? guide = null;
        void Try(float candidate, float line)
        {
            float d = Math.Abs(candidate - position);
            if (d > distance || (d == distance && guide != null)) return;
            (best, distance, guide) = (candidate, d, line);
        }
        Try(0, 0);
        Try(Margin, Margin);
        Try(screen - size, screen);
        Try(screen - size - Margin, screen - Margin);
        Try((screen - size) / 2, screen / 2);
        foreach (var (start, end, level) in others)
        {
            Try(start, start);              // same near edge
            Try(end - size, end);           // same far edge
            if (!level) continue;
            Try(end + Gap, end + Gap);      // docked after it
            Try(start - Gap - size, start - Gap);
        }
        return (best, guide);
    }
}
