using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Definitions;

/// <summary>
///     One structure row, including superweapons and the shared wall.
/// </summary>
public sealed class BuildingDef {
    public string Id { get; set; } = "";
    public FactionId Faction { get; set; }
    public string DisplayNameKey { get; set; } = "";
    public string Role { get; set; } = "";
    public ResourceCost Cost { get; set; } = new();
    public int HitPoints { get; set; }
    public int PowerProvided { get; set; }
    public int PowerRequired { get; set; }
    public int WidthTiles { get; set; } = 2;
    public int HeightTiles { get; set; } = 2;
    public string[] Prerequisites { get; set; } = [];
    public string[] ProducesUnitIds { get; set; } = [];
    public bool IsSuperweapon { get; set; }
    public string WeaponId { get; set; } = "";
    public string SpriteAtlas { get; set; } = "";
    public string HudIcon { get; set; } = "";
    public string Portrait { get; set; } = "";
}
