using System.Runtime.CompilerServices;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Areas;
using OpenWinter.Game.Scripting;
using OpenWinter.Game.Scripting.Compiler;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// A world that has run scripts must be collectable once it is dropped (loading a game makes a new one): the script
/// iteration functions keep cursors, which once sat in static dictionaries holding every such world for good.
/// </summary>
public class WorldReleaseTests
{
    [DataTheory]
    [InlineData("object o = GetFirstArea(); o = GetNextArea();")]
    [InlineData("object o = GetFirstObjectInArea(GetFirstArea()); o = GetNextObjectInArea(GetFirstArea());")]
    [InlineData("location l = Location(GetFirstArea(), Vector(), 0.0); object o = GetFirstObjectInShape(SHAPE_SPHERE, 5.0, l); o = GetNextObjectInShape(SHAPE_SPHERE, 5.0, l);")]
    [InlineData("object o = GetFirstPC(); o = GetNextPC();")]
    public void AWorldThatIteratedIsReleased(string body)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var world = RunInNewWorld(rm, "void main() { " + body + " }");
        for (int i = 0; i < 3 && world.IsAlive; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
        Assert.False(world.IsAlive);
    }

    // Not inlined, so no local in the test keeps the world reachable.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference RunInNewWorld(ResMan rm, string source)
    {
        var w = new World(rm);
        w.EnableScripts();
        w.Scripts!.VM.JitThreshold = -1; // a background compile would hold the world until it finishes
        w.Register(w.Module);
        var area = new Area { ResRef = "release", Tag = "release" };
        w.Register(area);
        w.Areas.Add(area);
        var code = NssCompiler.Compile(source, "release_probe", w.Scripts.Definitions, _ => null, out var error);
        Assert.True(code != null, error);
        w.Scripts.VM.Run(new NcsProgram("release_probe", code!), w.Module.Id);
        return new WeakReference(w);
    }
}
