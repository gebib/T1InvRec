namespace T1InvRec.Data.Definitions;

/// <summary>
///     Global tick and starting-economy constants. Affects simulation_hash.
/// </summary>
public sealed class BalanceConstants {
    public int TickRateHz { get; set; } = 10;
    public int MaxPlayers { get; set; } = 8;
    public int StartingCredits { get; set; } = 5000;
    public int StartingOre { get; set; } = 400;
    public int StartingWater { get; set; } = 0;
    public int StartingSpecimens { get; set; } = 0;
    public int UfoUplinkGeoMinimum { get; set; } = 260;

    public int TicksPerSecond => TickRateHz;
    public int HarvestPerTick => 8;
}
