using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Input;
using T1InvRec.Data.Hardware;
using T1InvRec.Data.Layout;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Localization;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Replays;
using T1InvRec.Data.Prefs;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Social;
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
        Social = new SocialChrome(this);
        Globe.Bounds = MenuChrome.GlobeBounds;
        Globe.UseAtlas = false;
        Globe.DrawFrame = false;
        Globe.Style = UiButtonStyle.Compact;
        Globe.GlowOnHover = false;
        Globe.Hint = "Language";
        Globe.Clicked += () => {
            Social.CloseOverlays();
            LocalePicker.Toggle();
        };
        Globe.WheelScope = LocalePicker;
        Friends.Bounds = MenuChrome.FriendsBounds;
        Friends.UseAtlas = false;
        Friends.DrawFrame = false;
        Friends.Style = UiButtonStyle.Compact;
        Friends.GlowOnHover = false;
        Friends.Hint = "Friends";
        Friends.Clicked += () => Social.ToggleList();
        LocalePicker.Selected += SetLocale;
    }

    public UiButton Globe { get; } = new();
    public UiButton Friends { get; } = new();
    public UiLocalePicker LocalePicker { get; } = new();
    public SocialChrome Social { get; }
    public int FrameTick { get; private set; }
    public int ChromeFrame { get; set; } = -1;

    public UiScreenManager Screens { get; }
    public UiContent Content { get; }
    public MenuAudioHook Audio { get; } = new();
    public DataPack? Pack { get; set; }
    public CampaignFlags Flags { get; set; } = new();
    public UserPrefs Prefs { get; set; } = new();
    public string RecommendedResolution { get; set; } = "1920x1080";
    public string[] ResolutionOptions { get; set; } = DisplayResolutions.Ids;
    public HardwareProfile? Hardware { get; set; }
    public SystemRankResult? SystemRank { get; set; }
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
    public event Action<UserPrefs>? ApplyAudio;
    public event Action<UserPrefs>? ApplyGameplay;
    public event Action? ExitToMenuFromPause;
    public event Action? ResumeFromPause;
    public event Action? PersistInputLayout;
    public event Action? PersistMenuLayout;

    public UiModal Modal { get; } = new();
    public BattleReturn BattleReturn { get; set; } = BattleReturn.Root;
    public bool LeaveText { get; set; }
    private readonly Dictionary<string, UiScreen> _warm = new(StringComparer.Ordinal);

    public string DataHash => Pack?.DataHash ?? "";
    public string HashLine => T("ui.mp.hash_line", "pt1." + (Pack?.Registry.Pack.SimulationProtocol ?? 1), ShortHash(DataHash));
    public string StatusLine => Studio?.StatusLine ?? "";

    public void Tick(GameTime gameTime) {
        FrameTick++;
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
        Screens.SetScreen(Warm("main", () => new MainMenuScreen(this)));
    }

    public void Push(UiScreen screen) {
        Screens.Push(screen);
    }

    private T Warm<T>(string key, Func<T> create) where T : UiScreen {
        if (_warm.TryGetValue(key, out var existing) && existing is T typed) {
            return typed;
        }

        var screen = create();
        _warm[key] = screen;
        return screen;
    }

    public bool TryBack() {
        if (Modal.Visible) {
            Modal.Cancel();
            return true;
        }

        if (UiLocalePicker.Open is not null) {
            UiLocalePicker.CloseOpen();
            return true;
        }

        if (Social.TryBack()) {
            return true;
        }

        if (UiCycleField.Open is not null) {
            UiCycleField.CloseOpen();
            return true;
        }

        if (Screens.ActiveScreen?.TryEscape() == true) {
            return true;
        }

        if (UiFocusList.TryLeaveActive()) {
            return true;
        }

        if (FocusedField is { Editing: true }) {
            LeaveText = true;
            return true;
        }

        return Screens.TryPop();
    }

    public bool TryForward() {
        if (Modal.Visible || UiLocalePicker.Open is not null || UiCycleField.Open is not null || Social.OverlayOpen) {
            return false;
        }

        return Screens.TryForward();
    }

    public void OpenSinglePlayer() {
        Push(Warm("single", () => new SinglePlayerScreen(this)));
    }

    public void OpenCampaign() {
        SpeedrunSelected = false;
        Push(Warm("campaign", () => new CampaignSelectScreen(this)));
    }

    public void OpenSpeedrun() {
        if (!CampaignLocks.SpeedrunUnlocked(Flags)) {
            return;
        }

        SpeedrunSelected = true;
        Flags.SpeedrunOptIn = true;
        PersistFlags?.Invoke();
        Push(Warm("speedrun-faction", () => new SpeedrunFactionScreen(this)));
    }

    public void OpenSpeedrunWall() {
        Push(Warm("speedrun-wall", () => new SpeedrunWallScreen(this)));
    }

    public void OpenSkirmish() {
        Push(Warm("skirmish-pick", () => new SkirmishPickScreen(this)));
    }

    public void OpenSkirmishSetup(FactionId faction) {
        SkirmishMapCatalog.Apply(Skirmish, SkirmishMapCatalog.Find(Skirmish.MapId, Pack));
        if (Skirmish.Slots.Count == 0) {
            OpenRoot();
            return;
        }

        Skirmish.Slots[0].Kind = MatchSlotKind.Human;
        MatchSlotRules.ClearAssignments(Skirmish.Slots[0]);
        Skirmish.Slots[0].Faction = faction;
        for (var i = 1; i < Skirmish.Slots.Count; i++) {
            MatchSlotRules.ClearOpen(Skirmish.Slots[i]);
        }

        MatchSlotRules.Repair(Skirmish);
        Push(Warm("skirmish-setup", () => new SkirmishSetupScreen(this)));
    }

    public void OpenMultiplayer() {
        if (!Prefs.SeenMultiplayerIntro) {
            Push(Warm("mp-first", () => new MultiplayerFirstTimeScreen(this)));
            return;
        }

        Push(Warm("custom-hub", () => new CustomMatchHubScreen(this)));
    }

    public void OpenQuickMatch() {
        Push(Warm("find-online", () => new FindMatchScreen(this, lan: false)));
    }

    public void OpenRankedMatch() {
        Push(Warm("ranked", () => new RankedMatchScreen(this)));
    }

    public void OpenCustomGames() {
        Push(Warm("custom-hub", () => new CustomMatchHubScreen(this)));
    }

    public void OpenLan() {
        Push(Warm("find-lan", () => new FindMatchScreen(this, lan: true)));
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

    public bool ConsumeLeaveText() {
        if (!LeaveText) {
            return false;
        }

        LeaveText = false;
        return true;
    }

    public void AcceptText(char c) {
        var field = TypeField();
        if (field is null) {
            return;
        }

        field.AcceptChar(c);
        if (field.Editing) {
            Focus(field);
        }
    }

    public void AcceptText(string text) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        var field = TypeField();
        if (field is null) {
            return;
        }

        field.AcceptString(text);
        if (field.Editing) {
            Focus(field);
        }
    }

    private UiTextField? TypeField() {
        if (FocusedField is { Editing: true }) {
            return FocusedField;
        }

        if (UiTextField.TypeTarget is { CanTypeToEdit: true } hovered) {
            return hovered;
        }

        return FocusedField is { CanTypeToEdit: true } ? FocusedField : null;
    }

    public void OpenReplays() {
        Push(Warm("replays", () => new ReplaysScreen(this)));
    }

    public void OpenProfile() {
        Push(Warm("profile", () => new ProfileScreen(this)));
    }

    public void OpenOptions() {
        Push(Warm("options", () => new OptionsScreen(this)));
    }

    public void OpenCredits() {
        Push(Warm("credits", () => new CreditsScreen(this)));
    }

    public void OpenIntel() {
        Push(Warm("intel", () => new IntelScreen(this)));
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

        if (input.TabPressed(previous) || input.FocusPrevPressed(previous)) {
            UiLocalePicker.CloseOpen();
            UiCycleField.CloseOpen();
            Social.CloseOverlays();
            return false;
        }

        if (Social.HandleChords(input, previous)) {
            UiLocalePicker.CloseOpen();
            UiCycleField.CloseOpen();
            return true;
        }

        if (UiPageTabs.Step(input, previous) != 0) {
            UiLocalePicker.CloseOpen();
            UiCycleField.CloseOpen();
            Social.CloseOverlays();
            return false;
        }

        if (UiLocalePicker.Open is not null) {
            return LocalePicker.UpdateOpen(context, input, previous);
        }

        if (Social.OverlayOpen) {
            MenuChrome.UpdateGlobe(context, this, input, previous);
            if (Social.OverlayOpen) {
                Social.UpdateOverlay(context, input, previous);
            }

            Social.UpdateNicks(context, input, previous);
            return true;
        }

        if (Social.Consumes(input)) {
            MenuChrome.UpdateGlobe(context, this, input, previous);
            Social.UpdateNicks(context, input, previous);
            return true;
        }

        if (UiCycleField.Open is null) {
            return false;
        }

        return UiCycleField.Open.UpdateOpen(context, input, previous);
    }

    public void DrawOverlays(UiContext context) {
        Social.Draw(context);
        LocalePicker.DrawOpen(context);
        UiCycleField.Open?.DrawOpen(context);
        Modal.Draw(context);
    }

    public void OpenMissions(FactionId faction) {
        if (!CampaignLocks.FactionUnlocked(Flags, faction)) {
            return;
        }

        CampaignFaction = faction;
        Push(Warm("missions", () => new MissionListScreen(this)));
    }

    public void OpenBriefing(MissionDef mission) {
        CampaignMissionId = mission.Id;
        Push(Warm("briefing:" + mission.Id, () => new BriefingScreen(this, mission)));
    }

    public void RequestEditor() {
        EditorRequested?.Invoke();
    }

    public void ConfirmQuit() {
        QuitRequested?.Invoke();
    }

    public void Launch(MatchSetup setup) {
        MatchSlotRules.FinalizeForLaunch(setup);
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
                Push(Warm("crisp", () => new UiCrispScreen(this)));
                break;
        }
    }

    public void SetLocale(string localeCode) {
        if (!UiLocalizationBridge.TrySetLocale(localeCode)) {
            return;
        }

        Prefs.Locale = localeCode;
        PersistPrefs?.Invoke();
        var info = LocaleCatalog.Find(localeCode);
        FooterHint = T("ui.menu.current_locale", info?.NativeName ?? localeCode);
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

        SetLocale(all[(index + 1) % all.Count].Code);
    }

    public string OwnCallsign() {
        var nick = string.IsNullOrWhiteSpace(Prefs.GameNickname)
            ? Studio?.Profile.Nickname ?? Steam?.PersonaName ?? ""
            : Prefs.GameNickname;
        return CallsignFormat.Shown(nick, SystemRankTag(), Prefs.HideSystemRank);
    }

    public string SystemRankTag() {
        return SystemRank?.Tag ?? Studio?.Profile.SystemRankTag ?? "";
    }

    public Color SystemRankColor() {
        return SystemRankPaint.Color(SystemRankTag());
    }

    public void SavePrefs() {
        PersistPrefs?.Invoke();
        ApplyDisplay?.Invoke(Prefs);
        ApplyAudio?.Invoke(Prefs);
        ApplyGameplay?.Invoke(Prefs);
    }

    public void PushAudio() => ApplyAudio?.Invoke(Prefs);

    public void PushGameplay() => ApplyGameplay?.Invoke(Prefs);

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
    public ReplayStore? Replays { get; set; }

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
                OpenSkirmishSetup(Skirmish.Slots.Count > 0 ? Skirmish.Slots[0].Faction : FactionId.NAAF);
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
                Push(Warm("custom-hub", () => new CustomMatchHubScreen(this)));
                break;
        }
    }

    private static string ShortHash(string hash) {
        return string.IsNullOrEmpty(hash) ? "—" : hash[..Math.Min(12, hash.Length)];
    }
}
