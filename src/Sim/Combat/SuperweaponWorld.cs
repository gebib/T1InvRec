using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Combat;

/// <summary>Live superweapon bolts, delayed blasts, and flattened trees.</summary>
public sealed class SuperweaponWorld {
    public List<SwBolt> Bolts { get; } = [];
    public List<SwDelay> Delays { get; } = [];
    public List<(int X, int Y)> ClearedTrees { get; } = [];

    public void MixChecksum(ref uint hash) {
        Mix(ref hash, (uint)Bolts.Count);
        foreach (var bolt in Bolts) {
            Mix(ref hash, (uint)bolt.Kind.Length);
            Mix(ref hash, (uint)bolt.PlayerId);
            Mix(ref hash, (uint)bolt.Position.X);
            Mix(ref hash, (uint)bolt.Position.Y);
            Mix(ref hash, (uint)bolt.Size);
        }

        Mix(ref hash, (uint)Delays.Count);
        foreach (var delay in Delays) {
            Mix(ref hash, (uint)delay.TicksLeft);
            Mix(ref hash, (uint)delay.Dest.X);
            Mix(ref hash, (uint)delay.Dest.Y);
        }

        Mix(ref hash, (uint)ClearedTrees.Count);
        foreach (var tree in ClearedTrees) {
            Mix(ref hash, (uint)tree.X);
            Mix(ref hash, (uint)tree.Y);
        }
    }

    private static void Mix(ref uint h, uint v) {
        h ^= v;
        h *= 16777619u;
    }
}

public sealed class SwBolt {
    public required string Kind;
    public int PlayerId;
    public int SourceId;
    public FixedVector2 Position;
    public FixedVector2 Dest;
    public int Speed;
    public int Radius;
    public int Damage;
    public int Size;
    public int MaxSize;
    public bool CarvePath;
    public readonly HashSet<int> Hit = [];
}

public sealed class SwDelay {
    public required string Kind;
    public int PlayerId;
    public FixedVector2 Dest;
    public int Radius;
    public int Damage;
    public int TicksLeft;
    public bool Teleport;
}
