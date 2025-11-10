using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Definitions;

/// <summary>
///     One trainable / starting unit row. Asset ids are strings, not Texture2D.
/// </summary>
public sealed class UnitDef {
    public string Id { get; set; } = "";
    public FactionId Faction { get; set; }
    public string DisplayNameKey { get; set; } = "";
    public string Category { get; set; } = "";
    public ResourceCost Cost { get; set; } = new();
    public int HitPoints { get; set; }
    public int Speed { get; set; }
    public int Sight { get; set; }
    public string WeaponId { get; set; } = "";
    public string ProducedFromBuildingId { get; set; } = "";
    public string[] Prerequisites { get; set; } = [];
    public string SpriteAtlas { get; set; } = "";
    public string HudIcon { get; set; } = "";
    public string Portrait { get; set; } = "";
}
