using System.Text;
using System.Text.Json;

namespace WookJavis.Core;

// A skill may describe a control by name. Only the desktop can bind it to a live UIA element.
public sealed class SkillRequest
{
    public const int ByteLimit = 8192;
    public string Window { get; }
    private readonly string action;
    private readonly string? target;
    private readonly string? text;

    private SkillRequest(string window, string action, string? target, string? text)
        => (Window, this.action, this.target, this.text) = (window, action, target, text);

    // Accept a single chat code block. Never search prose for an embedded action.
    public static SkillRequest ParsePasted(string text)
    {
        if (text.Length > ByteLimit || Encoding.UTF8.GetByteCount(text) > ByteLimit)
            throw new InvalidDataException("붙여넣은 요청은 8 KB까지 지원합니다.");
        var content = text.Trim();
        if (content.StartsWith("```", StringComparison.Ordinal))
        {
            var lines = content.ReplaceLineEndings("\n").Split('\n');
            if (lines.Length < 3 || !(lines[0] == "```" || lines[0].Equals("```json", StringComparison.OrdinalIgnoreCase))
                || lines[^1] != "```")
                throw new InvalidDataException("AI가 만든 코드 블록 하나만 붙여넣으세요.");
            content = string.Join('\n', lines, 1, lines.Length - 2);
        }
        return Parse(Encoding.UTF8.GetBytes(content));
    }

    public static SkillRequest Parse(ReadOnlyMemory<byte> input)
    {
        const string error = "요청 파일을 확인하세요. UTF-8 형식으로 창 하나와 동작 한 건만 지정하세요.";
        if (input.Length > ByteLimit) throw new InvalidDataException("요청 파일은 8 KB까지 지원합니다.");
        if (input.Span.StartsWith(System.Text.Encoding.UTF8.Preamble)) input = input[3..];
        try
        {
            using var document = JsonDocument.Parse(input, new JsonDocumentOptions { MaxDepth = 2, AllowDuplicateProperties = false });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var version)
                || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number) || number != 1)
                throw new InvalidDataException(error);
            string GetString(string name)
            {
                if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                    && value.GetString() is { } s && Planner.ValidText(s)) return s;
                throw new InvalidDataException(error);
            }
            string window = GetString("window");
            string action = GetString("action");
            // Requiring the exact number of unique properties also rules out extra options.
            return (action, root.GetPropertyCount()) switch
            {
                ("press", 4) => new(window, action, GetString("target"), null),
                ("fill", 5) => new(window, action, GetString("target"), GetString("text")),
                ("buttons" or "read", 3) => new(window, action, null, null),
                _ => throw new InvalidDataException(error)
            };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new InvalidDataException(error, ex);
        }
    }

    public WindowKey Resolve(IEnumerable<WindowKey> windows)
    {
        var matches = windows.Where(w => w.Title == Window).Take(2).ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException($"‘{Window}’ 창이 하나만 보이는지 확인하고 요청 파일을 다시 여세요.");
        return matches[0];
    }

    public Plan Preview(Snapshot view)
    {
        if (view.Window.Title != Window) throw new InvalidOperationException("요청한 창과 일치하지 않습니다.");
        if (action is "buttons" or "read") return Planner.Local(action == "buttons" ? "버튼 목록" : "화면 읽기", view);
        var role = action == "press" ? Role.Button : Role.Field;
        var items = view.Items.Where(i => i.Role == role && i.Name == target).Take(2).ToArray();
        if (items.Length != 1)
            throw new InvalidOperationException($"‘{target}’ 항목을 하나로 특정할 수 없습니다. 대상 창에서 이름을 확인하세요.");
        return role == Role.Button ? Plan.ForButton(items[0]) : Plan.ForField(items[0], text!);
    }
}
