namespace T1InvRec.Data.Definitions;

/// <summary>
///     Weapon and projectile family. VFX ids are strings (smallarms / cannon / missile / beam).
/// </summary>
public sealed class WeaponDef {
    public string Id { get; set; } = "";
    public string DisplayNameKey { get; set; } = "";
    public string ProjectileFamily { get; set; } = "smallarms";
    public int Damage { get; set; }
    public int RangeTiles { get; set; }
    public int CooldownTicks { get; set; }
    /// <summary>Blast radius in tiles for superweapons. 0 = derive from range.</summary>
    public int RadiusTiles { get; set; }
    public string VfxAtlas { get; set; } = "";
}
