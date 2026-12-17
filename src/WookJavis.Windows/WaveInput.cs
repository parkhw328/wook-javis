using System.IO;
using NAudio.Wave;
using WookJavis.Core;

namespace WookJavis.Windows;

public static class WaveInput
{
    public static float[] Read(string path)
    {
        const string error = "16 kHz, 16비트, 모노 PCM WAV 파일을 선택하세요. 최대 15초, 1 MB까지 지원합니다.";
        var fullPath = Path.GetFullPath(path);
        if (fullPath.StartsWith(@"\\") || fullPath.AsSpan(2).Contains(':') ||
            !fullPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("이 PC에 저장한 WAV 파일을 선택하세요.");
        using var input = File.OpenRead(fullPath);
        if (input.Length > 1024 * 1024) throw new InvalidDataException(error);
        try
        {
            using var wav = new WaveFileReader(input);
            var format = wav.WaveFormat;
            if (format.Encoding != WaveFormatEncoding.Pcm || format.SampleRate != Speech.SampleRate ||
                format.Channels != 1 || format.BitsPerSample != 16 || format.BlockAlign != 2 ||
                wav.Length % 2 != 0 || wav.Length is <= 0 or > Speech.SampleRate * Speech.MaxSeconds * 2)
                throw new InvalidDataException(error);
            var bytes = new byte[(int)wav.Length];
            wav.ReadExactly(bytes);
            var samples = new float[bytes.Length / 2];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = BitConverter.ToInt16(bytes, i * 2) / 32768f;
            return samples;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or EndOfStreamException)
        {
            throw new InvalidDataException(error, ex);
        }
    }
}
