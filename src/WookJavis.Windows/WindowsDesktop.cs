using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using WookJavis.Core;

namespace WookJavis.Windows;

// All UI Automation calls run off the WPF dispatcher. No native element crosses a preview boundary.
public sealed class WindowsDesktop : IDesktop
{
    private delegate bool WindowCallback(nint window, nint state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, nint state);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hwnd, StringBuilder text, int size);
    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint hwnd, int attr, out int value, int size);

    public static IReadOnlyList<WindowKey> Windows()
    {
        var list = new List<WindowKey>();
        EnumWindows((hwnd, _) =>
        {
            if (Identify(hwnd) is { } window) list.Add(window);
            return true;
        }, 0);
        return list;
    }

    private static WindowKey? Identify(nint hwnd)
    {
        if (!IsWindowVisible(hwnd) || IsIconic(hwnd) ||
            (DwmGetWindowAttribute(hwnd, 14, out var cloaked, sizeof(int)) == 0 && cloaked != 0)) return null;
        GetWindowThreadProcessId(hwnd, out int pid);
        if (pid <= 0 || pid == Environment.ProcessId) return null;
        var title = new StringBuilder(1024);
        if (GetWindowText(hwnd, title, title.Capacity) <= 0) return null;
        try
        {
            using var process = Process.GetProcessById(pid);
            var name = process.ProcessName;
            if (name is "ShellExperienceHost" or "StartMenuExperienceHost" or "SearchHost" or "LockApp"
                || name == "explorer" && title.ToString() == "Program Manager") return null;
            return new WindowKey(hwnd, pid, process.StartTime.ToUniversalTime().Ticks, name, title.ToString());
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    public static void Recheck(WindowKey window)
    {
        if (Identify(window.Handle) != window) throw new InvalidOperationException("선택한 창이 바뀌었습니다. 창을 다시 선택하세요.");
    }

    private static Item? Describe(AutomationElement element, int number)
    {
        var info = element.Current;
        if (info.IsOffscreen || info.IsPassword || !info.IsEnabled) return null;
        var type = info.ControlType;
        string? value = null;
        Role role;
        if (type == ControlType.Button && element.TryGetCurrentPattern(InvokePattern.Pattern, out _)) role = Role.Button;
        else if (type == ControlType.Edit && element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern)
            && pattern is ValuePattern field && !field.Current.IsReadOnly)
        {
            role = Role.Field;
            value = field.Current.Value;
            if (value.Length > 500 || value.Contains('\n') || value.Contains('\r')) return null;
        }
        else if (type == ControlType.Text) role = Role.Text;
        else return null;
        var name = info.Name.Trim();
        if (role == Role.Field && (name.Length == 0 || name == value))
            name = info.LabeledBy?.Current.Name?.Trim() is { Length: > 0 } label ? label : "입력";
        if (name.Length == 0 || name.Length > 200 || !Planner.ValidText(name)) return null;
        var runtimeId = element.GetRuntimeId();
        if (runtimeId == null || runtimeId.Length == 0) return null;
        return new Item(number, string.Join(".", runtimeId), role, name, value);
    }

    private static List<(Item Item, AutomationElement Element)> Scan(WindowKey window)
    {
        Recheck(window);
        var root = AutomationElement.FromHandle(window.Handle);
        var walker = TreeWalker.ControlViewWalker;
        var queue = new Queue<AutomationElement>();
        queue.Enqueue(root);
        var items = new List<(Item, AutomationElement)>();
        int visited = 0;
        while (queue.TryDequeue(out var parent) && visited < 450 && items.Count < 100)
        {
            for (var child = walker.GetFirstChild(parent); child != null && visited < 450 && items.Count < 100;
                 child = walker.GetNextSibling(child))
            {
                visited++;
                var info = child.Current;
                if (info.IsPassword || info.ControlType == ControlType.TitleBar) continue;
                if (Describe(child, items.Count + 1) is { } item) items.Add((item, child));
                if (info.ControlType != ControlType.Edit && info.ControlType != ControlType.Button)
                    queue.Enqueue(child);
            }
        }
        Recheck(window);
        return items;
    }

    public Snapshot Read(WindowKey window) => new(window, Scan(window).Select(pair => pair.Item).ToArray());

    public void Perform(WindowKey window, Item target, string? replacement)
    {
        var pair = Scan(window).SingleOrDefault(x => x.Item.Identity == target.Identity);
        Approval.Check(target, pair.Item);
        Recheck(window);
        var element = pair.Element;
        Approval.Check(target, Describe(element, target.Id));
        if (target.Role == Role.Button && replacement == null)
            ((InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        else if (target.Role == Role.Field && Planner.ValidText(replacement))
            ((ValuePattern)element.GetCurrentPattern(ValuePattern.Pattern)).SetValue(replacement);
        else throw new InvalidOperationException("지원하지 않는 항목입니다.");
    }
}
