using System.Security.Cryptography;
using Whisper.net;

namespace WookJavis.Core;

public static class Speech
{
    public const string FileName = "ggml-small-q5_1.bin";
    public const string Hash = "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb";
    public const string Url = "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/" + FileName;
    public const int SampleRate = 16000;
    public const int MaxSeconds = 15;
    private const long ModelSize = 190085487;

    public static async Task CheckAsync(string file, CancellationToken cancellation)
    {
        await using var input = File.OpenRead(file);
        if (input.Length != ModelSize ||
            !CryptographicOperations.FixedTimeEquals(await SHA256.HashDataAsync(input, cancellation), Convert.FromHexString(Hash)))
            throw new InvalidDataException("Whisper 모델 파일이 손상됐습니다. 다시 받아 주세요.");
    }

    public static async Task DownloadAsync(HttpClient client, string path, IProgress<int> progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            using var response = await client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, cancellation);
            response.EnsureSuccessStatusCode();
            await using (var src = await response.Content.ReadAsStreamAsync(cancellation))
            await using (var dst = File.Create(temp))
            {
                var buf = new byte[131072];
                int n, previous = -1;
                while ((n = await src.ReadAsync(buf, cancellation)) > 0)
                {
                    if (dst.Position + n > ModelSize) throw new InvalidDataException("모델 파일 크기가 다릅니다.");
                    await dst.WriteAsync(buf.AsMemory(0, n), cancellation);
                    int percent = (int)(100 * dst.Position / ModelSize);
                    if (percent != previous) progress.Report(previous = percent);
                }
            }
            await CheckAsync(temp, cancellation);
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }

    // A single click can exceed the peak threshold. Require activity in at least 100 ms of frames.
    private static bool HasSignal(float[] samples)
    {
        const int frame = SampleRate / 50;
        int active = 0;
        for (int start = 0; start + frame <= samples.Length; start += frame)
        {
            for (int i = start; i < start + frame; i++)
            {
                if (Math.Abs(samples[i]) <= 0.008f) continue;
                if (++active >= 5) return true;
                break;
            }
        }
        return false;
    }

    public static async Task<string> TranscribeAsync(string path, float[] samples, CancellationToken cancellation)
    {
        if (samples.Length < SampleRate / 4 || samples.Length > SampleRate * MaxSeconds || !HasSignal(samples))
            throw new InvalidOperationException("목소리가 너무 짧거나 작습니다. 마이크를 확인하고 다시 말해 주세요.");
        await CheckAsync(path, cancellation);
        using var factory = WhisperFactory.FromPath(path);
        // Hint at the command vocabulary without supplying a real target or replacement value.
        await using var recognizer = factory.CreateBuilder().WithLanguage("ko").WithNoContext()
            .WithPrompt("버튼 목록, 화면 읽기, 숫자 버튼을 눌러 주세요. 입력 칸에 문구를 입력해 주세요.")
            .WithThreads(Math.Clamp(Environment.ProcessorCount - 1, 1, 6)).WithTemperature(0).Build();
        var lines = new List<string>();
        await foreach (var segment in recognizer.ProcessAsync(samples, cancellation))
            lines.Add(segment.Text.Trim());
        var transcript = string.Join(" ", lines).Trim();
        // Non-speech sometimes produces only a caption such as "(끝)" or "[음악]".
        if (!Planner.ValidText(transcript) || transcript is ['(', .., ')'] or ['[', .., ']'])
            throw new InvalidOperationException("음성을 인식하지 못했습니다. 다시 말해 주세요.");
        return transcript;
    }
}
