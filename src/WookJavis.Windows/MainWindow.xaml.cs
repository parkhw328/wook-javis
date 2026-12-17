using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using WookJavis.Core;

namespace WookJavis.Windows;

public partial class MainWindow : Window
{
    private readonly WindowsDesktop desktop = new();
    private readonly HttpClient chat = ChatPlanner.CreateClient();
    private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WookJavis", "Models", Speech.FileName);
    private readonly DispatcherTimer expiry = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly DispatcherTimer meter = new() { Interval = TimeSpan.FromMilliseconds(80) };
    private readonly Stopwatch recordingClock = new();
    private Approval? pending;
    private Microphone? microphone;
    private bool hasMicrophone;
    private CancellationTokenSource? operation;
    private bool dispatching;

    public MainWindow()
    {
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        expiry.Tick += (_, _) => UpdateCountdown();
        meter.Tick += (_, _) =>
        {
            Volume.Value = Math.Min(1, (microphone?.Peak ?? 0) * 4);
            MicHelp.Text = $"듣고 있어요   {recordingClock.Elapsed.TotalSeconds:0.0} / {Speech.MaxSeconds}초   ·   Esc 취소";
            if (recordingClock.Elapsed.TotalSeconds >= Speech.MaxSeconds) StopMic();
        };
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (SystemParameters.HighContrast || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        // Use native Windows 11 caption controls and snap layouts, with the app's background.
        var handle = new WindowInteropHelper(this).Handle;
        int dark = 1;
        var color = ((SolidColorBrush)Background).Color;
        int caption = color.R | color.G << 8 | color.B << 16;
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Engine.SelectedItem = Local;
        Refresh(sender, e);
        var args = Environment.GetCommandLineArgs().Skip(1).ToArray();
        if (args is ["--request", var path]) await PreviewRequestAsync(path);
        else if (args.Length != 0) Reset("지원하는 실행 옵션은 --request <파일.wook.json>입니다.");
    }

    private void Ready()
    {
        bool installed = File.Exists(file);
        ModelStatus.Text = installed ? "Whisper small   ·   한국어   ·   이 PC에서 음성 인식"
            : "Whisper small   ·   음성 모델 설치 필요 (약 190 MB)";
        Install.Content = installed ? "모델 다시 받기" : "Whisper 받기";
        OpenWave.IsEnabled = installed;
        Mic.IsEnabled = installed && hasMicrophone && Target.SelectedItem != null;
        MicHelp.Text = !hasMicrophone ? "녹음 장치가 없습니다. 마이크를 연결한 뒤 새로 고침을 누르세요."
            : !installed ? "음성을 사용하려면 Whisper를 받아 주세요."
            : Target.SelectedItem == null ? "녹음하려면 대상 창을 선택하세요."
            : "Ctrl + Space로 녹음을 시작하고 끝냅니다.";
    }

    private void Refresh(object sender, RoutedEventArgs e)
    {
        var selected = Target.SelectedItem;
        hasMicrophone = Microphone.Available;
        Target.ItemsSource = AvailableWindows();
        Target.SelectedItem = selected;
        Reset(Target.SelectedItem == null ? "대상 창을 선택하세요. 최소화된 창은 목록에 표시되지 않습니다." : "대상 창을 확인하세요.");
        Ready();
    }

    private static WindowKey[] AvailableWindows() => WindowsDesktop.Windows()
        .Where(w => !w.Executable.Equals("wJavis", StringComparison.OrdinalIgnoreCase)
            && !w.Executable.Equals("WookJavis", StringComparison.OrdinalIgnoreCase)).ToArray();

    private async void OpenRequest(object sender, RoutedEventArgs e)
    {
        var picker = new Microsoft.Win32.OpenFileDialog
        {
            Title = "AI 요청 미리보기", Filter = "wJavis 요청 (*.wook.json)|*.wook.json"
        };
        if (picker.ShowDialog(this) == true) await PreviewRequestAsync(picker.FileName);
    }

    private Task PreviewRequestAsync(string path) => Busy(async token =>
    {
        // Imported files always stay on the local path, even after a cloud model was selected.
        Engine.SelectedItem = Local;
        Command.Clear();
        Target.SelectedItem = null;
        var fullPath = Path.GetFullPath(path);
        if (fullPath.StartsWith(@"\\") || fullPath.AsSpan(2).Contains(':')
            || !fullPath.EndsWith(".wook.json", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("이 PC에 저장한 .wook.json 파일을 선택하세요.");
        var buffer = new byte[SkillRequest.ByteLimit + 1];
        int count;
        await using (var stream = File.OpenRead(fullPath))
            count = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken: token);
        var request = SkillRequest.Parse(buffer.AsMemory(0, count));
        var windows = AvailableWindows();
        Target.ItemsSource = windows;
        var window = request.Resolve(windows);
        Target.SelectedItem = window;
        ShowStatus("AI 요청 확인", "이 PC에서 대상 창과 항목을 확인하고 있습니다.");
        var screen = await Task.Run(() => desktop.Read(window), token).WaitAsync(token);
        token.ThrowIfCancellationRequested();
        Present(screen, request.Preview(screen), "AI 요청 미리보기");
    });

    private ChatProvider SelectedProvider() => Engine.SelectedItem == OpenAI ? ChatProvider.OpenAI :
        Engine.SelectedItem == Anthropic ? ChatProvider.Anthropic :
        Engine.SelectedItem == Ollama ? ChatProvider.Ollama :
        Engine.SelectedItem == Vllm ? ChatProvider.Compatible : throw new InvalidOperationException("명령 해석 모드를 확인하세요.");

    private void EngineChanged(object sender, RoutedEventArgs e)
    {
        var engine = Engine.SelectedItem;
        bool cloud = engine == OpenAI || engine == Anthropic;
        bool showServer = cloud || engine == Ollama || engine == Vllm;
        ServerSettings.Visibility = showServer ? Visibility.Visible : Visibility.Collapsed;
        Address.IsReadOnly = cloud;
        ScopeIcon.Data = (Geometry)FindResource(engine == Local ? "ShieldIcon" : "CloudIcon");
        ScopeIcon.Stroke = (Brush)FindResource(engine == Local ? "Aqua" : "Amber");
        // These exact examples are handled by the built-in interpreter, even with a model selected.
        Examples.Visibility = engine == Local ? Visibility.Visible : Visibility.Collapsed;
        CommandHint.Text = engine == Freefall ? "선택한 창에 대해 질문하세요"
            : engine == Local ? "명령을 입력하거나 음성으로 말해 보세요" : "명령을 입력하거나 화면에 대해 질문하세요";
        if (showServer) (Address.Text, Model.Text) = ChatPlanner.Settings(SelectedProvider());
        Disclosure.Text = engine switch
        {
            _ when engine == Local => "선택한 창의 정보는 이 PC에서만 처리합니다.",
            _ when engine == Freefall => "미리보기 시 대상 앱의 화면과 질문을 Freefall 서버에 보냅니다. 앱 단위로 공유됩니다.",
            _ when cloud => $"미리보기 시 명령과 창의 항목 이름·문구를 {(engine == OpenAI ? "OpenAI" : "Anthropic")}에 보냅니다. API 요금이 발생할 수 있습니다.",
            _ => "미리보기 시 명령과 창에 보이는 항목 이름·문구를 위 서버로 보냅니다. 주소와 내용을 확인하세요."
        };
        Changed(sender, e);
    }

    private void FillExample(object sender, RoutedEventArgs e)
    {
        if (operation != null || sender is not Button { Content: string text }) return;
        Command.Text = text;
        Command.Focus();
        Command.CaretIndex = text.Length;
    }

    private void Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (operation == null)
        {
            Reset(Target.SelectedItem == null ? "대상 창을 선택하세요."
                : string.IsNullOrWhiteSpace(Command.Text) ? "명령을 입력한 다음 미리보기를 누르세요."
                : "대상 창과 명령을 확인한 뒤 미리보기를 누르세요.");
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

    private void ShowStatus(string title, string detail, string? tone = null)
    {
        State.Foreground = (Brush)FindResource(tone ?? (operation == null ? "Aqua" : "Lilac"));
        State.Text = title;
        Detail.Text = detail;
        UpdateShortcut();
    }

    private void UpdateShortcut()
    {
        bool cancel = pending != null || operation != null;
        Shortcut.Visibility = dispatching ? Visibility.Collapsed : Visibility.Visible;
        ShortcutKey.Text = cancel ? "Esc" : "Ctrl + Enter";
        ShortcutAction.Text = cancel ? "취소" : "미리보기";
    }

    private async Task Busy(Func<CancellationToken, Task> work, bool applying = false)
    {
        if (operation != null) return;
        using var source = new CancellationTokenSource();
        operation = source;
        dispatching = applying;
        Options.IsEnabled = Import.IsEnabled = Examples.IsEnabled = Install.IsEnabled = false;
        Mic.IsEnabled = OpenWave.IsEnabled = Preview.IsEnabled = Command.IsEnabled = false;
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
                IOException or UnauthorizedAccessException => "파일을 열 수 없습니다. 경로와 읽기 권한을 확인하세요.",
                System.Text.Json.JsonException or KeyNotFoundException or IndexOutOfRangeException => "모델 응답 형식이 올바르지 않습니다.",
                System.Windows.Automation.ElementNotAvailableException => "창의 항목이 바뀌었습니다. 다시 미리 보세요.",
                NAudio.MmException => "녹음 장치를 사용할 수 없습니다. 마이크 연결과 Windows 마이크 액세스를 확인하고 새로 고침을 누르세요.",
                DllNotFoundException or TypeInitializationException => "Whisper 구성 요소와 Visual C++ 재배포 패키지를 확인하세요.",
                _ => $"작업을 처리하지 못했습니다. ({ex.GetType().Name})"
            };
            ShowStatus(applying ? "실행 결과 확인 필요" : "확인 필요", reason +
                (applying ? "\n대상 창을 직접 확인하세요. 자동으로 재시도하지 않습니다." : ""), "Amber");
        }
        finally
        {
            operation = null;
            dispatching = false;
            Options.IsEnabled = Import.IsEnabled = Examples.IsEnabled = Install.IsEnabled = true;
            Preview.IsEnabled = Command.IsEnabled = true;
            Ready();
            UpdateShortcut();
            if (IsLoaded) Result.BringIntoView();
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
            ShowStatus("모델 준비 완료", "해시를 확인했습니다. WAV 파일을 열거나 대상 창을 고른 뒤 녹음하세요.");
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
                    Mic.IsEnabled = true;
                    Mic.Content = "녹음 종료";
                    Mic.Tag = FindResource("StopIcon");
                    Volume.Visibility = Visibility.Visible;
                    capture.Start();
                    recordingClock.Restart();
                    meter.Start();
                    samples = await capture.Recording.WaitAsync(token);
                }
                finally
                {
                    microphone = null;
                    hasMicrophone = Microphone.Available;
                    meter.Stop();
                    Mic.IsEnabled = false;
                    Mic.Content = "녹음 시작";
                    Mic.Tag = FindResource("MicIcon");
                    Volume.Visibility = Visibility.Collapsed;
                }
            }
            await Transcribe(samples, token);
        });
    }

    private async void OpenAudio(object sender, RoutedEventArgs e)
    {
        var picker = new Microsoft.Win32.OpenFileDialog
        {
            Title = "한국어 음성 받아쓰기", Filter = "WAV 음성 (*.wav)|*.wav"
        };
        if (picker.ShowDialog(this) != true) return;
        var path = picker.FileName;
        await Busy(async token =>
        {
            var samples = await Task.Run(() => WaveInput.Read(path), token);
            await Transcribe(samples, token);
        });
    }

    private async Task Transcribe(float[] samples, CancellationToken token)
    {
        ShowStatus("음성 인식 중", "이 PC에서 한국어 문장을 만들고 있습니다. Esc로 취소할 수 있습니다.");
        string text = await Task.Run(() => Speech.TranscribeAsync(file, samples, token), token);
        token.ThrowIfCancellationRequested();
        Command.Text = text;
        ShowStatus("인식 문장 확인", "잘못 들은 부분을 고친 뒤 미리보기를 누르세요. 아직 대상 앱에는 입력하지 않았습니다.");
    }

    private async void PreviewCommand(object sender, RoutedEventArgs e)
    {
        if (Target.SelectedItem is not WindowKey window) { Reset("대상 창을 먼저 선택하세요."); return; }
        var instruction = Command.Text.Trim();
        if (!Planner.ValidText(instruction)) { Reset("한 줄로 명령을 입력하세요."); return; }
        var engine = Engine.SelectedItem;
        await Busy(async token =>
        {
            ShowStatus("미리보기 준비", "선택한 창을 읽고 있습니다. Esc로 취소할 수 있습니다.");
            if (engine == Freefall)
            {
                var answer = await Task.Run(() => FreefallReader.AskAsync(window, instruction, token), token);
                token.ThrowIfCancellationRequested();
                ShowStatus("Freefall 답변", answer.Message);
                return;
            }

            var screen = await Task.Run(() => desktop.Read(window), token).WaitAsync(token);
            if (screen.Items.Count == 0) throw new InvalidOperationException("이 창에서 읽을 수 있는 항목이 없습니다.");
            var plan = engine == Local ? Planner.Local(instruction, screen)
                : await new ChatPlanner(chat).AskAsync(SelectedProvider(), Address.Text, Model.Text, instruction, screen, token);
            token.ThrowIfCancellationRequested();
            Present(screen, plan, "동작 미리보기");
        });
    }

    private void Present(Snapshot screen, Plan plan, string title)
    {
        if (plan.Target == null) { ShowStatus("답변", plan.Message, "Aqua"); return; }
        pending = new Approval(screen, plan);
        ShowStatus(title, $"{screen.Window}\n{plan.Message}", "Amber");
        Review.Visibility = Visibility.Visible;
        UpdateCountdown();
        expiry.Start();
        Review.BringIntoView();
    }

    private void UpdateCountdown()
    {
        if (pending == null) return;
        int seconds = pending.SecondsRemaining;
        if (seconds == 0) Reset("미리보기가 만료됐습니다. 다시 확인하세요.");
        else Countdown.Text = $"{seconds}초 후 만료";
    }

    private async void Apply(object sender, RoutedEventArgs e)
    {
        var ticket = pending;
        if (ticket == null || operation != null) return;
        await Busy(async token =>
        {
            ShowStatus("실행 중", "대상과 입력값을 다시 확인하고 한 번만 요청합니다.");
            var receipt = await Task.Run(() => ticket.ApplyAsync(desktop, token), token);
            ShowStatus(receipt.Verified ? "확인 완료" : "결과 확인 필요", receipt.Message,
                receipt.Verified ? "Aqua" : "Amber");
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
        // Let ComboBox handle Escape and Enter before considering window shortcuts.
        if (Target.IsDropDownOpen || Engine.IsDropDownOpen) return;
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            if (!e.IsRepeat && Preview.IsEnabled && pending == null) PreviewCommand(sender, e);
        }
        if (e.Key == Key.Escape && (operation != null || pending != null))
        {
            e.Handled = true;
            if (!e.IsRepeat) Discard(sender, e);
        }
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
