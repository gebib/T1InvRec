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

        if (command.Type == CommandType.PlaceCursor) {
            return true;
        }

        if (command.Type is CommandType.Produce or CommandType.PlaceBuilding or CommandType.Repair or CommandType.Sell or CommandType.HoldCancel) {
            if ((command.Type is CommandType.Produce or CommandType.PlaceBuilding or CommandType.HoldCancel) && command.Source.IsNone) {
                return true;
            }

            var building = buildings.Get(command.Source);
            return building is { Alive: true } && building.PlayerId == command.PlayerId;
        }

        var unit = units.Get(command.Source);
        return unit is { Alive: true } && unit.PlayerId == command.PlayerId;
    }
}
