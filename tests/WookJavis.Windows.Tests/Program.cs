using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.IO;
using System.Text.Json;
using NAudio.Wave;
using WookJavis.Core;
using WookJavis.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--speech", var folder])
            return SpeechChecks.RecognizeAsync(folder).GetAwaiter().GetResult();

        if (args is ["--fixture"])
        {
            var field = new TextBox { MinHeight = 38, Margin = new Thickness(10) };
            AutomationProperties.SetName(field, "이름");
            var status = new TextBlock { Text = "대기" };
            var button = new Button { Content = "확인", Height = 50 };
            var clicks = 0;
            button.Click += (_, _) => status.Text = $"완료 {field.Text} {++clicks}";
            var panel = new StackPanel { Children = { field, button, status, new PasswordBox { Password = "HIDDEN_TEST_VALUE" } } };
            var window = new Window { Title = "wJavis fixture", Width = 420, Height = 300, Content = panel };
            return new Application().Run(window);
        }

        SpeechChecks.CheckWaveInput();
        // Run the UIA client on the thread pool, with an independent WPF process as its only target.
        return Task.Run(() => ExerciseAsync(args.Single())).GetAwaiter().GetResult();
    }

    private static async Task<WindowKey> WaitForWindow(Process process)
    {
        for (int i = 0; i < 70 && !process.HasExited; ++i)
        {
            var window = WindowsDesktop.Windows().FirstOrDefault(w => w.ProcessId == process.Id);
            if (window != null) return window;
            await Task.Delay(200);
        }
        throw new InvalidOperationException("A test window failed to open.");
    }

    private static ProcessStartInfo WithoutDeveloperTools(string appPath)
    {
        var launch = new ProcessStartInfo(Path.GetFullPath(appPath)) { UseShellExecute = false };
        launch.Environment["PATH"] = Environment.SystemDirectory;
        foreach (var key in new[] { "DOTNET_ROOT", "DOTNET_ROOT_X64", "OPENAI_API_KEY", "ANTHROPIC_API_KEY", "WOOK_API_KEY" })
            launch.Environment.Remove(key);
        return launch;
    }

    private static async Task<Process> LaunchRequest(string appPath, string path, bool native)
    {
        if (native)
        {
            var start = WithoutDeveloperTools(appPath);
            start.ArgumentList.Add("--request");
            start.ArgumentList.Add(path);
            return Process.Start(start)!;
        }
        var launch = new ProcessStartInfo("node")
        {
            UseShellExecute = false, RedirectStandardOutput = true,
            ArgumentList = { "skills/wook-javis/scripts/wook-javis.mjs", "preview", path }
        };
        launch.Environment["WOOK_JAVIS_EXE"] = Path.GetFullPath(appPath);
        using var helper = Process.Start(launch)!;
        var output = await helper.StandardOutput.ReadToEndAsync();
        await helper.WaitForExitAsync();
        if (helper.ExitCode != 0) throw new Exception("Skill launcher failed.");
        using var result = JsonDocument.Parse(output);
        return Process.GetProcessById(result.RootElement.GetProperty("pid").GetInt32());
    }

    private static async Task CheckSkill(string appPath, WindowsDesktop desktop, WindowKey target,
        string request, string expectedState, string expectedDetail, bool review, bool native = true)
    {
        var path = Path.Combine(Path.GetTempPath(), $"요청 & preview {Guid.NewGuid():N}.wook.json");
        try
        {
            await File.WriteAllTextAsync(path, request);
            using var app = await LaunchRequest(appPath, path, native);
            try
            {
                var main = await WaitForWindow(app);
                var root = AutomationElement.FromHandle(main.Handle);
                AutomationElement? Find(string id) => root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, id));
                for (var i = 0; i < 50; i++)
                {
                    await Task.Delay(200);
                    if (Find("State")?.Current.Name != expectedState ||
                        Find("Detail")?.Current.Name.Contains(expectedDetail) != true) continue;
                    if ((Find("Confirm")?.Current.IsOffscreen == false) != review)
                        throw new Exception("Unexpected approval controls for " + request);
                    if (review && Find("Countdown")?.Current.Name.Contains("초 후 만료") != true)
                        throw new Exception("Missing approval countdown.");
                    if (WaveInEvent.DeviceCount == 0 && (Find("Mic")?.Current.IsEnabled != false ||
                        Find("MicHelp")?.Current.Name.Contains("녹음 장치가 없습니다") != true))
                        throw new Exception("Missing microphone guidance when no device is present.");
                    await Task.Delay(500);
                    var actual = desktop.Read(target);
                    if (!actual.Items.Any(x => x.Role == Role.Field && x.Name == "이름" && x.Value == "서울")
                        || !actual.Summary.Contains("완료 서울 1")) throw new Exception("Unexpected change before approval.");
                    Console.WriteLine($"{(native ? "Native" : "Node")}: {expectedState} / {expectedDetail}. No click or text change.");
                    return;
                }
                throw new Exception($"Missing skill result for {request}. " + Find("Detail")?.Current.Name);
            }
            finally { if (!app.HasExited) app.Kill(); }
        }
        finally { File.Delete(path); }
    }

    private static async Task<int> ExerciseAsync(string appPath)
    {
        var version = FileVersionInfo.GetVersionInfo(Path.GetFullPath(appPath));
        if (version.ProductName != "wJavis" || version.FileDescription != "wJavis")
            throw new Exception("The executable is missing the wJavis product name.");
        using var fixture = Process.Start(Environment.ProcessPath!, "--fixture")!;
        try
        {
            var target = await WaitForWindow(fixture);
            var desktop = new WindowsDesktop();
            await Task.Delay(650);
            var first = desktop.Read(target);
            if (first.Items.Any(i => i.Name.Contains("HIDDEN_TEST_VALUE") || i.Value == "HIDDEN_TEST_VALUE"))
                throw new Exception("Unexpected password field.");
            var fill = new Approval(first, Planner.Local("이름 칸에 서울 입력", first));
            var receipt = await fill.ApplyAsync(desktop);
            if (!receipt.Verified) throw new Exception(receipt.Message);
            var next = desktop.Read(target);
            var press = new Approval(next, Planner.Local("확인 버튼 눌러 줘", next));
            await press.ApplyAsync(desktop);
            var result = desktop.Read(target);
            if (!result.Summary.Contains("완료 서울 1")) throw new Exception("Did not observe exactly one click.");
            Console.WriteLine("Verified Korean field readback and one button invocation.");
            using var app = Process.Start(WithoutDeveloperTools(appPath))!;
            try
            {
                var main = await WaitForWindow(app);
                await Task.Delay(750);
                var root = AutomationElement.FromHandle(main.Handle);
                if (main.Title != "wJavis") throw new Exception("Unexpected app title.");
                var control = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "Preview"));
                if (control == null || root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "ChatRequest")) == null ||
                    root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "OpenWave")) == null ||
                    root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "Import")) == null)
                    throw new Exception("A request or input button is missing.");
                Console.WriteLine("App opened with a system-only PATH and no DOTNET_ROOT.");
                await CheckChatInput(root, target);
            }
            finally { if (!app.HasExited) app.Kill(); }
            await CheckSkill(appPath, desktop, target,
                """{"version":1,"window":"wJavis fixture","action":"fill","target":"이름","text":"부산"}""",
                "AI 요청 미리보기", "부산", true);
            await CheckSkill(appPath, desktop, target,
                """{"version":1,"window":"wJavis fixture","action":"press","target":"확인"}""",
                "AI 요청 미리보기", "‘확인’ 버튼 한 번 누르기", true);
            await CheckSkill(appPath, desktop, target,
                """{"version":1,"window":"wJavis fixture","action":"read"}""",
                "답변", "완료 서울 1", false);
            await CheckSkill(appPath, desktop, target,
                """{"version":1,"window":"wJavis fixture","action":"buttons"}""",
                "답변", "확인", false);
            await CheckSkill(appPath, desktop, target,
                """{"version":1,"window":"wJavis fixture","action":"press","target":"확인","approve":true}""",
                "확인 필요", "요청 파일을 확인하세요", false);
            await CheckSkill(appPath, desktop, target,
                """{"version":1,"window":"wJavis fixture","action":"read"}""",
                "답변", "완료 서울 1", false, native: false);
            return 0;
        }
        finally { if (!fixture.HasExited) fixture.Kill(); }
    }

    private static async Task CheckChatInput(AutomationElement root, WindowKey target)
    {
        // Only the test-owned wJavis process and fixture are addressed. Leave the clipboard alone.
        AutomationElement? Find(string id) => root.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, id));
        async Task<AutomationElement> Wait(string id, Func<AutomationElement, bool>? matches = null)
        {
            for (var i = 0; i < 40; ++i)
            {
                if (Find(id) is { } element && (matches == null || matches(element))) return element;
                await Task.Delay(125);
            }
            throw new Exception("Missing chat input state " + id);
        }
        async Task Click(string id) =>
            ((InvokePattern)(await Wait(id)).GetCurrentPattern(InvokePattern.Pattern)).Invoke();

        await Click("ChatRequest");
        var input = (ValuePattern)(await Wait("Response")).GetCurrentPattern(ValuePattern.Pattern);
        input.SetValue("""{"version":1,"window":"wJavis fixture","action":"press","target":"확인","approve":true}""");
        await Click("ReviewResponse");
        await Wait("Help", e => e.Current.Name.Contains("JSON"));
        input.SetValue("```json\n{\"version\":1,\"window\":\"wJavis fixture\",\"action\":\"read\"}\n```");
        await Click("ReviewResponse");
        await Wait("Detail", e => e.Current.Name.Contains("완료 서울 1"));
        if (Find("Confirm")?.Current.IsOffscreen == false ||
            !new WindowsDesktop().Read(target).Summary.Contains("완료 서울 1"))
            throw new Exception("Unexpected target change or approval after a chat answer.");
        Console.WriteLine("Chat input rejected approval data and read a single code block.");
    }
}
