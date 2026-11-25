using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Commands;

/*
 * File: src/Sim/Commands/CommandValidator.cs
 *
 * Rejects orders that target dead/foreign entities before Simulation applies them.
 */

/// <summary>Rejects illegal commands before state mutation.</summary>
public sealed class CommandValidator {
    public bool IsLegal(GameCommand command, UnitStore units, BuildingStore buildings) {
        if (command.Type == CommandType.None) {
            return false;
        }

        if (command.Type is CommandType.PlaceCursor or CommandType.PlantMark) {
            return true;
        }

        if (command.Type is CommandType.Produce or CommandType.PlaceBuilding or CommandType.Sell or CommandType.HoldCancel or CommandType.FireSuperweapon) {
            if ((command.Type is CommandType.Produce or CommandType.PlaceBuilding or CommandType.HoldCancel) && command.Source.IsNone) {
                return true;
            }

            var swBuilding = buildings.Get(command.Source);
            return swBuilding is { Alive: true } && swBuilding.PlayerId == command.PlayerId;
        }

        if (command.Type == CommandType.Repair) {
            var engineer = units.Get(command.Source);
            if (engineer is { Alive: true } && engineer.PlayerId == command.PlayerId) {
                return true;
            }

            var repairBuilding = buildings.Get(command.Source);
            return repairBuilding is { Alive: true } && repairBuilding.PlayerId == command.PlayerId;
        }

        var unit = units.Get(command.Source);
        return unit is { Alive: true } && unit.PlayerId == command.PlayerId;
    }
}
