using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;

namespace T1InvRec.Tests.Data;

public sealed class MenuSetupTests {
    [Fact]
    public void DefaultSkirmish_HasEightSlots_HumanAndCompetentAi() {
        var setup = MatchSetup.DefaultSkirmish();
        Assert.Equal(8, setup.Slots.Count);
        Assert.Equal(8, setup.PlayerSlots);
        Assert.Equal(MatchSlotKind.Human, setup.Slots[0].Kind);
        Assert.Equal(MatchSlotKind.Ai, setup.Slots[1].Kind);
        Assert.Equal(AiDifficulty.Competent, setup.Slots[1].Difficulty);
        Assert.Equal(SlotPalette.NaafIndex, setup.Slots[0].ColorIndex);
        Assert.Equal(SlotPalette.AcfIndex, setup.Slots[1].ColorIndex);
        Assert.All(setup.Slots.Skip(2), slot => Assert.Equal(MatchSlotKind.Open, slot.Kind));
        Assert.True(MatchSlotRules.Evaluate(setup).CanStart);
    }

    [Fact]
    public void DuelMap_ShowsTwoSlots_AndBlocksSameTeam() {
        var setup = MatchSetup.DefaultSkirmish();
        SkirmishMapCatalog.Apply(setup, SkirmishMapCatalog.Find("Sk_1v1_hilo"));
        Assert.Equal(2, setup.PlayerSlots);
        Assert.Equal(2, setup.Slots.Count);
        setup.Slots[1].Team = setup.Slots[0].Team;
        var report = MatchSlotRules.Evaluate(setup);
        Assert.False(report.CanStart);
        Assert.Equal("ui.skirmish.rule.min_teams", report.HintKey);
    }

    [Fact]
    public void Catalog_HasEightTestMaps_From1v1To4v4() {
        var maps = SkirmishMapCatalog.All();
        Assert.Equal(8, maps.Count);
        Assert.Equal(2, SkirmishMapCatalog.PlayerSlotsFor("Sk_1v1_hilo"));
        Assert.Equal(4, SkirmishMapCatalog.PlayerSlotsFor("Sk_2v2_ridge"));
        Assert.Equal(6, SkirmishMapCatalog.PlayerSlotsFor("Sk_3v3_delta"));
        Assert.Equal(8, SkirmishMapCatalog.PlayerSlotsFor("Sk_4v4_atoll"));
        foreach (var map in maps) {
            Assert.StartsWith("Sk_", map.Id, StringComparison.Ordinal);
            Assert.Equal(map.Versus * 2, map.PlayerSlots);
        }

        var sizes = maps.Select(m => (m.Width, m.Height)).Distinct().ToList();
        Assert.True(sizes.Count >= 6);
    }

    [Fact]
    public void OccupiedSlots_CanShareATeamLetter() {
        var setup = MatchSetup.DefaultSkirmish();
        setup.Slots[2].Kind = MatchSlotKind.Ai;
        setup.Slots[2].Team = setup.Slots[0].Team;
        setup.Slots[2].Faction = FactionId.UFO_Kethrani;
        setup.Slots[2].Position = 2;
        setup.Slots[2].ColorIndex = SlotPalette.KethraniIndex;
        MatchSlotRules.Repair(setup);
        Assert.Equal(setup.Slots[0].Team, setup.Slots[2].Team);
        Assert.True(MatchSlotRules.TeamTaken(setup, 2, setup.Slots[0].Team));
        Assert.True(MatchSlotRules.TeamFree(setup, 2, setup.Slots[0].Team));
        Assert.True(MatchSlotRules.Evaluate(setup).CanStart);
    }

