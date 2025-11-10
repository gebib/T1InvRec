using T1InvRec.Data.Enums;

namespace T1InvRec.Data.Definitions.TechTrees;

/// <summary>
///     Spine tech tree for one faction. Node entity ids must exist on buildings or units.
/// </summary>
public sealed class TechTreeDef {
    public string Id { get; set; } = "";
    public FactionId Faction { get; set; }
    public List<TechTreeNodeDef> Nodes { get; set; } = [];
}

public sealed class TechTreeNodeDef {
    public string EntityId { get; set; } = "";
    public int Tier { get; set; } = 1;
    public string[] Prerequisites { get; set; } = [];
}
