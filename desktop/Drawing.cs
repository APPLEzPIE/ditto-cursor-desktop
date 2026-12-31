using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Reflection;

namespace DittoDesktop
{
    internal sealed class Assets : IDisposable
    {
        readonly Dictionary<string, SoundPlayer> sounds = new Dictionary<string, SoundPlayer>();
        readonly List<Stream> keep = new List<Stream>();
        internal readonly Bitmap Previews, Toys;
        private Bitmap currentArt;
        private Stream strip;
        private int currentIndex = -1;
        internal readonly Icon TrayIcon;
        SoundPlayer current;

        private Stream Resource(string name)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (stream == null) throw new FileNotFoundException(name);
            keep.Add(stream);
            return stream;
        }

        internal Assets()
        {
            Previews = new Bitmap(Resource("previews.png"));
            Toys = new Bitmap(Resource("toys.png"));
            TrayIcon = new Icon(Resource("ditto.ico"), System.Windows.Forms.SystemInformation.SmallIconSize);
        }

        internal Bitmap Sprites(int index)
        {
            if (index != currentIndex)
            {
                if (currentArt != null) currentArt.Dispose();
                if (strip != null) strip.Dispose();
                strip = Assembly.GetExecutingAssembly().GetManifestResourceStream("form-" + index + ".png");
                currentArt = new Bitmap(strip);
                currentIndex = index;
            }
            return currentArt;
        }

        internal void LoadSound(string key)
        {
            if (sounds.ContainsKey(key)) return;
            SoundPlayer sound = new SoundPlayer(Resource(key + ".wav"));
            sound.Load();
            sounds.Add(key, sound);
        }

        internal void Play(string key)
        {
            try
            {
                LoadSound(key);
                current = sounds[key];
                current.Play();
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        }

        internal void Silence()
        {
            if (current != null) current.Stop();
            current = null;
        }

        public void Dispose()
        {
            Silence();
            foreach (SoundPlayer item in sounds.Values) item.Dispose();
            TrayIcon.Dispose();
            if (currentArt != null) currentArt.Dispose();
            if (strip != null) strip.Dispose();
            Previews.Dispose(); Toys.Dispose();
            foreach (Stream stream in keep) stream.Dispose();
        }
    }

    internal sealed class DesktopArt : IDisposable
    {
        readonly Assets resources;
        readonly Options prefs;
        readonly SpriteLayer pet = new SpriteLayer();
        readonly Rig character = new Rig();
        readonly Bitmap pixelRoll = new Bitmap(64,64);
        private int lastRest = -1;
        readonly SpriteLayer[] items = new SpriteLayer[4];
        readonly Point[] centers = new Point[4];
        readonly int[][] costumes = { new[] { 6, 8 }, new[] { 1, 5 }, new[] { 2, 3, 7 }, new[] { 4, 9, 10 } };
        readonly int[] next = new int[4];
        readonly bool[] touching = new bool[4];
        readonly long[] recover = new long[4];
        int lastTile = -1, lastSize, lastAlpha, lastAngle, lastToySize;
        Rectangle lastArea;

        internal DesktopArt(Assets assets, Options options)
        {
            resources = assets;
            prefs = options;
        }

        private bool excluded;
        internal bool SetCaptureHidden(bool hide)
        {
            if (excluded == hide) return true;
            if (!pet.ExcludeFromCapture(hide)) return false;
            excluded = hide;
            return true;
        }

        internal void UpdateItems(Point cursor, Rectangle area, double dpi, Motion motion, long now)
        {
            if (!prefs.Toys) { HideItems(); return; }
            int size = Math.Max(28, (int)Math.Round(34 * dpi));
            if (area != lastArea || size != lastToySize)
            {
                HideItems();
                lastArea = area;
                lastToySize = size;
                for (int i = 0; i < items.Length; i++)
                {
                    centers[i] = new Point(i % 2 == 0 ? area.Left + size : area.Right - size,
                        area.Top + area.Height * (i < 2 ? 1 : 3) / 4);
                    touching[i] = false;
                }
            }
            for (int i = 0; i < items.Length; i++)
            {
                if (now < recover[i]) continue;
                if (items[i] == null) items[i] = new SpriteLayer();
                int dx = cursor.X - centers[i].X, dy = cursor.Y - centers[i].Y;
                bool near = dx * dx + dy * dy < size * size / 3;
                if (near && !touching[i] && !motion.Down)
                {
                    int[] ids = costumes[i];
                    int id = ids[next[i]++ % ids.Length];
                    if (id == prefs.FormIndex) id = ids[next[i]++ % ids.Length];
                    motion.Choose(id, now);
                    recover[i] = now + 2400;
                    items[i].Hide();
                }
                else if (!items[i].Visible)
                {
                    Graphics g = items[i].Begin(size);
                    if(prefs.Style==2) PaperItems.Draw(g,size,i);
                    else g.DrawImage(resources.Toys, new Rectangle(0, 0, size, size), 32 * i, 0, 32, 32, GraphicsUnit.Pixel);
                    items[i].Present(centers[i], prefs.Opacity * 9 / 10);
                }
                touching[i] = near;
            }
        }

        private static void Spark(Graphics g, int x, int y, Brush brush, int k)
        {
            g.FillRectangle(brush, x-k, y-k*2, k, k*5);
            g.FillRectangle(brush, x-k*2, y, k*3, k);
        }

        internal Rectangle CoveringWindow(Rectangle target) { return pet.CoveringWindow(target); }

        internal void RaisePet() { pet.Raise(); }

        private Point DisplayPoint(Motion m)
        {
            return m.Docked ? m.DisplayCenter(pet.FootOffset()) : m.Center;
        }

