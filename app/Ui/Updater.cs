using Velopack;
using Velopack.Sources;

namespace GrpTabs.Ui;

/// <summary>
/// Automatic updates from GitHub Releases (Velopack). Checks at start and every
/// six hours while "Automatically check for updates" is on, downloads in the
/// background, then tells you an update is ready; it installs when you choose
/// Restart, or the next time GrpTabs closes.
/// </summary>
internal sealed class Updater
{
    public const string RepoUrl = "https://github.com/pitchiluxe/GrpTabs";
    private readonly UpdateManager? mgr;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 6 * 60 * 60 * 1000 };
    private UpdateInfo? ready;

    public event Action? StateChanged;
    public string? ReadyVersion => ready?.TargetFullRelease.Version.ToString();
    public bool Installed => mgr?.IsInstalled == true;

    public Updater()
    {
        try { mgr = new UpdateManager(new GithubSource(RepoUrl, null, false)); }
        catch (Exception) { mgr = null; }
        timer.Tick += async (_, _) => await CheckAsync(false);
    }

    public string CurrentVersion => mgr?.CurrentVersion?.ToString() ?? Application.ProductVersion.Split('+')[0];

    public void Start(bool auto)
    {
        timer.Enabled = auto && Installed;
        if (auto && Installed) _ = CheckAsync(false);
    }

    /// <summary>How the last check ended, for the colour of its sentence in Settings.</summary>
    public UpdateOutcome LastOutcome { get; private set; } = UpdateOutcome.None;
    public DateTime? LastChecked { get; private set; }
    public bool Checking => running is not null;
    private Task<string>? running;

    /// <summary>
    /// Checks GitHub; returns a sentence for the settings window. Interactive checks report "up to date" too.
    /// A check asked for while one is already running (the one at start, say) waits for that one's answer.
    /// </summary>
    public Task<string> CheckAsync(bool interactive)
    {
        if (mgr is null || !mgr.IsInstalled) { LastOutcome = UpdateOutcome.NotInstalled; return Task.FromResult("Updates work in the installed app (this copy runs from a build folder)."); }
        if (ready is not null) { LastOutcome = UpdateOutcome.Ready; return Task.FromResult($"GrpTabs {ReadyVersion} is ready: restart to install it."); }
        if (running is { } r) return interactive ? r : Task.FromResult("");
        running = RunCheckAsync(interactive);
        return running;
    }

    private async Task<string> RunCheckAsync(bool interactive)
    {
        try
        {
            var info = await mgr!.CheckForUpdatesAsync();
            LastChecked = DateTime.Now;
            if (info is null) { LastOutcome = UpdateOutcome.UpToDate; return $"GrpTabs {CurrentVersion} is the latest version."; }
            await mgr.DownloadUpdatesAsync(info);
            ready = info;
            LastOutcome = UpdateOutcome.Ready;
            StateChanged?.Invoke();
            Tray.Notify("GrpTabs update ready", $"Version {ReadyVersion} is downloaded. Click here or choose Restart to update in the tray menu.", () => RestartToUpdate());
            return $"GrpTabs {ReadyVersion} is ready: restart to install it.";
        }
        catch (Exception ex)
        {
            LastOutcome = UpdateOutcome.Failed;
            return $"Could not check for updates: {ex.Message}";
        }
        finally { running = null; }
    }

    /// <summary>Close GrpTabs cleanly (every hidden window shown again), install and start the new version.</summary>
    public void RestartToUpdate()
    {
        if (mgr is null || ready is null) return;
        Tray.ShutdownEngine();
        mgr.ApplyUpdatesAndRestart(ready.TargetFullRelease);
    }

    /// <summary>Install a downloaded update when GrpTabs exits, without restarting it.</summary>
    public void ApplyOnExit()
    {
        if (mgr is null || ready is null) return;
        try { mgr.WaitExitThenApplyUpdates(ready.TargetFullRelease, silent: true, restart: false); } catch (Exception) { }
    }
}

public enum UpdateOutcome { None, UpToDate, Ready, Failed, NotInstalled }
