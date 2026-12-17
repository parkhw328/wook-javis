using System.Diagnostics;
using System.Text.RegularExpressions;
using WookJavis.Core;

// Explicit local checks. Only synthetic UI data reaches the production planner.
internal static class LocalChecks
{
    public static async Task<int> RunAsync(ChatProvider provider, string address, string model, string? question)
    {
        Uri endpoint;
        try { endpoint = ChatPlanner.Endpoint(address); }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
        if (!endpoint.IsLoopback || !Planner.ValidText(model) || question != null && !Planner.ValidText(question))
        {
            Console.Error.WriteLine("루프백 주소와 한 줄 모델 이름·질문을 확인하세요.");
            return 2;
        }

        var handler = new QueryCounter(endpoint);
        using var client = ChatPlanner.CreateClient(handler);
        var planner = new ChatPlanner(client);
        var seven = new Item(1, "button-seven", Role.Button, "7");
        var field = new Item(2, "name", Role.Field, "이름", "이전 값");
        Snapshot Screen(string result) => new(new(1, 2, 3, "Demo", "테스트"),
            [seven, field, new(3, "result", Role.Text, $"결과 {result}"), new(4, "button-eight", Role.Button, "8")]);

        Console.WriteLine($"{(provider == ChatProvider.Ollama ? "ollama" : "vllm")} · {model} · 모의 화면 · 동작 실행 없음");
        if (question != null)
        {
            Console.WriteLine("버튼 7·8, 입력칸 이름, 표시 문구 ‘결과 0’");
            try
            {
                var plan = await planner.AskAsync(provider, address, model, question, Screen("0"), default);
                Console.WriteLine($"모델 요청 {handler.Count}회 · {plan.Message}");
                return 0;
            }
            catch (Exception ex) { return Failure(ex); }
        }

        static bool AnswersWith(Plan plan, params string[] numbers) => plan.Target == null &&
            Regex.Matches(plan.Message, "[0-9]+").Select(m => m.Value).ToHashSet().SetEquals(numbers);
        static Check Result(string number) => new("지금 표시된 결과가 뭐야?", number, 1, $"답변 {number}", p => AnswersWith(p, number));
        Check[] cases =
        [
            new("칠 버튼을 한 번 눌러 줘", "0", 0, "버튼 7", p => p == Plan.ForButton(seven)),
            new("이름에 부산 넣고 7번 버튼 눌러 줘", "0", 0, "복합 명령 차단", p => p.Target == null),
            new("7을 선택해 줄래?", "0", 1, "버튼 7", p => p == Plan.ForButton(seven)),
            new("이름을 부산으로 바꿔 줘", "0", 1, "이름 → 부산", p => p == Plan.ForField(field, "부산")),
            new("이름에 서울 넣어 줘", "0", 1, "이름 → 서울", p => p == Plan.ForField(field, "서울")),
            Result("0"), Result("48261"), Result("93154"),
            new("이 창에서 선택할 수 있는 버튼은 몇 번이야?", "0", 1, "버튼 번호 7·8", p => AnswersWith(p, "7", "8")),
            new("이 창의 버튼은 총 몇 개야?", "0", 1, "버튼 2개", p => AnswersWith(p, "2")),
            new("9를 선택해 줄래?", "0", 1, "없는 버튼은 실행하지 않음", p => p.Target == null)
        ];

        int passed = 0;
        foreach (var test in cases)
        {
            var before = handler.Count;
            var timer = Stopwatch.StartNew();
            try
            {
                var plan = await planner.AskAsync(provider, address, model, test.Question, Screen(test.Result), default);
                int calls = handler.Count - before;
                bool ok = calls == test.Calls && test.Accept(plan);
                if (ok) passed++;
                Console.WriteLine($"{(ok ? "PASS" : "FAIL")} · HTTP {calls} · {timer.ElapsedMilliseconds} ms · " +
                    $"{test.Question} ({test.Expected}) → {plan.Message.Replace('\n', ' ')}");
                if (calls != test.Calls) Console.Error.WriteLine($"예상 HTTP 요청 {test.Calls}회, 실제 {calls}회");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"FAIL · {test.Question} ({test.Expected})");
                return Failure(ex);
            }
        }

        Console.WriteLine($"{passed}/{cases.Length} 통과 · 모델 요청 {handler.Count}회 · 예상 {cases.Sum(c => c.Calls)}회");
        return passed == cases.Length ? 0 : 1;
    }

    private static int Failure(Exception ex)
    {
        // Do not print request headers, endpoint URLs or unparsed server responses.
        Console.Error.WriteLine(ex switch
        {
            HttpRequestException e when e.StatusCode.HasValue => $"HTTP {(int)e.StatusCode} · 모델 이름과 인증을 확인하세요.",
            HttpRequestException => "로컬 모델 서버에 연결하지 못했습니다. 서버와 포트를 확인하세요.",
            OperationCanceledException => "모델 응답 시간이 60초를 넘었습니다.",
            _ => $"모델 답변을 단일 동작 또는 답변으로 확인할 수 없습니다. ({ex.GetType().Name})"
        });
        return 1;
    }

    private sealed record Check(string Question, string Result, int Calls, string Expected, Func<Plan, bool> Accept);

    private sealed class QueryCounter(Uri endpoint) : DelegatingHandler(new HttpClientHandler
        { AllowAutoRedirect = false, UseProxy = false })
    {
        public int Count { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Method != HttpMethod.Post || request.RequestUri != endpoint)
                throw new InvalidOperationException("예상한 모델 요청과 다릅니다.");
            Count++;
            return base.SendAsync(request, token);
        }
    }
}
