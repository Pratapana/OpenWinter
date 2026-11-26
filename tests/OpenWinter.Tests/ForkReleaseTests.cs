using OpenWinter.Content;
using Xunit;

namespace OpenWinter.Tests;

public class ForkReleaseTests
{
    [Theory]
    [InlineData("v0.2.0-zh.2", "v0.2.0-zh.1", true)]
    [InlineData("v0.2.0-zh.10", "v0.2.0-zh.9", true)]
    [InlineData("v0.3.0-zh.1", "v0.2.0-zh.9", true)]
    [InlineData("v0.2.0-zh.2", "v0.2.0-zh.2", false)]
    [InlineData("v0.2.0-zh.1", "v0.2.0-zh.2", false)]
    public void ComparesTagsByTheirNumbers(string tag, string than, bool newer) => Assert.Equal(newer, ForkRelease.IsNewer(tag, than));

    [Fact]
    public void ReadsOnlyThisForksTags()
    {
        Assert.Equal("v0.2.0-zh.3", ForkRelease.TagOf("""{"tag_name":"v0.2.0-zh.3","html_url":"https://example.invalid/"}"""));
        Assert.Null(ForkRelease.TagOf("""{"tag_name":"v0.3.0"}"""));
        Assert.Null(ForkRelease.TagOf("""{"tag_name":"v0.2.0-zh.3 <script>"}"""));
        Assert.Null(ForkRelease.TagOf("""{"message":"Not Found"}"""));
        Assert.Null(ForkRelease.TagOf("[]"));
        Assert.Null(ForkRelease.TagOf("not json"));
        Assert.Matches(@"^v\d+\.\d+\.\d+-zh\.\d+$", ForkRelease.Current);
    }
}
