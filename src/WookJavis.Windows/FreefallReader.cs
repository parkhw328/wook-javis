using System.Diagnostics;
using System.IO;
using System.Text;
using WookJavis.Core;

namespace WookJavis.Windows;

// Optional, separate vision path. A response is always displayed as text, never parsed as actions.
internal static class FreefallReader
{
    public static async Task<Plan> AskAsync(WindowKey window, string question, CancellationToken token)
    {
        var path = Environment.GetEnvironmentVariable("WOOK_FREEFALL_CLIENT");
        if (path == null || !Path.IsPathFullyQualified(path) || path.StartsWith(@"\\") ||
            !Path.GetFileName(path).Equals("freefall-windows.exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            throw new InvalidOperationException("WOOK_FREEFALL_CLIENT에 설치한 freefall-windows.exe의 전체 경로를 지정하세요.");
        if (window.Executable.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase)
            || WindowsDesktop.Windows().Count(w => w.Executable.Equals(window.Executable, StringComparison.OrdinalIgnoreCase)) != 1)
            throw new InvalidOperationException("Freefall은 앱 단위로 공유합니다. 같은 앱의 창이 하나만 열려 있는지 확인하세요. 공용 호스트 창은 지원하지 않습니다.");
        WindowsDesktop.Recheck(window);
        var info = new ProcessStartInfo(path)
        {
            UseShellExecute = false, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8,
            CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(path)!
        };
        info.Environment.Remove("WOOK_API_KEY");
        info.Environment.Remove("OPENAI_API_KEY");
        info.Environment.Remove("ANTHROPIC_API_KEY");
        foreach (var arg in new[] { "--private", window.Executable, "--mode", "dry-run", "--seconds", "40",
            "--text", "화면을 보고 다음 질문에 say 명령 한 줄로만 답해 주세요. 조작은 금지합니다. " + question })
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Freefall을 시작할 수 없습니다.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(50));
        try
        {
            string output = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            var answer = output.Split('\n').FirstOrDefault(s => s.StartsWith("say: ", StringComparison.Ordinal));
            if (process.ExitCode != 0 || answer == null)
                throw new InvalidOperationException("Freefall에서 답변을 받지 못했습니다. 로컬 brain 서버와 대상 앱을 확인하세요.");
            return Plan.Answer(answer[5..].Trim());
        }
        finally { if (!process.HasExited) process.Kill(); }
    }
}
