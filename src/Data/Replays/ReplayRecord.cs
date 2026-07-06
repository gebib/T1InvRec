namespace T1InvRec.Data.Replays;

public sealed class ReplayPlayer {
    public string Name { get; set; } = "";
    public string Clan { get; set; } = "";
    public string Faction { get; set; } = "NAAF";
    public int Team { get; set; } = 1;
    public int ColorIndex { get; set; }
    public int RankLevel { get; set; }
    public int Position { get; set; }
}

public sealed class ReplaySwEvent {
    public float TimeSeconds { get; set; }
    public string WeaponId { get; set; } = "";
    public int? ColorIndex { get; set; }
}

/// <summary>
///     Local command-log replay. Autos expire after 30 days; kept (renamed/exported) stay until deleted.
/// </summary>
public sealed class ReplayRecord {
    public string Id { get; set; } = "";
    public DateTimeOffset RecordedUtc { get; set; }
    public bool Kept { get; set; }
    public string TitleSuffix { get; set; } = "";
    public string MapId { get; set; } = "";
    public string Mode { get; set; } = "skirmish";
    public int LengthSeconds { get; set; }
    public int OccupiedSlots { get; set; }
    public int MaxSlots { get; set; } = 8;
    public int Spectators { get; set; }
    public string HostName { get; set; } = "";
    public string HostClan { get; set; } = "";
    public int SuperWeapons { get; set; } = 3;
    /// <summary>ISO shipping-container option (display). JSON name stays SupplyCrates.</summary>
    public bool SupplyCrates { get; set; }
    public bool CommandCenterRepair { get; set; }
    public string Victory { get; set; } = "Annihilation";
    public int GameSpeed { get; set; } = 1;
    public List<ReplayPlayer> Players { get; set; } = [];
    public List<ReplaySwEvent> SuperWeaponEvents { get; set; } = [];
    /// <summary>Analyze-graph time pins, seconds from match start.</summary>
    public List<float> Bookmarks { get; set; } = [];
}
