using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

public sealed class DebugDayClockTests {
    [Theory]
    [InlineData("18", "18:00")]
    [InlineData("7:30", "07:30")]
    [InlineData("0", "00:00")]
    [InlineData("23:59", "23:59")]
    [InlineData("9:05:00", "09:05")]
    public void TryParse_AcceptsHourAndClock(string token, string clock) {
        Assert.True(DebugDayClock.TryParse(token, out var time));
        Assert.Equal(clock, DebugDayClock.Format(time));
    }

    [Theory]
    [InlineData("")]
    [InlineData("24")]
    [InlineData("7:60")]
    [InlineData("noon")]
    public void TryParse_RejectsBadTokens(string token) {
        Assert.False(DebugDayClock.TryParse(token, out _));
    }
}
