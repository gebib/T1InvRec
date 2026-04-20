namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/EntityId.cs
 *
 * Sequential entity identifier. None = 0. Never reused within a match.
 */

/// <summary>Stable deterministic entity identifier.</summary>
public readonly struct EntityId : IEquatable<EntityId> {
    public static readonly EntityId None = new(0);

    public EntityId(int value) => Value = value;

    public int Value { get; }
    public bool IsNone => Value == 0;

    public static bool operator ==(EntityId a, EntityId b) => a.Value == b.Value;
    public static bool operator !=(EntityId a, EntityId b) => a.Value != b.Value;
    public bool Equals(EntityId other) => Value == other.Value;
    public override bool Equals(object? obj) => obj is EntityId other && Equals(other);
    public override int GetHashCode() => Value;
    public override string ToString() => Value.ToString();
}
