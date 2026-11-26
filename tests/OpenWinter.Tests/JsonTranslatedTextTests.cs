using System.Text.Json.Nodes;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Scripting;
using OpenWinter.Game.Scripting.Compiler;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// Script strings put into json are what NUI windows show. Translated (UTF-8) text must arrive as itself, not as
/// one character per byte; strings Windows-1252 can hold keep the original's byte-for-code-point form.
/// </summary>
public class JsonTranslatedTextTests
{
    [Theory]
    [InlineData("选择法术")]
    [InlineData("3 个剩余法术")]
    [InlineData("等级 1：“戏法”")]
    [InlineData("柯瑞隆·拉瑞斯安 é")]
    public void TranslatedTextIsStoredAsItself(string text)
    {
        Assert.Equal(text, JsonCore.FromScript(text));
        Assert.Equal(text, JsonCore.ToScript(text));
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("café ©")]
    [InlineData("it’s €")] // Windows-1252 bytes 0x92 and 0x80 become the code points of the same value
    public void Windows1252TextKeepsItsByteForm(string text)
    {
        var json = JsonCore.FromScript(text);
        Assert.All(json, c => Assert.True(c <= 0xFF));
        Assert.Equal(text, JsonCore.ToScript(json));
    }

    [DataFact]
    public void ScriptsPutChineseIntoJsonAndReadItBack()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var w = new World(rm);
        w.EnableScripts();
        w.Register(w.Module);
        w.Scripts!.VM.JitThreshold = -1;
        const string source = """
            void main() {
              json j = JsonObject();
              j = JsonObjectSet(j, "标题", JsonString("选择法术"));
              SetLocalString(GetModule(), "dump", JsonDump(j));
              SetLocalString(GetModule(), "back", JsonGetString(JsonObjectGet(j, "标题")));
              SetLocalString(GetModule(), "parsed", JsonGetString(JsonObjectGet(JsonParse("{\"t\":\"等级 1\"}"), "t")));
              SetLocalString(GetModule(), "again", JsonGetString(JsonObjectGet(JsonParse(JsonDump(j)), "标题")));
              SetLocalJson(GetModule(), "node", j);
            }
            """;
        var code = NssCompiler.Compile(source, "json_text", w.Scripts.Definitions, _ => null, out var error);
        Assert.True(code != null, error);
        w.Scripts.VM.Run(new NcsProgram("json_text", code!), w.Module.Id);
        var locals = w.Module.Locals;
        // The node itself is what a NUI window sends to the client.
        var node = Assert.IsType<JsonObject>(locals.Jsons.GetValue("node")!.Node);
        Assert.Equal("选择法术", node["标题"]!.GetValue<string>());
        Assert.Equal("选择法术", locals.Strings.GetValueOrDefault("back"));
        Assert.Equal("等级 1", locals.Strings.GetValueOrDefault("parsed"));
        Assert.Equal("选择法术", locals.Strings.GetValueOrDefault("again"));
    }
}