    [Fact]
    public void ActivatingAi_StaysUnassignedUntilChosen() {
        var setup = MatchSetup.DefaultSkirmish();
        MatchSlotRules.ClearOpen(setup.Slots[1]);
        MatchSlotRules.Repair(setup);
        Assert.Null(MatchSlotRules.OccupantAt(setup, 1));
        setup.Slots[1].Kind = MatchSlotKind.Ai;
        setup.Slots[1].Difficulty = AiDifficulty.Competent;
        MatchSlotRules.FillNewOccupant(setup, 1);
        Assert.Equal(0, setup.Slots[1].Team);
        Assert.Equal(-1, setup.Slots[1].Position);
        Assert.Equal(-1, setup.Slots[1].ColorIndex);
        Assert.Equal(FactionId.None, setup.Slots[1].Faction);
        Assert.Null(MatchSlotRules.OccupantAt(setup, 1));
        MatchSlotRules.ClearOpen(setup.Slots[1]);
        Assert.True(MatchSlotRules.PositionFree(setup, 0, 1));
    }

    [Fact]
    public void TeamLetters_AreAThroughH() {
        Assert.Equal("A", SlotPalette.TeamLetter(0));
        Assert.Equal("H", SlotPalette.TeamLetter(7));
        Assert.Equal(8, SlotPalette.TeamCount);
    }

    [Fact]
    public void OpenSlots_DoNotHoldTeamPositionOrColor() {
        var setup = MatchSetup.DefaultSkirmish();
        MatchSlotRules.Repair(setup);
        Assert.All(setup.Slots.Skip(2), slot => {
            Assert.Equal(MatchSlotKind.Open, slot.Kind);
            Assert.Equal(0, slot.Team);
            Assert.Equal(-1, slot.Position);
            Assert.Equal(-1, slot.ColorIndex);
            Assert.Equal(FactionId.None, slot.Faction);
        });
        Assert.False(MatchSlotRules.ColorTaken(setup, 0, SlotPalette.KethraniIndex));
        Assert.True(MatchSlotRules.PositionFree(setup, 0, 2));
    }

    [Fact]
    public void OccupiedSlots_CannotShareColorOrPosition() {
        var setup = MatchSetup.DefaultSkirmish();
        setup.Slots[1].ColorIndex = setup.Slots[0].ColorIndex;
        MatchSlotRules.Repair(setup);
        Assert.NotEqual(setup.Slots[0].ColorIndex, setup.Slots[1].ColorIndex);
        setup.Slots[1].Position = setup.Slots[0].Position;
        MatchSlotRules.Repair(setup);
        Assert.NotEqual(setup.Slots[0].Position, setup.Slots[1].Position);
    }

    [Fact]
    public void OpenSlot_HasNoAssignmentUntilChosen() {
        var setup = MatchSetup.DefaultSkirmish();
        SkirmishMapCatalog.Apply(setup, SkirmishMapCatalog.Find("Sk_1v1_hilo"));
        Assert.Equal(2, setup.Slots.Count);
        setup.Slots[1].Kind = MatchSlotKind.Open;
        MatchSlotRules.Repair(setup);
        Assert.Equal(MatchSlotKind.Open, setup.Slots[1].Kind);
        Assert.Equal(0, setup.Slots[1].Team);
        Assert.Equal(-1, setup.Slots[1].Position);
        Assert.Equal(-1, setup.Slots[1].ColorIndex);
        Assert.False(MatchSlotRules.Occupied(setup.Slots[1]));
        Assert.False(MatchSlotRules.Evaluate(setup).CanStart);
        Assert.Equal("ui.skirmish.rule.min_players", MatchSlotRules.Evaluate(setup).HintKey);
    }

    [Fact]
    public void PlayerColumn_OpenThenDifficulty_IsAiNotHuman() {
        var slot = new MatchPlayerSlot { Kind = MatchSlotKind.Open, Position = 1 };
        Assert.Equal(0, AiDifficultyCatalog.PlayerColumnIndex(slot));
        AiDifficultyCatalog.ApplyPlayerColumn(slot, 1);
        Assert.Equal(MatchSlotKind.Ai, slot.Kind);
        Assert.Equal(AiDifficulty.CannonFodder, slot.Difficulty);
        AiDifficultyCatalog.ApplyPlayerColumn(slot, 7);
        Assert.Equal(AiDifficulty.ExtinctionEvent, slot.Difficulty);
        AiDifficultyCatalog.ApplyPlayerColumn(slot, 0);
        Assert.Equal(MatchSlotKind.Open, slot.Kind);
        Assert.Equal(AiDifficulty.ExtinctionEvent, AiDifficultyCatalog.FromLevel(7));
        Assert.Equal("7 Extinction Event", AiDifficultyCatalog.DebugLabel(7));
        Assert.True(AiDifficultyCatalog.TryParseLevel("0", out var zero));
        Assert.Equal(0, zero);
        Assert.False(AiDifficultyCatalog.TryParseLevel("8", out _));
    }

