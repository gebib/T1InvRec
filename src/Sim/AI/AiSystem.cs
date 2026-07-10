using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.AI;

/*
 * File: src/Sim/AI/AiSystem.cs
 *
 * Light skirmish opponent: same rules as a human. HQ queues the full spine
 * (power through both superweapons), trains mixed waves, and fires ready
 * superweapons at enemy concentrations. Difficulty is tempo and army cap —
 * not free units. Commands only — no teleport / HP edits / cheat spawns.
 */

/// <summary>Scripted command-source opponent. Difficulty changes tempo and army size.</summary>
public sealed class AiSystem {
    private readonly int[] _cooldown = new int[8];
    private readonly int[] _placeFail = new int[8];
    private readonly int[] _wave = new int[8];
    private readonly HashSet<string>[] _skip = Enumerable.Range(0, 8)
        .Select(_ => new HashSet<string>(StringComparer.Ordinal))
        .ToArray();

    public void Tick(
        int playerId,
        int tick,
        AiDifficulty difficulty,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue,
        Simulation sim) {
        var profile = Profile(difficulty);
        if (tick < profile.FirstActTick) {
            return;
        }

        var hq = buildings.FindHq(playerId);
        if (hq is null) {
            return;
        }

        var faction = data.Building(hq.DefId).Faction;
        PlaceReady(playerId, tick, hq, data, buildings, queue, sim);
        FireSuperweapons(playerId, tick, data, units, buildings, queue, sim);
        if (_cooldown[playerId] > 0) {
            _cooldown[playerId]--;
            return;
        }

        _cooldown[playerId] = profile.Cooldown;
        var army = CombatCount(playerId, data, units);
        var coreDone = CoreComplete(playerId, faction, profile, data, buildings);
        if (!coreDone || army >= 3 || tick % 2 == 0) {
            Expand(playerId, tick, hq, faction, profile, data, buildings, economy, queue, sim);
        }

        Train(playerId, tick, faction, profile, data, units, buildings, economy, queue, sim);
        Attack(playerId, tick, profile, data, units, buildings, queue, sim);
    }

    private void PlaceReady(
        int playerId,
        int tick,
        BuildingState hq,
        DefinitionRegistry data,
        BuildingStore buildings,
        CommandQueue queue,
        Simulation sim) {
        var ready = sim.ReadyToPlace[playerId];
        if (ready is null || !data.HasBuilding(ready)) {
            return;
        }

        var def = data.Building(ready);
        var spot = PlacementRules.FindSpotInBase(
            sim.PathGrid, buildings, sim.Units, sim.Economy, playerId,
            def.WidthTiles, def.HeightTiles, def.RequiresShore);
        if (spot is null) {
            _placeFail[playerId]++;
            if (_placeFail[playerId] < 8) {
                return;
            }

            _placeFail[playerId] = 0;
            _skip[playerId].Add(def.Id);
            queue.Enqueue(new GameCommand {
                Type = CommandType.HoldCancel,
                PlayerId = playerId,
                TargetTick = tick,
                Source = hq.Id,
                DefId = ready
            });
            queue.Enqueue(new GameCommand {
                Type = CommandType.HoldCancel,
                PlayerId = playerId,
                TargetTick = tick,
                Source = hq.Id,
                DefId = ready
            });
            return;
        }

        _placeFail[playerId] = 0;
        queue.Enqueue(new GameCommand {
            Type = CommandType.PlaceBuilding,
            PlayerId = playerId,
            TargetTick = tick,
            Source = hq.Id,
            DefId = ready,
            Destination = FixedVector2.FromTile(spot.Value.X, spot.Value.Y)
        });
    }

