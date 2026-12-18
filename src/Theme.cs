using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AeroShell7
{
    internal static class Theme
    {
        // Windows 7 Aero palette: light neutral surfaces, glass-blue frame accents.
        public static readonly Color WindowBg = Color.FromArgb(240, 240, 240);
        public static readonly Color WindowBgLight = Color.FromArgb(248, 248, 248);
        public static readonly Color ControlText = Color.FromArgb(0, 0, 0);
        public static readonly Color LinkBlue = Color.FromArgb(0, 102, 204);
        public static readonly Color TitleActiveLeft = Color.FromArgb(118, 163, 190);
        public static readonly Color TitleActiveMid = Color.FromArgb(181, 215, 233);
        public static readonly Color TitleActiveRight = Color.FromArgb(205, 230, 244);
        public static readonly Color TitleInactiveLeft = Color.FromArgb(196, 206, 214);
        public static readonly Color TitleInactiveRight = Color.FromArgb(223, 229, 234);
        public static readonly Color BorderActive = Color.FromArgb(84, 133, 163);
        public static readonly Color BorderInactive = Color.FromArgb(158, 171, 182);
        public static readonly Color SelectionBlue = Color.FromArgb(51, 153, 255);
        public static readonly Color SelectionHover = Color.FromArgb(92, 181, 255);
        public static readonly Color MenuBg = Color.FromArgb(240, 240, 240);
        public static readonly Color MenuGutter = Color.FromArgb(240, 240, 240);
        public static readonly Color MenuBorder = Color.FromArgb(160, 160, 160);
        public static readonly Color ButtonTextDisabled = Color.FromArgb(154, 154, 154);

        // Mutable so EnsureFontsAlive can recreate a shared font if a disposed WinForms
        // control (which owns and disposes any Font explicitly assigned to it) released it.
        public static Font FontUi = MakeFont("Microsoft YaHei UI", 9f, FontStyle.Regular);
        public static Font FontUiBold = MakeFont("Microsoft YaHei UI", 9f, FontStyle.Bold);
        public static Font FontSmall = MakeFont("Microsoft YaHei UI", 8.25f, FontStyle.Regular);
        public static Font FontTitle = MakeFont("Microsoft YaHei UI", 9.75f, FontStyle.Bold);
        public static Font FontBigTitle = MakeFont("Microsoft YaHei UI", 12f, FontStyle.Bold);
        public static Font FontStart = MakeFont("Microsoft YaHei UI", 12.5f, FontStyle.Bold | FontStyle.Italic);
        public static Font FontStartItem = MakeFont("Microsoft YaHei UI", 9f, FontStyle.Regular);
        public static Font FontStartBold = MakeFont("Microsoft YaHei UI", 9f, FontStyle.Bold);
        public static Font FontDesktop = MakeFont("Microsoft YaHei UI", 9f, FontStyle.Regular);
        public static Font FontClock = MakeFont("Segoe UI", 9f, FontStyle.Regular);
        public static Font FontDialog = MakeFont("Microsoft YaHei UI", 9f, FontStyle.Regular);
        public static Font FontHeading = MakeFont("Microsoft YaHei UI", 10f, FontStyle.Bold);

        /// <summary>Returns a private copy safe to assign to a Control.Font (controls dispose it).</summary>
        public static Font CloneFont(Font f)
        {
            if (f == null) return null;
            return new Font(f.FontFamily, f.SizeInPoints, f.Style, GraphicsUnit.Point);
        }

        private static Font Live(Font f, string name, float size, FontStyle style)
        {
            if (f != null)
            {
                try { f.GetHeight(); return f; }
                catch (Exception ex)
                {
                    Log.Write("共享主题字体已失效，已重建: " + name + " (" + ex.Message + ")");
                }
            }
            return MakeFont(name, size, style);
        }

        /// <summary>Call after disposing forms/controls to restore any shared theme fonts that they released.</summary>
        public static void EnsureFontsAlive()
        {
            FontUi = Live(FontUi, "Microsoft YaHei UI", 9f, FontStyle.Regular);
            FontUiBold = Live(FontUiBold, "Microsoft YaHei UI", 9f, FontStyle.Bold);
            FontSmall = Live(FontSmall, "Microsoft YaHei UI", 8.25f, FontStyle.Regular);
            FontTitle = Live(FontTitle, "Microsoft YaHei UI", 9.75f, FontStyle.Bold);
            FontBigTitle = Live(FontBigTitle, "Microsoft YaHei UI", 12f, FontStyle.Bold);
            FontStart = Live(FontStart, "Microsoft YaHei UI", 12.5f, FontStyle.Bold | FontStyle.Italic);
            FontStartItem = Live(FontStartItem, "Microsoft YaHei UI", 9f, FontStyle.Regular);
            FontStartBold = Live(FontStartBold, "Microsoft YaHei UI", 9f, FontStyle.Bold);
            FontDesktop = Live(FontDesktop, "Microsoft YaHei UI", 9f, FontStyle.Regular);
            FontClock = Live(FontClock, "Segoe UI", 9f, FontStyle.Regular);
            FontDialog = Live(FontDialog, "Microsoft YaHei UI", 9f, FontStyle.Regular);
            FontHeading = Live(FontHeading, "Microsoft YaHei UI", 10f, FontStyle.Bold);
        }

        private static Font MakeFont(string name, float size, FontStyle style)
        {
            try { return new Font(name, size, style, GraphicsUnit.Point); }
            catch { return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point); }
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0.1f) { p.AddRectangle(r); return p; }
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath RoundRectTop(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }

        public static LinearGradientBrush VGrad(Rectangle r, Color top, Color bottom)
        {
            if (r.Width <= 0) r.Width = 1;
            if (r.Height <= 0) r.Height = 1;
            return new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), top, bottom, LinearGradientMode.Vertical);
        }

        public static LinearGradientBrush HGrad(Rectangle r, Color left, Color right)
        {
            if (r.Width <= 0) r.Width = 1;
            if (r.Height <= 0) r.Height = 1;
            return new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width + 1, r.Height), left, right, LinearGradientMode.Horizontal);
        }

        public static void FillVGrad(Graphics g, Rectangle r, Color top, Color bottom)
        {
            using (LinearGradientBrush b = VGrad(r, top, bottom)) g.FillRectangle(b, r);
        }

        public static void FillHGrad(Graphics g, Rectangle r, Color left, Color right)
        {
            using (LinearGradientBrush b = HGrad(r, left, right)) g.FillRectangle(b, r);
        }

        public static void FillVGrad3(Graphics g, Rectangle r, Color top, Color mid, Color bottom, float midPos)
        {
            using (LinearGradientBrush b = VGrad(r, top, bottom))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { top, mid, bottom };
                cb.Positions = new float[] { 0f, midPos, 1f };
                b.InterpolationColors = cb;
                g.FillRectangle(b, r);
            }
        }

        public static void FillHGrad3(Graphics g, Rectangle r, Color left, Color mid, Color right, float midPos)
        {
            using (LinearGradientBrush b = HGrad(r, left, right))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { left, mid, right };
                cb.Positions = new float[] { 0f, midPos, 1f };
                b.InterpolationColors = cb;
                g.FillRectangle(b, r);
            }
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color top, Color bottom)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(r.X, r.Y, Math.Max(1f, r.Width), Math.Max(1f, r.Height + 1f)), top, bottom, LinearGradientMode.Vertical))
                g.FillPath(b, p);
        }

        public static void DrawString(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, font, b, x, y, StringFormat.GenericTypographic);
        }

        public static void DrawString(Graphics g, string text, Font font, Color color, RectangleF rect, StringFormat format)
        {
            using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, font, b, rect, format);
        }

        public static void DrawShadowString(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                g.DrawString(text, font, sb, x + 1f, y + 1f, StringFormat.GenericTypographic);
            DrawString(g, text, font, color, x, y);
        }

        public static void DrawSunkenBorder(Graphics g, Rectangle r, Color outer, Color inner)
        {
            using (Pen p = new Pen(outer)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (Pen p = new Pen(Color.FromArgb(140, inner))) g.DrawLine(p, r.X + 1, r.Y + 1, r.Right - 2, r.Y + 1);
            using (Pen p = new Pen(Color.FromArgb(120, Color.White))) g.DrawLine(p, r.X + 1, r.Bottom - 2, r.Right - 2, r.Bottom - 2);
        }

        public static void ConfigureGraphics(Graphics g)
        {
            // Shared fonts are only ever used at paint time (controls get private copies).
            // Self-heal here in case any GDI+ font was released by a disposed window; this
            // keeps every custom-painted control and the taskbar from crashing on DrawString.
            EnsureFontsAlive();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static Color Mix(Color a, Color b, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * amount),
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }

        public static Color Alpha(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        // Aero glass caption button painter. type: 0=min, 1=max/restore, 2=close; maxed draws restore glyph.
        public static void DrawCaptionButton(Graphics g, Rectangle r, int type, bool hot, bool pressed, bool active, bool maxed)
        {
            Color top, bottom, border;
            bool red = type == 2 && (hot || pressed);
            if (red)
            {
                top = pressed ? Color.FromArgb(190, 65, 52) : Color.FromArgb(228, 93, 78);
                bottom = pressed ? Color.FromArgb(135, 42, 33) : Color.FromArgb(185, 50, 36);
                border = Color.FromArgb(245, 196, 185);
            }
            else if (type == 2)
            {
                top = Color.FromArgb(active ? 100 : 60, 255, 255, 255);
                bottom = Color.FromArgb(active ? 35 : 22, 255, 255, 255);
                border = Color.FromArgb(active ? 145 : 85, 255, 255, 255);
            }
            else if (hot)
            {
                top = Color.FromArgb(135, 255, 255, 255); bottom = Color.FromArgb(58, 255, 255, 255); border = Color.FromArgb(180, 255, 255, 255);
            }
            else
            {
                top = Color.FromArgb(active ? 62 : 34, 255, 255, 255); bottom = Color.FromArgb(active ? 20 : 12, 255, 255, 255); border = Color.FromArgb(active ? 105 : 58, 255, 255, 255);
            }
            if (pressed && !red) { top = Color.FromArgb(45, 0, 0, 0); bottom = Color.FromArgb(65, 255, 255, 255); }
            using (GraphicsPath path = RoundRect(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1.5f, r.Height - 1.5f), 2.6f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), top, bottom, LinearGradientMode.Vertical))
                    g.FillPath(b, path);
                using (Pen p = new Pen(border, 1f)) g.DrawPath(p, path);
                if (!red)
                {
                    using (Pen shine = new Pen(Color.FromArgb(active ? 100 : 50, 255, 255, 255))) g.DrawLine(shine, r.X + 3, r.Y + 1, r.Right - 4, r.Y + 1);
                }
            }
            Color glyph = Color.White;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            using (Pen shadow = new Pen(Color.FromArgb(110, 0, 0, 0), 2.4f))
            using (Pen pen = new Pen(glyph, 1.8f))
            {
                pen.StartCap = LineCap.Square; pen.EndCap = LineCap.Square;
                if (type == 0)
                {
                    g.DrawLine(shadow, cx - 4f, cy + 4f, cx + 4f, cy + 4f);
                    g.DrawLine(pen, cx - 4f, cy + 3f, cx + 4f, cy + 3f);
                }
                else if (type == 1)
                {
                    if (maxed)
                    {
                        using (Pen p2 = new Pen(glyph, 1.5f))
                        {
                            g.DrawRectangle(p2, cx - 4.5f, cy - 2.5f, 7f, 6f);
                            g.DrawLine(p2, cx - 2.5f, cy - 4.5f, cx + 4.5f, cy - 4.5f);
                            g.DrawLine(p2, cx + 4.5f, cy - 4.5f, cx + 4.5f, cy + 3f);
                        }
                    }
                    else
                    {
                        g.DrawRectangle(shadow, cx - 4.3f, cy - 4.3f, 8.5f, 8.5f);
                        g.DrawRectangle(pen, cx - 4.5f, cy - 4.5f, 8.5f, 8.5f);
                        using (Pen thick = new Pen(glyph, 2.2f)) g.DrawLine(thick, cx - 4.5f, cy - 4.5f, cx + 4f, cy - 4.5f);
                    }
                }
                else
                {
                    g.DrawLine(shadow, cx - 4.5f, cy - 4.5f, cx + 5f, cy + 5f);
                    g.DrawLine(shadow, cx + 4.5f, cy - 4.5f, cx - 5f, cy + 5f);
                    using (Pen p2 = new Pen(glyph, 2.0f)) { g.DrawLine(p2, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f); g.DrawLine(p2, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f); }
                }
            }
        }    }
}
