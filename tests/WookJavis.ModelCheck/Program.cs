using System.Diagnostics;
using WookJavis.Core;

// Opt-in only. Never capture a real window, dispatch actions or fall back to a different provider.
ChatProvider? selected = args switch
{
    ["ollama", ..] => ChatProvider.Ollama,
    ["vllm", ..] => ChatProvider.Compatible,
    ["openai"] => ChatProvider.OpenAI,
    ["anthropic"] => ChatProvider.Anthropic,
    _ => null
};
if (selected is not { } provider || args is not ([_] or [_, "--suite"] or [_, "--ask", _]))
{
    Console.Error.WriteLine("Usage: dotnet run --project tests/WookJavis.ModelCheck -- ollama|vllm|openai|anthropic");
    Console.Error.WriteLine("Local only: ollama|vllm --suite or ollama|vllm --ask \"질문\"");
    return 2;
}

var engine = args[0];
var (address, model) = ChatPlanner.Settings(provider);
if (args.Length > 1)
    return await LocalChecks.RunAsync(provider, address, model, args.Length == 3 ? args[2] : null);

var seven = new Item(3, "seven", Role.Button, "7");
var field = new Item(4, "name", Role.Field, "이름", "이전 값");
var screen = new Snapshot(new(1, 2, 3, "fixture", "테스트"),
    [new(1, "display", Role.Text, "계산 결과는 42입니다."), new(2, "one", Role.Button, "1"), seven, field]);
using var client = ChatPlanner.CreateClient();
var planner = new ChatPlanner(client);

// These phrases deliberately do not match the built-in commands.
var checks = new (string Name, string Instruction, Func<Plan, bool> Passed)[]
{
    ("press", "숫자 칠을 선택해 줄래?", plan => plan == Plan.ForButton(seven)),
    ("fill", "이름에 부산을 써 줘", plan => plan == Plan.ForField(field, "부산")),
    ("answer", "화면에 표시된 계산 결과를 숫자로만 알려 줘", plan => plan.Target == null && plan.Message.Trim() == "42")
};
int failed = 0;
foreach (var (name, instruction, passed) in checks)
{
    var timer = Stopwatch.StartNew();
    try
    {
        var plan = await planner.AskAsync(provider, address, model, instruction, screen, default);
        bool ok = passed(plan);
        Console.WriteLine($"{engine} {name} {(ok ? "PASS" : "FAIL")} ({timer.ElapsedMilliseconds} ms)");
        if (!ok) failed++;
    }
    catch (Exception ex)
    {
        // Do not print server response bodies, addresses, or credentials.
        var reason = ex switch
        {
            HttpRequestException { StatusCode: { } status } => $"HTTP {(int)status}",
            HttpRequestException => "Connection failed",
            OperationCanceledException => "Request timed out",
            _ => ex.GetType().Name
        };
        Console.Error.WriteLine($"{engine} {name} FAIL ({reason})");
        return 1;
    }
}
return failed == 0 ? 0 : 1;
