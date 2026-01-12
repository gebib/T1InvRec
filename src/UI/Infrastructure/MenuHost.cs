using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Input;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Localization;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Prefs;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;
using T1InvRec.UI.Screens;

namespace T1InvRec.UI.Infrastructure;

public sealed class MatchLaunch {
    public required MatchSetup Setup { get; init; }
}

public enum BattleReturn {
    Root,
    SkirmishSetup,
    MissionList,
    CustomHub
}

/// <summary>
///     Menu composition root: pack, flags, prefs, navigation, studio HTTP.
/// </summary>
public sealed class MenuHost {
    public MenuHost(UiScreenManager screens, UiContent content) {
        Screens = screens;
        Content = content;
        Skirmish = MatchSetup.DefaultSkirmish();
        Lan = MatchSetup.DefaultSkirmish();
        Lan.Kind = MatchKind.Lan;
        Custom = MatchSetup.DefaultSkirmish();
        Custom.Kind = MatchKind.Custom;
        Globe.Bounds = MenuChrome.GlobeBounds;
        Globe.UseAtlas = false;
        Globe.Style = UiButtonStyle.Compact;
        Globe.GlowOnHover = true;
        Globe.Clicked += CycleLocale;
    }

    public UiButton Globe { get; } = new();

    public UiScreenManager Screens { get; }
    public UiContent Content { get; }
    public MenuAudioHook Audio { get; } = new();
    public DataPack? Pack { get; set; }
    public CampaignFlags Flags { get; set; } = new();
    public UserPrefs Prefs { get; set; } = new();
    public IStudioMenuClient? Studio { get; set; }
    public IOnlineSession? Steam { get; set; }
    public Texture2D? SteamAvatar { get; set; }
    public UiTextField? FocusedField { get; set; }
    public InputLayout InputLayout { get; set; } = DefaultInputLayout.Create();
    public MenuKeyLayout MenuKeys { get; set; } = DefaultMenuLayout.Create();
    public MatchSetup Skirmish { get; }
    public MatchSetup Lan { get; }
    public MatchSetup Custom { get; }
    public float Time { get; private set; }
    public string FooterHint { get; set; } = "";
    public bool SpeedrunSelected { get; set; }
    public FactionId CampaignFaction { get; set; } = FactionId.NAAF;
    public string? CampaignMissionId { get; set; }
    public bool PendingSpeedrunWall { get; set; }
    public int SpeedrunWallFaction { get; set; }

    public event Action? EditorRequested;
    public event Action? QuitRequested;
    public event Action<MatchLaunch>? MatchRequested;
    public event Action? PersistFlags;
    public event Action? PersistPrefs;
    public event Action<UserPrefs>? ApplyDisplay;
    public event Action? ExitToMenuFromPause;
    public event Action? ResumeFromPause;
    public event Action? PersistInputLayout;
    public event Action? PersistMenuLayout;

    public UiModal Modal { get; } = new();
    public BattleReturn BattleReturn { get; set; } = BattleReturn.Root;

    public string DataHash => Pack?.DataHash ?? "";
    public string HashLine => T("ui.mp.hash_line", "pt1." + (Pack?.Registry.Pack.SimulationProtocol ?? 1), ShortHash(DataHash));
    public string StatusLine => Studio?.StatusLine ?? "";

    public void Tick(GameTime gameTime) {
        Time += (float)gameTime.ElapsedGameTime.TotalSeconds;
        Audio.EnsureAmbient();
    }

    public string T(string key) {
        return UiLocalizationBridge.Get(key);
    }

    public string T(string key, params object[] args) {
        return UiLocalizationBridge.Get(key, args);
    }

    public void OpenRoot() {
        Screens.SetScreen(new MainMenuScreen(this));
    }

    public void Push(UiScreen screen) {
        Screens.Push(screen);
    }

    public bool TryBack() {
        if (Modal.Visible) {
            Modal.Cancel();
            return true;
        }

        if (UiCycleField.Open is not null) {
            UiCycleField.CloseOpen();
            return true;
        }

        if (Screens.ActiveScreen?.TryEscape() == true) {
            return true;
        }

        return Screens.TryPop();
    }

    public void OpenSinglePlayer() {
        Push(new SinglePlayerScreen(this));
    }

    public void OpenCampaign() {
        SpeedrunSelected = false;
        Push(new CampaignSelectScreen(this));
    }

    public void OpenSpeedrun() {
        if (!CampaignLocks.SpeedrunUnlocked(Flags)) {
            return;
        }

        SpeedrunSelected = true;
        Flags.SpeedrunOptIn = true;
        PersistFlags?.Invoke();
        Push(new SpeedrunFactionScreen(this));
    }

    public void OpenSpeedrunWall() {
        Push(new SpeedrunWallScreen(this));
    }

