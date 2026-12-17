namespace WookJavis.Core;

public enum Role { Button, Field, Text }

public sealed record WindowKey(nint Handle, int ProcessId, long Started, string Executable, string Title)
{
    public override string ToString() => $"{Title}   ·   {Executable}  ({ProcessId})";
}

public sealed record Item(int Id, string Identity, Role Role, string Name, string? Value = null);

public sealed record Snapshot(WindowKey Window, IReadOnlyList<Item> Items)
{
    public string Summary => string.Join("  ·  ", Items
        .Where(i => i.Role == Role.Text).Select(i => i.Name).Distinct().Take(12));
}

public sealed record Plan(Item? Target, string Message, string? Replacement = null)
{
    public static Plan Answer(string text) => new(null, text);
    public static Plan ForButton(Item item) => new(item, $"‘{item.Name}’ 버튼 한 번 누르기");
    public static Plan ForField(Item item, string text) => new(item, $"‘{item.Name}’ 칸의 내용을 다음 문구로 교체\n{text}", text);
}

public interface IDesktop
{
    Snapshot Read(WindowKey window);
    // Recheck identity and current value on the native element immediately before dispatch.
    void Perform(WindowKey window, Item target, string? replacement);
}

public sealed record Receipt(bool Verified, string Message);

/// A preview grants exactly one attempt, including when a provider times out.
public sealed class Approval(Snapshot snapshot, Plan plan, TimeProvider? time = null)
{
    private readonly TimeProvider clock = time ?? TimeProvider.System;
    private readonly long created = (time ?? TimeProvider.System).GetTimestamp();
    private int consumed;

    // The countdown and the final dispatch check share the same monotonic deadline.
    public int SecondsRemaining => Math.Max(0, (int)Math.Ceiling(30 - clock.GetElapsedTime(created).TotalSeconds));

    public static void Check(Item expected, Item? current)
    {
        // IDs displayed to a language model are snapshot-local. Never use them for dispatch.
        if (current == null || expected.Identity != current.Identity || expected.Role != current.Role
            || expected.Name != current.Name || expected.Value != current.Value)
            throw new InvalidOperationException("대상이나 입력값이 바뀌었습니다. 다시 미리 보세요.");
    }

    public async Task<Receipt> ApplyAsync(IDesktop desktop, CancellationToken cancellation = default)
    {
        if (Interlocked.Exchange(ref consumed, 1) != 0)
            throw new InvalidOperationException("이미 사용한 미리보기입니다.");
        var target = plan.Target ?? throw new InvalidOperationException("실행할 동작이 없습니다.");
        if (!snapshot.Items.Contains(target) || string.IsNullOrWhiteSpace(target.Identity)
            || target.Role == Role.Text || (target.Role == Role.Button && plan.Replacement != null)
            || (target.Role == Role.Field && !Planner.ValidText(plan.Replacement)))
            throw new InvalidOperationException("허용되지 않은 동작입니다.");

        cancellation.ThrowIfCancellationRequested();
        var before = desktop.Read(snapshot.Window);
        if (before.Window != snapshot.Window || SecondsRemaining == 0)
            throw new InvalidOperationException("창이 바뀌었거나 30초가 지났습니다. 다시 미리 보세요.");
        Check(target, before.Items.SingleOrDefault(i => i.Identity == target.Identity));
        if (target.Role == Role.Field && target.Value == plan.Replacement)
            return new(true, "이미 같은 내용입니다. 입력하지 않았습니다.");

        cancellation.ThrowIfCancellationRequested();
        desktop.Perform(before.Window, target, plan.Replacement);
        // Only observe after dispatch. A changed screen isn't proof of the requested result.
        for (var i = 0; i < 6; i++)
        {
            await Task.Delay(180, cancellation).ConfigureAwait(false);
            Snapshot now;
            try { now = desktop.Read(before.Window); }
            catch (InvalidOperationException) { break; }
            if (now.Window != before.Window) break;
            if (target.Role == Role.Field && now.Items.Any(x =>
                x.Identity == target.Identity && x.Name == target.Name && x.Role == Role.Field && x.Value == plan.Replacement))
                return new(true, "입력한 내용과 실제 입력값이 일치합니다.");
            if (target.Role == Role.Button && now.Summary.Length > 0 && now.Summary != before.Summary)
                return new(false, $"버튼을 한 번 호출했습니다. 바뀐 화면을 확인하세요.\n{now.Summary}");
        }
        return new(false, "한 번 요청했지만 결과를 확인하지 못했습니다. 대상 창을 확인하세요. 자동으로 재시도하지 않습니다.");
    }
}
