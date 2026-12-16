namespace GrpTabs.Core;

/// <summary>How to ask a program for one more window, for the + button after the tabs.</summary>
public static class NewWindow
{
    /// <summary>
    /// Programs that only open a new window when asked to: started plainly, they bring
    /// their open window forward (or open a tab in it) instead.
    /// </summary>
    private static readonly Dictionary<string, string> Args = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome.exe"] = "--new-window",
        ["msedge.exe"] = "--new-window",
        ["brave.exe"] = "--new-window",
        ["vivaldi.exe"] = "--new-window",
        ["opera.exe"] = "--new-window",
        ["firefox.exe"] = "-new-window",
        ["Code.exe"] = "--new-window",
        ["Code - Insiders.exe"] = "--new-window",
        ["Cursor.exe"] = "--new-window",
        ["Windsurf.exe"] = "--new-window",
        ["devenv.exe"] = "",
        ["WindowsTerminal.exe"] = "-w new",
    };

    /// <summary>
    /// Window hosts that are not the program itself (Store apps live in ApplicationFrameHost),
    /// or programs that never open a second window: the + button says so instead of starting something else.
    /// </summary>
    private static readonly HashSet<string> Unsupported = new(StringComparer.OrdinalIgnoreCase)
    {
        "ApplicationFrameHost.exe", "SystemSettings.exe", "TextInputHost.exe", "ShellExperienceHost.exe",
        "StartMenuExperienceHost.exe", "SearchHost.exe", "LockApp.exe", "dwm.exe", "csrss.exe",
    };

    public static bool CanOpen(string exe) => exe.Length > 0 && !Unsupported.Contains(exe);

    /// <summary>
    /// What to start for one more window of the program at <paramref name="exePath"/>.
    /// Windows Terminal is started through its alias (its own file cannot be started directly).
    /// </summary>
    public static (string File, string Arguments) Command(string exePath)
    {
        var exe = Path.GetFileName(exePath);
        var args = Args.GetValueOrDefault(exe, "");
        if (exe.Equals("WindowsTerminal.exe", StringComparison.OrdinalIgnoreCase)) return ("wt.exe", args);
        return (exePath, args);
    }
}

/// <summary>
/// A + button click waiting for its window: the first new window of the same program
/// that appears before <see cref="Deadline"/> becomes a tab next to <see cref="Beside"/>.
/// </summary>
public sealed record PendingNewTab(string Exe, IntPtr Beside, long Deadline, IReadOnlySet<IntPtr> Existing)
{
    /// <summary>How long a program gets to open its window (slow apps take a few seconds to start).</summary>
    public const int WaitMs = 15000;

    public bool Expired(long now) => now > Deadline;

    /// <summary>True for a window this click opened: same program, and not one that was already there.</summary>
    public bool Claims(IntPtr hwnd, string exe, long now) =>
        !Expired(now) && hwnd != Beside && !Existing.Contains(hwnd) && string.Equals(exe, Exe, StringComparison.OrdinalIgnoreCase);
}
