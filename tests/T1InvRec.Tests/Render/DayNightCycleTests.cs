using Microsoft.Xna.Framework;
using T1InvRec.Data.Debug;
using T1InvRec.Render.Shaders;

namespace T1InvRec.Tests.Render;

public sealed class DayNightCycleTests {
    [Fact]
    public void MidnightAmbient_IsDarkButNotBlack() {
        var cycle = new DayNightCycle();
        cycle.SetTime(DebugDayClock.AtHour(0));
        Assert.True(cycle.Ambient.R > 2);
        Assert.True(cycle.Ambient.G > 2);
        Assert.True(cycle.Ambient.B > 8);
        Assert.True(cycle.Ambient.R < 16);
        Assert.True(cycle.Ambient.G < 18);
        Assert.True(cycle.Ambient.B < 28);
    }

    [Fact]
    public void Albedo_NightHidesColorAsSilhouettes() {
        var cycle = new DayNightCycle();
        cycle.SetTime(DebugDayClock.AtHour(0));
        var night = DayNightCycle.Albedo(cycle.Ambient);
        cycle.SetTime(DebugDayClock.AtHour(12));
        var noon = DayNightCycle.Albedo(cycle.Ambient);
        Assert.True(night.R < 24);
        Assert.True(night.G < 26);
        Assert.True(night.B < 36);
        Assert.True(night.R > 4);
        Assert.True(night.R < noon.R / 8);
        Assert.True(night.G < noon.G / 8);
        Assert.True(night.B < noon.B / 6);
    }

    [Fact]
    public void NightHoldsFromLateEveningThroughPredawn() {
        var cycle = new DayNightCycle();
        cycle.SetTime(DebugDayClock.AtHour(0));
        var midnight = cycle.Ambient;
        cycle.SetTime(DebugDayClock.AtHour(22));
        Assert.Equal(midnight, cycle.Ambient);
        cycle.SetTime(DebugDayClock.AtHour(3));
        Assert.Equal(midnight, cycle.Ambient);
        cycle.SetTime(DebugDayClock.AtHour(12));
        Assert.Equal(Color.White, cycle.Ambient);
    }

    [Fact]
    public void SetTime_JumpsClock_CycleKeepsRunning() {
        var cycle = new DayNightCycle();
        cycle.SetTime(DebugDayClock.AtHourMinute(7, 30));
        Assert.False(cycle.Frozen);
        Assert.Equal("07:30", cycle.ClockText);
        cycle.Update(60f, 1f);
        Assert.NotEqual("07:30", cycle.ClockText);
    }

    [Fact]
    public void FreezeAt_HoldsTime_UnfreezeContinues() {
        var cycle = new DayNightCycle();
        cycle.FreezeAt(DebugDayClock.AtHourMinute(7, 30));
        Assert.True(cycle.Frozen);
        Assert.Equal("07:30", cycle.ClockText);
        cycle.Update(60f, 1f);
        Assert.Equal("07:30", cycle.ClockText);

        cycle.Unfreeze();
        Assert.False(cycle.Frozen);
        cycle.Update(60f, 1f);
        Assert.NotEqual("07:30", cycle.ClockText);
    }

    [Fact]
    public void ScaledStep_HoldIsZero_AndScalesBySpeed() {
        Assert.Equal(0f, DayNightCycle.ScaledStep(0.5f, 8f, hold: true));
        Assert.Equal(0f, DayNightCycle.ScaledStep(0f, 8f, hold: false));
        Assert.Equal(4f, DayNightCycle.ScaledStep(0.5f, 8f, hold: false));
        Assert.Equal(1.5f, DayNightCycle.ScaledStep(0.5f, 3f, hold: false));
    }

    [Fact]
    public void Update_FasterWhenDayNightSpeedHigher() {
        var slow = new DayNightCycle();
        var fast = new DayNightCycle();
        slow.Update(1f, 1f);
        fast.Update(1f, 8f);
        var slowDelta = slow.TimeOfDay - 0.35f;
        var fastDelta = fast.TimeOfDay - 0.35f;
        Assert.True(fastDelta > slowDelta);
        Assert.Equal(8f * slowDelta, fastDelta, 5);
    }
}
