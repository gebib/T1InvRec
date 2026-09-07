namespace T1InvRec.Sim.FogOfWar;

/*
 * File: src/Sim/FogOfWar/FogGrid.cs
 *
 * Binary fog: a cell is fully visible (1) or fully black (0). No explored shroud.
 */

/// <summary>Per-player binary visibility grids.</summary>
public sealed class FogGrid {
    public const int MaxPlayers = 8;
    private readonly byte[][] _visible;

    public FogGrid(int width, int height) {
        Width = width;
        Height = height;
        _visible = new byte[MaxPlayers][];
        for (var p = 0; p < MaxPlayers; p++) {
            _visible[p] = new byte[width * height];
        }
    }

    public int Width { get; }
    public int Height { get; }

    public void Clear() {
        for (var p = 0; p < MaxPlayers; p++) {
            Array.Clear(_visible[p]);
        }
    }

    public void RevealAll() {
        for (var p = 0; p < MaxPlayers; p++) {
            Array.Fill(_visible[p], (byte)1);
        }
    }

    public bool IsVisible(int playerId, int tileX, int tileY) {
        if ((uint)playerId >= MaxPlayers || (uint)tileX >= (uint)Width || (uint)tileY >= (uint)Height) {
            return false;
        }

        return _visible[playerId][tileY * Width + tileX] != 0;
    }

    public void SetVisible(int playerId, int tileX, int tileY) {
        if ((uint)playerId >= MaxPlayers || (uint)tileX >= (uint)Width || (uint)tileY >= (uint)Height) {
            return;
        }

        _visible[playerId][tileY * Width + tileX] = 1;
    }

    public byte[] Copy(int playerId) {
        var src = _visible[Math.Clamp(playerId, 0, MaxPlayers - 1)];
        var dst = new byte[src.Length];
        Buffer.BlockCopy(src, 0, dst, 0, src.Length);
        return dst;
    }

    public void CopyTo(int playerId, byte[] dst) {
        var src = _visible[Math.Clamp(playerId, 0, MaxPlayers - 1)];
        if (dst.Length < src.Length) {
            throw new ArgumentException("fog destination is smaller than the grid");
        }

        Buffer.BlockCopy(src, 0, dst, 0, src.Length);
    }
}
