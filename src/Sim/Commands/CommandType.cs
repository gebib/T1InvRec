namespace T1InvRec.Sim.Commands;

/*
 * File: src/Sim/Commands/CommandType.cs
 *
 * Player/AI command kinds consumed by Simulation.Step (lockstep-ready).
 */

/// <summary>Enumerates player-issued command kinds.</summary>
public enum CommandType {
    None = 0,
    Move = 1,
    Attack = 2,
    Stop = 3,
    Harvest = 4,
    Produce = 5,
    PlaceBuilding = 6,
    Repair = 7,
    Sell = 8,
    Deploy = 9,
    HoldCancel = 10,
    PlaceCursor = 11,
    FormUp = 12,
    FireSuperweapon = 13,
    ForceAttack = 14,
    PlantMark = 15
}
