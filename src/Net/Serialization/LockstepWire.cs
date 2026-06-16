using System.Text;
using T1InvRec.Net.Protocol;
using T1InvRec.Sim.Commands;

namespace T1InvRec.Net.Serialization;

/*
 * File: src/Net/Serialization/LockstepWire.cs
 *
 * Packet kinds: 1 command batch, 2 checksum, 3 handshake.
 */

/// <summary>Encodes/decodes lockstep UDP payloads.</summary>
public static class LockstepWire {
    public const byte KindCommands = 1;
    public const byte KindChecksum = 2;
    public const byte KindHandshake = 3;

    private static readonly CommandSerializer Commands = new();

    public static byte[] CommandsPacket(GameCommandPacket packet) {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);
        w.Write(KindCommands);
        w.Write(packet.Tick);
        w.Write(packet.PlayerId);
        w.Write(packet.Commands.Count);
        foreach (var command in packet.Commands) {
            Commands.Write(w, command);
        }

        return ms.ToArray();
    }

    public static byte[] ChecksumPacket(ChecksumPacket packet) {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);
        w.Write(KindChecksum);
        w.Write(packet.Tick);
        w.Write(packet.PlayerId);
        w.Write(packet.Hash);
        return ms.ToArray();
    }

    public static byte[] HandshakePacket(HandshakeMessage msg) {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);
        w.Write(KindHandshake);
        Utf8Wire.Write(w, msg.MapId);
        w.Write(msg.Seed);
        Utf8Wire.Write(w, msg.DataHash);
        Utf8Wire.Write(w, msg.SimHash);
        w.Write(msg.Ranked);
        w.Write(msg.AssignedPlayerId);
        w.Write(msg.DelayTicks);
        return ms.ToArray();
    }

    public static bool TryRead(byte[] bytes, out byte kind, out GameCommandPacket? commands, out ChecksumPacket? checksum, out HandshakeMessage? handshake) {
        kind = 0;
        commands = null;
        checksum = null;
        handshake = null;
        if (bytes.Length < 1) {
            return false;
        }

        using var ms = new MemoryStream(bytes);
        using var r = new BinaryReader(ms, Encoding.UTF8);
        kind = r.ReadByte();
        switch (kind) {
            case KindCommands:
                var tick = r.ReadInt32();
                var player = r.ReadInt32();
                var n = r.ReadInt32();
                var list = new List<GameCommand>(n);
                for (var i = 0; i < n; i++) {
                    list.Add(Commands.Read(r));
                }

                commands = new GameCommandPacket { Tick = tick, PlayerId = player, Commands = list };
                return true;
            case KindChecksum:
                checksum = new ChecksumPacket { Tick = r.ReadInt32(), PlayerId = r.ReadInt32(), Hash = r.ReadInt32() };
                return true;
            case KindHandshake:
                handshake = new HandshakeMessage {
                    MapId = Utf8Wire.Read(r),
                    Seed = r.ReadInt32(),
                    DataHash = Utf8Wire.Read(r),
                    SimHash = Utf8Wire.Read(r),
                    Ranked = r.ReadBoolean(),
                    AssignedPlayerId = r.ReadInt32(),
                    DelayTicks = r.ReadInt32()
                };
                return true;
            default:
                return false;
        }
    }
}
