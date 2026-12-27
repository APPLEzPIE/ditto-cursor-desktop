using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DittoDesktop
{
    // A per-pixel alpha window with no focus, taskbar button or input surface.
    internal sealed class SpriteLayer : NativeWindow, IDisposable
    {
        internal const int LayerFlags = 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x08;
        private const uint MoveOnly = 0x0010 | 0x0001 | 0x0004 | 0x0200;
        private IntPtr dc, dib, old, pixels;
        private int? footOffset;
        private Bitmap buffer;
        private Graphics graphics;
        private Point position;
        private bool shown;
        internal bool Visible { get { return shown; } }

        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);

        internal bool ExcludeFromCapture(bool hide)
        {
            const uint Exclude = 0x11;
            // Earlier Windows versions replace the window with a black rectangle.
            if (Environment.OSVersion.Version < new Version(10, 0, 19041)) return !hide;
            return SetWindowDisplayAffinity(Handle, hide ? Exclude : 0);
        }

        internal SpriteLayer()
        {
            CreateParams p = new CreateParams();
            p.Caption = "Ditto Cursor";
            p.ExStyle = LayerFlags;
            p.Style = unchecked((int)0x80000000) | 0x08000000;
            CreateHandle(p);
            dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) throw new Win32Exception();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; } // HTTRANSPARENT
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }  // MA_NOACTIVATE
            base.WndProc(ref m);
        }

        internal Graphics Begin(int side)
        {
            if (buffer == null || buffer.Width != side)
            {
                ReleaseSurface();
                BitmapHeader h = new BitmapHeader();
                h.Size = 40; h.Width = side; h.Height = -side; h.Planes = 1; h.BitCount = 32;
                dib = CreateDIBSection(dc, ref h, 0, out pixels, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero) throw new Win32Exception();
                old = SelectObject(dc, dib);
                buffer = new Bitmap(side, side, side * 4, PixelFormat.Format32bppPArgb, pixels);
                graphics = Graphics.FromImage(buffer);
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                graphics.SmoothingMode = SmoothingMode.None;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
            }
            footOffset = null;
            graphics.ResetTransform();
            graphics.Clear(Color.Transparent);
            return graphics;
        }

        // Top-down premultiplied BGRA. Ignore the translucent shadow under the feet.
        internal int FootOffset()
        {
            if (footOffset.HasValue) return footOffset.Value;
            graphics.Flush(FlushIntention.Sync);
            int side = buffer.Width;
            for (int y = side - 1; y >= side / 2; --y)
                for (int i = y * side * 4 + 3, end = (y + 1) * side * 4; i < end; i += 4)
                    if (Marshal.ReadByte(pixels, i) >= 160)
                    {
                        footOffset = y + 1 - side / 2;
                        return footOffset.Value;
                    }
            return 0;
        }

        internal void Present(Point center, int opacity)
        {
            graphics.Flush(FlushIntention.Sync);
            Point origin = Point.Empty;
            position = new Point(center.X - buffer.Width / 2, center.Y - buffer.Height / 2);
            Size size = buffer.Size;
            Blend blend = new Blend { Op = 0, Alpha = (byte)(opacity * 255 / 100), Format = 1 };
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref position, ref size, dc, ref origin, 0, ref blend, 2))
            {
                Hide();
                return;
            }
            if (!shown)
            {
                shown = SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0010 | 0x0001 | 0x0002 | 0x0040);
            }
        }

        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,int relation);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out BoundsRect rect);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window,int index);
        [StructLayout(LayoutKind.Sequential)] struct BoundsRect { public int left,top,right,bottom; }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int id);
        static int lastForegroundPid;
        static bool startPanel;

        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out BoundsRect rect);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref Point point);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)]
        static extern int GetClassName(IntPtr window,System.Text.StringBuilder name,int capacity);

        internal static bool CoversMonitor(string windowClass,Rectangle client,Rectangle monitor)
        {
            if(windowClass=="Progman" || windowClass=="WorkerW" || windowClass=="Shell_TrayWnd" ||
                windowClass=="Shell_SecondaryTrayWnd") return false;
            // Borderless games can be a pixel short to avoid exclusive presentation.
            monitor.Inflate(-1,-1);
            return client.Contains(monitor);
        }

        internal static bool FullScreenActive()
        {
            int state;
            if(SHQueryUserNotificationState(out state)==0 && state==3) return true; // exclusive Direct3D
            IntPtr window=GetForegroundWindow();
            BoundsRect b;
            Point origin=Point.Empty;
            if(window==IntPtr.Zero || !IsWindowVisible(window) || !GetClientRect(window,out b) ||
                !ClientToScreen(window,ref origin)) return false;
            var name=new System.Text.StringBuilder(128);
            if(GetClassName(window,name,name.Capacity)==0) return false;
            Rectangle client=new Rectangle(origin.X,origin.Y,b.right,b.bottom);
            return CoversMonitor(name.ToString(),client,Screen.FromHandle(window).Bounds);
        }

        internal static bool IsStartHost(string name)
        {
            return name=="StartMenuExperienceHost" || name=="SearchHost" || name=="SearchApp";
        }

        internal static bool OverStartPanel(Point pointer)
        {
            IntPtr window=GetForegroundWindow();
            int pid;
            if(window==IntPtr.Zero || GetWindowThreadProcessId(window,out pid)==0) return false;
            if(pid!=lastForegroundPid)
            {
                lastForegroundPid=pid;
                startPanel=false;
                try
                {
                    using(var process=System.Diagnostics.Process.GetProcessById(pid))
                        startPanel=IsStartHost(process.ProcessName);
                }
                catch(ArgumentException) { }
                catch(InvalidOperationException) { }
                catch(Win32Exception) { }
            }
            BoundsRect b;
            return startPanel && GetWindowRect(window,out b) &&
                Rectangle.FromLTRB(b.left,b.top,b.right,b.bottom).Contains(pointer);
        }

        // Inspect only visible windows ahead of this layer. Ignore our other
        // click-through layers and transparent overlays.
        internal Rectangle CoveringWindow(Rectangle target)
        {
            if(!shown) return Rectangle.Empty;
            IntPtr h=Handle;
            for(int i=0;i<64;i++)
            {
                h=GetWindow(h,3);
                if(h==IntPtr.Zero) break;
                if(!IsWindowVisible(h) || (GetWindowLong(h,-20)&0x20)!=0) continue;
                BoundsRect b;
                if(!GetWindowRect(h,out b)) continue;
                Rectangle bounds=Rectangle.FromLTRB(b.left,b.top,b.right,b.bottom);
                if(bounds.IntersectsWith(target)) return bounds;
            }
            return Rectangle.Empty;
        }

        internal void Raise()
        {
            // Reassert topmost without stealing activation, focus or pointer events.
            if (shown) SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0010|0x0001|0x0002);
        }

        internal void Move(Point center)
        {
            if (!shown) return;
            Point next = new Point(center.X - buffer.Width / 2, center.Y - buffer.Height / 2);
            if (next == position) return;
            position = next;
            SetWindowPos(Handle, IntPtr.Zero, next.X, next.Y, 0, 0, MoveOnly);
        }

        internal void Hide()
        {
            if (shown) ShowWindow(Handle, 0);
            shown = false;
        }

        private void ReleaseSurface()
        {
            if (graphics != null) graphics.Dispose();
            if (buffer != null) buffer.Dispose();
            if (dib != IntPtr.Zero)
            {
                SelectObject(dc, old);
                DeleteObject(dib);
            }
            graphics = null; buffer = null; dib = IntPtr.Zero;
        }

        public void Dispose()
        {
            Hide();
            ReleaseSurface();
            if (dc != IntPtr.Zero) DeleteDC(dc);
            dc = IntPtr.Zero;
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend { internal byte Op, Flags, Alpha, Format; }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader
        {
            internal uint Size;
            internal int Width, Height;
            internal ushort Planes, BitCount;
            internal uint Compression, ImageSize;
            internal int Xppm, Yppm;
            internal uint Used, Important;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dst, ref Point loc, ref Size size,
            IntPtr source, ref Point src, uint key, ref Blend blend, uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int how);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr CreateCompatibleDC(IntPtr target);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header,
            uint colorUse, out IntPtr bits, IntPtr section, uint offset);
    }

    // Raw input is read-only. Only mouse buttons and wheel direction are used.
    // No hooks, keyboard registration, input injection, capture or event storage.
    internal sealed class MouseSource : NativeWindow, IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Device { internal ushort Page, Usage; internal uint Flags; internal IntPtr Target; }
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices(ref Device device, uint count, uint size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr packet, uint command, IntPtr data, ref uint size, uint header);

        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point pt);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point pt, uint mode);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int virtualButton);

        readonly uint headerSize = (uint)(8 + 2 * IntPtr.Size);
        readonly IntPtr input = Marshal.AllocHGlobal(96);
        bool active;
        internal Action<int, int, Point> OnButtons;
        internal Action RestoreCursor;
        internal bool Registered { get { return active; } }

        internal MouseSource()
        {
            CreateParams p = new CreateParams();
            p.Parent = new IntPtr(-3); // HWND_MESSAGE
            p.Caption = "Ditto Mouse";
            CreateHandle(p);
            Listen(true);
        }

        internal void Listen(bool enabled)
        {
            if (enabled == active) return;
            Device device = new Device { Page = 1, Usage = 2, Flags = enabled ? 0x100u : 1u,
                Target = enabled ? Handle : IntPtr.Zero };
            if (RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf(typeof(Device)))) active = enabled;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312 && m.WParam.ToInt32() == CursorMode.HotkeyId && RestoreCursor != null)
            {
                RestoreCursor();
                return;
            }
            if (m.Msg == 0xff && active && OnButtons != null)
            {
                uint size = 96;
                uint read = GetRawInputData(m.LParam, 0x10000003, input, ref size, headerSize);
                if (read <= 96 && read >= headerSize + 8 && Marshal.ReadInt32(input) == 0)
                {
                    int offset = (int)headerSize + 4;
                    int flags = (ushort)Marshal.ReadInt16(input, offset);
                    Point location;
                    if ((flags & 0xc1f) != 0 && GetCursorPos(out location))
                        OnButtons(flags, Marshal.ReadInt16(input, offset + 2), location);
                }
            }
            base.WndProc(ref m);
        }

        // Editors may temporarily hide or clear the cursor while typing.
        // This does not invalidate its position or suspend the pet.
        internal static bool Position(out Point pt) { return GetCursorPos(out pt); }
        internal static bool LeftHeld()
        {
            return (GetAsyncKeyState(1) & 0x8000) != 0;
        }

        internal static int MouseButtons()
        {
            return (LeftHeld() ? 1 : 0) | ((GetAsyncKeyState(2) & 0x8000) != 0 ? 4 : 0) |
                ((GetAsyncKeyState(4) & 0x8000) != 0 ? 16 : 0);
        }

        internal static double MonitorScale(Point location)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorFromPoint(location, 2), 0, out x, out y) == 0)
                    return Math.Max(1, Math.Min(4, x / 96.0));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return 1;
        }

        public void Dispose()
        {
            Listen(false);
            OnButtons = null;
            RestoreCursor = null;
            if (Handle != IntPtr.Zero) DestroyHandle();
            Marshal.FreeHGlobal(input);
        }
    }
}