    private void Expand(
        int playerId,
        int tick,
        BuildingState hq,
        FactionId faction,
        AiProfile profile,
        DefinitionRegistry data,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue,
        Simulation sim) {
        if (sim.ReadyToPlace[playerId] is not null || sim.Production.Busy(playerId)) {
            return;
        }

        var owned = sim.Tech.CompletedBuildings(buildings, playerId);
        var powerDef = SkirmishKit.FirstRole(data, faction, "power");
        foreach (var def in Spine(data, faction, profile.UseFactory)) {
            if (_skip[playerId].Contains(def.Id) || Owns(buildings, playerId, def.Id)) {
                continue;
            }

            if (!sim.Tech.IsUnlocked(data, faction, owned, def.Id)) {
                continue;
            }

            if (def.RequiresShore
                && PlacementRules.FindSpotInBase(
                    sim.PathGrid, buildings, sim.Units, sim.Economy, playerId,
                    def.WidthTiles, def.HeightTiles, requireShore: true) is null) {
                _skip[playerId].Add(def.Id);
                continue;
            }

            if (powerDef is not null
                && def.Role != "power"
                && NeedPower(playerId, sim, def)
                && CountOf(buildings, playerId, powerDef.Id) < 8
                && CanPay(economy, playerId, powerDef.Cost, faction)) {
                Produce(playerId, tick, hq.Id, powerDef.Id, queue);
                return;
            }

            if (!CanPay(economy, playerId, def.Cost, faction)) {
                continue;
            }

            Produce(playerId, tick, hq.Id, def.Id, queue);
            return;
        }
    }

    private static void Train(
        int playerId,
        int tick,
        FactionId faction,
        AiProfile profile,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue,
        Simulation sim) {
        var army = CombatCount(playerId, data, units);
        if (army >= profile.MaxArmy) {
            return;
        }

        if (sim.Production.Busy(playerId)) {
            return;
        }

        var owned = sim.Tech.CompletedBuildings(buildings, playerId);
        var infantryDef = SkirmishKit.FirstOf(data, faction, "infantry");
        var tankDef = SkirmishKit.FirstOf(data, faction, "vehicle");
        var heavyDef = data.UnitsFor(faction).FirstOrDefault(u =>
            string.Equals(u.Category, "vehicle", StringComparison.OrdinalIgnoreCase)
            && tankDef is not null
            && !string.Equals(u.Id, tankDef.Id, StringComparison.Ordinal));
        var airDef = SkirmishKit.FirstOf(data, faction, "aircraft");
        var harvesterDef = SkirmishKit.FirstOf(data, faction, "harvester");
        var barracksDef = SkirmishKit.FirstRole(data, faction, "barracks");
        var factoryDef = SkirmishKit.FirstRole(data, faction, "factory");
        var airfieldDef = SkirmishKit.FirstRole(data, faction, "air");
        var barracks = CompleteOf(buildings, playerId, barracksDef);
        var factory = CompleteOf(buildings, playerId, factoryDef);
        var airfield = CompleteOf(buildings, playerId, airfieldDef);

        var wantHarvesters = 1 + (profile.UseFactory ? 1 : 0) + (profile.MaxArmy >= 14 ? 1 : 0);
        var harvesters = harvesterDef is null
            ? wantHarvesters
            : units.Alive.Count(u => u.PlayerId == playerId && u.DefId == harvesterDef.Id);
        if (harvesterDef is not null
            && factory is not null
            && harvesters < wantHarvesters
            && UnlockedCanPay(sim, data, faction, owned, economy, playerId, harvesterDef)) {
            Produce(playerId, tick, factory.Id, harvesterDef.Id, queue);
            return;
        }

        var mix = (tick + playerId) % 5;
        if (profile.UseTanks && tankDef is not null && factory is not null && mix is 1 or 4) {
            var pick = mix == 4
                       && heavyDef is not null
                       && UnlockedCanPay(sim, data, faction, owned, economy, playerId, heavyDef)
                ? heavyDef
                : tankDef;
            if (UnlockedCanPay(sim, data, faction, owned, economy, playerId, pick)) {
                Produce(playerId, tick, factory.Id, pick.Id, queue);
                return;
            }
        }

        if (airDef is not null
            && airfield is not null
            && mix == 3
            && UnlockedCanPay(sim, data, faction, owned, economy, playerId, airDef)) {
            Produce(playerId, tick, airfield.Id, airDef.Id, queue);
            return;
        }

        if (infantryDef is not null
            && barracks is not null
            && UnlockedCanPay(sim, data, faction, owned, economy, playerId, infantryDef)) {
            Produce(playerId, tick, barracks.Id, infantryDef.Id, queue);
        }
    }

