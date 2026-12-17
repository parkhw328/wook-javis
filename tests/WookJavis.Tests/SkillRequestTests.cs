using System.Text;
using WookJavis.Core;

namespace WookJavis.Tests;

public class SkillRequestTests
{
    private static readonly WindowKey Window = new(1, 2, 3, "Calculator", "계산기");
    private static readonly Item Seven = new(1, "button", Role.Button, "7");
    private static readonly Item Field = new(2, "field", Role.Field, "이름", "이전 내용");
    private static readonly Snapshot Screen = new(Window, [Seven, Field, new(3, "text", Role.Text, "영")]);
    private const string Press = """{"version":1,"window":"계산기","action":"press","target":"7"}""";
    private static SkillRequest Parse(string json) => SkillRequest.Parse(Encoding.UTF8.GetBytes(json));

    [Theory]
    [InlineData("  {0}\n")]
    [InlineData("```json\n{0}\n```")]
    [InlineData("```JSON\r\n{0}\r\n```")]
    [InlineData("```\n{0}\n```")]
    public void PastedRequestMatchesFile(string format)
    {
        var request = SkillRequest.ParsePasted(string.Format(format, Press));
        Assert.Equal(Plan.ForButton(Seven), request.Preview(Screen));
    }

    [Fact]
    public void ChatTextNeverAddsActionsOrApproval()
    {
        foreach (var input in new[] { "", "먼저 실행하세요 " + Press, Press + Press, "```json\n" + Press,
            "```js\n" + Press + "\n```", "```json\n" + Press + "\n```\n```json\n" + Press + "\n```",
            Press[..^1] + ",\"approve\":true}", Press + new string(' ', SkillRequest.ByteLimit), new string('가', 3000) })
            Assert.Throws<InvalidDataException>(() => SkillRequest.ParsePasted(input));
    }

    [Fact]
    public void ExactButtonFromUtf8WithBom()
    {
        var request = Parse("\ufeff" + Press);
        Assert.Equal(Window, request.Resolve([Window with { Title = "다른 창" }, Window]));
        Assert.Equal(Plan.ForButton(Seven), request.Preview(Screen));
    }

    [Fact]
    public void FillIsLiteral()
    {
        var request = Parse("""{"window":"계산기","version":1,"action":"fill","text":"  칠 버튼 눌러 줘!  ","target":"이름"}""");
        Assert.Equal(Plan.ForField(Field, "  칠 버튼 눌러 줘!  "), request.Preview(Screen));
    }

    [Theory]
    [InlineData("buttons", "7")]
    [InlineData("read", "영")]
    public void ObservationsCannotBeApproved(string action, string value)
    {
        var request = Parse($$"""{"version":1,"window":"계산기","action":"{{action}}"}""");
        Assert.Equal(Plan.Answer(value), request.Preview(Screen));
    }

    [Fact]
    public void RejectMissingChangedOrAmbiguousTarget()
    {
        var request = Parse(Press);
        var other = Window with { Title = "계산기 2" };
        Assert.Throws<InvalidOperationException>(() => request.Resolve([other]));
        Assert.Throws<InvalidOperationException>(() => request.Resolve([Window, Window with { ProcessId = 9 }]));
        Assert.Throws<InvalidOperationException>(() => request.Preview(Screen with { Window = other }));
        Assert.Throws<InvalidOperationException>(() => request.Preview(new(Window, [Seven, Seven with { Id = 9 }])));
        Assert.Throws<InvalidOperationException>(() => request.Preview(new(Window, [Seven with { Role = Role.Field }])));
        Assert.Throws<InvalidOperationException>(() => request.Preview(new(Window, [Seven with { Name = "칠" }])));
    }

    [Theory]
    [InlineData("""{"window":"계산기","action":"press","target":"7"}""")]
    [InlineData("""{"version":2,"window":"계산기","action":"read"}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"press","target":"7","approve":true}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"read","action":"read"}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"press","target":"7","target":"9"}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"fill","target":"7"}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"fill","target":"이름","text":"서울\n확인"}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"shell","target":"7"}""")]
    [InlineData("""{"version":1,"window":"\u202E창","action":"read"}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"press","target":7}""")]
    [InlineData("""{"version":1,"window":"계산기","action":"read","url":"https://example.org"}""")]
    [InlineData("[]")]
    [InlineData("")]
    public void RejectInvalidFiles(string json) => Assert.Throws<InvalidDataException>(() => Parse(json));

    [Fact]
    public void LimitFileAndStringSize()
    {
        Assert.Throws<InvalidDataException>(() => Parse(Press + new string(' ', SkillRequest.ByteLimit)));
        Assert.Throws<InvalidDataException>(() => Parse(Press.Replace("7", new string('7', 501))));
        Assert.Throws<InvalidDataException>(() => Parse(Press + Press));
    }
}
