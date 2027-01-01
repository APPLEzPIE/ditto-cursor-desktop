using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.IO;
using System.Diagnostics;
using System.Reflection;

[assembly: AssemblyTitle("百变怪任务栏避让版")]
[assembly: AssemblyProduct("Ditto Cursor Work Area")]
[assembly: AssemblyDescription("会变身的桌面鼠标伙伴")]
[assembly: AssemblyVersion("1.1.17.0")]

namespace DittoDesktop
{
    internal sealed class Options
    {
        internal static readonly string[] Forms = { "百变怪", "皮卡丘", "妙蛙种子", "小火龙", "杰尼龟", "伊布", "胖丁", "耿鬼", "卡比兽", "月亮伊布", "大舌贝" };
        internal int FollowDistance = 25, DotSize = 9, Size = 36, Opacity = 100, Speed = 1, FormIndex;
        internal bool AutoCheck, Sound, Toys, HideInCapture, Effects = true, DoubleClick = true, Paused, HideCursor, ShowPin = true;
        internal int Style = 2;
        internal int Damping=1, Activity=1, IdleRate=1, PlayRate=1, SleepMs=12500;
        internal bool Sculpted { get { return Style!=0; } }
        private static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DittoCursorWorkArea", "options.txt"); }
        }
        internal void Load(string file=null)
        {
            try
            {
                if (!File.Exists(file ?? FilePath)) return;
                foreach (string line in File.ReadAllLines(file ?? FilePath))
                {
                    string[] parts = line.Split('=');
                    int v;
                    if (parts.Length != 2 || !int.TryParse(parts[1], out v)) continue;
                    switch (parts[0])
                    {
                        case "size": if (v == 26 || v == 36 || v == 48 || v == 64) Size = v; break;
                        case "opacity": if (v == 50 || v == 75 || v == 100) Opacity = v; break;
                        case "damping": if(v>=0 && v<=2) Damping=v; break;
                        case "activity": if(v>=0 && v<=2) Activity=v; break;
                        case "idleRate": if(v>=0 && v<=2) IdleRate=v; break;
                        case "playRate": if(v>=0 && v<=2) PlayRate=v; break;
                        case "sleepMs": if(v==8000 || v==12500 || v==30000 || v==60000) SleepMs=v; break;
                        case "speed": if (v >= 0 && v < 3) Speed = v; break;
                        case "form": if (v >= 0 && v < Forms.Length) FormIndex = v; break;
                        case "hideInCapture": HideInCapture = v == 1; break;
                        case "effects": Effects = v == 1; break;
                        case "autoCheck": AutoCheck = v == 1; break;
                        case "sound": Sound = v == 1; break;
                        case "toys": Toys = v == 1; break;
                        case "double": DoubleClick = v == 1; break;
                        case "distance": if (v==16 || v==25 || v==36 || v==50) FollowDistance=v; break;
                        case "diameter": if (v==6 || v==9 || v==11 || v==14) DotSize=v; break;
                        case "dot": HideCursor=v==1; break;
                        case "pin": ShowPin = v == 1; break;
                        case "style": if (v>=0 && v<=2) Style=v; break;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        internal void Save(string file=null)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file ?? FilePath));
                File.WriteAllLines(file ?? FilePath, new[] {
                    "damping="+Damping, "activity="+Activity, "idleRate="+IdleRate, "playRate="+PlayRate, "sleepMs="+SleepMs,
                    "autoCheck=" + (AutoCheck ? 1 : 0), "size=" + Size, "opacity=" + Opacity, "speed=" + Speed, "form=" + FormIndex,
                    "hideInCapture=" + (HideInCapture ? 1 : 0),
                    "effects=" + (Effects ? 1 : 0), "toys=" + (Toys ? 1 : 0),
                    "double=" + (DoubleClick ? 1 : 0), "sound=" + (Sound ? 1 : 0), "pin=" + (ShowPin ? 1 : 0),
                    "style=" + Style, "distance=" + FollowDistance, "diameter=" + DotSize, "dot=" + (HideCursor ? 1 : 0)
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    // Composited taskbar thumbnails may have no visible HWND of their own.
    internal sealed class PreviewGuard
    {
        long entered=-1;
        int anchor;
        
        internal bool Update(Rectangle screen,Rectangle work,Point pointer,double dpi,long now)
        {
            int reserve=Math.Min((int)Math.Ceiling(210*dpi),work.Height/3);
            bool bar=work.Bottom<screen.Bottom && pointer.Y>=work.Bottom;
            if(bar)
            {
                if(entered<0) entered=now;
                anchor=pointer.X;
            }
            bool ready=entered>=0 && now-entered>=260;
            bool inside=ready && pointer.Y>=work.Bottom-reserve &&
                Math.Abs(pointer.X-anchor)<330*dpi && screen.Contains(pointer);
            if(!bar && !inside) entered=-1;

            return inside;
        }
    }

    internal sealed class Companion : ApplicationContext
    {
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Options prefs = new Options();
        readonly Assets assets;
        readonly Motion motion;
        readonly DesktopArt art;
        readonly MouseSource input;
        readonly CursorMode cursor;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem pauseEntry, soundEntry, cursorEntry;
        readonly System.Windows.Forms.Timer ticker = new System.Windows.Forms.Timer();
        readonly EventWaitHandle showRequest, quitRequest;
        PetPanel panel;
        Rectangle screen, workArea;
        double dpi = 1;
        long nextCheck, nextScreenCheck, lastPress, lastSound;
        int previousButtons;
        bool suspended, soundWasOn, fullScreen;

        internal Companion(EventWaitHandle show, EventWaitHandle quit, bool openPanel, bool dot)
        {
            prefs.Load();
            if (dot) { prefs.HideCursor=true; prefs.Save(); }
            showRequest = show; quitRequest = quit;
            soundWasOn = prefs.Sound;
            assets = new Assets();
            motion = new Motion(prefs);
            motion.Sound = Play; motion.FormChanged = RefreshUi;
            art = new DesktopArt(assets, prefs);
            input = new MouseSource();
            input.OnButtons = Buttons;
            cursor = new CursorMode(input.Handle);
            input.RestoreCursor = Restore;
            menu.Opening += delegate { cursor.Reveal(); };
            menu.ShowImageMargin = false;
            menu.Items.Add("形态与设置…", null, delegate { OpenPanel(); });
            menu.Items.Add("随机变身", null, delegate { Pick(-1); });
            menu.Items.Add("变回百变怪", null, delegate { Pick(0); });
            menu.Items.Add(new ToolStripSeparator());
            soundEntry = new ToolStripMenuItem("开启音效", null, delegate { prefs.Sound = !prefs.Sound; Apply(); });
            menu.Items.Add(soundEntry);
            cursorEntry = new ToolStripMenuItem("切换黑点光标", null, delegate { prefs.HideCursor = !prefs.HideCursor; Apply(); });
            menu.Items.Add(cursorEntry);
            pauseEntry = new ToolStripMenuItem("暂停跟随", null, delegate { Pause(); });
            menu.Items.Add(pauseEntry);
            menu.Items.Add(new ToolStripSeparator());
            var autoCheck = new ToolStripMenuItem("自动检查更新") { Checked=prefs.AutoCheck, CheckOnClick=true };
            autoCheck.CheckedChanged += delegate {
                prefs.AutoCheck=autoCheck.Checked;
                prefs.Save();
                nextUpdateCheck=clock.ElapsedMilliseconds+1000;
            };
            menu.Items.Add(autoCheck);
            menu.Items.Add("检查更新…", null, delegate { OpenPanel(); panel.CheckUpdates(); });
            menu.Items.Add("退出程序", null, delegate { ExitThread(); });
            tray = new NotifyIcon { Icon = assets.TrayIcon, ContextMenuStrip = menu, Text = "百变怪桌面伙伴" };
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) OpenPanel();
            };
            tray.BalloonTipClicked += delegate {
                if (updateAvailable) { OpenPanel(); panel.CheckUpdates(); }
            };
            tray.Visible = true;
            ApplyCapture();
            RefreshUi();
            ticker.Interval = 15;
            ticker.Tick += Tick;
            ticker.Start();
            if (openPanel) OpenPanel();
        }

        private void Play(string key)
        {
            long now = clock.ElapsedMilliseconds;
            if (!prefs.Sound || prefs.Paused || now - lastSound < 85) return;
            lastSound = now;
            assets.Play(key);
        }

        private void OpenPanel()
        {
            cursor.Reveal();
            if (panel == null || panel.IsDisposed) panel = new PetPanel(prefs, assets.Previews, Apply, Pick, Pause, ExitThread);
            panel.OpenAt(Cursor.Position);
        }

        private void RefreshUi()
        {
            tray.Text = "百变怪任务栏避让版 · " + (prefs.Paused ? "已暂停" : Options.Forms[prefs.FormIndex]) + "\n单击打开设置，右键更多操作";
            pauseEntry.Text = prefs.Paused ? "恢复跟随" : "暂停跟随";
            soundEntry.Text = prefs.Sound ? "关闭音效" : "开启音效";
            cursorEntry.Text = prefs.HideCursor ? "显示系统光标   Ctrl+Alt+F8" : "切换黑点光标";
            if (panel != null && panel.Visible) panel.RefreshState();
        }

        private void Pick(int index)
        {
            motion.Choose(index, clock.ElapsedMilliseconds);
            prefs.Save();
        }

        private void ApplyCapture()
        {
            if (art.SetCaptureHidden(prefs.HideInCapture)) return;
            prefs.HideInCapture = !prefs.HideInCapture;
            tray.ShowBalloonTip(4000, "截图时隐藏", "无法更改截图设置。请使用 Windows 10 2004 或更高版本。", ToolTipIcon.Warning);
        }

        private void Apply()
        {
            ApplyCapture();
            if (!prefs.HideCursor || prefs.Paused) cursor.Stop();
            if (!prefs.Sound) assets.Silence();
            else if (!soundWasOn) Play("ui");
            soundWasOn = prefs.Sound;
            art.Hide();
            RefreshUi();
            prefs.Save();
        }

        private void Pause()
        {
            prefs.Paused = !prefs.Paused;
            if (prefs.Paused) cursor.Stop();
            input.Listen(!prefs.Paused && !fullScreen);
            motion.Reset(clock.ElapsedMilliseconds);
            if (prefs.Paused) { art.Hide(); assets.Silence(); }
            ticker.Interval = prefs.Paused ? 160 : 15;
            RefreshUi();
        }

        private void Restore()
        {
            prefs.HideCursor = false;
            prefs.Save();
            cursor.Stop();
            RefreshUi();
        }

        private bool OverControls(Point p)
        {
            return menu.Visible || (panel != null && panel.Visible && panel.Bounds.Contains(p));
        }

        private long nextRaise;
        private PreviewGuard preview=new PreviewGuard();

        private void Buttons(int flags, int delta, Point p)
        {
            if (prefs.Paused || fullScreen || suspended || OverControls(p)) return;
            long now = clock.ElapsedMilliseconds;
            if ((flags & 1) != 0) lastPress = now;
            if ((flags & 12)!=0) nextRaise=now;
            motion.Input(flags, delta, p, now, dpi);
            if (ticker.Interval > 15) ticker.Interval = 15;
        }

        long nextUpdateCheck=15000;
        bool updateAvailable;

        private async void CheckInBackground()
        {
            Updates release;
            try { release=await System.Threading.Tasks.Task.Run(() => Updates.Latest()); }
            catch (Exception) { return; } // Manual checks expose network failures.
            if(!tray.Visible || !prefs.AutoCheck || fullScreen || release.Version<=Updates.Current) return;
            updateAvailable=true;
            tray.ShowBalloonTip(6000,"Ditto Cursor  v"+release.Version,"发现新版本，点击查看并确认更新。",ToolTipIcon.Info);
        }

        private void Tick(object sender, EventArgs e)
        {
            long now = clock.ElapsedMilliseconds;
            if (now >= nextCheck)
            {
                nextCheck = now + 140;
                if (quitRequest.WaitOne(0)) { ExitThread(); return; }
                if (showRequest.WaitOne(0)) OpenPanel();
                bool covered=SpriteLayer.FullScreenActive();
                if (covered != fullScreen)
                {
                    fullScreen=covered;
                    input.Listen(!covered && !prefs.Paused);
                    motion.Reset(now);
                    previousButtons=MouseSource.MouseButtons();
                    preview=new PreviewGuard();
                    nextScreenCheck=0;
                    if (covered)
                    {
                        art.Hide();
                        assets.Silence();
                        cursor.Stop();
                    }
                }
            }
            if (fullScreen) { ticker.Interval=75; return; }
            if (prefs.AutoCheck && now>=nextUpdateCheck)
            {
                nextUpdateCheck=now+86400000;
                CheckInBackground();
            }
            if (prefs.Paused) return;
            Point p;
            bool located = MouseSource.Position(out p);
            if (!screen.Contains(p) || now >= nextScreenCheck)
            {
                Screen monitor=Screen.FromPoint(p);
                if(screen!=monitor.Bounds || workArea!=monitor.WorkingArea) preview=new PreviewGuard();
                screen=monitor.Bounds;
                workArea=monitor.WorkingArea;
                dpi = MouseSource.MonitorScale(p);
                nextScreenCheck = now + 1200;
            }
            bool arrow=preview.Update(screen,workArea,p,dpi,now) ||
                (prefs.HideCursor && located && SpriteLayer.OverStartPanel(p));
            bool inSettings = menu.Visible || (panel != null && panel.Visible);
            string error = cursor.Update(prefs.HideCursor, located && !inSettings && !arrow, prefs.ShowPin, p, dpi, prefs.DotSize);
            if (error != null)
            {
                Restore();
                tray.ShowBalloonTip(3200, "百变怪桌面伙伴", error, ToolTipIcon.Info);
            }
            if (!located || OverControls(p))
            {
                if (!suspended) { art.Hide(); motion.Reset(now); suspended = true; }
                ticker.Interval = 62;
                return;
            }
            suspended = false;
            // Poll the three mouse buttons only if raw input could not be registered.
            if (!input.Registered)
            {
                int buttons = MouseSource.MouseButtons();
                int flags = (buttons & ~previousButtons) | ((previousButtons & ~buttons) << 1);
                previousButtons = buttons;
                if (flags != 0) Buttons(flags, 0, p);
            }
            if (motion.Down && now - lastPress > 180 && !MouseSource.LeftHeld())
                motion.Input(2, 0, p, now, dpi);
            art.UpdateItems(p, workArea, dpi, motion, now);
            motion.Tick(p, screen, dpi, now, workArea);
            if (!inSettings && now>=nextRaise)
            {
                int r=motion.ScaleSize;
                Rectangle petArea=new Rectangle(motion.Center.X-r,motion.Center.Y-r,2*r,2*r);
                Rectangle tip=new Rectangle(p.X-2,p.Y-2,5,5);
                if(!art.CoveringWindow(petArea).IsEmpty || !art.CoveringWindow(tip).IsEmpty)
                {
                    art.RaisePet();
                    cursor.RaisePin();
                }


                nextRaise=now+75;
            }
            art.Render(motion);
            int interval = motion.AtRest && !motion.Down && !cursor.Hidden ? 31 : 15;
            if (ticker.Interval != interval) ticker.Interval = interval;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ticker.Stop(); ticker.Dispose();
                cursor.Dispose();
                tray.Visible = false; tray.Dispose(); menu.Dispose();
                if (panel != null) panel.Dispose();
                input.Dispose();
                art.Dispose();
                assets.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    static class LoginStart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name = "DittoCursorWorkArea";
        static string Command { get { return "\"" + Application.ExecutablePath + "\" --startup"; } }

        internal static bool Enabled
        {
            get
            {
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))
                        return key != null && string.Equals(key.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
                }
                catch (System.Security.SecurityException) { return false; }
                catch (UnauthorizedAccessException) { return false; }
                catch (IOException) { return false; }
            }
        }

        internal static void Set(bool enabled)
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled) key.SetValue(Name, Command);
                else if (Enabled) key.DeleteValue(Name, false);
            }
        }
    }

    static class App
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--cursor-guard") return CursorMode.Guard(args[1]);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string cmd = args.Length == 0 ? "" : args[0].ToLowerInvariant();
            if (cmd == "--self-test") return Checks.Run();
            bool owner;
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DittoCursor.Show.87B51", out owner))
            using (EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DittoCursor.Quit.87B51"))
            {
                if (cmd == "--quit") { if (!owner) quit.Set(); return 0; }
                if (!owner) { if(cmd!="--startup") show.Set(); return 0; }
                try
                {
                    using (Companion companion = new Companion(show, quit, cmd == "--settings", cmd == "--dot"))
                        Application.Run(companion);
                    return 0;
                }
                catch (Exception error)
                {
                    MessageBox.Show("无法启动百变怪桌面伙伴。\n" + error.Message, "Ditto Cursor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }
        }
    }
}
