using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace AeroShell7
{
    internal class TaskInfo
    {
        public IntPtr Hwnd;
        public XpWindowForm Form;
        public string Title = string.Empty;
        public Image Icon;
        public bool Active;
        public bool External;
    }

    internal class TaskbarForm : Form
    {
        private readonly ShellController shell;
        private List<TaskInfo> tasks = new List<TaskInfo>();
        private string lastSignature = string.Empty;
        private string clockText = string.Empty;

        // Windows 7 Aero Superbar: 40px tall glass bar, round Start orb and wide glass task buttons.
        private const int StartW = 52;
        private const int TaskStart = StartW + 4;
        private const int ButtonH = 30;

        private int hoverZone = -1;
        private int hoverIndex = -1;
        private int pressedZone = -1;
        private int pressedIndex = -1;
        private XpBalloonForm balloon;
        private static readonly Font UserFont = new Font("宋体", 11f, FontStyle.Bold);
        // The XP bar is 30px, but the Windows 11 taskbar underneath is 48px tall (in this
        // process's virtualized coordinates). The window is extended upward by `barInset`
        // and that strip is painted as the desktop wallpaper, so Windows 11's taskbar can
        // never peek out above the XP bar even while Explorer temporarily raises it.
        private const int BarHeight = 40;
        private readonly int barInset = 8;
        // Per-row colours measured from the original XP Aero taskbar reference
        // (cto_Taskbar.jpg, x=150..300 median). Using all 30 rows avoids the washed-out
        // top rim and too-light bottom edge of the earlier 9-stop approximation.
        private static readonly Color[] BarRowColors = new Color[]
        {
            Color.FromArgb(50, 104, 213), Color.FromArgb(56, 136, 233), Color.FromArgb(72, 147, 230),
            Color.FromArgb(48, 122, 229), Color.FromArgb(40, 105, 221), Color.FromArgb(35, 94, 214),
            Color.FromArgb(35, 89, 215), Color.FromArgb(34, 88, 214), Color.FromArgb(33, 87, 213),
            Color.FromArgb(34, 88, 214), Color.FromArgb(34, 87, 215), Color.FromArgb(34, 89, 215),
            Color.FromArgb(35, 90, 217), Color.FromArgb(34, 92, 217), Color.FromArgb(35, 93, 219),
            Color.FromArgb(35, 93, 218), Color.FromArgb(36, 94, 220), Color.FromArgb(35, 93, 219),
            Color.FromArgb(36, 94, 220), Color.FromArgb(37, 95, 220), Color.FromArgb(38, 96, 221),
            Color.FromArgb(37, 97, 221), Color.FromArgb(38, 98, 222), Color.FromArgb(38, 97, 223),
            Color.FromArgb(38, 99, 224), Color.FromArgb(38, 99, 224), Color.FromArgb(37, 97, 221),
            Color.FromArgb(36, 91, 218), Color.FromArgb(30, 80, 195), Color.FromArgb(25, 64, 165)
        };
        private static readonly Color[] TrayRowColors = new Color[]
        {
            Color.FromArgb(9, 91, 201), Color.FromArgb(22, 174, 241), Color.FromArgb(26, 185, 243),
            Color.FromArgb(19, 159, 237), Color.FromArgb(18, 153, 235), Color.FromArgb(18, 144, 231),
            Color.FromArgb(19, 144, 232), Color.FromArgb(18, 143, 233), Color.FromArgb(18, 145, 233),
            Color.FromArgb(18, 144, 233), Color.FromArgb(17, 143, 234), Color.FromArgb(18, 143, 233),
            Color.FromArgb(17, 142, 233), Color.FromArgb(17, 142, 233), Color.FromArgb(15, 141, 233),
            Color.FromArgb(13, 141, 234), Color.FromArgb(13, 141, 234), Color.FromArgb(13, 141, 234),
            Color.FromArgb(13, 141, 234), Color.FromArgb(13, 144, 235), Color.FromArgb(13, 147, 237),
            Color.FromArgb(12, 150, 238), Color.FromArgb(13, 154, 238), Color.FromArgb(13, 157, 240),
            Color.FromArgb(14, 159, 240), Color.FromArgb(15, 159, 238), Color.FromArgb(17, 156, 235),
            Color.FromArgb(19, 147, 228), Color.FromArgb(21, 130, 218), Color.FromArgb(9, 91, 201)
        };

        private static ColorBlend MakeRowBlend(Color[] rows)
        {
            int n = rows.Length;
            ColorBlend cb = new ColorBlend(n + 2);
            Color[] colors = new Color[n + 2];
            float[] positions = new float[n + 2];
            colors[0] = rows[0]; positions[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                colors[i + 1] = rows[i];
                positions[i + 1] = (i + 0.5f) / n;
            }
            colors[n + 1] = rows[n - 1]; positions[n + 1] = 1f;
            cb.Colors = colors; cb.Positions = positions;
            return cb;
        }

        public TaskbarForm(ShellController controller)
        {
            shell = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            barInset = ComputeBarInset(controller);
            Bounds = new Rectangle(controller.TaskbarBounds.X, controller.TaskbarBounds.Y - barInset,
                controller.TaskbarBounds.Width, controller.TaskbarBounds.Height + barInset);
            TopMost = true;
            BackColor = Color.FromArgb(30, 100, 212);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        private static int ComputeBarInset(ShellController controller)
        {
            try
            {
                IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
                Native.RECT tr;
                if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out tr))
                {
                    int barTop = controller.TaskbarBounds.Top;
                    // Cover the full height of the real Windows 11 taskbar (normally 48px:
                    // 866..914 logical while our XP bar is 884..914).
                    if (tr.Top < barTop && tr.Top >= controller.ScreenBounds.Bottom - 96)
                        return Math.Min(60, barTop - tr.Top);
                }
            }
            catch { }
            return 8;
        }

        public bool IsBalloonShowing
        {
            get { return balloon != null && !balloon.IsDisposed && balloon.Visible; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW so it never shows in Alt+Tab
                return cp;
            }
        }

        public void ApplyActiveState()
        {
            clockText = CurrentClockText();
            RefreshTasks();
            EnsureOnTop();
            Invalidate();
        }

        public void EnsureOnTop()
        {
            if (IsDisposed || !IsHandleCreated || !Visible) return;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        private static bool IsWindowAbove(IntPtr aboveCandidate, IntPtr below)
        {
            // Walk from `below` towards the top of the Z-order. If our candidate appears
            // in that chain, it is above the Windows 11 taskbar.
            for (IntPtr h = Native.GetWindow(below, Native.GW_HWNDPREV); h != IntPtr.Zero; h = Native.GetWindow(h, Native.GW_HWNDPREV))
                if (h == aboveCandidate) return true;
            return false;
        }

        /// <summary>
        /// Cheap Z-order watchdog: most ticks our taskbar is already above Explorer's
        /// taskbar and nothing is changed. If Windows 11's Shell_TrayWnd temporarily rose
        /// above us (animation, Win-key overlay, shell startup), bring the whole 48px cover
        /// back to the top of the topmost band immediately.
        /// </summary>
        public void EnsureAboveShellTaskbar()
        {
            if (IsDisposed || !IsHandleCreated || !Visible) return;
            IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
            if (tray == IntPtr.Zero) return;
            if (IsWindowAbove(Handle, tray)) return;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            if (!IsWindowAbove(Handle, tray))
            {
                // Some Windows 11 shells ignore HWND_TOPMOST when the window is already
                // topmost. Dropping the band for one call reliably reorders it to the top.
                Native.SetWindowPos(Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
        }

        private string CurrentClockText()
        {
            return DateTime.Now.ToString(Core.Settings.ShowClockSeconds ? "HH:mm:ss" : "HH:mm");
        }

        private int ClockWidth(string text)
        {
            return Math.Max(44, TextRenderer.MeasureText(text, Theme.FontClock).Width + 8);
        }

        private int TrayWidth()
        {
            // Original tray is compact (about 90px at 96dpi): expander circle + volume
            // icon + right-aligned clock, not the oversized 114px cyan block from v1.0.1.
            return 66 + ClockWidth(clockText.Length == 0 ? CurrentClockText() : clockText);
        }

        private int TrayLeft()
        {
            return Width - TrayWidth();
        }

        private int ClockLeft()
        {
            return TrayLeft() + 46;
        }

        private int ClockRight()
        {
            return Width - 20;
        }

        private int ButtonWidth(int count)
        {
            int avail = TrayLeft() - TaskStart - 4;
            if (count <= 0) return 0;
            int w = (avail - (count - 1) * 2) / count;
            if (w > 160) w = 160;
            if (w < 60) w = 60;
            return w;
        }

        private Rectangle TaskRect(int index)
        {
            int w = ButtonWidth(tasks.Count);
            return new Rectangle(TaskStart + index * (w + 2), 5, w, ButtonH);
        }

        public void RefreshTasks()
        {
            if (IsDisposed || !IsHandleCreated) return;
            List<TaskInfo> list = new List<TaskInfo>();
            IntPtr fg = Native.GetForegroundWindow();
            foreach (XpWindowForm w in shell.GetWindowList())
            {
                if (w.IsDisposed || !w.IsTaskbarWindow) continue;
                if (w.Owner != null) continue;
                TaskInfo ti = new TaskInfo();
                ti.Hwnd = w.Handle;
                ti.Form = w;
                ti.Title = w.Text ?? string.Empty;
                ti.Icon = w.WindowIconImage != null ? w.WindowIconImage : XpIcons.Get(w.WindowIconKind, 16);
                ti.Active = fg == w.Handle || w.WindowState == FormWindowState.Minimized && Form.ActiveForm == w;
                ti.External = false;
                list.Add(ti);
            }
            uint myPid = (uint)Process.GetCurrentProcess().Id;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!ShellController.IsTaskbarWindowCandidate(h)) return true;
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                if (pid == myPid) return true;
                TaskInfo ti = new TaskInfo();
                ti.Hwnd = h;
                ti.Title = Native.GetWindowTitle(h);
                ti.Icon = ShellIcons.GetWindowIcon(h, 16);
                ti.Active = fg == h;
                ti.External = true;
                list.Add(ti);
                return true;
            }, IntPtr.Zero);

            string nowClock = CurrentClockText();
            StringBuilder sb = new StringBuilder();
            sb.Append(nowClock).Append('|').Append(shell.StartMenu.Visible ? '1' : '0').Append('|');
            foreach (TaskInfo t in list) sb.Append(t.Hwnd.ToInt64()).Append(',').Append(t.Active ? '1' : '0').Append(',').Append(t.Title).Append(';');
            string sig = sb.ToString();
            tasks = list;
            clockText = nowClock;
            if (sig != lastSignature)
            {
                lastSignature = sig;
                Invalidate();
            }
            else Invalidate(new Rectangle(Math.Max(0, TrayLeft()), barInset, Width - Math.Max(0, TrayLeft()), BarHeight));
        }

        private void UpdateHover(Point p)
        {
            int zone, index;
            GetZone(p, out zone, out index);
            if (zone != hoverZone || index != hoverIndex)
            {
                hoverZone = zone; hoverIndex = index;
                Cursor = zone == 1 || zone == 4 || zone == 5 || zone == 6 || zone == 7 || zone == 9 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void GetZone(Point p, out int zone, out int index)
        {
            zone = -1; index = -1;
            p.Y -= barInset;
            if (p.Y < 0 || p.Y > BarHeight) return;
            if (p.X < StartW) { zone = 1; return; }
            if (p.X < TaskStart) return;
            if (p.X >= TrayLeft())
            {
                if (p.X >= Width - 17) { zone = 9; return; }
                if (new Rectangle(TrayLeft() + 1, 6, 23, 30).Contains(p)) { zone = 5; return; }
                if (new Rectangle(TrayLeft() + 24, 6, 21, 30).Contains(p)) { zone = 6; return; }
                if (p.X >= ClockLeft() - 1) { zone = 7; return; }
                zone = 8; return;
            }
            int bw = ButtonWidth(tasks.Count);
            int taskAreaWidth = tasks.Count * (bw + 2);
            if (p.X >= TaskStart && p.X < TaskStart + taskAreaWidth && tasks.Count > 0)
            {
                int idx = (p.X - TaskStart) / (bw + 2);
                if (idx >= 0 && idx < tasks.Count)
                {
                    Rectangle r = new Rectangle(TaskStart + idx * (bw + 2), 0, bw, BarHeight);
                    if (r.Contains(p)) { zone = 4; index = idx; return; }
                }
            }
            zone = 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdateHover(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverZone != -1) { hoverZone = -1; hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int z, i;
                GetZone(e.Location, out z, out i);
                pressedZone = z; pressedIndex = i;
                hoverZone = z; hoverIndex = i;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int z, i;
            GetZone(e.Location, out z, out i);
            if (e.Button == MouseButtons.Left)
            {
                int pz = pressedZone, pi = pressedIndex;
                pressedZone = -1; pressedIndex = -1;
                Invalidate();
                if (z == pz && i == pi && z != -1) ExecuteZone(z, i);
            }
            else if (e.Button == MouseButtons.Right)
            {
                Point screen = PointToScreen(e.Location);
                if (z == 1) ShowStartButtonMenu(screen);
                else if (z == 4 && i >= 0 && i < tasks.Count) ShowTaskMenu(i, screen);
                else ShowTaskbarMenu(screen);
            }
        }

        private void ExecuteZone(int zone, int index)
        {
            if (zone == 1)
            {
                shell.ToggleStartMenu();
            }
            else if (zone == 4 && index >= 0 && index < tasks.Count)
            {
                ActivateTask(tasks[index]);
            }
            else if (zone == 5)
            {
                shell.ShowXpNotice("通知区域", "隐藏的图标：\r\n• 音量\r\n\r\nWindows 11 的网络、电源、输入法等系统托盘图标在 AeroShell 7 接管模式下被屏蔽。\r\n按 Ctrl+Alt+Q 返回 Windows 11 后可查看完整的现代托盘。", this);
            }
            else if (zone == 6)
            {
                shell.ShowSoundProperties(this);
            }
            else if (zone == 7)
            {
                shell.ShowDateTime(this);
            }
            else if (zone == 9)
            {
                shell.ToggleShowDesktop();
            }
        }

        private void ActivateTask(TaskInfo task)
        {
            if (task == null) return;
            if (task.Form != null)
            {
                XpWindowForm w = task.Form;
                if (w.IsDisposed) return;
                if (Native.GetForegroundWindow() == w.Handle && w.WindowState != FormWindowState.Minimized)
                    w.MinimizeWindow();
                else
                    w.RestoreAndActivate();
                RefreshTasks();
                return;
            }
            IntPtr h = task.Hwnd;
            if (!Native.IsWindow(h)) { RefreshTasks(); return; }
            if (Native.GetForegroundWindow() == h && !Native.IsIconic(h)) Native.ShowWindowAsync(h, Native.SW_MINIMIZE);
            else
            {
                if (Native.IsIconic(h)) Native.ShowWindowAsync(h, Native.SW_RESTORE);
                else Native.ShowWindowAsync(h, Native.SW_SHOW);
                Native.SetForegroundWindow(h);
            }
            RefreshTasks();
        }

        private void ShowTaskMenu(int index, Point screen)
        {
            if (index < 0 || index >= tasks.Count) return;
            TaskInfo t = tasks[index];
            List<XpMenuItem> list = new List<XpMenuItem>();
            bool minimized = t.Form != null ? t.Form.WindowState == FormWindowState.Minimized : Native.IsIconic(t.Hwnd);
            bool maximized = t.Form != null ? t.Form.IsMaximized : Native.IsZoomed(t.Hwnd);
            bool canMax = t.Form != null ? t.Form.CanMaximize : true;
            list.Add(XpMenuItem.Make("还原(R)", delegate
            {
                if (t.Form != null) { if (t.Form.WindowState == FormWindowState.Minimized) t.Form.RestoreAndActivate(); }
                else Native.ShowWindowAsync(t.Hwnd, Native.SW_RESTORE);
                RefreshTasks();
            }).DisableIf(!minimized && !maximized));
            list.Add(XpMenuItem.Make("移动(M)", delegate { }).Disable());
            list.Add(XpMenuItem.Make("大小(S)", delegate { }).Disable());
            list.Add(XpMenuItem.Make("最小化(N)", delegate
            {
                if (t.Form != null) t.Form.MinimizeWindow(); else Native.ShowWindowAsync(t.Hwnd, Native.SW_MINIMIZE);
                RefreshTasks();
            }).DisableIf(minimized));
            list.Add(XpMenuItem.Make("最大化(X)", delegate
            {
                if (t.Form != null) { if (!t.Form.IsMaximized) { t.Form.RestoreAndActivate(); if (t.Form.CanMaximize) t.Form.ToggleMaximize(); } }
                else Native.ShowWindowAsync(t.Hwnd, Native.SW_MAXIMIZE);
                RefreshTasks();
            }).DisableIf(!canMax || maximized));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("关闭(C)", delegate
            {
                if (t.Form != null) t.Form.Close(); else Native.PostMessage(t.Hwnd, 0x0010, IntPtr.Zero, IntPtr.Zero);
                RefreshTasks();
            }));
            XpMenu.ShowAt(screen, list);
        }

        private void ShowTaskbarMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Make("层叠窗口(D)", delegate { shell.ArrangeWindows(0); }));
            list.Add(XpMenuItem.Make("横向平铺窗口(H)", delegate { shell.ArrangeWindows(1); }));
            list.Add(XpMenuItem.Make("纵向平铺窗口(V)", delegate { shell.ArrangeWindows(2); }));
            list.Add(XpMenuItem.Make("显示桌面(S)", delegate { shell.ToggleShowDesktop(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("任务管理器(K)", IconKind.Window, delegate
            {
                try { Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); }
                catch (Exception ex) { XpMessageBox.Error(shell.GetDialogOwner(this), "无法启动任务管理器。\r\n" + ex.Message, "任务管理器"); }
            }));
            list.Add(XpMenuItem.Check("锁定任务栏(L)", Core.Settings.LockTaskbar, delegate { Core.Settings.LockTaskbar = !Core.Settings.LockTaskbar; Core.Settings.Save(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("属性(R)", IconKind.Display, delegate { shell.ShowDisplayProperties(this); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("返回 Windows 11 (Ctrl+Alt+Q)", IconKind.Logoff, delegate { shell.Deactivate(); }));
            XpMenu.ShowAt(screen, list);
        }

        private void ShowStartButtonMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Make("资源管理器(E)", IconKind.Folder, delegate { shell.OpenExplorerSpecial(SpecialLocation.MyComputer); }));
            list.Add(XpMenuItem.Make("搜索(S)", IconKind.Search, delegate { shell.OpenSearch(null); }));
            list.Add(XpMenuItem.Make("运行(R)...", IconKind.Run, delegate { shell.ShowRunDialog(this); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("显示桌面(D)", IconKind.Desktop, delegate { shell.ToggleShowDesktop(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("返回 Windows 11", IconKind.Logoff, delegate { shell.Deactivate(); }));
            list.Add(XpMenuItem.Make("退出 AeroShell 7...", IconKind.Power, delegate { shell.ExitShell(); }));
            XpMenu.ShowAt(screen, list);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            // Upper collar: paint the real desktop wallpaper slice so the 48px window is
            // visually identical to the classic 30px taskbar while masking the taller
            // Windows 11 taskbar underneath.
            if (barInset > 0)
            {
                GraphicsState cs = g.Save();
                try
                {
                    g.SetClip(new Rectangle(0, 0, Width, barInset), CombineMode.Intersect);
                    if (shell != null && shell.Desktop != null)
                        shell.Desktop.PaintScreenRegion(g, new Rectangle(Left, Top, Width, barInset), 0, 0);
                    else
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(28, 108, 190))) g.FillRectangle(b, 0, 0, Width, barInset);
                }
                finally { g.Restore(cs); }
            }
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(new Rectangle(0, barInset, Width, BarHeight), CombineMode.Intersect);
                g.TranslateTransform(0, barInset);
                PaintBar(g);
            }
            finally { g.Restore(state); }
        }

        /// <summary>Paints only the classic 30px XP bar (used by the off-screen previewer).</summary>
        public void PaintBarForPreview(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            PaintBar(g);
        }

        private void PaintBar(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bar = new Rectangle(0, 0, Width, BarHeight);
            // Windows 7 Aero glass Superbar: blue-grey translucent glass with a bright upper sheen.
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, Width, BarHeight + 1), Color.FromArgb(175, 217, 238), Color.FromArgb(14, 52, 84), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(11);
                cb.Colors = new Color[] {
                    Color.FromArgb(175, 217, 238), Color.FromArgb(115, 183, 217), Color.FromArgb(77, 155, 198),
                    Color.FromArgb(51, 134, 183), Color.FromArgb(43, 120, 166), Color.FromArgb(35, 107, 152),
                    Color.FromArgb(29, 94, 136), Color.FromArgb(24, 80, 120), Color.FromArgb(21, 69, 107),
                    Color.FromArgb(18, 53, 87), Color.FromArgb(14, 52, 84)
                };
                cb.Positions = new float[] { 0f, 0.035f, 0.09f, 0.19f, 0.36f, 0.52f, 0.68f, 0.82f, 0.92f, 0.975f, 1f };
                bg.InterpolationColors = cb;
                g.FillRectangle(bg, bar);
            }
            using (LinearGradientBrush sheen = new LinearGradientBrush(new Rectangle(0, 0, Width, 19), Color.FromArgb(48, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                g.FillRectangle(sheen, 0, 0, Width, 18);
            using (Pen topGlow = new Pen(Color.FromArgb(185, 241, 252, 255))) g.DrawLine(topGlow, 0, 0, Width, 0);
            using (Pen bottomDark = new Pen(Color.FromArgb(190, 4, 22, 38))) g.DrawLine(bottomDark, 0, BarHeight - 1, Width, BarHeight - 1);
            using (Pen sep = new Pen(Color.FromArgb(70, 255, 255, 255))) g.DrawLine(sep, TaskStart - 3, 7, TaskStart - 3, BarHeight - 8);
            using (Pen sep2 = new Pen(Color.FromArgb(60, 255, 255, 255))) g.DrawLine(sep2, TrayLeft(), 5, TrayLeft(), BarHeight - 6);

            int bw = ButtonWidth(tasks.Count);
            for (int i = 0; i < tasks.Count; i++)
            {
                Rectangle tr = TaskRect(i);
                if (tr.Right > TrayLeft() - 4) break;
                TaskInfo t = tasks[i];
                bool active = t.Active;
                bool hot = hoverZone == 4 && hoverIndex == i;
                bool pressed = (pressedZone == 4 && pressedIndex == i) || active;
                Color top, mid, bottom, border;
                if (pressed)
                {
                    top = Color.FromArgb(160, 232, 244, 253); mid = Color.FromArgb(143, 181, 213, 237); bottom = Color.FromArgb(118, 139, 179, 213); border = Color.FromArgb(185, 236, 248, 255);
                }
                else if (hot)
                {
                    top = Color.FromArgb(155, 160, 203, 233); mid = Color.FromArgb(136, 102, 152, 190); bottom = Color.FromArgb(119, 74, 124, 164); border = Color.FromArgb(160, 200, 229, 247);
                }
                else
                {
                    top = Color.FromArgb(112, 104, 153, 189); mid = Color.FromArgb(96, 68, 119, 156); bottom = Color.FromArgb(86, 50, 99, 134); border = Color.FromArgb(112, 140, 180, 208);
                }
                RectangleF rr = new RectangleF(tr.X + 1, tr.Y, tr.Width - 2, tr.Height);
                using (GraphicsPath p = Theme.RoundRect(rr, 3f))
                {
                    if (hot || active)
                    {
                        using (Pen glow = new Pen(Color.FromArgb(hot ? 95 : 60, 130, 202, 246), 3f)) g.DrawPath(glow, p);
                    }
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(tr.X, tr.Y, tr.Width, tr.Height + 1), top, bottom, LinearGradientMode.Vertical))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { top, mid, bottom }; cb.Positions = new float[] { 0f, 0.50f, 1f };
                        b.InterpolationColors = cb;
                        g.FillPath(b, p);
                    }
                    using (Pen bp = new Pen(border)) g.DrawPath(bp, p);
                    using (Pen gl = new Pen(Color.FromArgb(active ? 120 : 65, 255, 255, 255))) g.DrawLine(gl, tr.X + 5, tr.Y + 1, tr.X + tr.Width - 6, tr.Y + 1);
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(t.Icon, new Rectangle(tr.X + 8, tr.Y + 3, 24, 24));
                Rectangle textRect = new Rectangle(tr.X + 37, tr.Y, Math.Max(10, tr.Width - 44), tr.Height);
                using (StringFormat sf = new StringFormat())
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(110, 0, 20, 40)))
                using (SolidBrush text = new SolidBrush(Color.White))
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.DrawString(t.Title, Theme.FontStartItem, shadow, new RectangleF(textRect.X + 1, textRect.Y + 1, textRect.Width, textRect.Height), sf);
                    g.DrawString(t.Title, Theme.FontStartItem, text, textRect, sf);
                }
            }

            DrawTray(g);
            DrawStartButton(g);
        }

        private void DrawStartButton(Graphics g)
        {
            bool hot = hoverZone == 1 || shell.StartMenu.Visible;
            bool pressed = (pressedZone == 1) || shell.StartMenu.Visible;
            RectangleF orb = new RectangleF(4f, pressed ? 2f : 0f, 44f, 42f);
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(orb.X - 2f, orb.Y - 1f, orb.Width + 4f, orb.Height + 4f);
                using (PathGradientBrush glow = new PathGradientBrush(glowPath))
                {
                    glow.CenterColor = Color.FromArgb(hot ? 145 : 72, 126, 211, 255);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, 70, 150, 210) };
                    g.FillPath(glow, glowPath);
                }
            }
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(orb);
                using (PathGradientBrush sphere = new PathGradientBrush(path))
                {
                    sphere.CenterPoint = new PointF(orb.X + 15f, orb.Y + 12f);
                    sphere.CenterColor = Color.FromArgb(pressed ? 230 : 255, 150, 223, 255);
                    sphere.SurroundColors = new Color[] { Color.FromArgb(12, 58, 115) };
                    g.FillPath(sphere, path);
                }
                using (LinearGradientBrush gloss = new LinearGradientBrush(new RectangleF(orb.X, orb.Y, orb.Width, orb.Height + 1), Color.FromArgb(pressed ? 25 : 105, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                {
                    GraphicsPath upper = new GraphicsPath();
                    upper.AddEllipse(orb.X + 2f, orb.Y + 2f, orb.Width - 4f, 19f);
                    g.FillPath(gloss, upper); upper.Dispose();
                }
                using (Pen rim = new Pen(Color.FromArgb(190, 44, 121, 185), 1.8f)) g.DrawPath(rim, path);
                using (Pen inner = new Pen(Color.FromArgb(125, 202, 238, 255), 1f)) g.DrawArc(inner, orb.X + 4f, orb.Y + 3f, orb.Width - 8f, orb.Height - 6f, 190, 115);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Bitmap flag = XpIcons.Get(IconKind.WindowsFlag, 24);
            if (flag != null) g.DrawImage(flag, new RectangleF(14f, orb.Y + 8.5f, 24f, 24f));
        }
        private void DrawTray(Graphics g)
        {
            int left = TrayLeft();
            using (LinearGradientBrush tb = new LinearGradientBrush(new Rectangle(left, 0, Width - left + 1, BarHeight + 1), Color.FromArgb(115, 178, 213, 238), Color.FromArgb(46, 21, 63, 94), LinearGradientMode.Vertical))
                g.FillRectangle(tb, left, 0, Width - left, BarHeight);
            using (Pen sep = new Pen(Color.FromArgb(78, 255, 255, 255))) g.DrawLine(sep, left, 5, left, BarHeight - 6);
            if (hoverZone == 5 || pressedZone == 5) DrawTrayHover(g, new Rectangle(left + 1, 5, 23, 30));
            if (hoverZone == 6 || pressedZone == 6) DrawTrayHover(g, new Rectangle(left + 24, 5, 21, 30));
            if (hoverZone == 7 || pressedZone == 7) DrawTrayHover(g, new Rectangle(ClockLeft() - 2, 5, ClockRight() - ClockLeft() + 4, 30));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // Win7 slightly transparent notification area: small expander arrow + volume + clock + Show desktop strip.
            using (SolidBrush arrow = new SolidBrush(Color.FromArgb(225, 240, 248, 255)))
            using (SolidBrush asd = new SolidBrush(Color.FromArgb(95, 0, 20, 40)))
            {
                PointF[] pts = new PointF[] { new PointF(left + 8, 23), new PointF(left + 13, 17), new PointF(left + 18, 23) };
                g.FillPolygon(asd, new PointF[] { new PointF(left + 9, 24), new PointF(left + 14, 18), new PointF(left + 19, 24) });
                g.FillPolygon(arrow, pts);
            }
            g.DrawImage(XpIcons.Get(IconKind.Volume, 16), new Rectangle(left + 27, 12, 16, 16));
            using (StringFormat sf = new StringFormat())
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(110, 0, 20, 40)))
            using (SolidBrush text = new SolidBrush(Color.White))
            {
                sf.Alignment = StringAlignment.Far; sf.LineAlignment = StringAlignment.Center;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                string clock = clockText.Length == 0 ? CurrentClockText() : clockText;
                RectangleF cr = new RectangleF(left + 46, 0, Width - left - 46 - 20, BarHeight);
                g.DrawString(clock, Theme.FontClock, sh, new RectangleF(cr.X + 1, cr.Y + 1, cr.Width, cr.Height), sf);
                g.DrawString(clock, Theme.FontClock, text, cr, sf);
            }
            // Show desktop button flush right (Aero glass strip).
            int sx = Width - 15;
            using (LinearGradientBrush sd = new LinearGradientBrush(new Rectangle(sx, 0, 15, BarHeight + 1), Color.FromArgb(135, 222, 240, 253), Color.FromArgb(70, 38, 88, 120), LinearGradientMode.Vertical))
                g.FillRectangle(sd, sx, 0, 15, BarHeight);
            using (Pen sl = new Pen(Color.FromArgb(85, 255, 255, 255))) g.DrawLine(sl, sx, 2, sx, BarHeight - 3);
            using (Pen sd2 = new Pen(Color.FromArgb(105, 8, 30, 48))) g.DrawLine(sd2, sx - 1, 1, sx - 1, BarHeight - 2);
            if (hoverZone == 9 || pressedZone == 9)
            {
                using (LinearGradientBrush hg = new LinearGradientBrush(new Rectangle(sx, 0, 15, BarHeight + 1), Color.FromArgb(185, 237, 249, 255), Color.FromArgb(115, 100, 163, 200), LinearGradientMode.Vertical))
                    g.FillRectangle(hg, sx + 1, 2, 14, BarHeight - 4);
            }
        }

        private void DrawTrayHover(Graphics g, Rectangle r)
        {
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 2.6f))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(68, 255, 255, 255))) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(112, 226, 243, 255))) g.DrawPath(pen, p);
            }
        }
        protected override void WndProc(ref Message m)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            if (m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)3; // MA_NOACTIVATE: keep the foreground app active when clicking the taskbar
                return;
            }
            if (m.Msg == 0x0084 && barInset > 0)
            {
                // WM_NCHITTEST: make the wallpaper collar click-through to our own desktop
                // window so the extra mask strip behaves exactly like the old 30px bar.
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF), sy = (short)((lp >> 16) & 0xFFFF);
                Point client = PointToClient(new Point(sx, sy));
                if (client.Y < barInset) { m.Result = new IntPtr(-1); return; } // HTTRANSPARENT
            }
            base.WndProc(ref m);
        }

        public void ShowWelcomeBalloon()
        {
            if (balloon != null && !balloon.IsDisposed) { balloon.Close(); balloon = null; }
            balloon = new XpBalloonForm("AeroShell 7", "Windows 7 经典桌面已启用。\r\n按 Ctrl+Alt+Q 可随时返回 Windows 11。");
            Rectangle wa = shell.WorkArea;
            balloon.Location = new Point(Math.Max(wa.Left + 8, shell.ScreenBounds.Right - balloon.Width - 14), shell.TaskbarBounds.Top - balloon.Height - 8);
            balloon.Show();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (balloon != null && !balloon.IsDisposed) balloon.Close();
            base.OnFormClosed(e);
        }
    }

    internal class XpBalloonForm : Form
    {
        private readonly string title;
        private readonly string message;
        private readonly System.Windows.Forms.Timer timer;
        private Rectangle closeRect;
        private bool closeHover;

        public XpBalloonForm(string titleText, string messageText)
        {
            title = titleText;
            message = messageText;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(255, 255, 225);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(284, 88);
            closeRect = new Rectangle(Width - 23, 6, 16, 16);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 9000;
            timer.Tick += delegate { timer.Stop(); Close(); };
            Shown += delegate { timer.Start(); };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.Clear(Color.FromArgb(255, 255, 225));
            using (Pen border = new Pen(Color.FromArgb(135, 132, 104))) g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            using (Pen inner = new Pen(Color.FromArgb(255, 255, 246))) g.DrawRectangle(inner, 1, 1, Width - 3, Height - 3);
            g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 16), 10, 9, 16, 16);
            Theme.DrawString(g, title, Theme.FontUiBold, Theme.ControlText, 32, 8);
            using (SolidBrush tb = new SolidBrush(Theme.ControlText))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                g.DrawString(message, Theme.FontUi, tb, new RectangleF(14, 32, Width - 28, Height - 38), sf);
            }
            using (Pen xp = new Pen(closeHover ? Color.FromArgb(190, 40, 20) : Color.FromArgb(105, 101, 82), 1.5f))
            {
                g.DrawLine(xp, closeRect.X + 4, closeRect.Y + 4, closeRect.X + 11, closeRect.Y + 11);
                g.DrawLine(xp, closeRect.X + 11, closeRect.Y + 4, closeRect.X + 4, closeRect.Y + 11);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool h = closeRect.Contains(e.Location);
            if (h != closeHover) { closeHover = h; Invalidate(closeRect); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (closeRect.Contains(e.Location)) Close();
        }
    }

}
