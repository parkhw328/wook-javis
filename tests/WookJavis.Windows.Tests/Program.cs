using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.IO;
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
                if (control == null) throw new Exception("Preview button is missing.");
                Console.WriteLine("Published app opened with the Preview button.");
            }
            finally { if (!app.HasExited) app.Kill(); }
            return 0;
        }
        finally { if (!fixture.HasExited) fixture.Kill(); }
    }
}
