using WookJavis.Core;

namespace WookJavis.Tests;

public class CoreTests
{
    private static readonly WindowKey Window = new(1, 2, 3, "Sample", "테스트");
    private static readonly Item Button = new(1, "b1", Role.Button, "7");
    private static readonly Item Field = new(2, "f1", Role.Field, "이름", "이전 값");
    private static readonly Snapshot View = new(Window, [Button, Field, new(3, "t1", Role.Text, "표시는 0")]);

    [Theory]
    [InlineData("7 눌러 줘")]
    [InlineData("숫자 칠 버튼을 한 번 눌러 주세요.")]
    [InlineData("일곱 클릭")]
    public void KoreanButton(string request) => Assert.Equal(Button, Planner.Local(request, View).Target);

    [Fact]
    public void ReadWithoutAction()
    {
        var plan = Planner.Local("화면을 읽어주세요.", View);
        Assert.Null(plan.Target);
        Assert.Equal("표시는 0", plan.Message);
    }

    [Fact]
    public void InputIsLiteral()
    {
        var plan = Planner.Local("이름 칸에 서울 강남 입력해 줘.", View);
        Assert.Equal(Field, plan.Target);
        Assert.Equal("서울 강남", plan.Replacement);
    }

    [Theory]
    [InlineData("7 누르고 확인 눌러줘")]
    [InlineData("명령 프롬프트 실행")]
    [InlineData("8 클릭")]
    [InlineData("7 클릭\n7 클릭")]
    public void UnsupportedRequests(string text) =>
        Assert.Throws<InvalidOperationException>(() => Planner.Local(text, View));

    [Fact]
    public void AmbiguousButtons() =>
        Assert.Throws<InvalidOperationException>(() => Planner.Local("7 클릭", new(Window, [Button, Button with { Id = 4 }])));

    [Theory]
    [InlineData("""{"action":"press","id":1,"again":true}""")]
    [InlineData("""{"action":"press","id":1,"id":1}""")]
    [InlineData("""{"action":"fill","id":1,"text":"hello"}""")]
    [InlineData("""{"action":"fill","id":2,"text":"hello\nnext"}""")]
    [InlineData("""{"action":"click","x":1,"y":1}""")]
    [InlineData("""{"action":"press","id":7}""")]
    [InlineData("""{"action":"exec","id":1}""")]
    [InlineData("""[{"action":"press","id":1}]""")]
    public void RejectUnexpectedJson(string json) => Assert.Throws<InvalidOperationException>(() => ChatPlanner.Parse(json, View));

    [Fact]
    public void KnownId() => Assert.Equal(Button, ChatPlanner.Parse("""{"action":"press","id":1}""", View).Target);

    [Theory]
    [InlineData("http://192.168.1.9:8000/v1")]
    [InlineData("https://user:pass@example.com/v1")]
    [InlineData("http://localhost.example.org/v1")]
    [InlineData("https://example.org/v1?key=abc")]
    public void RefusePlaintextOrEmbeddedKeys(string address) =>
        Assert.Throws<InvalidOperationException>(() => ChatPlanner.Endpoint(address));

    [Fact]
    public async Task OnlyOneDispatchEvenOnFailure()
    {
        var desktop = new Fake { Fail = true };
        var ticket = new Approval(View, Plan.ForButton(Button));
        await Assert.ThrowsAsync<TimeoutException>(() => ticket.ApplyAsync(desktop));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ticket.ApplyAsync(desktop));
        Assert.Equal(1, desktop.Count);
    }

    [Fact]
    public async Task StaleTargetAndChangedField()
    {
        foreach (var snapshot in new[] {
            View with { Window = Window with { ProcessId = 9 } }, new(Window, [Field with { Value = "사용자 수정" }]),
            new(Window, [Field with { Identity = "new" }]), new(Window, []) })
        {
            var desktop = new Fake { State = snapshot };
            var ticket = new Approval(View, Plan.ForField(Field, "서울"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => ticket.ApplyAsync(desktop));
            Assert.Equal(0, desktop.Count);
        }
    }

    [Fact]
    public async Task Expiration()
    {
        var time = new Clock();
        var desktop = new Fake();
        var ticket = new Approval(View, Plan.ForButton(Button), time);
        Assert.Equal(30, ticket.SecondsRemaining);
        time.Seconds = 29;
        Assert.Equal(1, ticket.SecondsRemaining);
        time.Seconds = 30;
        Assert.Equal(0, ticket.SecondsRemaining);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ticket.ApplyAsync(desktop));
        Assert.Equal(0, desktop.Count);
    }

    [Fact]
    public async Task VerifyByReadingBack()
    {
        var desktop = new Fake();
        var ticket = new Approval(View, Plan.ForField(Field, "서울"));
        var task = ticket.ApplyAsync(desktop);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ticket.ApplyAsync(desktop));
        Assert.True((await task).Verified);
        Assert.Equal(1, desktop.Count);
    }

    [Fact]
    public async Task SilenceIsRejectedBeforeLoadingWhisper() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => Speech.TranscribeAsync("missing", new float[16000], default));

    private class Clock : TimeProvider
    {
        public int Seconds;
        public override long GetTimestamp() => Seconds * TimestampFrequency;
    }

    private class Fake : IDesktop
    {
        public Snapshot State = View;
        public int Count;
        public bool Fail;
        public Snapshot Read(WindowKey window) => State;
        public void Perform(WindowKey window, Item target, string? replacement)
        {
            Count++;
            if (Fail) throw new TimeoutException();
            State = new(window, [target with { Value = replacement }]);
        }
    }
}
