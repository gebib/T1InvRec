namespace T1InvRec.Data.Definitions.Mods;

/// <summary>
///     Mod pack metadata. Mods are out of Prototype 1; the type exists for the MP hash gate later.
/// </summary>
public sealed class ModDef {
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool Enabled { get; set; }
}
