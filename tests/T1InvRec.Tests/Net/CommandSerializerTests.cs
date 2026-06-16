using T1InvRec.Net.Serialization;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Net;

public sealed class CommandSerializerTests {
    [Fact]
    public void RoundTrip_KeepsFourByteUtf8InDefId() {
        var star = char.ConvertFromUtf32(0x1F31F);
        var command = new GameCommand {
            Type = CommandType.Produce,
            PlayerId = 1,
            TargetTick = 8,
            Source = new EntityId(3),
            Target = new EntityId(4),
            Destination = new FixedVector2(10, 20),
            DefId = "unit_" + star
        };
        var codec = new CommandSerializer();
        var again = codec.Read(codec.Write(command));
        Assert.Equal(command.DefId, again.DefId);
        Assert.Equal(command.Type, again.Type);
    }

    [Fact]
    public void Utf8Wire_LengthPrefixed_NotAscii() {
        var star = char.ConvertFromUtf32(0x1F31F);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) {
            Utf8Wire.Write(w, "hi " + star);
        }

        ms.Position = 0;
        using var r = new BinaryReader(ms, System.Text.Encoding.UTF8);
        Assert.Equal("hi " + star, Utf8Wire.Read(r));
    }
}