    [Fact]
    public void ApplyMapOnEnter_ResizesToMapPlayerCount() {
        var setup = MatchSetup.DefaultSkirmish();
        Assert.Equal(8, setup.Slots.Count);
        SkirmishMapCatalog.Apply(setup, SkirmishMapCatalog.Find("Sk_2v2_ridge"));
        Assert.Equal(4, setup.PlayerSlots);
        Assert.Equal(4, setup.Slots.Count);
        SkirmishMapCatalog.Apply(setup, SkirmishMapCatalog.Find(SkirmishMapCatalog.DefaultId));
        Assert.Equal(8, setup.Slots.Count);
    }

    [Fact]
    public void SpeedrunUnlock_HonorsDebugFlag() {
        var flags = new CampaignFlags { UnlockSpeedrun = true };
        Assert.True(CampaignLocks.SpeedrunUnlocked(flags));
    }

    [Fact]
    public void UnassignedTeamPosColor_CanStartWhenTwoSeatsExist() {
        var setup = MatchSetup.DefaultSkirmish();
        MatchSlotRules.ClearAssignments(setup.Slots[0]);
        MatchSlotRules.ClearAssignments(setup.Slots[1]);
        var report = MatchSlotRules.Evaluate(setup);
        Assert.True(report.CanStart);
        Assert.True(MatchSlotRules.CanFormTwoTeams([0, 0]));
        Assert.False(MatchSlotRules.CanFormTwoTeams([1, 1]));
        Assert.True(MatchSlotRules.CanFormTwoTeams([1, 0]));
        Assert.True(MatchSlotRules.CanFormTwoTeams([1, 2, 1]));
    }

    [Fact]
    public void FinalizeForLaunch_FillsUnassignedUniquelyAndSplitsTeams() {
        var setup = MatchSetup.DefaultSkirmish();
        MatchSlotRules.ClearAssignments(setup.Slots[0]);
        MatchSlotRules.ClearAssignments(setup.Slots[1]);
        MatchSlotRules.FinalizeForLaunch(setup);
        Assert.True(MatchSlotRules.Complete(setup.Slots[0], setup.PlayerSlots));
        Assert.True(MatchSlotRules.Complete(setup.Slots[1], setup.PlayerSlots));
        Assert.NotEqual(setup.Slots[0].Team, setup.Slots[1].Team);
        Assert.NotEqual(setup.Slots[0].ColorIndex, setup.Slots[1].ColorIndex);
        Assert.NotEqual(setup.Slots[0].Position, setup.Slots[1].Position);
    }

    [Fact]
    public void CanStartLobby_NeedsTwoTeamGroups() {
        Assert.False(MatchSlotRules.CanStartLobby([(1, false), (1, false)], 8));
        Assert.True(MatchSlotRules.CanStartLobby([(1, false), (2, false)], 8));
        Assert.True(MatchSlotRules.CanStartLobby([(0, false), (0, false)], 8));
        Assert.False(MatchSlotRules.CanStartLobby([(1, false), (0, true)], 8));
    }

    [Fact]
    public void RankCatalog_ParsesGrandDirectorVariant() {
        Assert.True(RankCatalog.TryParse("a11_grand_director_b", out var level, out var variant));
        Assert.Equal(11, level);
        Assert.Equal("b", variant);
        Assert.Equal("a11_grand_director_b", RankCatalog.Stem(level, variant));
    }
}
