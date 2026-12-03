using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using ZenExternal.Features;
using ZenExternal.Game;
using ZenExternal.Native;

namespace ZenExternal.Overlay
{
    /// <summary>
    /// Full-screen, click-through painter. It owns the process handle, the
    /// entity snapshot and both aim loops. All of its settings are read live
    /// from <see cref="Settings"/>, which the menu writes.
    /// </summary>
    public sealed class OverlayForm : Form
    {
        private readonly Memory _mem = new Memory();
        private readonly Snapshot _snap;

        private Thread _worker;
        private Thread _silentWorker;
        private volatile bool _running = true;

        private Entity _target;
        private float _fps;
        private long _lastTopmost;
        private long _fpsStart;
        private int _frames;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private long _lastReposition;

        // screen-space rectangle the menu occupies, so ESP never paints over it
        private readonly object _holeLock = new object();
        private Rectangle _hole;

        public OverlayForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            DoubleBuffered = true;
            Text = "zen external";
            _snap = new Snapshot(_mem);
            SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint, true);
        }

        public bool GameAttached { get { return _mem.IsAttached; } }
        public int GamePid { get { return _mem.Pid; } }
        public int EntityCount { get { return _snap.Entities.Length; } }
        public float Fps { get { return _fps; } }
        public string GameName { get { return _snap.GameName; } }

        /// <summary>Called from the menu thread with the menu's screen bounds.</summary>
        public void SetHole(Rectangle screenRect)
        {
            lock (_holeLock)
                _hole = screenRect;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // painted from the render thread straight onto the layered surface
        }

        protected override void OnPaint(PaintEventArgs e)
        {
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Name = "overlay-render";
            _worker.Start();

            _silentWorker = new Thread(SilentLoop);
            _silentWorker.IsBackground = true;
            _silentWorker.Name = "silent-aim";
            _silentWorker.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _running = false;
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _mem.Dispose();

            base.Dispose(disposing);
        }

        private void WorkerLoop()
        {
            while (_running)
            {
                try
                {
                    if (!_mem.IsAttached)
                    {
                        _mem.Dispose();
                        if (!_mem.Attach())
                        {
                            Thread.Sleep(1000);
                            continue;
                        }
                    }

                    _snap.Refresh(_mem);

                    var active = IsGameForeground();
                    _target = null;

                    if (active && Settings.AimbotEnabled && Win32.IsDown(Settings.AimKey))
                    {
                        _target = _snap.BestTarget(Settings.AimFov, Settings.AimTargetHead);
                        Aim.MoveMouse(_snap, _target);
                    }
                    else if (active && Settings.SilentAimEnabled)
                    {
                        _target = _snap.BestTarget(Settings.AimFov, Settings.AimTargetHead);
                    }

                    Render(active);

                    if (_clock.ElapsedMilliseconds - _lastTopmost > 1000)
                    {
                        Win32.SetWindowPos(Handle, Win32.HWND_TOPMOST, 0, 0, 0, 0,
                            Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE);
                        _lastTopmost = _clock.ElapsedMilliseconds;
                    }
                }
                catch
                {
                    Thread.Sleep(250);
                }

                Thread.Sleep(1);
            }
        }

        /// <summary>
        /// Silent aim runs in its own tight loop so the camera write lands as
        /// close to the engine's shot trace as possible.
        /// </summary>
        private void SilentLoop()
        {
            while (_running)
            {
                try
                {
                    if (Settings.SilentAimEnabled
                        && _mem.IsAttached
                        && _mem.Window != IntPtr.Zero
                        && Win32.GetForegroundWindow() == _mem.Window
                        && Win32.IsDown(Settings.AimKey))
                    {
                        var target = _snap.BestTarget(Settings.AimFov, Settings.AimTargetHead);
                        if (target != null && target.Health > 0f)
                        {
                            Aim.WriteLookAt(_mem, _snap.Camera, _snap.CameraPosition, _snap.AimPoint(target),
                                Settings.SilentWriteRenderCopies);
                        }
                    }
                }
                catch
                {
                    Thread.Sleep(50);
                }

                Thread.Sleep(1);
            }
        }

        private Rectangle HoleRelative()
        {
            Rectangle hole;
            lock (_holeLock)
                hole = _hole;

            if (hole.Width <= 0 || hole.Height <= 0)
                return Rectangle.Empty;

            return new Rectangle(hole.X - Bounds.X, hole.Y - Bounds.Y, hole.Width, hole.Height);
        }

        private void Render(bool active)
        {
            if (!Win32.IsWindow(_mem.Window) || Win32.IsIconic(_mem.Window))
                active = false;

            var offset = PointF.Empty;

            if (active)
            {
                Win32.RECT client;
                if (!Win32.GetClientRect(_mem.Window, out client) || client.Width <= 0 || client.Height <= 0)
                {
                    active = false;
                }
                else
                {
                    var origin = new Win32.POINT();
                    origin.X = client.Left;
                    origin.Y = client.Top;
                    if (!Win32.ClientToScreen(_mem.Window, ref origin))
                    {
                        active = false;
                    }
                    else
                    {
                        offset = new PointF(origin.X - Bounds.X, origin.Y - Bounds.Y);
                    }
                }
            }

            if (_clock.ElapsedMilliseconds - _lastReposition > 2000)
            {
                var screen = SystemInformation.VirtualScreen;
                if (Bounds != screen)
                    Bounds = screen;
                _lastReposition = _clock.ElapsedMilliseconds;
            }

            using (var g = Graphics.FromHwnd(Handle))
            {
                g.Clear(BackColor);

                var hole = HoleRelative();
                if (hole.Width > 0 && hole.Height > 0)
                    g.SetClip(hole, CombineMode.Exclude);

                EspRenderer.Draw(g, _snap, active ? _target : null, offset, _fps, _mem.Pid, active);
                g.ResetClip();
            }

            _frames++;
            if (_clock.ElapsedMilliseconds - _fpsStart > 500)
            {
                _fps = _frames * 1000f / (_clock.ElapsedMilliseconds - _fpsStart);
                _frames = 0;
                _fpsStart = _clock.ElapsedMilliseconds;
            }
        }

        private bool IsGameForeground()
        {
            var fg = Win32.GetForegroundWindow();
            return fg != IntPtr.Zero && fg == _mem.Window;
        }
    }
}
