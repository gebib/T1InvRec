using T1InvRec.Data.World;

namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/FixedVector2.cs
 *
 * Integer world-space 2D vector. Authoritative unit is the meter; stored as
 * WorldMetrics.UnitsPerMeter subunits so lockstep never uses IEEE floats.
 * 1024 subunits = 1 visual tile = 8 m. FromTile places at tile center.
 */

/// <summary>Deterministic world-space 2D vector (fixed-point meters).</summary>
public readonly struct FixedVector2 : IEquatable<FixedVector2> {
    public const int UnitsPerTile = WorldMetrics.UnitsPerTile;

    public FixedVector2(int x, int y) {
        X = x;
        Y = y;
    }

    public int X { get; }
    public int Y { get; }

    public static FixedVector2 FromTile(int tileX, int tileY) {
        return new FixedVector2(WorldCoords.TileCenterFixed(tileX), WorldCoords.TileCenterFixed(tileY));
    }

    public int TileX => WorldCoords.FixedToTile(X);
    public int TileY => WorldCoords.FixedToTile(Y);

    public int MetersX => WorldCoords.FixedToMeters(X);
    public int MetersY => WorldCoords.FixedToMeters(Y);

    public long LengthSquared => (long)X * X + (long)Y * Y;

    public static FixedVector2 operator +(FixedVector2 a, FixedVector2 b) => new(a.X + b.X, a.Y + b.Y);
    public static FixedVector2 operator -(FixedVector2 a, FixedVector2 b) => new(a.X - b.X, a.Y - b.Y);
    public static bool operator ==(FixedVector2 a, FixedVector2 b) => a.Equals(b);
    public static bool operator !=(FixedVector2 a, FixedVector2 b) => !a.Equals(b);

    public bool Equals(FixedVector2 other) => X == other.X && Y == other.Y;
    public override bool Equals(object? obj) => obj is FixedVector2 other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(X, Y);

    public FixedVector2 MoveTowards(FixedVector2 target, int speed) {
        var dx = target.X - X;
        var dy = target.Y - Y;
        var distSq = (long)dx * dx + (long)dy * dy;
        if (distSq == 0 || speed <= 0) {
            return this;
        }

        var dist = IntegerSqrt(distSq);
        if (dist <= speed) {
            return target;
        }

        return new FixedVector2(X + dx * speed / dist, Y + dy * speed / dist);
    }

    /// <summary>Integer square root (Newton). No IEEE floats in sim motion.</summary>
    public static int IntegerSqrt(long n) {
        if (n <= 0) {
            return 0;
        }

        var x = n;
        var y = (x + 1) / 2;
        while (y < x) {
            x = y;
            y = (x + n / x) / 2;
        }

        return (int)x;
    }
}
