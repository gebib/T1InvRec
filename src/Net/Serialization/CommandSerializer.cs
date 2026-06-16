using System.Text;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;

namespace T1InvRec.Net.Serialization;

/*
 * File: src/Net/Serialization/CommandSerializer.cs
 *
 * Binary GameCommand codec for lockstep packets and replay files.
 */

/// <summary>Serializes GameCommand for transport and replay.</summary>
public sealed class CommandSerializer {
    public byte[] Write(GameCommand command) {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);
        w.Write((int)command.Type);
        w.Write(command.PlayerId);
        w.Write(command.TargetTick);
        w.Write(command.Source.Value);
        w.Write(command.Target.Value);
        w.Write(command.Destination.X);
        w.Write(command.Destination.Y);
        Utf8Wire.Write(w, command.DefId ?? "");
        return ms.ToArray();
    }

    public GameCommand Read(byte[] bytes) {
        using var ms = new MemoryStream(bytes);
        using var r = new BinaryReader(ms, Encoding.UTF8);
        return Read(r);
    }

    public GameCommand Read(BinaryReader r) {
        return new GameCommand {
            Type = (CommandType)r.ReadInt32(),
            PlayerId = r.ReadInt32(),
            TargetTick = r.ReadInt32(),
            Source = new EntityId(r.ReadInt32()),
            Target = new EntityId(r.ReadInt32()),
            Destination = new FixedVector2(r.ReadInt32(), r.ReadInt32()),
            DefId = Utf8Wire.Read(r)
        };
    }

    public void Write(BinaryWriter w, GameCommand command) {
        w.Write((int)command.Type);
        w.Write(command.PlayerId);
        w.Write(command.TargetTick);
        w.Write(command.Source.Value);
        w.Write(command.Target.Value);
        w.Write(command.Destination.X);
        w.Write(command.Destination.Y);
        Utf8Wire.Write(w, command.DefId ?? "");
    }
}
