using System.Text.Json;
using OpenWinter.Client.Gameplay.Logic;
using OpenWinter.Net;
using N = System.Numerics;

namespace OpenWinter.Client.Views;

public partial class CreatureView
{
    readonly JumpArcMotion _arc = new();

    public override float CameraLift => _arc.Active ? _arc.Lift : 0;

    /// <summary>The server announced a jump: draw it as an arc, which the camera follows along the ground only.</summary>
    public void JumpArc(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var a = root.GetProperty("to");
        var to = new N.Vector3(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());
        _bump.Cancel();
        _arc.Begin(Rendering.Convert.N(Position), Rendering.Convert.N(TargetPosition), to,
            root.GetProperty("duration").GetSingle(), root.GetProperty("height").GetSingle());
        Duck();
    }

    /// <summary>A crouch for take-off and landing, where the model has one.</summary>
    void Duck()
    {
        foreach (var clip in new[] { "dodgeduck", "cdodgeduck" })
            if (Animator?.HasClip(clip) == true)
            {
                PlayAnimation(new PlayAnimationMessage { ObjectId = ObjectId, Animation = clip });
                return;
            }
    }

    /// <summary>True while the arc places the creature.</summary>
    bool StepJumpArc(float delta)
    {
        if (!_arc.Active) return false;
        Position = Rendering.Convert.V(_arc.Step(delta));
        if (!_arc.Active) Duck();
        return true;
    }
}
