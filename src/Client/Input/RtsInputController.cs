using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Client.Core;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;
using T1InvRec.UI.HUD;

namespace T1InvRec.Client.Input;

/*
 * File: src/Client/Input/RtsInputController.cs
 *
 * RA2 orders: LMB select/box, RMB move/attack/harvest, edge-scroll, double-click type-select.
 */

/// <summary>In-match RTS input.</summary>
public sealed class RtsInputController {
    private MouseState _prevMouse;
    private Point? _boxStart;
    private double _lastClickMs;
    private int _lastClickId = -1;
    public bool RepairMode { get; set; }
    public bool SellMode { get; set; }
    public string? PlaceDefId { get; set; }

    public HashSet<int> Selected { get; } = [];
    public RtsCursorKind Cursor { get; private set; } = RtsCursorKind.Default;
    public bool PlacingBuilding => PlaceDefId is not null;

    public event Action? UnitSelectedBark;
    public event Action? MoveBark;
    public event Action? AttackBark;

    public void BeginPlace(string buildingDefId) => PlaceDefId = buildingDefId;

    public void Update(
        Simulation sim,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        CommandBus bus,
        int localPlayer,
        int worldVw,
        int vh,
        int sidebarLeft,
        GameTime gameTime) {
        var mouse = Mouse.GetState();
        var kb = Keyboard.GetState();
        var overHud = mouse.X >= sidebarLeft;
        const float pan = 16f;
        if (kb.IsKeyDown(Keys.A) || kb.IsKeyDown(Keys.Left) || (!overHud && mouse.X < 8)) {
            camera.PanBy(new Vector2(-pan, 0));
        }

        if (kb.IsKeyDown(Keys.D) || kb.IsKeyDown(Keys.Right) || (!overHud && mouse.X > sidebarLeft - 8 && mouse.X < sidebarLeft)) {
            camera.PanBy(new Vector2(pan, 0));
        }

        if (kb.IsKeyDown(Keys.W) || kb.IsKeyDown(Keys.Up) || mouse.Y < 8) {
            camera.PanBy(new Vector2(0, -pan));
        }

        if (kb.IsKeyDown(Keys.S) || kb.IsKeyDown(Keys.Down) || mouse.Y > vh - 8) {
            camera.PanBy(new Vector2(0, pan));
        }

        var wheel = mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue;
        if (wheel != 0) {
            camera.Zoom = Math.Clamp(camera.Zoom + Math.Sign(wheel) * 0.1f, 0.45f, 2.2f);
        }

        var (tx, ty) = camera.ScreenToTile(mouse.X, mouse.Y, worldVw, vh);
        var dest = FixedVector2.FromTile(tx, ty);
        var hoverEnemy = HoverEnemy(snapshot, camera, mouse.X, mouse.Y, localPlayer, worldVw, vh);
        var hoverOre = snapshot.Ore.Any(o => o.TileX == tx && o.TileY == ty);
        var hoverOwn = HoverOwn(snapshot, camera, mouse.X, mouse.Y, localPlayer, worldVw, vh);
        var selectedCombat = Selected.Any(id => snapshot.Units.Any(u => u.Id.Value == id && !data.Unit(u.DefId).CanHarvest));
        var selectedHarvester = Selected.Any(id => snapshot.Units.Any(u => u.Id.Value == id && data.Unit(u.DefId).CanHarvest));

        if (PlaceDefId is not null) {
            Cursor = sim.CanPlace(tx, ty, data.Building(PlaceDefId).Footprint) ? RtsCursorKind.Place : RtsCursorKind.No;
        } else if (RepairMode) {
            Cursor = RtsCursorKind.Repair;
        } else if (SellMode) {
            Cursor = RtsCursorKind.Sell;
        } else if (!overHud && hoverEnemy >= 0 && selectedCombat) {
            Cursor = RtsCursorKind.Attack;
        } else if (!overHud && hoverOre && selectedHarvester) {
            Cursor = RtsCursorKind.Harvest;
        } else if (!overHud && Selected.Count > 0 && hoverOwn < 0) {
            Cursor = RtsCursorKind.Move;
        } else if (!overHud && hoverOwn >= 0) {
            Cursor = RtsCursorKind.Select;
        } else {
            Cursor = RtsCursorKind.Default;
        }

        if (!overHud && mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released) {
            if (RepairMode) {
                var b = PickBuilding(snapshot, camera, mouse.X, mouse.Y, localPlayer, worldVw, vh);
                if (b >= 0) {
                    bus.Submit(new GameCommand { Type = CommandType.Repair, PlayerId = localPlayer, Source = new EntityId(b) });
                }

                RepairMode = false;
            } else if (SellMode) {
                var b = PickBuilding(snapshot, camera, mouse.X, mouse.Y, localPlayer, worldVw, vh);
                if (b >= 0) {
                    bus.Submit(new GameCommand { Type = CommandType.Sell, PlayerId = localPlayer, Source = new EntityId(b) });
                }

                SellMode = false;
            } else if (PlaceDefId is not null) {
                var hq = snapshot.Buildings.FirstOrDefault(b => b.PlayerId == localPlayer && T1InvRec.Data.Gameplay.SkirmishKit.IsHq(b.DefId));
                bus.Submit(new GameCommand {
                    Type = CommandType.PlaceBuilding,
                    PlayerId = localPlayer,
                    Source = hq.Id,
                    DefId = PlaceDefId,
                    Destination = dest
                });
                PlaceDefId = null;
            } else {
                _boxStart = new Point(mouse.X, mouse.Y);
            }
        }

        if (mouse.LeftButton == ButtonState.Released && _prevMouse.LeftButton == ButtonState.Pressed && _boxStart is { } start) {
            if (!overHud) {
                var rect = Normalize(start, new Point(mouse.X, mouse.Y));
                Selected.Clear();
                if (rect.Width < 8 && rect.Height < 8) {
                    Pick(snapshot, camera, mouse.X, mouse.Y, localPlayer, worldVw, vh);
                    var now = gameTime.TotalGameTime.TotalMilliseconds;
                    if (Selected.Count == 1 && Selected.First() == _lastClickId && now - _lastClickMs < 350) {
                        var def = snapshot.Units.FirstOrDefault(u => u.Id.Value == _lastClickId).DefId;
                        foreach (var unit in snapshot.Units.Where(u => u.PlayerId == localPlayer && u.DefId == def)) {
                            Selected.Add(unit.Id.Value);
                        }
                    }

                    if (Selected.Count > 0) {
                        _lastClickId = Selected.First();
                        _lastClickMs = now;
                        UnitSelectedBark?.Invoke();
                    }
                } else {
                    foreach (var unit in snapshot.Units) {
                        if (unit.PlayerId != localPlayer) {
                            continue;
                        }

                        var p = camera.WorldToView(unit.X, unit.Y, worldVw, vh);
                        if (rect.Contains(p.ToPoint())) {
                            Selected.Add(unit.Id.Value);
                        }
                    }
                }
            }

            _boxStart = null;
        }

        if (!overHud && mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released) {
            RepairMode = false;
            SellMode = false;
            PlaceDefId = null;
            var attacked = IssueRightClick(data, snapshot, bus, localPlayer, dest, hoverEnemy);
            if (attacked) {
                AttackBark?.Invoke();
            } else if (Selected.Count > 0) {
                MoveBark?.Invoke();
            }
        }

        _prevMouse = mouse;
        _ = sim;
    }

