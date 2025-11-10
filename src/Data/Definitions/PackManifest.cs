namespace T1InvRec.Data.Definitions;

/// <summary>
///     content/T1InvRec/Data/pack.json — protocol version baked into simulation_hash.
/// </summary>
public sealed class PackManifest {
    public string Id { get; set; } = "pt1";
    public int SimulationProtocol { get; set; } = 1;
}
