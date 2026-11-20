using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Screens;

namespace T1InvRec.Tests.UI;

public sealed class MenuHostBattleReturnTests {
    private static MenuHost Host() {
        return new MenuHost(new UiScreenManager(), new UiContent());
    }

    [Fact]
    public void RestoreAfterBattle_FromEmptyStack_OpensMainMenu() {
        var host = Host();
        host.BattleReturn = BattleReturn.Root;
        host.RestoreAfterBattle();
        Assert.IsType<MainMenuScreen>(host.Screens.ActiveScreen);
        Assert.Equal(1, host.Screens.Depth);
    }

    [Fact]
    public void RestoreAfterBattle_SkirmishSetup_FromEmptyStack_DoesNotThrow() {
        var host = Host();
        host.Launch(MatchSetup.DefaultSkirmish());
        host.RestoreAfterBattle();
        Assert.IsType<SkirmishSetupScreen>(host.Screens.ActiveScreen);
        Assert.True(host.Screens.Depth >= 2);
        Assert.True(host.Skirmish.Slots.Count >= 2);
    }

    [Fact]
    public void DebugLaunch_ReturnsToRoot() {
        var host = Host();
        host.Launch(MatchSetup.DefaultSkirmish());
        host.BattleReturn = BattleReturn.Root;
        host.RestoreAfterBattle();
        Assert.IsType<MainMenuScreen>(host.Screens.ActiveScreen);
    }

    [Fact]
    public void SavePrefs_PushesDisplayAudioAndGameplay() {
        var host = Host();
        var display = 0;
        var audio = 0;
        var game = 0;
        host.ApplyDisplay += _ => display++;
        host.ApplyAudio += _ => audio++;
        host.ApplyGameplay += _ => game++;
        host.SavePrefs();
        Assert.Equal(1, display);
        Assert.Equal(1, audio);
        Assert.Equal(1, game);
        host.PushGameplay();
        Assert.Equal(2, game);
        Assert.Equal(1, display);
    }
}
