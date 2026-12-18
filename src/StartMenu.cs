using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AeroShell7
{
    /// <summary>
    /// Windows 7 Aero Start menu, laid out after Microsoft's original XP Start-menu
    /// reference (382x478): 64px account header, two columns, green arrow "All Programs"
    /// row and logoff/power on the right side of the footer.
    /// </summary>
    internal class StartMenuForm : Form
    {
        private readonly ShellController shell;
        private int hoverId = -1;
        private int pressedId = -1;
        private bool suppressingDeactivate;

        private const int W = 424, H = 566;
        private const int HeaderH = 76, FooterH = 44;
        private const int BodyBottom = H - FooterH;
        private const int LeftW = 216;
        private const int PinBase = 100, RecentBase = 200, RightBase = 300, AllProgramsId = 400, LogoffId = 500, PowerId = 501, SearchBoxId = 502;

        private static readonly int[] RightY = new int[] { 82, 108, 134, 160, 186, 218, 244, 270, 302, 328, 354 };
        private static readonly string[] RightText = new string[] { "我的文档", "我最近的文档", "我的图片", "我的音乐", "我的电脑", "控制面板", "网络连接", "打印机和传真", "帮助和支持", "搜索", "运行..." };
        private static readonly IconKind[] RightIcons = new IconKind[] { IconKind.MyDocuments, IconKind.RecentDocuments, IconKind.MyPictures, IconKind.MyMusic, IconKind.Computer, IconKind.ControlPanel, IconKind.NetworkConnections, IconKind.Printer, IconKind.Help, IconKind.Search, IconKind.Run };
        private static readonly bool[] RightBold = new bool[] { true, true, true, true, true, true, false, false, true, false, false };
        private static readonly bool[] RightArrow = new bool[] { false, true, false, false, false, false, true, false, false, false, false };
        private static readonly string[] RecentText = new string[] { "我的电脑", "画图", "计算器", "命令提示符", "帮助和支持" };
        private static readonly IconKind[] RecentIcons = new IconKind[] { IconKind.Computer, IconKind.Paint, IconKind.Calculator, IconKind.Run, IconKind.Help };
        private static readonly Font UserFont = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
        private static readonly Font PinnedSubFont = new Font("Microsoft YaHei UI", 8.25f, FontStyle.Regular);

        public StartMenuForm(ShellController controller)
        {
            shell = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(W, H);
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        public void PreparePosition()
        {
            Rectangle wa = shell.WorkArea;
            int x = wa.Left;
            int y = wa.Bottom - H;
            if (y < wa.Top) y = wa.Top;
            Bounds = new Rectangle(x, y, W, H);
            using (GraphicsPath p = Theme.RoundRectTop(new RectangleF(0, 0, W, H), 7f))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        public void HideWithoutClosing()
        {
            if (!Visible) return;
            suppressingDeactivate = true;
            Hide();
            suppressingDeactivate = false;
            hoverId = -1; pressedId = -1;
            if (shell != null) shell.NotifyStartMenuHidden();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (suppressingDeactivate || Core.TestNoPopupAutoHide) return;
            HideWithoutClosing();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { HideWithoutClosing(); e.Handled = true; }
        }

        private Rectangle PinnedRect(int i) { return new Rectangle(6, 10 + i * 38, LeftW - 12, 36); }
        private Rectangle RecentRect(int i) { return new Rectangle(4, 104 + i * 27, LeftW - 8, 27); }
        private Rectangle RightRect(int i) { return new Rectangle(LeftW + 3, RightY[i], W - LeftW - 6, 24); }
        private Rectangle AllProgramsRect { get { return new Rectangle(4, BodyBottom - 38, LeftW - 8, 34); } }
        private Rectangle LogoffRect { get { return new Rectangle(LeftW + 4, BodyBottom + 6, 86, FooterH - 12); } }
        private Rectangle PowerRect { get { return new Rectangle(W - 120, BodyBottom + 5, 112, FooterH - 10); } }
        private Rectangle SearchRect { get { return new Rectangle(9, BodyBottom + 7, LeftW - 18, FooterH - 14); } }

        private int GetHoverId(Point p)
        {
            for (int i = 0; i < 2; i++) if (PinnedRect(i).Contains(p)) return PinBase + i;
            for (int i = 0; i < RecentText.Length; i++) if (RecentRect(i).Contains(p)) return RecentBase + i;
            for (int i = 0; i < RightText.Length; i++) if (RightRect(i).Contains(p)) return RightBase + i;
            if (AllProgramsRect.Contains(p)) return AllProgramsId;
            if (LogoffRect.Contains(p)) return LogoffId;
            if (PowerRect.Contains(p)) return PowerId;
            if (SearchRect.Contains(p)) return SearchBoxId;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int id = GetHoverId(e.Location);
            if (id != hoverId)
            {
                hoverId = id;
                Cursor = id >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverId != -1) { hoverId = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                pressedId = GetHoverId(e.Location);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                int id = pressedId;
                pressedId = -1;
                Invalidate();
                if (id >= 0 && id == GetHoverId(e.Location)) Execute(id);
            }
        }

        private void Execute(int id)
        {
            Point allMenuPoint = PointToScreen(new Point(8, BodyBottom - 36));
            HideWithoutClosing();
            shell.NotifyStartMenuHidden();

            if (id == PinBase + 0) { shell.OpenInternetExplorer(); return; }
            if (id == PinBase + 1) { shell.OpenNotepad(null); return; }
            if (id >= RecentBase && id < RecentBase + RecentText.Length)
            {
                int i = id - RecentBase;
                if (i == 0) shell.OpenExplorerSpecial(SpecialLocation.MyComputer);
                else if (i == 1) shell.OpenPaint();
                else if (i == 2) shell.OpenCalculator();
                else if (i == 3) shell.OpenCommandPrompt();
                else if (i == 4) shell.ShowHelp(shell.Taskbar);
                return;
            }
            if (id >= RightBase && id < RightBase + RightText.Length)
            {
                int i = id - RightBase;
                switch (i)
                {
                    case 0: shell.OpenExplorerSpecial(SpecialLocation.MyDocuments); break;
                    case 1:
                        string recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
                        if (!string.IsNullOrEmpty(recent) && System.IO.Directory.Exists(recent)) shell.OpenExplorer(recent);
                        else shell.ShowMessage(shell.Taskbar, "“我最近的文档”文件夹当前不可用。", "我最近的文档");
                        break;
                    case 2: shell.OpenExplorerSpecial(SpecialLocation.MyPictures); break;
                    case 3: shell.OpenExplorerSpecial(SpecialLocation.MyMusic); break;
                    case 4: shell.OpenExplorerSpecial(SpecialLocation.MyComputer); break;
                    case 5: shell.OpenExplorerSpecial(SpecialLocation.ControlPanel); break;
                    case 6: shell.OpenExplorerSpecial(SpecialLocation.NetworkPlaces); break;
                    case 7:
                        shell.ShowXpNotice("打印机和传真", "Windows 7 接管模式已屏蔽 Windows 11 的打印机和传真设置。\r\n\r\n打印后台处理程序与驱动仍由 Windows 11 提供；按 Ctrl+Alt+Q 返回 Windows 11 后可管理打印机。", shell.Taskbar);
                        break;
                    case 8: shell.ShowHelp(shell.Taskbar); break;
                    case 9: shell.OpenSearch(null); break;
                    case 10: shell.ShowRunDialog(shell.Taskbar); break;
                }
                return;
            }
            if (id == SearchBoxId) { shell.OpenSearch(null); return; }
            if (id == AllProgramsId)
            {
                List<XpMenuItem> list = new List<XpMenuItem>();
                list.Add(XpMenuItem.Make("记事本", IconKind.Notepad, delegate { shell.OpenNotepad(null); }));
                list.Add(XpMenuItem.Make("画图", IconKind.Paint, delegate { shell.OpenPaint(); }));
                list.Add(XpMenuItem.Make("计算器", IconKind.Calculator, delegate { shell.OpenCalculator(); }));
                list.Add(XpMenuItem.Make("命令提示符", IconKind.Run, delegate { shell.OpenCommandPrompt(); }));
                list.Add(XpMenuItem.Make("Internet Explorer", IconKind.InternetExplorer, delegate { shell.OpenInternetExplorer(); }));
                list.Add(XpMenuItem.Make("Windows 资源管理器", IconKind.Folder, delegate { shell.OpenExplorerSpecial(SpecialLocation.MyComputer); }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("系统属性", IconKind.Computer, delegate { shell.ShowSystemProperties(shell.Taskbar); }));
                list.Add(XpMenuItem.Make("帮助和支持", IconKind.Help, delegate { shell.ShowHelp(shell.Taskbar); }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("返回 Windows 11", IconKind.Logoff, delegate { shell.Deactivate(); }));
                XpMenu.ShowAt(allMenuPoint, list);
                return;
            }
            if (id == LogoffId) { shell.ShowLogoffDialog(shell.Taskbar); return; }
            if (id == PowerId) { shell.ShowPowerDialog(shell.Taskbar); return; }
        }

        private static void DrawLightHover(Graphics g, Rectangle r)
        {
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 2f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), Color.FromArgb(255, 255, 255), Color.FromArgb(197, 224, 252), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(126, 166, 221))) g.DrawPath(pen, p);
            }
        }

        private void DrawPinnedRow(Graphics g, int i, string primary, string subtitle, IconKind icon, bool hot)
        {
            Rectangle r = PinnedRect(i);
            if (hot) DrawLightHover(g, new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(icon, 28), new Rectangle(r.X + 6, r.Y + 4, 28, 28));
            Color tc = hot ? Color.FromArgb(12, 46, 113) : Color.Black;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(tc))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(primary, Theme.FontStartBold, tb, new RectangleF(r.X + 42, r.Y + 3, r.Width - 46, 17), sf);
            }
            using (SolidBrush sb = new SolidBrush(hot ? Color.FromArgb(25, 66, 138) : Color.FromArgb(56, 86, 133)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(subtitle, PinnedSubFont, sb, new RectangleF(r.X + 42, r.Y + 18, r.Width - 46, 15), sf);
            }
            // thin separator under each pinned shortcut
            using (Pen sep = new Pen(Color.FromArgb(236, 238, 243))) g.DrawLine(sep, r.X + 8, r.Bottom, r.Right - 8, r.Bottom);
        }

        private void DrawRecentRow(Graphics g, Rectangle r, string text, IconKind icon, bool hot)
        {
            if (hot) DrawLightHover(g, new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height - 1));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(icon, 24), new Rectangle(r.X + 6, r.Y + (r.Height - 24) / 2, 24, 24));
            Color tc = hot ? Color.FromArgb(12, 46, 113) : Color.Black;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(tc))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, Theme.FontStartItem, tb, new RectangleF(r.X + 38, r.Y, r.Width - 42, r.Height), sf);
            }
        }

        private void DrawRightRow(Graphics g, int index, Rectangle r, bool hot)
        {
            if (hot)
            {
                Rectangle hr = new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height - 1);
                using (GraphicsPath p = Theme.RoundRect(new RectangleF(hr.X, hr.Y, hr.Width, hr.Height), 2f))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(hr.X, hr.Y, hr.Width, hr.Height + 1), Color.FromArgb(125, 236, 248, 255), Color.FromArgb(55, 155, 203, 236), LinearGradientMode.Vertical))
                    g.FillPath(b, p);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(RightIcons[index], 24), new Rectangle(r.X + 3, r.Y + (r.Height - 24) / 2, 24, 24));
            Color tc = hot ? Color.White : Color.FromArgb(244, 250, 255);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(tc))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                Font f = RightBold[index] ? Theme.FontStartBold : Theme.FontStartItem;
                g.DrawString(RightText[index], f, tb, new RectangleF(r.X + 33, r.Y, r.Width - (RightArrow[index] ? 48 : 38), r.Height), sf);
            }
            if (RightArrow[index])
            {
                using (SolidBrush ab = new SolidBrush(hot ? Color.White : Color.FromArgb(222, 239, 252)))
                    g.FillPolygon(ab, new PointF[] { new PointF(r.Right - 16, r.Y + r.Height / 2f - 4), new PointF(r.Right - 10, r.Y + r.Height / 2f), new PointF(r.Right - 16, r.Y + r.Height / 2f + 4) });
            }
        }

        private void DrawFooterItem(Graphics g, Rectangle r, string text, IconKind icon, bool hot)
        {
            if (hot)
            {
                using (GraphicsPath p = Theme.RoundRect(new RectangleF(r.X + 1, r.Y + 2, r.Width - 2, r.Height - 4), 3f))
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(44, 255, 255, 255))) g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(95, 195, 228, 255))) g.DrawPath(pen, p);
                }
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(icon, 24), new Rectangle(r.X + 5, r.Y + (r.Height - 24) / 2, 24, 24));
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Theme.DrawShadowString(g, text, Theme.FontUi, Color.White, r.X + 33, r.Y + (r.Height - 15) / 2f - 1f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle left = new Rectangle(0, 0, LeftW, BodyBottom);
            Rectangle right = new Rectangle(LeftW, 0, W - LeftW, BodyBottom);
            Rectangle footer = new Rectangle(0, BodyBottom, W, FooterH);
            g.Clear(Color.FromArgb(14, 49, 77));

            // White programs column.
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, left);
            using (LinearGradientBrush lt = new LinearGradientBrush(new Rectangle(0, 0, LeftW, 34), Color.FromArgb(246, 249, 252), Color.FromArgb(255, 255, 255), LinearGradientMode.Vertical))
                g.FillRectangle(lt, 0, 0, LeftW, 34);

            // Windows 7 glass user-links column.
            using (LinearGradientBrush rb = new LinearGradientBrush(new Rectangle(right.X, right.Y, right.Width, right.Height + 1), Color.FromArgb(133, 183, 212), Color.FromArgb(36, 87, 124), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(5);
                cb.Colors = new Color[] { Color.FromArgb(139, 188, 216), Color.FromArgb(103, 158, 190), Color.FromArgb(73, 129, 164), Color.FromArgb(51, 105, 141), Color.FromArgb(39, 90, 127) };
                cb.Positions = new float[] { 0f, 0.25f, 0.60f, 0.86f, 1f };
                rb.InterpolationColors = cb;
                g.FillRectangle(rb, right);
            }
            using (LinearGradientBrush sheen = new LinearGradientBrush(new Rectangle(right.X, 0, 80, right.Height), Color.FromArgb(62, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Horizontal))
                g.FillRectangle(sheen, right.X, 0, 80, right.Height);
            using (Pen div = new Pen(Color.FromArgb(176, 191, 204))) g.DrawLine(div, LeftW - 1, 0, LeftW - 1, BodyBottom);
            using (Pen divHi = new Pen(Color.FromArgb(220, 255, 255, 255))) g.DrawLine(divHi, LeftW, 0, LeftW, BodyBottom);
            using (Pen topR = new Pen(Color.FromArgb(200, 255, 255, 255))) g.DrawLine(topR, left.X, 0, right.Right - 1, 0);

            // User picture and name sit in the top-right glass header, like Windows 7.
            Rectangle av = new Rectangle(LeftW + 16, 15, 46, 46);
            using (GraphicsPath shadowPath = Theme.RoundRect(new RectangleF(av.X + 2, av.Y + 2, av.Width, av.Height), 3f))
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(55, 0, 22, 48))) g.FillPath(sh, shadowPath);
            using (GraphicsPath avp = Theme.RoundRect(new RectangleF(av.X, av.Y, av.Width, av.Height), 3f))
            {
                using (LinearGradientBrush ab = new LinearGradientBrush(new Rectangle(av.X, av.Y, av.Width, av.Height + 1), Color.White, Color.FromArgb(210, 228, 246), LinearGradientMode.Vertical)) g.FillPath(ab, avp);
                using (Pen pen = new Pen(Color.FromArgb(25, 73, 110))) g.DrawPath(pen, avp);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.User, 40), new Rectangle(av.X + 3, av.Y + 3, 40, 40));
            Theme.DrawShadowString(g, Core.UserDisplayName, UserFont, Color.White, LeftW + 70, 27);

            // Right column links, with subtle glass separators.
            for (int i = 0; i < RightText.Length; i++) DrawRightRow(g, i, RightRect(i), hoverId == RightBase + i);
            using (Pen sep = new Pen(Color.FromArgb(68, 234, 247, 255)))
            {
                g.DrawLine(sep, LeftW + 12, 214, W - 12, 214);
                g.DrawLine(sep, LeftW + 12, 298, W - 12, 298);
            }

            // Left column: pinned programs, recent programs, then All Programs.
            DrawPinnedRow(g, 0, "Internet", "Internet Explorer", IconKind.InternetExplorer, hoverId == PinBase);
            DrawPinnedRow(g, 1, "记事本", "Notepad", IconKind.Notepad, hoverId == PinBase + 1);
            using (Pen sep = new Pen(Color.FromArgb(214, 220, 230))) g.DrawLine(sep, 12, 92, LeftW - 12, 92);
            for (int i = 0; i < RecentText.Length; i++)
                DrawRecentRow(g, RecentRect(i), RecentText[i], RecentIcons[i], hoverId == RecentBase + i);
            using (Pen sep2 = new Pen(Color.FromArgb(224, 229, 237))) g.DrawLine(sep2, 12, 246, LeftW - 12, 246);

            Rectangle ap = AllProgramsRect;
            bool apHot = hoverId == AllProgramsId;
            if (apHot)
            {
                using (GraphicsPath hp = Theme.RoundRect(new RectangleF(ap.X + 1, ap.Y + 1, ap.Width - 2, ap.Height - 2), 3f))
                using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(ap.X, ap.Y, ap.Width, ap.Height + 1), Color.FromArgb(231, 243, 253), Color.FromArgb(187, 222, 244), LinearGradientMode.Vertical))
                    g.FillPath(hb, hp);
            }
            Theme.DrawString(g, "所有程序", Theme.FontStartBold, Color.FromArgb(15, 45, 73), 34f, ap.Y + 7f);
            g.FillPolygon(new SolidBrush(Color.FromArgb(24, 97, 160)), new PointF[] { new PointF(ap.Right - 26, ap.Y + ap.Height / 2f - 5), new PointF(ap.Right - 15, ap.Y + ap.Height / 2f), new PointF(ap.Right - 26, ap.Y + ap.Height / 2f + 5) });

            // Dark glass footer: search box on the left, Log Off + Shut Down glass button on the right.
            using (LinearGradientBrush fb = new LinearGradientBrush(new Rectangle(0, BodyBottom, W, FooterH + 1), Color.FromArgb(58, 103, 135), Color.FromArgb(12, 39, 61), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(4);
                cb.Colors = new Color[] { Color.FromArgb(72, 119, 151), Color.FromArgb(38, 82, 113), Color.FromArgb(20, 57, 84), Color.FromArgb(12, 37, 58) };
                cb.Positions = new float[] { 0f, 0.22f, 0.70f, 1f };
                fb.InterpolationColors = cb;
                g.FillRectangle(fb, footer);
            }
            using (Pen ft = new Pen(Color.FromArgb(135, 228, 244, 255))) g.DrawLine(ft, 0, BodyBottom, W, BodyBottom);
            using (Pen ft2 = new Pen(Color.FromArgb(75, 9, 30, 48))) g.DrawLine(ft2, 0, H - 2, W, H - 2);

            Rectangle sr = SearchRect;
            using (GraphicsPath sp = Theme.RoundRect(new RectangleF(sr.X, sr.Y, sr.Width, sr.Height), 2f))
            {
                using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(sr.X, sr.Y, sr.Width, sr.Height + 1), Color.FromArgb(252, 253, 255), Color.FromArgb(232, 240, 249), LinearGradientMode.Vertical)) g.FillPath(sb, sp);
                using (Pen pen = new Pen(hoverId == SearchBoxId ? Color.FromArgb(80, 170, 235) : Color.FromArgb(112, 139, 162))) g.DrawPath(pen, sp);
            }
            using (Pen mag = new Pen(Color.FromArgb(76, 108, 134), 1.5f))
            {
                g.DrawEllipse(mag, sr.X + 9, sr.Y + 6, 10, 10);
                g.DrawLine(mag, sr.X + 17, sr.Y + 15, sr.X + 22, sr.Y + 20);
            }
            using (SolidBrush ph = new SolidBrush(Color.FromArgb(112, 132, 151)))
                g.DrawString("搜索程序和文件", Theme.FontStartItem, ph, new RectangleF(sr.X + 28, sr.Y, sr.Width - 32, sr.Height), new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });

            DrawFooterItem(g, LogoffRect, "注销", IconKind.Logoff, hoverId == LogoffId);
            // Aero glass shutdown button.
            Rectangle pr = PowerRect;
            bool ph2 = hoverId == PowerId;
            using (GraphicsPath pp = Theme.RoundRect(new RectangleF(pr.X, pr.Y, pr.Width, pr.Height), 3f))
            {
                using (LinearGradientBrush pb = new LinearGradientBrush(new Rectangle(pr.X, pr.Y, pr.Width, pr.Height + 1), ph2 ? Color.FromArgb(129, 180, 214) : Color.FromArgb(83, 130, 164), ph2 ? Color.FromArgb(58, 109, 146) : Color.FromArgb(27, 69, 99), LinearGradientMode.Vertical)) g.FillPath(pb, pp);
                using (Pen bp = new Pen(Color.FromArgb(185, 223, 242, 255))) g.DrawPath(bp, pp);
                using (Pen gl = new Pen(Color.FromArgb(110, 255, 255, 255))) g.DrawLine(gl, pr.X + 3, pr.Y + 1, pr.Right - 4, pr.Y + 1);
            }
            g.DrawImage(XpIcons.Get(IconKind.Power, 20), new Rectangle(pr.X + 9, pr.Y + (pr.Height - 20) / 2, 20, 20));
            Theme.DrawShadowString(g, "关机", Theme.FontUi, Color.White, pr.X + 34, pr.Y + (pr.Height - 17) / 2f);
            using (Pen border = new Pen(Color.FromArgb(38, 70, 94))) g.DrawRectangle(border, 0, 0, W - 1, H - 1);
        }
    }
}