    public Rectangle? CurrentBox(int mx, int my) {
        if (_boxStart is not { } start) {
            return null;
        }

        return Normalize(start, new Point(mx, my));
    }

    private void Pick(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int localPlayer, int vw, int vh) {
        var best = HoverOwn(snapshot, camera, mx, my, localPlayer, vw, vh);
        if (best >= 0) {
            Selected.Add(best);
        }
    }

    private static int HoverOwn(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int localPlayer, int vw, int vh) {
        var best = -1;
        var bestD = 48f * 48f;
        foreach (var unit in snapshot.Units) {
            if (unit.PlayerId != localPlayer) {
                continue;
            }

            var p = camera.WorldToView(unit.X, unit.Y, vw, vh);
            var d = Vector2.DistanceSquared(p, new Vector2(mx, my));
            if (d < bestD) {
                bestD = d;
                best = unit.Id.Value;
            }
        }

        if (best >= 0) {
            return best;
        }

        return PickBuilding(snapshot, camera, mx, my, localPlayer, vw, vh);
    }

    private static int HoverEnemy(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int localPlayer, int vw, int vh) {
        var best = -1;
        var bestD = 40f * 40f;
        foreach (var unit in snapshot.Units) {
            if (unit.PlayerId == localPlayer) {
                continue;
            }

            var p = camera.WorldToView(unit.X, unit.Y, vw, vh);
            var d = Vector2.DistanceSquared(p, new Vector2(mx, my));
            if (d < bestD) {
                bestD = d;
                best = unit.Id.Value;
            }
        }

        if (best >= 0) {
            return best;
        }

        foreach (var b in snapshot.Buildings) {
            if (b.PlayerId == localPlayer) {
                continue;
            }

            var p = camera.WorldToView(b.TileX * 1024 + 512, b.TileY * 1024 + 512, vw, vh);
            if (Vector2.DistanceSquared(p, new Vector2(mx, my)) < 60 * 60) {
                return b.Id.Value;
            }
        }

        return -1;
    }

    private static int PickBuilding(SimSnapshot snapshot, IsometricCamera camera, int mx, int my, int localPlayer, int vw, int vh) {
        foreach (var b in snapshot.Buildings) {
            if (b.PlayerId != localPlayer) {
                continue;
            }

            var p = camera.WorldToView(b.TileX * 1024 + 512, b.TileY * 1024 + 512, vw, vh);
            if (Vector2.DistanceSquared(p, new Vector2(mx, my)) < 70 * 70) {
                return b.Id.Value;
            }
        }

        return -1;
    }

    private bool IssueRightClick(
        DefinitionRegistry data,
        SimSnapshot snapshot,
        CommandBus bus,
        int localPlayer,
        FixedVector2 dest,
        int hoverEnemy) {
        EntityId enemy = hoverEnemy >= 0 ? new EntityId(hoverEnemy) : EntityId.None;
        var ore = snapshot.Ore.Any(o => o.TileX == dest.TileX && o.TileY == dest.TileY);
        var attacked = false;
        foreach (var id in Selected) {
            var unit = snapshot.Units.FirstOrDefault(u => u.Id.Value == id);
            if (unit.Id.IsNone) {
                continue;
            }

            var def = data.Unit(unit.DefId);
            if (def.CanHarvest && (ore || enemy.IsNone)) {
                bus.Submit(new GameCommand { Type = CommandType.Harvest, PlayerId = localPlayer, Source = unit.Id, Destination = dest });
            } else if (!enemy.IsNone && !def.CanHarvest) {
                bus.Submit(new GameCommand { Type = CommandType.Attack, PlayerId = localPlayer, Source = unit.Id, Target = enemy, Destination = dest });
                attacked = true;
            } else {
                bus.Submit(new GameCommand { Type = CommandType.Move, PlayerId = localPlayer, Source = unit.Id, Destination = dest });
            }
        }

        return attacked;
    }

    private static Rectangle Normalize(Point a, Point b) {
        var x = Math.Min(a.X, b.X);
        var y = Math.Min(a.Y, b.Y);
        return new Rectangle(x, y, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }
}
