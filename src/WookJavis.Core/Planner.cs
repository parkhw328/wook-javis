using System.Text.RegularExpressions;

namespace WookJavis.Core;

public static class Planner
{
    private static readonly Dictionary<string, string> Numbers = new()
    {
        ["영"]="0", ["공"]="0", ["일"]="1", ["하나"]="1", ["이"]="2", ["둘"]="2", ["삼"]="3", ["셋"]="3",
        ["사"]="4", ["넷"]="4", ["오"]="5", ["다섯"]="5", ["육"]="6", ["여섯"]="6", ["칠"]="7",
        ["일곱"]="7", ["팔"]="8", ["여덟"]="8", ["구"]="9", ["아홉"]="9"
    };

    public static bool ValidText(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= 500
        && !text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029' or >= '\u202a' and <= '\u202e' or >= '\u2066' and <= '\u2069');

    private static string Key(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c))).ToLowerInvariant();

    public static Plan Local(string instruction, Snapshot view)
    {
        if (!ValidText(instruction)) throw new InvalidOperationException("명령은 한 줄로 입력하세요. 최대 500자입니다.");
        string text = instruction.Trim().TrimEnd('.', '!', '?', '。').Trim();
        string key = Key(text);
        if (key is "화면읽어줘" or "화면읽기" or "화면읽어주세요" or "화면을읽어줘" or "화면을읽어주세요")
            return Plan.Answer(view.Summary.Length == 0 ? "읽을 수 있는 화면 문구가 없습니다." : view.Summary);
        if (key is "버튼목록" or "버튼알려줘" or "버튼목록알려줘")
        {
            var buttons = view.Items.Where(i => i.Role == Role.Button).Select(i => i.Name);
            return Plan.Answer(string.Join(" · ", buttons.DefaultIfEmpty("버튼을 찾지 못했습니다.")));
        }

        var write = Regex.Match(text, @"^(.+?)\s*칸에\s*(.+?)\s*입력(?:해\s*(?:줘|주세요))?$",
            RegexOptions.None, TimeSpan.FromMilliseconds(100));
        if (write.Success)
        {
            var field = Unique(view, Role.Field, Key(write.Groups[1].Value));
            string value = write.Groups[2].Value.Trim();
            if (value.Length >= 2 && (value[0], value[^1]) is ('"', '"') or ('“', '”')) value = value[1..^1];
            if (!ValidText(value)) throw new InvalidOperationException("입력할 내용을 확인하세요.");
            return Plan.ForField(field, value);
        }

        var press = Regex.Match(key, @"^(?:숫자)?(.+?)(?:버튼)?(?:을|를)?(?:한번)?(?:눌러(?:줘|주세요)?|누르기|클릭(?:해줘|해주세요)?)$");
        if (press.Success)
        {
            string name = press.Groups[1].Value;
            if (Numbers.TryGetValue(name, out var digit)) name = digit;
            if (name == "0" && !view.Items.Any(i => i.Role == Role.Button && i.Name == "0")) name = "공";
            return Plan.ForButton(Unique(view, Role.Button, name));
        }
        throw new InvalidOperationException("한 번에 한 동작을 요청하세요. 예를 들어 ‘7 눌러 줘’, ‘이름 칸에 서울 입력’, ‘화면 읽어 줘’처럼 말해 보세요.");
    }

    private static Item Unique(Snapshot view, Role type, string name)
    {
        var candidates = view.Items.Where(x => x.Role == type && Key(x.Name) == name).ToArray();
        if (candidates.Length != 1)
            throw new InvalidOperationException(candidates.Length == 0
                ? "일치하는 항목이 없습니다. 대상 창에서 항목의 정확한 이름을 확인하세요."
                : "같은 이름의 항목이 여러 개입니다. 하나만 보이도록 대상 창을 조정하세요.");
        return candidates[0];
    }
}
