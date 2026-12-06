using System.Buffers.Binary;
using System.IO;

namespace PentisGame.UI.Audio;

/// <summary>
/// Generează fișiere WAV PCM 16-bit mono în memorie (fără dependențe externe).
/// </summary>
internal static class WavTone
{
    public const int SampleRate = 22050;

    public static MemoryStream Build(IEnumerable<(float FreqHz, int DurationMs, float Volume)> notes)
    {
        var samples = new List<short>(SampleRate);
        foreach (var (freq, durationMs, volume) in notes)
        {
            AppendTone(samples, freq, durationMs, volume);
        }

        return ToStream(samples);
    }

    public static MemoryStream BuildSilencePaddedLoop(
        IReadOnlyList<(float FreqHz, int DurationMs, float Volume)> melody,
        int totalMs)
    {
        var samples = new List<short>(SampleRate * Math.Max(1, totalMs) / 1000);
        foreach (var (freq, durationMs, volume) in melody)
        {
            AppendTone(samples, freq, durationMs, volume);
        }

        var target = SampleRate * totalMs / 1000;
        while (samples.Count < target)
        {
            samples.Add(0);
        }

        if (samples.Count > target)
        {
            samples.RemoveRange(target, samples.Count - target);
        }

        return ToStream(samples);
    }

    private static void AppendTone(List<short> samples, float freqHz, int durationMs, float volume)
    {
        var count = Math.Max(1, SampleRate * durationMs / 1000);
        var amp = Math.Clamp(volume, 0f, 1f) * short.MaxValue * 0.35f;
        for (var i = 0; i < count; i++)
        {
            var t = i / (float)SampleRate;
            // Attack / release scurte ca să nu pocnească.
            var env = 1f;
            var attack = Math.Min(count / 8, SampleRate / 50);
            var release = Math.Min(count / 4, SampleRate / 20);
            if (i < attack)
            {
                env = i / (float)attack;
            }
            else if (i > count - release)
            {
                env = (count - i) / (float)release;
            }

            var sample = (short)(Math.Sin(2 * Math.PI * freqHz * t) * amp * env);
            samples.Add(sample);
        }
    }

    private static MemoryStream ToStream(List<short> samples)
    {
        var dataBytes = samples.Count * 2;
        var stream = new MemoryStream(44 + dataBytes);
        Span<byte> header = stackalloc byte[44];
        WriteAscii(header, 0, "RIFF");
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], 36 + dataBytes);
        WriteAscii(header, 8, "WAVE");
        WriteAscii(header, 12, "fmt ");
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1); // mono
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], SampleRate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);
        WriteAscii(header, 36, "data");
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], dataBytes);
        stream.Write(header);

        Span<byte> sampleBytes = stackalloc byte[2];
        foreach (var sample in samples)
        {
            BinaryPrimitives.WriteInt16LittleEndian(sampleBytes, sample);
            stream.Write(sampleBytes);
        }

        stream.Position = 0;
        return stream;
    }

    private static void WriteAscii(Span<byte> buffer, int offset, string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            buffer[offset + i] = (byte)text[i];
        }
    }
}
