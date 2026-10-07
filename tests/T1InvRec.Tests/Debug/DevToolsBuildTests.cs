using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

public sealed class DevToolsBuildTests {
    [Fact]
    public void Enabled_MatchesCompileDefine() {
#if T1_DEVTOOLS
        Assert.True(DevToolsBuild.Enabled);
#else
        Assert.False(DevToolsBuild.Enabled);
#endif
    }
}