        internal void Render(Motion m)
        {
            if (prefs.Sculpted)
            {
                // Continuous poses while moving; lower the redraw cadence only after settling.
                int tick=(int)(m.Time*18);
                if(m.AtRest && m.Animation==Pose.Idle && tick==lastRest && pet.Visible)
                {
                    pet.Move(DisplayPoint(m));
                    return;
                }
                lastRest=tick;
                int side3D=(int)Math.Ceiling(m.ScaleSize*(m.Animation==Pose.Drag || m.Dropping ? 5.2 : 2.5));
                Graphics page=pet.Begin(side3D);
                page.TranslateTransform(side3D/2,side3D/2);
                character.Sticker=prefs.Style==2;
                character.Draw(page,m,m.ScaleSize,prefs.Effects);
                pet.Present(DisplayPoint(m),Math.Max(1,(int)Math.Round(prefs.Opacity*m.Clearance)));
                return;
            }
            bool drag = m.Animation == Pose.Drag;
            bool spin = m.Animation == Pose.Spin;
            bool copy = m.Animation == Pose.Copy;
            int form=m.RenderForm;
            bool bipedNap=(form==1 || form==3 || form==4 || form==6 || form==7 || form==8) &&
                (m.Animation==Pose.Sleep || (m.Animation==Pose.Idle && m.Curl>.04));
            bool proceduralStep=form==10 || m.Signature>.01 || m.TapCarry>.01 || m.Prepare+m.Swat+m.Miss>.001 || (m.CanGallop && m.Run>.02 || m.FootPlant>0 && m.Walk>.02) &&
                (m.Animation==Pose.Left || m.Animation==Pose.Right || m.Animation==Pose.Idle);
            int row = 12 * m.RenderForm + (int)m.Animation;
            int tile = row * 24 + m.Frame;
            int angle = 0;
            int size = m.ScaleSize;
            int opacity=Math.Max(1,(int)Math.Round(prefs.Opacity*m.Clearance));
            bool gesture = m.Air>.01 || Math.Abs(m.Squish)>.01 || m.Animation==Pose.Idle &&
                Math.Abs(m.IdleLean)+Math.Abs(m.IdleHop)+Math.Abs(m.IdleStretch)+m.Yawn>.01;
            if (gesture) angle = 2;
            if (bipedNap) angle = 3;
            if (proceduralStep) angle = 4;
            if (!proceduralStep && !drag && !m.Dropping && !spin && !copy && !gesture && lastTile == tile && size == lastSize && opacity == lastAlpha && angle == lastAngle && pet.Visible)
            {
                pet.Move(DisplayPoint(m));
                return;
            }
            lastTile = tile; lastSize = size; lastAlpha = opacity; lastAngle = angle;
            int side = Math.Max(48, (int)Math.Ceiling(size * (drag ? 2.8 : 2.0)));
            Graphics g = pet.Begin(side);
            g.TranslateTransform(side / 2, side / 2);
            float scale = size / 36f;
            if (gesture && m.Tuck==0)
            {
                float height = (float)(1+.20*m.IdleStretch+m.Squish+.12*m.Yawn);
                g.TranslateTransform(0,(float)(-scale*(7*m.IdleHop+9*m.Air)));
                g.RotateTransform((float)(23*m.IdleLean));
                g.ScaleTransform(1f/(float)Math.Sqrt(height),height);
            }
            if (spin)
            {
                g.TranslateTransform(0,(float)(-scale*1.6*m.Tuck));
                g.RotateTransform((float)(360*m.Phase));
                g.ScaleTransform(1,(float)(1-.13*m.Tuck));
            }
            int half = (int)Math.Round(32 * scale);
            if (copy || drag || m.Dropping || bipedNap || proceduralStep)
            {
                // Quantize the procedural animation to the sprite grid.
                using(Graphics pixel=Graphics.FromImage(pixelRoll))
                {
                    pixel.Clear(Color.Transparent);
                    pixel.TranslateTransform(32,32);
                    character.Sticker=true;
                    character.Draw(pixel,m,36,prefs.Effects);
                }
                g.ResetTransform();
                g.TranslateTransform(side/2,side/2);
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(pixelRoll,-half,-half,2*half,2*half);
            }
            else g.DrawImage(resources.Sprites(m.RenderForm), new Rectangle(-half, -half, half*2, half*2),
                spin ? 0 : m.Frame * 64, spin ? 0 : (int)m.Animation * 64, 64, 64, GraphicsUnit.Pixel);
            if (prefs.Effects && (m.Animation == Pose.Left || m.Animation == Pose.Right ||
                m.Animation == Pose.Morph || m.Animation == Pose.Tap))
            {
                int dir = m.Animation == Pose.Left ? 1 : -1;
                int unit = Math.Max(1, (int)Math.Round(scale));
                for (int n = 0; n < 3; n++)
                {
                    double phase = ((m.Frame + n*8) % 24) / 24.0;
                    double theta = phase * 2.0 * Math.PI;
                    int a = (int)(scale * (m.Animation == Pose.Morph ? Math.Cos(theta)*27 : dir*(21+phase*10)));
                    int b = (int)(scale * Math.Sin(theta) * (m.Animation == Pose.Morph ? 25 : 10));
                    Spark(g, a, b, n == 0 ? Brushes.Gold : n == 1 ? Brushes.Plum : Brushes.LightSkyBlue, unit);
                }
            }
            pet.Present(DisplayPoint(m), opacity);
        }

        private void HideItems()
        {
            foreach (SpriteLayer item in items) if (item != null) item.Hide();
        }

        internal void Hide()
        {
            pet.Hide(); HideItems();
        }

        public void Dispose()
        {
            pixelRoll.Dispose();
            character.Dispose();
            foreach (SpriteLayer item in items) if (item != null) item.Dispose();
            pet.Dispose();
        }
    }
}
