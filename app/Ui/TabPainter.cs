using System.Drawing.Drawing2D;
using GrpTabs.Core;

namespace GrpTabs.Ui;

/// <summary>
/// Draws one tab bubble. Shared by the tab strip, the tab you drag and the
/// preview in Settings > Appearance, so all three always look the same.
/// The active tab is a glossy bubble of its colour with a soft coloured
/// shadow; the other tabs are soft tinted bubbles with a hairline edge.
/// </summary>
internal static class TabPainter
{
    /// <summary>A rectangle with every corner rounded.</summary>
    public static GraphicsPath Bubble(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Max(2f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static float Radius(Rectangle r, float scale) => Math.Min(r.Height / 2f, 9f * scale);

    /// <summary>
    /// Paint a tab's bubble (not its text) into <paramref name="r"/>. <paramref name="opacity"/>
    /// (0-255) fades the whole bubble; it is only used where the window itself cannot be faded (the preview).
    /// </summary>
    public static void Draw(Graphics g, Rectangle r, TabPalette pal, bool on, bool hover, float scale, int opacity = 255)
    {
        if (r.Width < 4 || r.Height < 4) return;
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float radius = Radius(r, scale);
        var rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);

        // A soft shadow in the tab's own colour lifts the active bubble off the window.
        if (on)
        {
            for (int i = 3; i >= 1; i--)
            {
                float o = i * scale;
                using var sp = Bubble(new RectangleF(rf.X + o * 0.3f, rf.Y + o, rf.Width - o * 0.6f, rf.Height), radius);
                using var sb = new SolidBrush(Fade(Color.FromArgb(28 + (3 - i) * 14, TabColors.Mix(pal.On, Color.Black, 0.45)), opacity));
                g.FillPath(sb, sp);
            }
        }

        using var path = Bubble(rf, radius);
        if (on)
        {
            using var fill = new LinearGradientBrush(new RectangleF(rf.X, rf.Y - 1, rf.Width, rf.Height + 2), Fade(pal.OnTop, opacity), Fade(pal.OnBottom, opacity), 90f);
            g.FillPath(fill, path);
            // Gloss: a soft white sheen over the top half.
            var top = new RectangleF(rf.X + 1.5f * scale, rf.Y + 1f * scale, rf.Width - 3f * scale, rf.Height * 0.48f);
            using (var gloss = Bubble(top, Math.Max(1f, radius - 1.5f * scale)))
            using (var shine = new LinearGradientBrush(new RectangleF(top.X, top.Y - 1, top.Width, top.Height + 2), Fade(Color.FromArgb(70, Color.White), opacity), Fade(Color.FromArgb(0, Color.White), opacity), 90f))
                g.FillPath(shine, gloss);
            using var edge = new Pen(Fade(Color.FromArgb(150, TabColors.Mix(pal.On, Color.Black, 0.3)), opacity), Math.Max(1f, scale));
            g.DrawPath(edge, path);
        }
        else
        {
            var baseFill = hover ? pal.Hover : pal.Tab;
            using var fill = new LinearGradientBrush(new RectangleF(rf.X, rf.Y - 1, rf.Width, rf.Height + 2), Fade(TabColors.Mix(baseFill, Color.White, 0.18), opacity), Fade(baseFill, opacity), 90f);
            g.FillPath(fill, path);
            using var edge = new Pen(Fade(hover ? pal.On : pal.Line, opacity), Math.Max(1f, scale));
            g.DrawPath(edge, path);
        }
        g.SmoothingMode = old;
    }

    /// <summary>The round × button; red when the pointer is on it.</summary>
    public static void DrawClose(Graphics g, Rectangle c, TabPalette pal, bool on, bool over, float scale)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (over) using (var bg = new SolidBrush(pal.Close)) g.FillEllipse(bg, c);
        var ink = over ? Color.White : on ? pal.OnInk : pal.TabInk;
        using var pen = new Pen(ink, Math.Max(1.2f, 1.4f * scale)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float m = c.Width * 0.32f;
        g.DrawLine(pen, c.Left + m, c.Top + m, c.Right - m, c.Bottom - m);
        g.DrawLine(pen, c.Right - m, c.Top + m, c.Left + m, c.Bottom - m);
        g.SmoothingMode = old;
    }

    /// <summary>
    /// The + button after the tabs: a small round bubble in the active tab's tint,
    /// filled with the tab's colour while the pointer is on it.
    /// </summary>
    public static void DrawPlus(Graphics g, Rectangle r, TabPalette pal, bool hover, float scale, int opacity = 255)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
        if (hover)
        {
            using var shadow = new SolidBrush(Fade(Color.FromArgb(50, TabColors.Mix(pal.On, Color.Black, 0.45)), opacity));
            g.FillEllipse(shadow, rf.X, rf.Y + 1.5f * scale, rf.Width, rf.Height);
            using var fill = new LinearGradientBrush(new RectangleF(rf.X, rf.Y - 1, rf.Width, rf.Height + 2), Fade(pal.OnTop, opacity), Fade(pal.OnBottom, opacity), 90f);
            g.FillEllipse(fill, rf);
        }
        else
        {
            using var fill = new LinearGradientBrush(new RectangleF(rf.X, rf.Y - 1, rf.Width, rf.Height + 2), Fade(TabColors.Mix(pal.Tab, Color.White, 0.18), opacity), Fade(pal.Tab, opacity), 90f);
            g.FillEllipse(fill, rf);
            using var edge = new Pen(Fade(pal.Line, opacity), Math.Max(1f, scale));
            g.DrawEllipse(edge, rf);
        }
        using var pen = new Pen(Fade(hover ? pal.OnInk : pal.TabInk, opacity), Math.Max(1.4f, 1.7f * scale)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float cx = rf.X + rf.Width / 2f, cy = rf.Y + rf.Height / 2f, arm = rf.Width * 0.24f;
        g.DrawLine(pen, cx - arm, cy, cx + arm, cy);
        g.DrawLine(pen, cx, cy - arm, cx, cy + arm);
        g.SmoothingMode = old;
    }

    private static Color Fade(Color c, int opacity) => opacity >= 255 ? c : Color.FromArgb(c.A * opacity / 255, c);
}
