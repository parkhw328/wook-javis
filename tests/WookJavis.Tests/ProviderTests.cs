using System.Text.Json;
using WookJavis.Core;

namespace WookJavis.Tests;

public class ProviderTests
{
    private static readonly Item Button = new(1, "internal-id", Role.Button, "7");
    private static readonly Snapshot Screen = new(new(7, 8, 9, "private-app", "private-title"),
        [Button, new(2, "internal-field", Role.Field, "이름", "private-value")]);
    private const string Address = "http://127.0.0.1:11434/v1";
    private const string Press = """{"action":"press","id":1}""";

    [Theory]
    [InlineData(ChatProvider.Ollama, "OLLAMA", Address, "qwen3.5:4b")]
    [InlineData(ChatProvider.Compatible, "VLLM", "http://127.0.0.1:8000/v1", "Qwen/Qwen3.5-4B")]
    [InlineData(ChatProvider.OpenAI, "OPENAI", ChatPlanner.OpenAIUrl, "gpt-6.1-terra")]
    [InlineData(ChatProvider.Anthropic, "ANTHROPIC", ChatPlanner.AnthropicUrl, "claude-haiku-5-5")]
    public void SharedSettingsKeepCloudEndpointsFixed(ChatProvider provider, string name, string address, string model)
    {
        Assert.Equal((address, model), ChatPlanner.Settings(provider, _ => null));
        const string localUrl = "http://localhost:5010/v1";
        var overrides = new Dictionary<string, string>
        {
            [$"WOOK_{name}_URL"] = localUrl,
            [$"WOOK_{name}_MODEL"] = "custom"
        };
        var expected = provider is ChatProvider.Ollama or ChatProvider.Compatible ? localUrl : address;
        Assert.Equal((expected, "custom"), ChatPlanner.Settings(provider, key => overrides.GetValueOrDefault(key)));
    }

