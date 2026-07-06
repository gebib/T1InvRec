using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;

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
    /// <summary>
    ///     Occupied tiles for PathGrid / placement / flow fields. Must match the building's
    ///     ground coverage (placeholder 128px sprites are 2×2). Not a sprite AABB.
    /// </summary>
    public int WidthTiles { get; set; } = 2;
    public int HeightTiles { get; set; } = 2;
    public string[] Prerequisites { get; set; } = [];
    public string[] ProducesUnitIds { get; set; } = [];
    public bool IsSuperweapon { get; set; }
    public string WeaponId { get; set; } = "";
    public string SpriteAtlas { get; set; } = "";
    public string HudIcon { get; set; } = "";
    public string Portrait { get; set; } = "";

    public int MaxHp => HitPoints;
    public int VisionTiles => 8;
    public int CostCredits => Cost.Credits > 0 ? Cost.Credits : Cost.Ore;
    public int BuildTicks => Math.Max(20, CostCredits / 25);
    public int Footprint => Math.Max(1, Math.Max(WidthTiles, HeightTiles));
    public string[] ProducedUnitIds => ProducesUnitIds;
    public string[] PlaceableBuildingIds { get; } = [];
    public bool CanPlaceBuildings => Role == "hq";
    public bool RequiresShore => Role is "naval";
    public string SidebarTab => Role is "radar" || IsSuperweapon ? "defense" : "buildings";
    public string Sprite => SkirmishKit.Sprite(Id);
}