    public void OpenSkirmish() {
        Push(new SkirmishPickScreen(this));
    }

    public void OpenSkirmishSetup(FactionId faction) {
        SkirmishMapCatalog.Apply(Skirmish, SkirmishMapCatalog.Find(Skirmish.MapId, Pack));
        Skirmish.Slots[0].Faction = faction;
        Skirmish.Slots[0].ColorIndex = SlotPalette.DefaultIndex(faction);
        for (var i = 1; i < Skirmish.Slots.Count; i++) {
            MatchSlotRules.ClearOpen(Skirmish.Slots[i]);
        }

        MatchSlotRules.Repair(Skirmish);
        Push(new SkirmishSetupScreen(this));
    }

    public void OpenMultiplayer() {
        if (!Prefs.SeenMultiplayerIntro) {
            Push(new MultiplayerFirstTimeScreen(this));
            return;
        }

        Push(new CustomMatchHubScreen(this));
    }

    public void OpenQuickMatch() {
        Push(new FindMatchScreen(this, lan: false));
    }

    public void OpenRankedMatch() {
        Push(new RankedMatchScreen(this));
    }

    public void OpenCustomGames() {
        Push(new CustomMatchHubScreen(this));
    }

    public void OpenLan() {
        Push(new FindMatchScreen(this, lan: true));
    }

    public void OpenLobby(string lobbyId) {
        Push(new LobbyRoomScreen(this, lobbyId));
    }

    public void Focus(UiTextField field) {
        if (FocusedField is not null && !ReferenceEquals(FocusedField, field)) {
            FocusedField.Focused = false;
        }

        FocusedField = field;
        field.Focused = true;
    }

    public void ClearFocus() {
        if (FocusedField is not null) {
            FocusedField.Focused = false;
        }

        FocusedField = null;
    }

    public void AcceptText(char c) {
        FocusedField?.AcceptChar(c);
    }

    public void OpenReplays() {
        Push(new ReplaysScreen(this));
    }

    public void OpenProfile() {
        Push(new ProfileScreen(this));
    }

    public void OpenOptions() {
        Push(new OptionsScreen(this));
    }

    public void OpenCredits() {
        Push(new CreditsScreen(this));
    }

    public void OpenIntel() {
        Push(new IntelScreen(this));
    }

    public void OpenQuitConfirm() {
        Modal.Show(
            T("ui.quit.title"),
            T("ui.quit.confirm"),
            (T("ui.quit.no"), DismissModal),
            (T("ui.quit.yes"), ConfirmQuit));
    }

    public void DismissModal() {
        Modal.Hide();
    }

    public void ShowError(string title, string body) {
        Modal.Show(title, body, (T("ui.common.close"), DismissModal));
    }

    public bool RequireStudio() {
        if (Studio is { IsConnected: true }) {
            return true;
        }

        var detail = string.IsNullOrWhiteSpace(Studio?.StatusLine)
            ? T("ui.error.backend_unknown")
            : Studio!.StatusLine;
        ShowError(T("ui.error.backend_title"), T("ui.error.backend_body", detail));
        return false;
    }

    public void ShowStudioError(string? detail = null) {
        var line = detail;
        if (string.IsNullOrWhiteSpace(line)) {
            line = string.IsNullOrWhiteSpace(Studio?.LastError) ? StatusLine : Studio!.LastError;
        }

        ShowError(T("ui.error.backend_title"), T("ui.error.backend_body", line ?? T("ui.error.backend_unknown")));
    }

    public bool HandleOverlays(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (Modal.Visible) {
            Modal.Update(context, input, previous);
            return true;
        }

        if (UiCycleField.Open is null) {
            return false;
        }

        return UiCycleField.Open.UpdateOpen(context, input, previous);
    }

    public void DrawOverlays(UiContext context) {
        UiCycleField.Open?.DrawOpen(context);
        Modal.Draw(context);
    }

    public void OpenMissions(FactionId faction) {
        if (!CampaignLocks.FactionUnlocked(Flags, faction)) {
            return;
        }

        CampaignFaction = faction;
        Push(new MissionListScreen(this));
    }

    public void OpenBriefing(MissionDef mission) {
        CampaignMissionId = mission.Id;
        Push(new BriefingScreen(this, mission));
    }

    public void RequestEditor() {
        EditorRequested?.Invoke();
    }

    public void ConfirmQuit() {
        QuitRequested?.Invoke();
    }

    public void Launch(MatchSetup setup) {
        PendingSpeedrunWall = setup.Kind == MatchKind.Speedrun || setup.Speedrun;
        BattleReturn = setup.Kind switch {
            MatchKind.Skirmish => BattleReturn.SkirmishSetup,
            MatchKind.Campaign or MatchKind.Speedrun => BattleReturn.MissionList,
            MatchKind.Lan or MatchKind.Custom or MatchKind.Quick => BattleReturn.CustomHub,
            _ => BattleReturn.Root
        };
        MatchRequested?.Invoke(new MatchLaunch { Setup = setup });
    }