    private sealed class Handler(Func<HttpRequestMessage, Task<string>> reply) : HttpMessageHandler
    {
        public int Calls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            return new HttpResponseMessage { Content = new StringContent(await reply(request)) };
        }
    }

    [Theory]
    [InlineData(ChatProvider.Compatible, "WOOK_API_KEY", Address + "/chat/completions")]
    [InlineData(ChatProvider.Ollama, "WOOK_API_KEY", Address + "/chat/completions")]
    [InlineData(ChatProvider.OpenAI, "OPENAI_API_KEY", "https://api.openai.com/v1/responses")]
    [InlineData(ChatProvider.Anthropic, "ANTHROPIC_API_KEY", "https://api.anthropic.com/v1/messages")]
    public async Task EndpointsCredentialsAndPayloads(ChatProvider provider, string keyName, string url)
    {
        var handler = new Handler(async request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(url, request.RequestUri!.AbsoluteUri);
            var raw = await request.Content!.ReadAsStringAsync();
            Assert.DoesNotContain("private-", raw);
            Assert.DoesNotContain("internal-", raw);
            Assert.DoesNotContain("API_KEY", raw);
            using var body = JsonDocument.Parse(raw);
            var root = body.RootElement;
            Assert.Equal("my-model", root.GetProperty("model").GetString());
            if (provider == ChatProvider.Ollama)
                Assert.Equal("none", root.GetProperty("reasoning_effort").GetString());
            else Assert.False(root.TryGetProperty("reasoning_effort", out _));
            if (provider == ChatProvider.Anthropic)
            {
                Assert.Null(request.Headers.Authorization);
                Assert.Equal(keyName, Assert.Single(request.Headers.GetValues("x-api-key")));
                Assert.True(request.Headers.Contains("anthropic-version"));
            }
            else
            {
                Assert.Equal("Bearer " + keyName, request.Headers.Authorization!.ToString());
                Assert.False(request.Headers.Contains("x-api-key"));
            }

            string input;
            object reply;
            if (provider == ChatProvider.OpenAI)
            {
                Assert.False(root.GetProperty("store").GetBoolean());
                Assert.Equal("json_object", root.GetProperty("text").GetProperty("format").GetProperty("type").GetString());
                var message = root.GetProperty("input").GetString()!;
                var parts = message.Split('\n', 2);
                Assert.Equal(2, parts.Length);
                Assert.Contains("JSON", parts[0]);
                input = parts[1];
                reply = new { status = "completed", output = new object[] {
                    new { type = "reasoning" },
                    new { type = "message", content = new[] { new { type = "output_text", text = Press } } }
                }};
            }
            else if (provider == ChatProvider.Anthropic)
            {
                Assert.True(root.TryGetProperty("system", out _));
                Assert.Equal("json_schema", root.GetProperty("output_config").GetProperty("format").GetProperty("type").GetString());
                input = root.GetProperty("messages")[0].GetProperty("content").GetString()!;
                reply = new { stop_reason = "end_turn", content = new object[] {
                    new { type = "thinking" }, new { type = "text", text = Press }
                }};
            }
            else
            {
                input = root.GetProperty("messages")[1].GetProperty("content").GetString()!;
                reply = new { choices = new[] { new { finish_reason = "stop", message = new { content = Press } } } };
            }
            Assert.Contains("칠 선택 부탁해", input);
            Assert.Contains("이름", input);
            using var context = JsonDocument.Parse(input);
            Assert.Equal("칠 선택 부탁해", context.RootElement.GetProperty("instruction").GetString());
            Assert.Equal("이름", context.RootElement.GetProperty("elements")[1].GetProperty("name").GetString());
            Assert.Equal(3, context.RootElement.GetProperty("elements")[1].GetPropertyCount());
            return JsonSerializer.Serialize(reply);
        });
        using var client = new HttpClient(handler);
        var planner = new ChatPlanner(client, name => { Assert.Equal(keyName, name); return name; });
        var plan = await planner.AskAsync(provider, Address, "my-model", "칠 선택 부탁해", Screen, default);
        Assert.Equal(Plan.ForButton(Button), plan);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task PreferExactLocalActionsAndRejectChainedCommandsBeforeCallingCloud()
    {
        var handler = new Handler(_ => throw new Exception("Unexpected HTTP request"));
        using var client = new HttpClient(handler);
        var planner = new ChatPlanner(client, _ => throw new Exception("Unexpected key lookup"));
        Task<Plan> Ask(string text) => planner.AskAsync(ChatProvider.OpenAI, Address, "model", text, Screen, default);
        Assert.Equal(Plan.ForButton(Button), await Ask("칠 버튼을 한 번 눌러 줘"));
        Assert.Equal("넣고 눌러", (await Ask("이름 칸에 “넣고 눌러” 입력")).Replacement);
        Assert.Null((await Ask("이름에 부산 넣고 7번 버튼 눌러 줘")).Target);
        Assert.Null((await Ask("이름 칸에 부산 입력하고 이름 칸에 서울 입력")).Target);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task RefuseInventedReplacement()
    {
        var response = new { choices = new[] {
            new { message = new { content = """{"action":"fill","id":2,"text":"서울"}""" } }
        }};
        var handler = new Handler(_ => Task.FromResult(JsonSerializer.Serialize(response)));
        using var client = new HttpClient(handler);
        var planner = new ChatPlanner(client, _ => null);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            planner.AskAsync(ChatProvider.Compatible, Address, "model", "이름에 부산 넣어 줘", Screen, default));
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(ChatProvider.OpenAI, "OPENAI_API_KEY")]
    [InlineData(ChatProvider.Anthropic, "ANTHROPIC_API_KEY")]
    public async Task NeverFallBackToLocalKey(ChatProvider provider, string keyName)
    {
        var handler = new Handler(_ => throw new Exception("Unexpected HTTP request"));
        using var client = new HttpClient(handler);
        var planner = new ChatPlanner(client, name => name == "WOOK_API_KEY" ? "local" : null);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            planner.AskAsync(provider, Address, "model", "7 선택해 줘", Screen, default));
        Assert.Contains(keyName, error.Message);
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData(ChatProvider.OpenAI, """{"status":"incomplete","output":[]}""")]
    [InlineData(ChatProvider.OpenAI, """{"status":"completed","output":[{"type":"message","content":[{"type":"refusal"}]}]}""")]
    [InlineData(ChatProvider.OpenAI, """{"status":"completed","output":[{"type":"function_call"}]}""")]
    [InlineData(ChatProvider.Anthropic, """{"stop_reason":"max_tokens","content":[]}""")]
    [InlineData(ChatProvider.Anthropic, """{"stop_reason":"end_turn","content":[{"type":"text"},{"type":"tool_use"}]}""")]
    [InlineData(ChatProvider.Compatible, """{"choices":[{"finish_reason":"length"}]}""")]
    [InlineData(ChatProvider.Compatible, """{"choices":[{},{}]}""")]
    public async Task RefuseIncompleteOrMultipleResponses(ChatProvider provider, string raw)
    {
        var handler = new Handler(_ => Task.FromResult(raw));
        using var client = new HttpClient(handler);
        var planner = new ChatPlanner(client, _ => "key");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            planner.AskAsync(provider, Address, "model", "7 선택해 줘", Screen, default));
        Assert.Equal(1, handler.Calls);
    }
}
