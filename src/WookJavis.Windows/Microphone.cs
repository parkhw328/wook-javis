using NAudio.Wave;
using WookJavis.Core;

namespace WookJavis.Windows;

internal sealed class Microphone : IDisposable
{
    public static bool Available => WaveInEvent.DeviceCount > 0;

    private readonly WaveInEvent device = new()
    {
        DeviceNumber = -1, // WAVE_MAPPER selects the Windows default recording device.
        WaveFormat = new WaveFormat(Speech.SampleRate, 16, 1),
        BufferMilliseconds = 60
    };
    private readonly float[] samples = new float[Speech.SampleRate * Speech.MaxSeconds];
    private int count;
    private readonly TaskCompletionSource<float[]> result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<float[]> Recording => result.Task;
    public float Peak { get; private set; }

    public void Start()
    {
        device.DataAvailable += (_, e) =>
        {
            float peak = 0;
            for (var i = 0; i + 1 < e.BytesRecorded && count < samples.Length; i += 2)
            {
                float sample = BitConverter.ToInt16(e.Buffer, i) / 32768f;
                samples[count++] = sample;
                peak = Math.Max(peak, Math.Abs(sample));
            }
            Peak = peak;
            if (count == samples.Length) Stop();
        };
        device.RecordingStopped += (_, e) =>
        {
            if (e.Exception != null) result.TrySetException(e.Exception);
            else result.TrySetResult(samples[..count]);
        };
        device.StartRecording();
    }

    public void Stop() => device.StopRecording();
    public void Dispose() => device.Dispose();
}
