using GrpTabs.Core;
using Microsoft.Win32;

namespace GrpTabs.Ui;

/// <summary>GrpTabs colours: the brand indigo for the settings window, and the tab palette from Settings > Appearance.</summary>
internal static class Palette
{
    public static readonly Color Indigo = Color.FromArgb(79, 70, 229);
    public static readonly Color IndigoDeep = Color.FromArgb(49, 46, 129);
    public static readonly Color IndigoSoft = Color.FromArgb(224, 231, 255);
    public static readonly Color Ink = Color.FromArgb(30, 27, 75);
    public static readonly Color Paper = Color.FromArgb(247, 247, 252);

    /// <summary>The tab colours for these settings: the chosen colour (or Windows accent), light or dark.</summary>
    public static TabPalette For(Settings st) => TabColors.Derive(BaseColor(st.TabColor), IsDark(st.Theme));

    /// <summary>The palette for one tab of colour <paramref name="c"/>, light or dark.</summary>
    public static TabPalette For(Color c, Settings st) => TabColors.Derive(c, IsDark(st.Theme));

    /// <summary>The one colour of a single-colour setting (rainbow and unknown values give indigo).</summary>
    public static Color BaseColor(string tabColor) =>
        tabColor == "accent" ? WindowsAccent() ?? TabColors.Indigo : TabColors.Parse(tabColor) ?? TabColors.Indigo;

    public static bool IsDark(GrpTheme theme) => theme switch { GrpTheme.Dark => true, GrpTheme.Light => false, _ => SystemUsesDark() };

    // Both are read on every strip redraw check (each time a window moves): cache them and
    // read the registry again only when Windows says the user's preferences changed.
    private static bool? darkCache;
    private static (bool Read, Color? Value) accentCache;
    private static bool watching;

    /// <summary>Raised (on the UI thread) when Windows' light/dark mode or accent colour may have changed.</summary>
    public static event Action? SystemChanged;

    /// <summary>Start listening for Windows theme changes. Call once from the UI thread.</summary>
    public static void Watch()
    {
        if (watching) return;
        watching = true;
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    public static void Unwatch()
    {
        if (!watching) return;
        watching = false;
        SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
    }

    private static void OnPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        darkCache = null;
        accentCache = default;
        SystemChanged?.Invoke();
    }

    /// <summary>Windows' "Choose your app mode" setting.</summary>
    public static bool SystemUsesDark()
    {
        if (watching && darkCache is { } d) return d;
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        bool dark = k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        darkCache = dark;
        return dark;
    }

    /// <summary>The accent colour from Settings > Personalization > Colors (stored as 0xAABBGGRR).</summary>
    public static Color? WindowsAccent()
    {
        if (watching && accentCache.Read) return accentCache.Value;
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
        Color? c = k?.GetValue("AccentColor") is int v ? Color.FromArgb(v & 0xFF, (v >> 8) & 0xFF, (v >> 16) & 0xFF) : null;
        accentCache = (true, c);
        return c;
    }
}
