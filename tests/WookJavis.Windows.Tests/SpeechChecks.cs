using System.IO;
using NAudio.Wave;
using WookJavis.Core;
using WookJavis.Windows;

internal static class SpeechChecks
{
    public static void CheckWaveInput()
    {
        var path = Path.Combine(Path.GetTempPath(), $"음성 {Guid.NewGuid():N}.wav");
        try
        {
            void Write(int rate, int channels, int seconds)
            {
                using var writer = new WaveFileWriter(path, new WaveFormat(rate, 16, channels));
                var pcm = new short[rate * channels * seconds];
                pcm[0] = short.MinValue;
                pcm[1] = 16384;
                writer.WriteSamples(pcm, 0, pcm.Length);
            }
            void Reject()
            {
                try { WaveInput.Read(path); }
                catch (InvalidDataException) { return; }
                throw new Exception("Invalid WAV file accepted.");
            }
            Write(Speech.SampleRate, 1, Speech.MaxSeconds);
            var audio = WaveInput.Read(path);
            if (audio.Length != Speech.SampleRate * Speech.MaxSeconds || audio[0] != -1 || audio[1] != 0.5f)
                throw new Exception("Incorrect WAV decoding.");
            Write(Speech.SampleRate, 1, Speech.MaxSeconds + 1);
            Reject();
            Write(8000, 1, 1);
            Reject();
            Write(Speech.SampleRate, 2, 1);
            Reject();
            File.WriteAllText(path, "not a wave file");
            Reject();
            Console.WriteLine("Verified WAV decoding and format / duration limits.");
        }
        finally { File.Delete(path); }
    }

    // Optional smoke test with the actual local model. No microphone, network or desktop actions.
    public static async Task<int> RecognizeAsync(string folder)
    {
        var model = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WookJavis", "Models", Speech.FileName);
        var seven = new Item(1, "seven", Role.Button, "7");
        var zero = new Item(2, "zero", Role.Button, "공");
        var name = new Item(3, "name", Role.Field, "이름", "");
        var view = new Snapshot(new(1, 2, 3, "test", "테스트"),
            [seven, zero, name, new(4, "display", Role.Text, "표시는 0")]);
        var cases = new Dictionary<string, Plan>
        {
            ["seven.wav"] = Plan.ForButton(seven),
            ["zero.wav"] = Plan.ForButton(zero),
            ["read.wav"] = Plan.Answer("표시는 0"),
            ["buttons.wav"] = Plan.Answer("7 · 공"),
            ["name.wav"] = Plan.ForField(name, "서울")
        };
        foreach (var (file, expected) in cases)
        {
            var samples = WaveInput.Read(Path.Combine(folder, file));
            var text = await Speech.TranscribeAsync(model, samples, default);
            Console.WriteLine($"{file}  {text}");
            if (Planner.Local(text, view) != expected) throw new Exception("Unexpected plan for " + file);
        }
        return 0;
    }
}
