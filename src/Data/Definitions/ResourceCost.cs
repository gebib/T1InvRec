namespace T1InvRec.Data.Definitions;

/// <summary>
///     Build / train cost. NAAF and ACF spend credits. UFO spends ore (and may gate on water / specimens / geo).
/// </summary>
public sealed class ResourceCost {
    public int Credits { get; set; }
    public int Ore { get; set; }
    public int Water { get; set; }
    public int Specimens { get; set; }
    public int Geo { get; set; }
    public int Supply { get; set; }
}
