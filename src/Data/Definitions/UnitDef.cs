using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;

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

    public int MaxHp => HitPoints;
    public int VisionTiles => Math.Max(1, Sight);
    public int CostCredits => Cost.Credits > 0 ? Cost.Credits : Cost.Ore;
    public int BuildTicks => Math.Max(12, CostCredits / 20);
    public bool CanHarvest => string.Equals(Category, "harvester", StringComparison.OrdinalIgnoreCase);
    public bool CanDeploy => string.Equals(Category, "mcv", StringComparison.OrdinalIgnoreCase);
    public bool IsNaval => string.Equals(Category, "naval", StringComparison.OrdinalIgnoreCase);
    public bool IsEngineer => string.Equals(Category, "engineer", StringComparison.OrdinalIgnoreCase);
    public bool CanCarryContainer => string.Equals(Category, "logistics", StringComparison.OrdinalIgnoreCase);
    public int CargoCapacity => CanHarvest ? 200 : CanCarryContainer ? 1 : 0;
    /// <summary>Circle radius in fixed-point world units. Pathfinding still uses tiles; this is local avoidance.</summary>
    public int CollisionRadiusUnits => CollisionBody.UnitRadius(Category);
    public int MoveSpeed => Math.Max(48, Speed) * 4;
    public string SidebarTab => Category is "infantry" or "hero" or "engineer" ? "infantry" : "vehicles";
    public string Sprite => SkirmishKit.Sprite(Id);
}
