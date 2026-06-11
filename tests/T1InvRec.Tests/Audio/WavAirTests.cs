using T1InvRec.Audio.SFX;

namespace T1InvRec.Tests.Audio;

public sealed class WavAirTests {
    [Fact]
    public void Filter_KeepsPcmHeader_AndChangesSamples() {
        var wav = SquarePcm16(rate: 22050, hz: 4000, samples: 256);
        Assert.True(WavAir.TryPcm16(wav, out var ch, out var rate, out var dataAt, out var dataLen));
        Assert.Equal(1, ch);
        Assert.Equal(22050, rate);

        var far = WavAir.Filter(wav);
        Assert.NotNull(far);
        Assert.Equal(wav.Length, far.Length);
        Assert.True(WavAir.TryPcm16(far, out _, out _, out var farAt, out var farLen));
        Assert.Equal(dataAt, farAt);
        Assert.Equal(dataLen, farLen);
        Assert.False(wav.AsSpan(dataAt, dataLen).SequenceEqual(far.AsSpan(farAt, farLen)));
    }

    [Fact]
    public void Filter_RejectsGarbage() {
        Assert.Null(WavAir.Filter([1, 2, 3, 4]));
    }

    private static byte[] SquarePcm16(int rate, int hz, int samples) {
        var dataLen = samples * 2;
        var wav = new byte[44 + dataLen];
        wav[0] = (byte)'R';
        wav[1] = (byte)'I';
        wav[2] = (byte)'F';
        wav[3] = (byte)'F';
        BitConverter.GetBytes(36 + dataLen).CopyTo(wav, 4);
        wav[8] = (byte)'W';
        wav[9] = (byte)'A';
        wav[10] = (byte)'V';
        wav[11] = (byte)'E';
        wav[12] = (byte)'f';
        wav[13] = (byte)'m';
        wav[14] = (byte)'t';
        wav[15] = (byte)' ';
        BitConverter.GetBytes(16).CopyTo(wav, 16);
        BitConverter.GetBytes((short)1).CopyTo(wav, 20);
        BitConverter.GetBytes((short)1).CopyTo(wav, 22);
        BitConverter.GetBytes(rate).CopyTo(wav, 24);
        BitConverter.GetBytes(rate * 2).CopyTo(wav, 28);
        BitConverter.GetBytes((short)2).CopyTo(wav, 32);
        BitConverter.GetBytes((short)16).CopyTo(wav, 34);
        wav[36] = (byte)'d';
        wav[37] = (byte)'a';
        wav[38] = (byte)'t';
        wav[39] = (byte)'a';
        BitConverter.GetBytes(dataLen).CopyTo(wav, 40);
        var period = Math.Max(2, rate / Math.Max(1, hz));
        for (var i = 0; i < samples; i++) {
            var s = (i / (period / 2)) % 2 == 0 ? (short)16000 : (short)-16000;
            wav[44 + i * 2] = (byte)(s & 0xFF);
            wav[44 + i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }

        return wav;
    }
}
