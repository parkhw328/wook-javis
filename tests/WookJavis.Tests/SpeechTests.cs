using WookJavis.Core;

namespace WookJavis.Tests;

public class SpeechTests
{
    [Fact]
    public async Task RejectSingleClickInSilence()
    {
        var audio = new float[Speech.SampleRate];
        audio[Speech.SampleRate / 2] = 0.9f;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Speech.TranscribeAsync("missing", audio, default));
    }

    [Theory]
    [InlineData(Speech.SampleRate / 4 - 1)]
    [InlineData(Speech.SampleRate * Speech.MaxSeconds + 1)]
    public async Task RejectOutOfRangeAudioBeforeLoadingModel(int length)
    {
        var audio = Enumerable.Repeat(0.2f, length).ToArray();
        await Assert.ThrowsAsync<InvalidOperationException>(() => Speech.TranscribeAsync("missing", audio, default));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedDownloadPreservesPreviousModelAndRemovesPartialFile(bool cancel)
    {
        var folder = Directory.CreateTempSubdirectory("wook-speech-");
        var file = Path.Combine(folder.FullName, Speech.FileName);
        try
        {
            await File.WriteAllTextAsync(file, "previous");
            using var source = new CancellationTokenSource();
            using var client = new HttpClient(new ShortDownload());
            Task Download() => Speech.DownloadAsync(client, file, new ProgressCallback(() =>
            {
                if (cancel) source.Cancel();
            }), source.Token);
            if (cancel) await Assert.ThrowsAnyAsync<OperationCanceledException>(Download);
            else await Assert.ThrowsAsync<InvalidDataException>(Download);
            Assert.Equal("previous", await File.ReadAllTextAsync(file));
            Assert.Equal(file, Assert.Single(Directory.GetFiles(folder.FullName)));
        }
        finally { folder.Delete(true); }
    }

    private sealed class ProgressCallback(Action report) : IProgress<int>
    {
        public void Report(int value) => report();
    }

    private sealed class ShortDownload : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            => Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(new byte[150000]) });
    }
}
