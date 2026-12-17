using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using WookJavis.Core;

namespace WookJavis.Windows;

public partial class MainWindow : Window
{
    private readonly WindowsDesktop desktop = new();
    private readonly HttpClient chat = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(60), MaxResponseContentBufferSize = 256 * 1024 };
    private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WookJavis", "Models", Speech.FileName);
    private readonly DispatcherTimer expiry = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly DispatcherTimer meter = new() { Interval = TimeSpan.FromMilliseconds(80) };
    private readonly Stopwatch recordingClock = new();
    private Approval? pending;
    private Microphone? microphone;
    private CancellationTokenSource? operation;
    private bool dispatching;

    public MainWindow()
    {
        InitializeComponent();
        expiry.Tick += (_, _) => Reset("미리보기가 만료됐습니다. 다시 확인하세요.");
        meter.Tick += (_, _) =>
        {
            Volume.Value = Math.Min(1, (microphone?.Peak ?? 0) * 4);
            MicHelp.Text = $"듣고 있어요   {recordingClock.Elapsed.TotalSeconds:0.0} / {Speech.MaxSeconds}초   ·   Esc 취소";
            if (recordingClock.Elapsed.TotalSeconds >= Speech.MaxSeconds) StopMic();
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Engine.SelectedIndex = 0;
        Refresh(sender, e);
        Ready();
    }

    private void Ready()
    {
        bool installed = File.Exists(file);
        ModelStatus.Text = installed ? "Whisper small  ·  한국어  ·  음성은 이 PC에서 처리합니다."
            : "먼저 직접 입력해 보세요. 음성은 모델을 한 번 받으면 쓸 수 있습니다. (약 190 MB)";
        Install.Content = installed ? "모델 다시 받기" : "Whisper 받기";
        Mic.IsEnabled = installed && Target.SelectedItem != null;
        MicHelp.Text = installed ? "Ctrl + Space로 녹음을 시작하고 끝냅니다." : "음성을 사용하려면 Whisper를 받아 주세요.";
    }

    private void Refresh(object sender, RoutedEventArgs e)
    {
        var selected = Target.SelectedItem;
        Target.ItemsSource = WindowsDesktop.Windows();
        Target.SelectedItem = selected;
        Reset(Target.SelectedItem == null ? "조작할 창을 선택하세요. 최소화된 창은 목록에서 빠집니다." : "대상 창을 확인하세요.");
    }

    private void EngineChanged(object sender, RoutedEventArgs e)
    {
        var index = Engine.SelectedIndex;
        ServerSettings.Visibility = index is 1 or 2 ? Visibility.Visible : Visibility.Collapsed;
        if (index is 1 or 2)
        {
            string prefix = index == 1 ? "WOOK_OLLAMA" : "WOOK_VLLM";
            Address.Text = Environment.GetEnvironmentVariable(prefix + "_URL") ??
                (index == 1 ? "http://127.0.0.1:11434/v1" : "http://127.0.0.1:8000/v1");
            Model.Text = Environment.GetEnvironmentVariable(prefix + "_MODEL") ??
                (index == 1 ? "qwen3.5:4b" : "Qwen/Qwen3.5-4B");
        }
        Disclosure.Text = index switch
        {
            0 => "선택한 창의 접근성 정보를 이 PC에서만 읽습니다.",
            3 => "미리보기 시 대상 앱의 화면과 질문을 Freefall 서버에 보냅니다. 앱 단위로 공유됩니다.",
            _ => "미리보기 시 명령과 창에 보이는 항목 이름·문구를 위 서버로 보냅니다. 주소와 내용을 확인하세요."
        };
        Changed(sender, e);
    }

    private void Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (operation == null)
        {
            Reset(Target.SelectedItem == null ? "대상 창을 선택하세요." : "명령을 입력한 다음 미리보기를 누르세요.");
            Ready();
        }
    }

    private void Reset(string message)
    {
        pending = null;
        expiry.Stop();
        Review.Visibility = Visibility.Collapsed;
        ShowStatus("준비", message);
    }

    private void ShowStatus(string title, string detail)
    {
        State.Text = title;
        Detail.Text = detail;
    }

    private async Task Busy(Func<CancellationToken, Task> work, bool applying = false)
    {
        if (operation != null) return;
        using var source = new CancellationTokenSource();
        operation = source;
        dispatching = applying;
        Options.IsEnabled = Install.IsEnabled = Mic.IsEnabled = Preview.IsEnabled = Command.IsEnabled = false;
        Reset("잠시만 기다려 주세요.");
        try { await work(source.Token); }
        catch (OperationCanceledException)
        {
            Reset(source.IsCancellationRequested ? "취소했습니다." : "응답 시간이 초과됐습니다.");
        }
        catch (Exception ex)
        {
            // A provider may fail after dispatch. Never offer an automatic retry.
            string reason = ex switch
            {
                HttpRequestException http when http.StatusCode.HasValue => $"서버 응답 오류 ({(int)http.StatusCode})입니다. 주소와 모델을 확인하세요.",
                HttpRequestException => "서버에 연결하지 못했습니다. 주소와 네트워크를 확인하세요.",
                InvalidOperationException or InvalidDataException => ex.Message,
                System.Text.Json.JsonException or KeyNotFoundException or IndexOutOfRangeException => "모델 응답 형식이 올바르지 않습니다.",
                System.Windows.Automation.ElementNotAvailableException => "창의 항목이 바뀌었습니다. 다시 미리 보세요.",
                DllNotFoundException or TypeInitializationException => "Whisper 구성 요소와 Visual C++ 재배포 패키지를 확인하세요.",
                _ => $"작업을 처리하지 못했습니다. ({ex.GetType().Name})"
            };
            ShowStatus(applying ? "실행 결과 확인 필요" : "확인 필요", reason +
                (applying ? "\n대상 창을 직접 확인하세요. 자동으로 재시도하지 않습니다." : ""));
        }
        finally
        {
            operation = null;
            dispatching = false;
            Options.IsEnabled = Install.IsEnabled = Preview.IsEnabled = Command.IsEnabled = true;
            Ready();
        }
    }

    private async void Download(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Hugging Face에서 Whisper small(약 190 MB)을 받습니다. 계속할까요?", "로컬 음성 모델",
            MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
        await Busy(async token =>
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            ShowStatus("다운로드 준비", "Hugging Face에 연결 중입니다. Esc로 취소할 수 있습니다.");
            await Speech.DownloadAsync(client, file, new Progress<int>(p =>
            {
                if (operation?.Token == token) ShowStatus("Whisper 다운로드", $"{p}%   ·   Esc 취소");
            }), token);
            ShowStatus("모델 준비 완료", "해시를 확인했습니다. 대상 창을 고른 뒤 녹음을 시작하세요.");
        });
    }

    private void StopMic()
    {
        meter.Stop();
        Mic.IsEnabled = false;
        microphone?.Stop();
    }

    private async void Record(object sender, RoutedEventArgs e)
    {
        if (microphone != null) { StopMic(); return; }
        if (!Mic.IsEnabled) return;
        await Busy(async token =>
        {
            float[] samples;
            using (var capture = new Microphone())
            {
                microphone = capture;
                try
                {
                    ShowStatus("녹음 중", "한 문장으로 말한 뒤 녹음 종료를 누르세요.");
                    Command.Clear();
                    Mic.IsEnabled = true;
                    Mic.Content = "녹음 종료";
                    Volume.Visibility = Visibility.Visible;
                    capture.Start();
                    recordingClock.Restart();
                    meter.Start();
                    samples = await capture.Recording.WaitAsync(token);
                }
                finally
                {
                    microphone = null;
                    meter.Stop();
                    Mic.IsEnabled = false;
                    Mic.Content = "녹음 시작";
                    Volume.Visibility = Visibility.Collapsed;
                }
            }
            ShowStatus("음성 인식 중", "이 PC에서 한국어 문장을 만들고 있습니다.");
            string text = await Task.Run(() => Speech.TranscribeAsync(file, samples, token), token);
            token.ThrowIfCancellationRequested();
            Command.Text = text;
            ShowStatus("인식 문장 확인", "잘못 들은 부분을 고친 뒤 미리보기를 누르세요. 아직 대상 앱에는 입력하지 않았습니다.");
        });
    }

    private async void PreviewCommand(object sender, RoutedEventArgs e)
    {
        if (Target.SelectedItem is not WindowKey window) { Reset("대상 창을 먼저 선택하세요."); return; }
        var instruction = Command.Text.Trim();
        if (!Planner.ValidText(instruction)) { Reset("한 줄로 명령을 입력하세요."); return; }
        var engine = Engine.SelectedIndex;
        await Busy(async token =>
        {
            ShowStatus("미리보기 준비", "선택한 창을 읽고 있습니다. Esc로 취소할 수 있습니다.");
            if (engine == 3)
            {
                var answer = await Task.Run(() => FreefallReader.AskAsync(window, instruction, token), token);
                token.ThrowIfCancellationRequested();
                ShowStatus("Freefall 답변", answer.Message);
                return;
            }

            var screen = await Task.Run(() => desktop.Read(window), token).WaitAsync(token);
            if (screen.Items.Count == 0) throw new InvalidOperationException("이 창에서 읽을 수 있는 항목이 없습니다.");
            var plan = engine == 0 ? Planner.Local(instruction, screen)
                : await new ChatPlanner(chat).AskAsync(Address.Text, Model.Text,
                    Environment.GetEnvironmentVariable("WOOK_API_KEY"), instruction, screen, token);
            token.ThrowIfCancellationRequested();
            if (plan.Target == null) { ShowStatus("답변", plan.Message); return; }
            pending = new Approval(screen, plan);
            ShowStatus("동작 미리보기", $"{window}\n{plan.Message}");
            Review.Visibility = Visibility.Visible;
            expiry.Start();
            Review.BringIntoView();
        });
    }

    private async void Apply(object sender, RoutedEventArgs e)
    {
        var ticket = pending;
        if (ticket == null || operation != null) return;
        await Busy(async token =>
        {
            ShowStatus("실행 중", "대상과 입력값을 다시 확인하고 한 번만 요청합니다.");
            var receipt = await Task.Run(() => ticket.ApplyAsync(desktop, token), token);
            ShowStatus(receipt.Verified ? "확인 완료" : "결과 확인 필요", receipt.Message);
        }, applying: true);
    }

    private void Discard(object sender, RoutedEventArgs e)
    {
        if (dispatching) return;
        if (operation != null) { operation.Cancel(); return; }
        Reset("미리보기를 취소했습니다.");
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; Discard(sender, e); }
        if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            if (!e.IsRepeat && Mic.IsEnabled) Record(sender, e);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        expiry.Stop();
        meter.Stop();
        operation?.Cancel();
        chat.Dispose();
    }
}
