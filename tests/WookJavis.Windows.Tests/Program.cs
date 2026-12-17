using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.IO;
using System.Text.Json;
using WookJavis.Core;
using WookJavis.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--fixture"])
        {
            var field = new TextBox { MinHeight = 38, Margin = new Thickness(10) };
            AutomationProperties.SetName(field, "이름");
            var status = new TextBlock { Text = "대기" };
            var button = new Button { Content = "확인", Height = 50 };
            var clicks = 0;
            button.Click += (_, _) => status.Text = $"완료 {field.Text} {++clicks}";
            var panel = new StackPanel { Children = { field, button, status, new PasswordBox { Password = "HIDDEN_TEST_VALUE" } } };
            var window = new Window { Title = "Wook Javis fixture", Width = 420, Height = 300, Content = panel };
            return new Application().Run(window);
        }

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

    private static async Task CheckSkill(string appPath, WindowsDesktop desktop, WindowKey target)
    {
        var path = Path.Combine(Path.GetTempPath(), $"요청 & preview {Guid.NewGuid():N}.wook.json");
        try
        {
            await File.WriteAllTextAsync(path, """{"version":1,"window":"Wook Javis fixture","action":"fill","target":"이름","text":"부산"}""");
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
            using var app = Process.GetProcessById(result.RootElement.GetProperty("pid").GetInt32());
            try
            {
                var main = await WaitForWindow(app);
                var root = AutomationElement.FromHandle(main.Handle);
                AutomationElement? Find(string id) => root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, id));
                for (var i = 0; i < 50; i++)
                {
                    await Task.Delay(200);
                    if (Find("Detail")?.Current.Name.Contains("부산") != true ||
                        Find("Confirm")?.Current.IsOffscreen != false) continue;
                    await Task.Delay(500);
                    var actual = desktop.Read(target);
                    if (!actual.Items.Any(x => x.Role == Role.Field && x.Name == "이름" && x.Value == "서울")
                        || !actual.Summary.Contains("완료 서울 1")) throw new Exception("Unexpected change before approval.");
                    Console.WriteLine("Skill launched the Windows preview. No click or text change before approval.");
                    return;
                }
                throw new Exception("Missing skill preview. " + Find("Detail")?.Current.Name);
            }
            finally { if (!app.HasExited) app.Kill(); }
        }
        finally { File.Delete(path); }
    }

    private static async Task<int> ExerciseAsync(string appPath)
    {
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
            using var app = Process.Start(new ProcessStartInfo(Path.GetFullPath(appPath)) { UseShellExecute = false })!;
            try
            {
                var main = await WaitForWindow(app);
                await Task.Delay(750);
                var root = AutomationElement.FromHandle(main.Handle);
                var control = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "Preview"));
                if (control == null || root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "Import")) == null)
                    throw new Exception("Preview or Import button is missing.");
                Console.WriteLine("Published app opened with the Preview and Import buttons.");
            }
            finally { if (!app.HasExited) app.Kill(); }
            await CheckSkill(appPath, desktop, target);
            return 0;
        }
        finally { if (!fixture.HasExited) fixture.Kill(); }
    }
}