    private void Attack(
        int playerId,
        int tick,
        AiProfile profile,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        CommandQueue queue,
        Simulation sim) {
        var prey = TacticalTarget(playerId, data, units, buildings, sim, out var threatAtHome);
        if (prey is null) {
            return;
        }

        var dest = prey.Value.dest;
        var target = prey.Value.id;
        var idle = new List<UnitState>();
        var attacking = 0;
        foreach (var unit in units.Alive) {
            if (unit.PlayerId != playerId || !IsCombat(data, unit)) {
                continue;
            }

            if (unit.Order is UnitOrder.AttackMove or UnitOrder.Attack) {
                attacking++;
                if (profile.Retarget && tick % 30 == 0 && units.Get(unit.Target) is null && buildings.Get(unit.Target) is null) {
                    idle.Add(unit);
                }

                continue;
            }

            if (unit.Order == UnitOrder.Idle) {
                idle.Add(unit);
            }
        }

        var waveSize = WaveSize(profile, _wave[playerId], threatAtHome, idle.Count);
        if (!threatAtHome && _wave[playerId] > 0 && idle.Count < Math.Min(2, waveSize) && attacking > 0) {
            return;
        }

        SortWave(idle, data, _wave[playerId]);
        var sent = 0;
        foreach (var unit in idle) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Attack,
                PlayerId = playerId,
                TargetTick = tick,
                Source = unit.Id,
                Target = target,
                Destination = dest
            });
            sent++;
            if (sent >= waveSize) {
                break;
            }
        }

        if (sent > 0) {
            _wave[playerId]++;
        }
    }

    private static void FireSuperweapons(
        int playerId,
        int tick,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        CommandQueue queue,
        Simulation sim) {
        foreach (var building in buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete || building.Cooldown > 0) {
                continue;
            }

            var def = data.Building(building.DefId);
            if (!def.IsSuperweapon) {
                continue;
            }

            var weapon = data.Weapon(def.WeaponId);
            if (weapon is null) {
                continue;
            }

            var radius = SuperweaponSystem.RadiusTiles(weapon);
            var aim = DensestHostile(playerId, units, buildings, sim, radius);
            if (aim is null) {
                continue;
            }

            queue.Enqueue(new GameCommand {
                Type = CommandType.FireSuperweapon,
                PlayerId = playerId,
                TargetTick = tick,
                Source = building.Id,
                Destination = aim.Value
            });
        }
    }

    private static (EntityId id, FixedVector2 dest)? TacticalTarget(
        int playerId,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        Simulation sim,
        out bool threatAtHome) {
        threatAtHome = false;
        var hq = buildings.FindHq(playerId);
        var ox = hq?.TileX ?? 0;
        var oy = hq?.TileY ?? 0;
        EntityId homeId = EntityId.None;
        var homeDest = default(FixedVector2);
        var homeD = long.MaxValue;

        EntityId bestId = EntityId.None;
        var bestDest = default(FixedVector2);
        var bestScore = int.MinValue;

        foreach (var unit in units.Alive) {
            if (unit.PlayerId == playerId || sim.Allied(playerId, unit.PlayerId)) {
                continue;
            }

            var d = Dist(ox, oy, unit.Position.TileX, unit.Position.TileY);
            if (d < 16L * 16 && d < homeD) {
                threatAtHome = true;
                homeD = d;
                homeId = unit.Id;
                homeDest = unit.Position;
            }

            var score = HostileScore(playerId, unit.Position.TileX, unit.Position.TileY, units, buildings, sim, 6);
            if (data.Unit(unit.DefId).CanHarvest) {
                score += 2;
            }

            if (score > bestScore) {
                bestScore = score;
                bestId = unit.Id;
                bestDest = unit.Position;
            }
        }

        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId)) {
                continue;
            }

            var d = Dist(ox, oy, building.TileX, building.TileY);
            var center = CombatSystem.BuildingCenter(building);
            if (d < 16L * 16 && d < homeD) {
                threatAtHome = true;
                homeD = d;
                homeId = building.Id;
                homeDest = center;
            }

            var role = data.Building(building.DefId).Role;
            var bonus = role switch {
                "hq" => 8,
                "economy" => 7,
                "power" => 6,
                "superweapon" => 9,
                "factory" or "barracks" or "air" or "naval" => 5,
                "tech" => 4,
                _ => 3
            };
            var score = HostileScore(playerId, building.TileX, building.TileY, units, buildings, sim, 6) + bonus;
            if (score > bestScore) {
                bestScore = score;
                bestId = building.Id;
                bestDest = center;
            }
        }

        if (threatAtHome && !homeId.IsNone) {
            return (homeId, homeDest);
        }

        return bestId.IsNone ? null : (bestId, bestDest);
    }

    private static FixedVector2? DensestHostile(
        int playerId,
        UnitStore units,
        BuildingStore buildings,
        Simulation sim,
        int radiusTiles) {
        FixedVector2? best = null;
        var bestScore = 0;
        foreach (var unit in units.Alive) {
            if (unit.PlayerId == playerId || sim.Allied(playerId, unit.PlayerId)) {
                continue;
            }

            var score = BlastScore(playerId, unit.Position, units, buildings, sim, radiusTiles);
            if (score > bestScore) {
                bestScore = score;
                best = unit.Position;
            }
        }

        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId)) {
                continue;
            }

            var center = CombatSystem.BuildingCenter(building);
            var score = BlastScore(playerId, center, units, buildings, sim, radiusTiles) + 3;
            if (score > bestScore) {
                bestScore = score;
                best = center;
            }
        }

        return bestScore >= 2 ? best : null;
    }

    private static int BlastScore(
        int playerId,
        FixedVector2 origin,
        UnitStore units,
        BuildingStore buildings,
        Simulation sim,
        int radiusTiles) {
        var r = Math.Max(1, radiusTiles) * FixedVector2.UnitsPerTile;
        var r2 = (long)r * r;
        var score = 0;
        foreach (var unit in units.Alive) {
            if ((unit.Position - origin).LengthSquared > r2) {
                continue;
            }

            score += unit.PlayerId == playerId || sim.Allied(playerId, unit.PlayerId) ? -2 : 1;
        }

        foreach (var building in buildings.Alive) {
            if ((CombatSystem.BuildingCenter(building) - origin).LengthSquared > r2) {
                continue;
            }

            score += building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId) ? -3 : 3;
        }

        return score;
    }

    private static int HostileScore(
        int playerId,
        int tileX,
        int tileY,
        UnitStore units,
        BuildingStore buildings,
        Simulation sim,
        int radius) {
        var n = 0;
        foreach (var unit in units.Alive) {
            if (unit.PlayerId == playerId || sim.Allied(playerId, unit.PlayerId)) {
                continue;
            }

            if (Chebyshev(tileX, tileY, unit.Position.TileX, unit.Position.TileY) <= radius) {
                n++;
            }
        }

        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId)) {
                continue;
            }

            if (Chebyshev(tileX, tileY, building.TileX, building.TileY) <= radius) {
                n += 2;
            }
        }

        return n;
    }

    private static void SortWave(List<UnitState> idle, DefinitionRegistry data, int wave) {
        var style = wave % 3;
        idle.Sort((a, b) => {
            var ia = Foot(data.Unit(a.DefId).Category);
            var ib = Foot(data.Unit(b.DefId).Category);
            return style switch {
                0 => ia.CompareTo(ib),
                1 => ib.CompareTo(ia),
                _ => (a.Id.Value + b.Id.Value) % 2 == 0 ? ia.CompareTo(ib) : ib.CompareTo(ia)
            };
        });

        static int Foot(string category) =>
            category is "infantry" or "engineer" or "hero" ? 0 : 1;
    }

    private static int WaveSize(AiProfile profile, int wave, bool threatAtHome, int idle) {
        if (threatAtHome) {
            return Math.Max(1, idle);
        }

        var sizes = new[] {
            Math.Max(1, profile.AttackWave / 2),
            profile.AttackWave,
            Math.Max(profile.AttackWave, profile.AttackWave + 3),
            Math.Max(2, profile.AttackWave - 1)
        };
        return Math.Clamp(sizes[wave % sizes.Length], 1, Math.Max(1, idle));
    }

    private static IEnumerable<BuildingDef> Spine(DefinitionRegistry data, FactionId faction, bool useFactory) {
        var roles = useFactory
            ? new[] { "power", "economy", "barracks", "factory", "radar", "air", "naval", "tech", "repair", "superweapon" }
            : new[] { "power", "economy", "barracks" };
        foreach (var role in roles) {
            foreach (var def in data.BuildingsFor(faction)) {
                if (string.Equals(def.Role, role, StringComparison.OrdinalIgnoreCase)) {
                    yield return def;
                }
            }
        }
    }

    private static bool CoreComplete(
        int playerId,
        FactionId faction,
        AiProfile profile,
        DefinitionRegistry data,
        BuildingStore buildings) {
        foreach (var role in profile.UseFactory
                     ? new[] { "power", "economy", "barracks", "factory" }
                     : new[] { "power", "economy", "barracks" }) {
            var def = SkirmishKit.FirstRole(data, faction, role);
            if (def is not null && CompleteOf(buildings, playerId, def) is null) {
                return false;
            }
        }

        return true;
    }

    private static bool NeedPower(int playerId, Simulation sim, BuildingDef next) {
        var surplus = sim.Power.Provided(playerId) - sim.Power.Required(playerId);
        return sim.Power.LowPower(playerId) || surplus < Math.Max(40, next.PowerRequired + 20);
    }

    private static bool Owns(BuildingStore buildings, int playerId, string defId) {
        return buildings.Alive.Any(b => b.PlayerId == playerId && string.Equals(b.DefId, defId, StringComparison.Ordinal));
    }

    private static int CountOf(BuildingStore buildings, int playerId, string defId) {
        return buildings.Alive.Count(b => b.PlayerId == playerId && string.Equals(b.DefId, defId, StringComparison.Ordinal));
    }

    private static BuildingState? CompleteOf(BuildingStore buildings, int playerId, BuildingDef? def) {
        return def is null
            ? null
            : buildings.Alive.FirstOrDefault(b =>
                b.PlayerId == playerId && b.IsComplete && string.Equals(b.DefId, def.Id, StringComparison.Ordinal));
    }

    private static int CombatCount(int playerId, DefinitionRegistry data, UnitStore units) {
        var n = 0;
        foreach (var unit in units.Alive) {
            if (unit.PlayerId == playerId && IsCombat(data, unit)) {
                n++;
            }
        }

        return n;
    }

    private static bool IsCombat(DefinitionRegistry data, UnitState unit) {
        var def = data.Unit(unit.DefId);
        return !def.CanHarvest && !def.CanDeploy && !def.CanCarryContainer && !def.IsEngineer;
    }

    private static bool UnlockedCanPay(
        Simulation sim,
        DefinitionRegistry data,
        FactionId faction,
        IReadOnlyCollection<string> owned,
        EconomySystem economy,
        int playerId,
        UnitDef def) {
        return sim.Tech.IsUnlocked(data, faction, owned, def.Id) && CanPay(economy, playerId, def.Cost, faction);
    }

    private static void Produce(int playerId, int tick, EntityId source, string defId, CommandQueue queue) {
        queue.Enqueue(new GameCommand {
            Type = CommandType.Produce,
            PlayerId = playerId,
            TargetTick = tick,
            Source = source,
            DefId = defId
        });
    }

    private static bool CanPay(EconomySystem economy, int playerId, ResourceCost cost, FactionId faction) {
        if (faction == FactionId.UFO_Kethrani) {
            var ore = cost.Ore > 0 ? cost.Ore : cost.Credits;
            return economy.OreStock(playerId) >= ore
                   && economy.Water(playerId) >= cost.Water
                   && economy.Specimens(playerId) >= cost.Specimens
                   && economy.Geo(playerId) >= cost.Geo;
        }

        return economy.Credits(playerId) >= cost.Credits
               && economy.OreStock(playerId) >= cost.Ore;
    }

    private static long Dist(int ax, int ay, int bx, int by) {
        var dx = ax - bx;
        var dy = ay - by;
        return (long)dx * dx + (long)dy * dy;
    }

    private static int Chebyshev(int ax, int ay, int bx, int by) {
        return Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));
    }

    private static AiProfile Profile(AiDifficulty difficulty) {
        return difficulty switch {
            AiDifficulty.CannonFodder => new AiProfile(40, 70, 4, false, false, 2, false),
            AiDifficulty.FreshMeat => new AiProfile(16, 50, 6, false, true, 3, false),
            AiDifficulty.Competent => new AiProfile(4, 32, 10, true, true, 5, false),
            AiDifficulty.Dangerous => new AiProfile(2, 22, 18, true, true, 8, true),
            AiDifficulty.Ruthless => new AiProfile(1, 16, 24, true, true, 10, true),
            AiDifficulty.Unhinged => new AiProfile(0, 10, 32, true, true, 14, true),
            AiDifficulty.ExtinctionEvent => new AiProfile(0, 6, 40, true, true, 20, true),
            _ => new AiProfile(4, 32, 10, true, true, 5, false)
        };
    }

    private readonly record struct AiProfile(
        int FirstActTick,
        int Cooldown,
        int MaxArmy,
        bool UseTanks,
        bool UseFactory,
        int AttackWave,
        bool Retarget);
}
