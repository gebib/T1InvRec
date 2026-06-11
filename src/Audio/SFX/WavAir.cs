using Microsoft.Xna.Framework.Audio;

namespace T1InvRec.Audio.SFX;

/// <summary>
///     Gentle far-field copy of a PCM WAV (air absorption). Mix with the dry clip by distance.
/// </summary>
public static class WavAir {
    /// <summary>~2.8 kHz at 22.05 kHz. Slightly dull, not a radio.</summary>
    public const float FarCutoffHz = 2800f;

    public static byte[]? Filter(byte[] wav) {
        if (wav is null || wav.Length < 44 || !TryPcm16(wav, out var channels, out var rate, out var dataAt, out var dataLen)) {
            return null;
        }

        var copy = (byte[])wav.Clone();
        var alpha = 1f - MathF.Exp(-2f * MathF.PI * FarCutoffHz / Math.Max(8000f, rate));
        var acc = new float[Math.Max(1, channels)];
        var samples = dataLen / 2;
        for (var i = 0; i < samples; i++) {
            var at = dataAt + i * 2;
            if (at + 1 >= copy.Length) {
                break;
            }

            var ch = i % channels;
            var x = BitConverter.ToInt16(copy, at) / 32768f;
            acc[ch] += alpha * (x - acc[ch]);
            var y = Math.Clamp(acc[ch], -1f, 1f);
            var s = (short)Math.Clamp((int)MathF.Round(y * 32767f), short.MinValue, short.MaxValue);
            copy[at] = (byte)(s & 0xFF);
            copy[at + 1] = (byte)((s >> 8) & 0xFF);
        }

        return copy;
    }

    public static SoundEffect? FarCopy(byte[] wav) {
        var filtered = Filter(wav);
        if (filtered is null) {
            return null;
        }

        using var stream = new MemoryStream(filtered);
        return SoundEffect.FromStream(stream);
    }

    public static bool TryPcm16(byte[] wav, out int channels, out int rate, out int dataAt, out int dataLen) {
        channels = 0;
        rate = 0;
        dataAt = 0;
        dataLen = 0;
        if (wav.Length < 12
            || wav[0] != (byte)'R' || wav[1] != (byte)'I' || wav[2] != (byte)'F' || wav[3] != (byte)'F'
            || wav[8] != (byte)'W' || wav[9] != (byte)'A' || wav[10] != (byte)'V' || wav[11] != (byte)'E') {
            return false;
        }

        var i = 12;
        var pcm = false;
        var bits = 0;
        while (i + 8 <= wav.Length) {
            var id0 = wav[i];
            var id1 = wav[i + 1];
            var id2 = wav[i + 2];
            var id3 = wav[i + 3];
            var size = BitConverter.ToInt32(wav, i + 4);
            var body = i + 8;
            if (size < 0 || body + size > wav.Length) {
                return false;
            }

            if (id0 == (byte)'f' && id1 == (byte)'m' && id2 == (byte)'t' && id3 == (byte)' ') {
                if (size < 16) {
                    return false;
                }

                pcm = BitConverter.ToInt16(wav, body) == 1;
                channels = BitConverter.ToInt16(wav, body + 2);
                rate = BitConverter.ToInt32(wav, body + 4);
                bits = BitConverter.ToInt16(wav, body + 14);
            } else if (id0 == (byte)'d' && id1 == (byte)'a' && id2 == (byte)'t' && id3 == (byte)'a') {
                dataAt = body;
                dataLen = size;
                return pcm && channels is 1 or 2 && bits == 16 && rate > 0 && dataLen >= 2;
            }

            i = body + size + (size & 1);
        }

        return false;
    }
}