    public void LaunchSpeedrun(FactionId faction) {
        var mission = MissionsFor(faction).OrderBy(m => m.MissionIndex).FirstOrDefault();
        if (mission is null) {
            return;
        }

        CampaignFaction = faction;
        SpeedrunSelected = true;
        Launch(MatchSetup.Campaign(mission.Id, mission.MapId, faction, true));
    }

    public void SaveInputLayout() {
        PersistInputLayout?.Invoke();
    }

    public void SaveMenuLayout() {
        PersistMenuLayout?.Invoke();
    }

    public void Goto(string name) {
        var key = name.Trim().ToLowerInvariant();
        OpenRoot();
        switch (key) {
            case "single":
            case "singleplayer":
                OpenSinglePlayer();
                break;
            case "campaign":
            case "campaigns":
                OpenCampaign();
                break;
            case "skirmish":
                OpenSkirmish();
                break;
            case "speedrun":
                Flags.UnlockSpeedrun = true;
                OpenSpeedrun();
                break;
            case "mp":
            case "multiplayer":
            case "custom":
                Prefs.SeenMultiplayerIntro = true;
                OpenCustomGames();
                break;
            case "first":
            case "mp-first":
            case "mp_first":
                Prefs.SeenMultiplayerIntro = false;
                OpenMultiplayer();
                break;
            case "profile":
                Prefs.SeenMultiplayerIntro = true;
                OpenProfile();
                break;
            case "ranked":
                Prefs.SeenMultiplayerIntro = true;
                OpenRankedMatch();
                break;
            case "quick":
                Prefs.SeenMultiplayerIntro = true;
                OpenQuickMatch();
                break;
            case "replays":
                OpenReplays();
                break;
            case "options":
            case "settings":
                OpenOptions();
                break;
            case "credits":
                OpenCredits();
                break;
            case "intel":
                OpenIntel();
                break;
            case "wof":
            case "wall":
                OpenSpeedrunWall();
                break;
            case "crisp":
            case "ui_crisp":
            case "uicrisp":
                Push(new UiCrispScreen(this));
                break;
        }
    }

    public void CycleLocale() {
        var all = LocaleCatalog.All;
        var current = UiLocalizationBridge.CurrentLocale;
        var index = 0;
        for (var i = 0; i < all.Count; i++) {
            if (string.Equals(all[i].Code, current, StringComparison.OrdinalIgnoreCase)) {
                index = i;
                break;
            }
        }

        var next = all[(index + 1) % all.Count];
        if (!UiLocalizationBridge.TrySetLocale(next.Code)) {
            return;
        }

        Prefs.Locale = next.Code;
        PersistPrefs?.Invoke();
        FooterHint = T("ui.menu.current_locale", next.NativeName);
    }

    public void SavePrefs() {
        PersistPrefs?.Invoke();
        ApplyDisplay?.Invoke(Prefs);
    }

    public IEnumerable<MissionDef> MissionsFor(FactionId faction) {
        if (Pack is null) {
            return [];
        }

        return Pack.Registry.Missions.Values
            .Where(m => m.Faction == faction)
            .OrderBy(m => m.MissionIndex);
    }

    public IEnumerable<MapDef> PlayableMaps() {
        if (Pack is null) {
            return [];
        }

        return Pack.Registry.Maps.Values.OrderBy(m => m.Id, StringComparer.Ordinal);
    }

    public IReadOnlyList<string> LocalReplayIds { get; set; } = [];

    public void ResumePause() {
        ResumeFromPause?.Invoke();
    }

    public void ExitPauseToMenu() {
        ExitToMenuFromPause?.Invoke();
    }

    public void RestoreAfterBattle() {
        OpenRoot();
        switch (BattleReturn) {
            case BattleReturn.SkirmishSetup:
                OpenSinglePlayer();
                OpenSkirmish();
                OpenSkirmishSetup(Skirmish.Slots[0].Faction);
                break;
            case BattleReturn.MissionList:
                OpenSinglePlayer();
                if (SpeedrunSelected) {
                    OpenSpeedrun();
                    OpenMissions(CampaignFaction);
                } else {
                    OpenCampaign();
                    OpenMissions(CampaignFaction);
                }

                break;
            case BattleReturn.CustomHub:
                Push(new CustomMatchHubScreen(this));
                break;
        }
    }

    private static string ShortHash(string hash) {
        return string.IsNullOrEmpty(hash) ? "—" : hash[..Math.Min(12, hash.Length)];
    }
}
