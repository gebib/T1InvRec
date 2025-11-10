using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Definitions;

/// <summary>
///     Faction metadata. Folder must be NAAF, ACF, or UFO_Kethrani.
/// </summary>
public sealed class FactionDef {
    public FactionId Id { get; set; }
    public string Folder { get; set; } = "";
    public string DisplayNameKey { get; set; } = "";
    public ResourceModel ResourceModel { get; set; }
    public string Emblem { get; set; } = "";
    public string StartingBuildingId { get; set; } = "";
    public string StartingUnitId { get; set; } = "";
}
