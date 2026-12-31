using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DittoDesktop
{
    // A tray flyout. Only OpenAt shows or activates it.
    internal sealed class PetPanel : Form
    {
        private const int PanelWidth = 410, PanelHeight = 744;
        private static readonly string[] Names = Options.Forms;
        private static readonly Color Ink = Color.FromArgb(29, 28, 26);
        private static readonly Color Quiet = Color.FromArgb(90, 89, 85);
        private static readonly Color Paper = Color.FromArgb(237, 237, 234);
        private static readonly Color Milk = Color.FromArgb(252, 251, 246);
        private static readonly Color Gold = Color.FromArgb(255, 198, 69);
        private static readonly Color Divider = Color.FromArgb(215, 215, 209);
        private readonly Options options;
        private readonly Bitmap atlas;
        private readonly Rig sample = new Rig();
        private readonly Timer animate = new Timer { Interval = 33 };
        private readonly System.Diagnostics.Stopwatch previewClock = new System.Diagnostics.Stopwatch();
        private Chip previewing;
        private readonly Action apply;
        private readonly Chip pause;
        private Font bodyFont, smallFont, titleFont, labelFont, selectedFont;
        private float zoom = 1;
        private bool positioning;
        private Point anchor;

        private readonly Chip update, motionPage;
        private int firstBasic, firstMotion, endMotion;
        private bool showMotion;
        private readonly Action exitAfterUpdate;
        private bool updating;
        private enum Kind { Form, Choice, Switch, Dismiss, Primary, Exit }

        internal PetPanel(Options options, Bitmap atlas, Action apply, Action<int> choose, Action pause, Action quit)
        {
            this.options = options;
            this.atlas = atlas;
            this.apply = apply;
            Text = "百变怪 · 桌面设置";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Paper;
            ClientSize = new Size(PanelWidth, PanelHeight);
            SuspendLayout();
            for (int n = 0; n < Names.Length; n++)
            {
                int i = n;
                Chip tile = Add(Kind.Form, Names[i], 18 + (i>=6 ? 31 : 0) + i % 6 * 63, 56 + i / 6 * 82, 59, 78,
                    () => options.FormIndex == i, () => choose(i));
                tile.Species = i;
                tile.MouseEnter += delegate
                {
                    previewing=tile;
                    previewClock.Restart();
                    if(options.Sculpted) animate.Start();
                };
                tile.MouseLeave += delegate
                {
                    if (previewing==tile) { previewing=null; animate.Stop(); }
                };
            }
            animate.Tick += delegate
            {
                if (!Visible || previewing==null || !options.Sculpted) animate.Stop();
                else previewing.Invalidate();
            };
            firstBasic=Controls.Count;
            Row(237, "动画风格", new[] { "贴纸", "立体", "像素" },
                new[] { 2, 1, 0 }, () => options.Style, v => options.Style = v);
            Row(280, "精灵大小", new[] { "26 px", "36 px", "48 px", "64 px" },
                new[] { 26, 36, 48, 64 }, () => options.Size, v => options.Size = v);
            Row(323, "不透明度", new[] { "50%", "75%", "100%" },
                new[] { 50, 75, 100 }, () => options.Opacity, v => options.Opacity = v);
            Row(366, "跟随速度", new[] { "舒缓", "适中", "灵敏" },
                new[] { 0, 1, 2 }, () => options.Speed, v => options.Speed = v);
            Row(409, "跟随距离", new[] { "16 px", "25 px", "36 px", "50 px" },
                new[] { 16, 25, 36, 50 }, () => options.FollowDistance, v => options.FollowDistance = v);
            Row(452, "黑点直径", new[] { "6 px", "9 px", "11 px", "14 px" },
                new[] { 6, 9, 11, 14 }, () => options.DotSize, v => options.DotSize = v);
            firstMotion=Controls.Count;
            int[] levels={0,1,2};
            Row(237,"跟随阻尼",new[]{"轻","标准","重"},levels,()=>options.Damping,v=>options.Damping=v);
            Row(280,"动作幅度",new[]{"轻柔","自然","活泼"},levels,()=>options.Activity,v=>options.Activity=v);
            Row(323,"待机频率",new[]{"偶尔","正常","频繁"},levels,()=>options.IdleRate,v=>options.IdleRate=v);
            Row(366,"入睡时间",new[]{"8 秒","12.5 秒","30 秒","60 秒"},new[]{8000,12500,30000,60000},()=>options.SleepMs,v=>options.SleepMs=v);
            Row(409,"互动频率",new[]{"偶尔","正常","频繁"},levels,()=>options.PlayRate,v=>options.PlayRate=v);
            endMotion=Controls.Count;
            motionPage=Add(Kind.Choice,"动作设置",201,12,82,34,null,delegate { ShowMotion(!showMotion); });
            ShowMotion(false);
            Toggle(18, 508, "双击变身", () => options.DoubleClick, v => options.DoubleClick = v);
            Toggle(218, 508, "互动音效", () => options.Sound, v => options.Sound = v);
            Toggle(18, 544, "场景道具", () => options.Toys, v => options.Toys = v);
            Toggle(218, 544, "星光特效", () => options.Effects, v => options.Effects = v);
            Toggle(18, 580, "黑点光标", () => options.HideCursor, v => options.HideCursor = v);
            Toggle(218, 580, "白色描边", () => options.ShowPin, v => options.ShowPin = v);
            Add(Kind.Switch, "开机自启动", 18, 616, 174, 32, () => LoginStart.Enabled, delegate {
                try { LoginStart.Set(!LoginStart.Enabled); }
                catch (Exception error)
                {
                    MessageBox.Show(this, "无法更改开机自启动设置。\n" + error.Message, "Ditto Cursor",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                RefreshState();
            });
            exitAfterUpdate = quit;
            Toggle(218, 616, "截图时隐藏", () => options.HideInCapture, v => options.HideInCapture = v);
            update = Add(Kind.Choice, "检查更新", 218, 650, 174, 32, null, CheckUpdates);
            this.pause = Add(Kind.Primary, "暂停跟随", 18, 686, 231, 40, null, pause);
            Add(Kind.Exit, "退出程序", 259, 686, 133, 40, null, quit);
            Add(Kind.Dismiss, "关闭设置", 360, 13, 32, 32, null, Hide);
            Reflow(1);
            ResumeLayout();
        }

        private Chip Add(Kind kind, string text, int x, int y, int w, int h, Func<bool> selected, Action click)
        {
            Chip chip = new Chip(this, kind, text, new Rectangle(x, y, w, h), selected);
            chip.Click += delegate { click(); };
            Controls.Add(chip);
            return chip;
        }

        internal void ShowMotion(bool value)
        {
            showMotion=value;
            motionPage.Text=motionPage.AccessibleName=value ? "返回常规" : "动作设置";
            for(int i=firstBasic;i<endMotion;i++) Controls[i].Visible=(i>=firstMotion)==value;
            Invalidate();
        }

        #if TEST
        internal bool OnCurrentPage(Control control)
        {
            int index=Controls.IndexOf(control);
            return index<firstBasic || index>=endMotion || (index>=firstMotion)==showMotion;
        }
#endif

        private void Row(int y, string title, string[] choices, int[] values, Func<int> read, Action<int> set)
        {
            int count = choices.Length;
            for (int n = 0; n < count; n++)
            {
                int value = values[n];
                int x = 100 + 298 * n / count;
                Chip button = Add(Kind.Choice, choices[n], x, y, 100 + 298 * (n + 1) / count - x - 6, 34,
                    () => read() == value, delegate { set(value); apply(); });
                button.AccessibleName = title + " " + choices[n];
            }
        }

        private void Toggle(int x, int y, string name, Func<bool> read, Action<bool> set)
        {
            Add(Kind.Switch, name, x, y, 174, 32, read, delegate { set(!read()); apply(); });
        }

        internal async void CheckUpdates()
        {
            if (updating) return;
            updating = true;
            update.Enabled = false;
            update.Text = "正在检查…";
            string title = "Ditto Cursor  v" + Updates.Current;
            try
            {
                var release = await System.Threading.Tasks.Task.Run(() => Updates.Latest());
                if (IsDisposed) return;
                if (release.Version <= Updates.Current)
                {
                    MessageBox.Show(this, "当前已是最新版本。", title);
                    return;
                }
                if (MessageBox.Show(this, "发现新版本 v" + release.Version + "。是否立即更新？下载校验后将自动备份、安装并重启，保留当前设置。",
                    title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                update.Text = "正在下载…";
                string path = await System.Threading.Tasks.Task.Run(() => release.Download());
                if (IsDisposed) return;
                update.Text = "正在安装…";
                using (var installer = System.IO.File.OpenRead(path))
                {
                    release.Verify(installer);
                    using (var current = System.Diagnostics.Process.GetCurrentProcess())
                        System.Diagnostics.Process.Start(path, Updates.InstallArguments(current.Id,Application.StartupPath));
                }
                exitAfterUpdate();
            }
            catch (Exception error)
            {
                if (IsDisposed) return;
                string reason = error is System.IO.InvalidDataException ? "安装包校验失败，已停止更新。" :
                    "无法完成更新。请检查网络或稍后重试。";
                if (MessageBox.Show(this, reason + "\n是否在浏览器中打开 GitHub 发布页？",
                    title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try { System.Diagnostics.Process.Start(Updates.Page); }
                    catch (System.ComponentModel.Win32Exception) { MessageBox.Show(this, Updates.Page, title); }
                }
            }
            finally
            {
                updating = false;
                if (!IsDisposed) { update.Text = "检查更新"; update.Enabled = true; }
            }
        }

        internal void RefreshState()
        {
            if (IsDisposed) return;
            pause.Text = pause.AccessibleName = options.Paused ? "恢复跟随" : "暂停跟随";
            foreach (Chip chip in Controls) chip.Sync();
            Invalidate();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

        private float ScaleAt(Point point)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorFromPoint(point, 2), 0, out x, out y) == 0 && x > 0)
                    return x / 96f;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            using (Graphics g = CreateGraphics()) return g.DpiX / 96f;
        }

        internal void OpenAt(Point point)
        {
            anchor = point;
            PositionAtAnchor();
            RefreshState();
            if (!Visible) Show();
            Activate();
            Controls[Math.Max(0, Math.Min(Names.Length-1, options.FormIndex))].Select();
        }

        private void PositionAtAnchor()
        {
            if (positioning) return;
            positioning = true;
            try
            {
                Rectangle work = Screen.FromPoint(anchor).WorkingArea;
                float fit = Math.Min((work.Width - 16f) / PanelWidth, (work.Height - 16f) / PanelHeight);
                Reflow(Math.Min(ScaleAt(anchor), Math.Max(.5f, fit)));
                int x = anchor.X - Width / 2;
                int y = anchor.Y - Height - P(10);
                if (y < work.Top && anchor.Y + Height + P(10) <= work.Bottom) y = anchor.Y + P(10);
                Location = new Point(
                    Math.Max(work.Left + 6, Math.Min(work.Right - Width - 6, x)),
                    Math.Max(work.Top + 6, Math.Min(work.Bottom - Height - 6, y)));
            }
            finally { positioning = false; }
        }

        private int P(int value) { return (int)Math.Round(zoom * value); }
        private Rectangle Box(int x, int y, int w, int h)
        {
            return Rectangle.FromLTRB(P(x), P(y), P(x + w), P(y + h));
        }

        private Font MakeFont(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", Math.Max(7, size * zoom), style, GraphicsUnit.Pixel);
        }

        private void Reflow(float scale)
        {
            if (Math.Abs(zoom - scale) < .001f && bodyFont != null) return;
            zoom = scale;
            SuspendLayout();
            DisposeFonts();
            titleFont = new Font("Segoe UI", Math.Max(10, 21 * zoom), FontStyle.Bold, GraphicsUnit.Pixel);
            labelFont = MakeFont(14, FontStyle.Bold);
            bodyFont = MakeFont(14, FontStyle.Regular);
            smallFont = MakeFont(12.5f, FontStyle.Regular);
            selectedFont = MakeFont(12.5f, FontStyle.Bold);
            ClientSize = new Size(P(PanelWidth), P(PanelHeight));
            using (GraphicsPath outline = Rounded(ClientRectangle, P(20))) Region = new Region(outline);
            foreach (Chip chip in Controls)
            {
                Rectangle d = chip.Design;
                chip.Bounds = Box(d.X, d.Y, d.Width, d.Height);
            }
            ResumeLayout();
            Invalidate(true);
        }

        private void DisposeFonts()
        {
            if (bodyFont == null) return;
            bodyFont.Dispose();
            titleFont.Dispose();
            labelFont.Dispose();
            smallFont.Dispose();
            selectedFont.Dispose();
            bodyFont = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { animate.Dispose(); DisposeFonts(); sample.Dispose(); }
            base.Dispose(disposing);
        }

        protected override void WndProc(ref Message m)
        {
            // Pixel geometry is scaled explicitly. Avoid a second WinForms DPI scale.
            if (m.Msg == 0x02E0 && bodyFont != null)
            {
                if (!positioning && Visible) PositionAtAnchor();
                return;
            }
            base.WndProc(ref m);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Hide(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            animate.Stop();
            previewing=null;
            base.OnDeactivate(e);
            if (!updating && !Disposing && !IsDisposed && Visible) Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }

        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            int d = Math.Min(Math.Min(r.Width, r.Height), Math.Max(2, 2 * radius));
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void Fill(Graphics g, Rectangle r, Color color, int radius)
        {
            using (GraphicsPath shape = Rounded(r, radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, shape);
        }

        private static void Write(Graphics g, string text, Font font, Rectangle rect, Color color, bool centered)
        {
            TextRenderer.DrawText(g, text, font, rect, color, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | (centered ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }

        private void Sprite(Graphics g, int index, int cx, int cy, int side)
        {
            GraphicsState state = g.Save();
            if (options.Sculpted || index==10)
            {
                sample.Sticker = options.Style == 2;
                g.TranslateTransform(cx,cy);
                double a=index==0?-.2:.22;
                if(previewing!=null && previewing.Species==index && side==P(80))
                {
                    double time=previewClock.Elapsed.TotalSeconds;
                    sample.Preview(g,index,a+1.2*Math.Sin(time*2.72),(int)(side*.54),time*9,.84);
                }
                else sample.Preview(g,index,a,(int)(side*.54));
                g.Restore(state);
                return;
            }
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;
            g.DrawImage(atlas, new Rectangle(cx - side / 2, cy - side / 2, side, side),
                0, index * 64, 64, 64, GraphicsUnit.Pixel);
            g.Restore(state);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (bodyFont == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(193, 193, 187));
            Fill(g, Box(1, 1, PanelWidth-2, PanelHeight-2), Paper, P(19));
            using (SolidBrush line = new SolidBrush(Divider))
            {
                g.FillRectangle(line, Box(18, 224, 374, 1));
                g.FillRectangle(line, Box(18, 499, 374, 1));
            }
            Sprite(g, 0, P(36), P(30), P(61));
            Write(g, "Ditto Cursor", titleFont, Box(60, 2, 141, 54), Ink, false);
            Write(g, options.Paused ? "已暂停" : "跟随中", smallFont, Box(302, 2, 45, 54), Quiet, true);
            using (SolidBrush status = new SolidBrush(options.Paused ? Color.DarkGray : Gold))
                g.FillEllipse(status, Box(289, 25, 8, 8));
            if(showMotion)
            {
                string[] labels={"跟随阻尼","动作幅度","待机频率","入睡时间","互动频率"};
                for(int i=0;i<labels.Length;i++) Write(g,labels[i],bodyFont,Box(20,237+i*43,76,34),Ink,false);
                Write(g,"阻尼越重，起步和停下越缓。设置自动保存。",smallFont,Box(18,452,374,34),Quiet,true);
            }
            else
            {
                Write(g, "动画风格", bodyFont, Box(20, 237, 76, 34), Ink, false);
                Write(g, "精灵大小", bodyFont, Box(20, 280, 76, 34), Ink, false);
                Write(g, "不透明度", bodyFont, Box(20, 323, 76, 34), Ink, false);
                Write(g, "跟随速度", bodyFont, Box(20, 366, 76, 34), Ink, false);
                Write(g, "跟随距离", bodyFont, Box(20, 409, 76, 34), Ink, false);
                Write(g, "黑点直径", bodyFont, Box(20, 452, 76, 34), Ink, false);
            }
            Write(g, "恢复光标  Ctrl + Alt + F8", smallFont, Box(18, 650, 174, 32), Quiet, true);
        }

        // Native Button supplies tab navigation, keyboard activation and accessibility.
        private sealed class Chip : Button
        {
            internal readonly Rectangle Design;
            internal int Species;
            private readonly PetPanel host;
            private readonly Kind kind;
            private readonly Func<bool> read;
            private bool active, hover, down;

            internal Chip(PetPanel host, Kind kind, string text, Rectangle design, Func<bool> read)
            {
                this.host = host;
                this.kind = kind;
                this.read = read;
                Design = design;
                Text = AccessibleName = text;
                AccessibleRole = kind == Kind.Switch ? AccessibleRole.CheckButton :
                    read != null ? AccessibleRole.RadioButton : AccessibleRole.PushButton;
                TabIndex = host.Controls.Count;
                Cursor = Cursors.Hand;
                BackColor = Paper;
                SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            internal void Sync()
            {
                if (read == null) return;
                active = read();
                AccessibleDescription = kind == Kind.Switch ? (active ? "已开启" : "已关闭") : (active ? "已选择" : "未选择");
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = down = false; Invalidate(); }
            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); down = e.Button == MouseButtons.Left; Invalidate(); }
            protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); down = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                int w = Width, h = Height;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BackColor);
                int offset = down ? host.P(1) : 0;
                if (kind == Kind.Switch)
                {
                    Write(g, Text, host.bodyFont, host.Box(2, 0, 116, 32), hover ? Color.Black : Ink, false);
                    Color rail = active ? (hover ? Color.FromArgb(255, 184, 34) : Gold)
                                        : (hover ? Color.FromArgb(179, 179, 171) : Color.FromArgb(202, 202, 195));
                    Fill(g, host.Box(134, 6, 38, 21), rail, host.P(11));
                    using (SolidBrush knob = new SolidBrush(active ? Ink : Milk))
                        g.FillEllipse(knob, host.Box(active ? 154 : 137, 9, 15, 15));
                }
                else if (kind == Kind.Dismiss)
                {
                    if (hover) Fill(g, ClientRectangle, Milk, h/2);
                    int d = host.P(5);
                    using (Pen pen = new Pen(Ink, Math.Max(1, 1.7f * host.zoom)))
                    {
                        pen.StartCap = pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, w/2-d, h/2-d+offset, w/2+d, h/2+d+offset);
                        g.DrawLine(pen, w/2-d, h/2+d+offset, w/2+d, h/2-d+offset);
                    }
                }
                else if (kind == Kind.Form)
                {
                    // Each animal sits directly on paper. Its ground mark stays put
                    // when the character lifts, so the hover motion reads as a hop.
                    if (active || hover)
                    {
                        using (SolidBrush pool = new SolidBrush(active ? Gold : Color.FromArgb(217, 217, 212)))
                            g.FillEllipse(pool,host.Box(4, 37, 51, 15));
                    }
                    host.Sprite(g, Species, w / 2, host.P(29) + offset - (hover ? host.P(2) : 0), host.P(80));
                    Write(g, Text, active ? host.selectedFont : host.smallFont, host.Box(0, 53, 59, 21),
                        active || hover ? Ink : Quiet, true);
                }
                else
                {
                    bool primary = kind == Kind.Primary;
                    Color fill = primary ? (hover ? Color.FromArgb(54, 53, 49) : Ink)
                        : active ? Gold : down ? Divider : hover ? Color.White : Milk;
                    Rectangle pill = new Rectangle(0, offset, w, h-offset);
                    Fill(g, pill, fill, h/2);
                    Write(g, Text, primary || active ? host.labelFont : host.bodyFont, pill, primary ? Milk : Ink, true);
                }
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -host.P(4), -host.P(4)), Ink, Paper);
            }
        }
    }
}
