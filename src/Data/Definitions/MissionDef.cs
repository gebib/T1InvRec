using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Definitions;

/// <summary>
///     Campaign mission (prototype: two per faction).
/// </summary>
public sealed class MissionDef {
    public string Id { get; set; } = "";
    public FactionId Faction { get; set; }
    public int MissionIndex { get; set; }
    public string TitleKey { get; set; } = "";
    public string BriefingKey { get; set; } = "";
    public string MapId { get; set; } = "";
    public string NextMissionId { get; set; } = "";
    public bool CompletesCampaign { get; set; }
    public List<MissionObjectiveDef> Objectives { get; set; } = [];
    public MissionWinDef Win { get; set; } = new();
    public string[] ScriptBeats { get; set; } = [];
}

public sealed class MissionObjectiveDef {
    public string Id { get; set; } = "";
    public string TextKey { get; set; } = "";
    public string Type { get; set; } = "";
}

public sealed class MissionWinDef {
    public string Type { get; set; } = "";
    public string TextKey { get; set; } = "";
}
