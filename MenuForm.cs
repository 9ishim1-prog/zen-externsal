using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ZenExternal.Native;
using ZenExternal.Overlay;

namespace ZenExternal.Ui
{
    /// <summary>
    /// The interactive settings window. Owns the overlay, the hotkeys and the
    /// config file. Everything it edits lives on <see cref="Settings"/>, which
    /// the overlay reads live.
    /// </summary>
    public sealed class MenuForm : Form
    {
        private const int HeaderH = 54;
        private const int SidebarW = 190;
        private const int WinW = 900;
        private const int WinH = 600;

        private static readonly string[] KeyNames = { "Mouse 5", "Mouse 4", "Right mouse", "Left alt", "Left shift", "Left ctrl", "C" };
        private static readonly int[] KeyCodes = { 0x06, 0x05, 0x02, 0xA4, 0xA0, 0xA2, 0x43 };

        private OverlayForm _overlay;

        private Panel _content;
        private Panel _pageVisuals;
        private Panel _pageAim;
        private Panel _pageConfig;

        private ZenNavItem _navVisuals;
        private ZenNavItem _navAim;
        private ZenNavItem _navConfig;

        private ZenToggle _espToggle;
        private ZenToggle _aimToggle;
        private ZenToggle _silentToggle;

        private ZenSlider _maxDistance;
        private ZenSlider _boxFill;
        private ZenSlider _feetOffset;
        private ZenSlider _fov;
        private ZenSlider _smooth;
        private ZenDropdown _target;
        private ZenDropdown _aimKey;
        private ZenSwatch _espColor;
        private ZenSwatch _aimColor;

        private Label _sidebarStatus;
        private Label _sessionInfo;

        private readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer();
        private readonly Dictionary<int, bool> _keys = new Dictionary<int, bool>();

        private bool _closeHover;

        public MenuForm()
        {
            Settings.Load();

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(WinW, WinH);
            BackColor = Theme.Bg;
            Text = "ZEN EXTERNAL";
            KeyPreview = true;
            DoubleBuffered = true;

            Theme.EnableDrag(this, this);

            _content = new Panel();
            _content.SetBounds(SidebarW, HeaderH, WinW - SidebarW, WinH - HeaderH);
            _content.BackColor = Theme.Bg;
            Controls.Add(_content);

            BuildSidebar();
            BuildVisuals();
            BuildAim();
            BuildConfig();

            ShowPage(0);

            _tick.Interval = 15;
            _tick.Tick += delegate { OnTick(); };
            _tick.Start();
        }

        private Rectangle CloseRect
        {
            get { return new Rectangle(WinW - 40, 12, 26, 26); }
        }

        // ------------------------------------------------------------------ build

        private void BuildSidebar()
        {
            var bar = new Panel();
            bar.SetBounds(0, HeaderH, SidebarW, WinH - HeaderH);
            bar.BackColor = Theme.Panel;
            Controls.Add(bar);

            var label = new Label();
            label.AutoSize = true;
            label.BackColor = Theme.Panel;
            label.ForeColor = Theme.TextFaint;
            label.Font = Theme.Small;
            label.Text = "NAVIGATION";
            label.Location = new Point(24, 22);
            bar.Controls.Add(label);

            _navVisuals = Nav(bar, "VISUALS", 52, 0);
            _navAim = Nav(bar, "AIM", 100, 1);
            _navConfig = Nav(bar, "CONFIG", 148, 2);

            var line = new Panel();
            line.SetBounds(20, WinH - HeaderH - 108, SidebarW - 40, 1);
            line.BackColor = Theme.Stroke;
            bar.Controls.Add(line);

            _sidebarStatus = new Label();
            _sidebarStatus.AutoSize = false;
            _sidebarStatus.SetBounds(24, WinH - HeaderH - 96, SidebarW - 40, 84);
            _sidebarStatus.BackColor = Theme.Panel;
            _sidebarStatus.ForeColor = Theme.TextFaint;
            _sidebarStatus.Font = Theme.Mono;
            _sidebarStatus.Text = "connecting...";
            bar.Controls.Add(_sidebarStatus);
        }

        private ZenNavItem Nav(Panel host, string text, int y, int index)
        {
            var item = new ZenNavItem();
            item.Text = text;
            item.SetBounds(8, y, SidebarW - 16, 42);
            item.Click += delegate { ShowPage(index); };
            host.Controls.Add(item);
            return item;
        }

        private Panel NewPage()
        {
            var page = new Panel();
            page.SetBounds(0, 0, _content.Width, _content.Height);
            page.BackColor = Theme.Bg;
            _content.Controls.Add(page);
            return page;
        }

        private void BuildVisuals()
        {
            _pageVisuals = NewPage();

            var esp = Card(_pageVisuals, "ESP", 20, 18, 320, 342);
            _espToggle = Toggle(esp, "Master switch", 14, 44, 292, Settings.EspEnabled, delegate (bool v) { Settings.EspEnabled = v; });
            Toggle(esp, "Player box", 14, 80, 292, Settings.DrawBox, delegate (bool v) { Settings.DrawBox = v; });
            Toggle(esp, "Skeleton", 14, 116, 292, Settings.DrawSkeleton, delegate (bool v) { Settings.DrawSkeleton = v; });
            Toggle(esp, "Snapline", 14, 152, 292, Settings.DrawSnapline, delegate (bool v) { Settings.DrawSnapline = v; });
            Toggle(esp, "Head dot", 14, 188, 292, Settings.DrawHeadDot, delegate (bool v) { Settings.DrawHeadDot = v; });
            Toggle(esp, "FOV circle", 14, 224, 292, Settings.DrawFovCircle, delegate (bool v) { Settings.DrawFovCircle = v; });

            var info = Card(_pageVisuals, "OVERLAY", 360, 18, 330, 396);
            Toggle(info, "Name", 14, 44, 300, Settings.DrawName, delegate (bool v) { Settings.DrawName = v; });
            Toggle(info, "Health bar", 14, 80, 300, Settings.DrawHealth, delegate (bool v) { Settings.DrawHealth = v; });
            Toggle(info, "Distance", 14, 116, 300, Settings.DrawDistance, delegate (bool v) { Settings.DrawDistance = v; });

            _espColor = Swatch(info, "ESP colour", 14, 158, 300,
                Color.FromArgb(Settings.ColorR, Settings.ColorG, Settings.ColorB),
                delegate (Color c) { Settings.ColorR = c.R; Settings.ColorG = c.G; Settings.ColorB = c.B; });

            _maxDistance = Slider(info, "Max distance", 14, 206, 300, 50, 3000, 10, "m", Settings.MaxDistance,
                delegate (float v) { Settings.MaxDistance = v; });
            _boxFill = Slider(info, "Box fill", 14, 258, 300, 0.20f, 0.80f, 0.01f, "", Settings.BoxFill,
                delegate (float v) { Settings.BoxFill = v; });
            _feetOffset = Slider(info, "Feet offset", 14, 310, 300, 0f, 6f, 0.1f, "", Settings.FeetOffset,
                delegate (float v) { Settings.FeetOffset = v; });
        }

        private void BuildAim()
        {
            _pageAim = NewPage();

            var aim = Card(_pageAim, "AIMBOT", 20, 18, 320, 286);
            _aimToggle = Toggle(aim, "Aimbot", 14, 44, 292, Settings.AimbotEnabled, delegate (bool v) { Settings.AimbotEnabled = v; });
            _fov = Slider(aim, "Field of view", 14, 82, 292, 20, 800, 5, "px", Settings.AimFov,
                delegate (float v) { Settings.AimFov = v; });
            _smooth = Slider(aim, "Smoothing", 14, 134, 292, 1, 20, 0.1f, "x", Settings.AimSmooth,
                delegate (float v) { Settings.AimSmooth = v; });
            _aimKey = Dropdown(aim, "Aim key", 14, 194, 292, KeyNames, KeyIndex(), delegate (int i) { Settings.AimKey = KeyCodes[i]; });

            var silent = Card(_pageAim, "SILENT AIM", 360, 18, 330, 246);
            _silentToggle = Toggle(silent, "Silent aim", 14, 44, 300, Settings.SilentAimEnabled, delegate (bool v) { Settings.SilentAimEnabled = v; });
            Toggle(silent, "Write render copies", 14, 80, 300, Settings.SilentWriteRenderCopies,
                delegate (bool v) { Settings.SilentWriteRenderCopies = v; });
            _target = Dropdown(silent, "Target bone", 14, 120, 300, new[] { "Head", "Body" },
                Settings.AimTargetHead ? 0 : 1, delegate (int i) { Settings.AimTargetHead = i == 0; });
            _aimColor = Swatch(silent, "Aim colour", 14, 178, 300,
                Color.FromArgb(Settings.AimColorR, Settings.AimColorG, Settings.AimColorB),
                delegate (Color c) { Settings.AimColorR = c.R; Settings.AimColorG = c.G; Settings.AimColorB = c.B; });

            var notes = Card(_pageAim, "NOTES", 20, 322, 670, 118);
            Caption(notes, "hold the aim key to snap - the target must be inside the FOV circle", 14, 44, Theme.TextDim);
            Caption(notes, "silent aim rotates the engine camera; your crosshair never moves", 14, 66, Theme.TextDim);
            Caption(notes, "smoothing 1 is instant, higher values ease the mouse in", 14, 88, Theme.TextDim);
        }

        private void BuildConfig()
        {
            _pageConfig = NewPage();

            var keys = Card(_pageConfig, "KEYBINDS", 20, 18, 320, 300);
            KeyRow(keys, "menu", "INSERT", 44);
            KeyRow(keys, "esp", "F1", 74);
            KeyRow(keys, "aimbot", "F2", 104);
            KeyRow(keys, "silent aim", "F3", 134);
            KeyRow(keys, "hold to aim", "MOUSE 5", 164);
            KeyRow(keys, "exit", "END", 194);
            Caption(keys, "hotkeys work while the game is focused", 14, 240, Theme.TextFaint);
            Caption(keys, "the menu itself stays clickable", 14, 260, Theme.TextFaint);

            var session = Card(_pageConfig, "SESSION", 360, 18, 330, 250);
            _sessionInfo = new Label();
            _sessionInfo.AutoSize = false;
            _sessionInfo.SetBounds(14, 44, 302, 44);
            _sessionInfo.BackColor = Theme.Panel;
            _sessionInfo.ForeColor = Theme.TextDim;
            _sessionInfo.Font = Theme.Mono;
            _sessionInfo.Text = "not attached";
            session.Controls.Add(_sessionInfo);

            var save = Button(session, "SAVE", 14, 96, 140, delegate { Settings.Save(); Flash("saved"); });
            var reload = Button(session, "RELOAD", 166, 96, 150, delegate { Settings.Load(); SyncUi(); Flash("reloaded"); });
            var reset = Button(session, "RESET", 14, 140, 140, delegate { Settings.ResetDefaults(); SyncUi(); Settings.Save(); Flash("defaults restored"); });
            var close = Button(session, "CLOSE", 166, 140, 150, delegate { Close(); });
            save.BackColor = Theme.Panel;
            reload.BackColor = Theme.Panel;
            reset.BackColor = Theme.Panel;
            close.BackColor = Theme.Panel;

            Caption(session, "config: %APPDATA%\\ZenExternal\\config.ini", 14, 190, Theme.TextFaint);

            var about = Card(_pageConfig, "ABOUT", 360, 286, 330, 150);
            Caption(about, "ZEN EXTERNAL", 14, 44, Theme.Text);
            Caption(about, "build 2.2.5", 14, 68, Theme.TextDim);
            Caption(about, "version-a6be0dc9d0dd480e", 14, 90, Theme.TextDim);
            Caption(about, "external - no injection, no driver", 14, 112, Theme.TextFaint);
        }

        private ZenCard Card(Panel page, string title, int x, int y, int w, int h)
        {
            var card = new ZenCard();
            card.Title = title;
            card.SetBounds(x, y, w, h);
            page.Controls.Add(card);
            return card;
        }

        private ZenToggle Toggle(ZenCard card, string label, int x, int y, int w, bool initial, Action<bool> set)
        {
            var toggle = new ZenToggle();
            toggle.Text = label;
            toggle.SetBounds(x, y, w, 34);
            toggle.CheckedChanged += delegate { set(toggle.Checked); };
            toggle.Checked = initial;
            card.Controls.Add(toggle);
            return toggle;
        }

        private ZenSlider Slider(ZenCard card, string label, int x, int y, int w, float min, float max, float step,
            string suffix, float initial, Action<float> set)
        {
            var slider = new ZenSlider();
            slider.Text = label;
            slider.Min = min;
            slider.Max = max;
            slider.Step = step;
            slider.Suffix = suffix;
            slider.SetBounds(x, y, w, 50);
            slider.ValueChanged += delegate { set(slider.Value); };
            slider.Value = initial;
            card.Controls.Add(slider);
            return slider;
        }

        private ZenDropdown Dropdown(ZenCard card, string label, int x, int y, int w, string[] items, int index, Action<int> set)
        {
            var dropdown = new ZenDropdown();
            dropdown.Text = label;
            dropdown.SetBounds(x, y, w, 52);
            dropdown.Items = items;
            dropdown.SelectedIndexChanged += delegate { set(dropdown.SelectedIndex); };
            dropdown.SelectedIndex = index;
            card.Controls.Add(dropdown);
            return dropdown;
        }

        private ZenSwatch Swatch(ZenCard card, string label, int x, int y, int w, Color initial, Action<Color> set)
        {
            var swatch = new ZenSwatch();
            swatch.Text = label;
            swatch.SetBounds(x, y, w, 40);
            swatch.ValueChanged += delegate { set(swatch.Value); };
            swatch.Value = initial;
            card.Controls.Add(swatch);
            return swatch;
        }

        private ZenButton Button(ZenCard card, string label, int x, int y, int w, Action click)
        {
            var button = new ZenButton();
            button.Text = label;
            button.SetBounds(x, y, w, 34);
            button.Click += delegate { click(); };
            card.Controls.Add(button);
            return button;
        }

        private Label Caption(Control host, string text, int x, int y, Color color)
        {
            var label = new Label();
            label.AutoSize = true;
            label.BackColor = Theme.Panel;
            label.ForeColor = color;
            label.Font = Theme.Body;
            label.Text = text;
            label.Location = new Point(x, y);
            host.Controls.Add(label);
            return label;
        }

        private void KeyRow(ZenCard card, string name, string key, int y)
        {
            var left = new Label();
            left.AutoSize = true;
            left.BackColor = Theme.Panel;
            left.ForeColor = Theme.TextDim;
            left.Font = Theme.Body;
            left.Text = name;
            left.Location = new Point(14, y);
            card.Controls.Add(left);

            var right = new Label();
            right.AutoSize = true;
            right.BackColor = Theme.Panel;
            right.ForeColor = Theme.AccentBright;
            right.Font = Theme.Mono;
            right.Text = key;
            right.Location = new Point(300 - 14 - (int)right.PreferredWidth, y);
            card.Controls.Add(right);

            right.BringToFront();
        }

        // ------------------------------------------------------------------ state

        private void ShowPage(int index)
        {
            _pageVisuals.Visible = index == 0;
            _pageAim.Visible = index == 1;
            _pageConfig.Visible = index == 2;

            Active(_navVisuals, index == 0);
            Active(_navAim, index == 1);
            Active(_navConfig, index == 2);
        }

        private static void Active(ZenNavItem item, bool on)
        {
            if (item.Active == on)
                return;
            item.Active = on;
            item.Invalidate();
        }

        private void SyncUi()
        {
            _espToggle.Checked = Settings.EspEnabled;
            _aimToggle.Checked = Settings.AimbotEnabled;
            _silentToggle.Checked = Settings.SilentAimEnabled;

            _maxDistance.Value = Settings.MaxDistance;
            _boxFill.Value = Settings.BoxFill;
            _feetOffset.Value = Settings.FeetOffset;
            _fov.Value = Settings.AimFov;
            _smooth.Value = Settings.AimSmooth;

            _target.SelectedIndex = Settings.AimTargetHead ? 0 : 1;
            _aimKey.SelectedIndex = KeyIndex();

            _espColor.Value = Color.FromArgb(Settings.ColorR, Settings.ColorG, Settings.ColorB);
            _espColor.Invalidate();
            _aimColor.Value = Color.FromArgb(Settings.AimColorR, Settings.AimColorG, Settings.AimColorB);
            _aimColor.Invalidate();
        }

        private static int KeyIndex()
        {
            for (var i = 0; i < KeyCodes.Length; i++)
            {
                if (KeyCodes[i] == Settings.AimKey)
                    return i;
            }

            return 0;
        }

        private void Flash(string text)
        {
            if (_sessionInfo == null)
                return;

            _sessionInfo.Text = text;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            _overlay = new OverlayForm();
            _overlay.Show();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _tick.Stop();
            Settings.Save();

            if (_overlay != null && !_overlay.IsDisposed)
                _overlay.Close();

            base.OnFormClosing(e);
        }

        private void OnTick()
        {
            PollHotkeys();

            if (_overlay == null || _overlay.IsDisposed)
                return;

            var hole = Visible && WindowState != FormWindowState.Minimized ? Bounds : Rectangle.Empty;
            _overlay.SetHole(hole);

            if (_overlay.GameAttached)
            {
                _sidebarStatus.Text = string.Format(
                    "attached\npid {0}\n{1} models\n{2:F0} fps\n{3}",
                    _overlay.GamePid, _overlay.EntityCount, _overlay.Fps,
                    string.IsNullOrEmpty(_overlay.GameName) ? "" : _overlay.GameName);

                if (_sessionInfo != null && !_sessionInfo.Text.StartsWith("attached", StringComparison.Ordinal))
                    _sessionInfo.Text = "attached   pid " + _overlay.GamePid;
            }
            else
            {
                _sidebarStatus.Text = "not attached\nwaiting for\nRobloxPlayerBeta.exe";

                if (_sessionInfo != null && !_sessionInfo.Text.StartsWith("not", StringComparison.Ordinal))
                    _sessionInfo.Text = "not attached";
            }
        }

        private void PollHotkeys()
        {
            Trigger(Settings.MenuKey, delegate { Visible = !Visible; });
            Trigger(Settings.EspKey, delegate
            {
                Settings.EspEnabled = !Settings.EspEnabled;
                _espToggle.Checked = Settings.EspEnabled;
            });
            Trigger(Settings.AimbotKey, delegate
            {
                Settings.AimbotEnabled = !Settings.AimbotEnabled;
                _aimToggle.Checked = Settings.AimbotEnabled;
            });
            Trigger(Settings.SilentKey, delegate
            {
                Settings.SilentAimEnabled = !Settings.SilentAimEnabled;
                _silentToggle.Checked = Settings.SilentAimEnabled;
            });
            Trigger(Settings.ExitKey, delegate { Close(); });
        }

        private void Trigger(int key, Action action)
        {
            var down = Win32.IsDown(key);
            bool wasDown;
            _keys.TryGetValue(key, out wasDown);

            if (down && !wasDown)
                action();

            _keys[key] = down;
        }

        // ------------------------------------------------------------------ paint

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Bg);

            Theme.Fill(g, Theme.Panel, new Rectangle(0, 0, WinW, HeaderH), 0);
            Theme.Fill(g, Theme.Accent, new Rectangle(0, HeaderH - 2, WinW, 2), 0);

            Theme.DrawText(g, "ZEN", Theme.H0, Theme.Accent, 22, 11);
            var zen = g.MeasureString("ZEN ", Theme.H0);
            Theme.DrawText(g, "EXTERNAL", Theme.H0, Theme.Text, 22 + (int)zen.Width, 11);

            Theme.DrawTextRight(g, "version-a6be0dc9d0dd480e", Theme.Mono, Theme.TextFaint, WinW - 56, 22);

            var close = CloseRect;
            Theme.Fill(g, _closeHover ? Theme.SurfaceHover : Theme.Panel, close, 5);
            using (var pen = new Pen(_closeHover ? Theme.Text : Theme.TextFaint, 1.4f))
            {
                g.DrawLine(pen, close.X + 7, close.Y + 7, close.Right - 7, close.Bottom - 7);
                g.DrawLine(pen, close.Right - 7, close.Y + 7, close.X + 7, close.Bottom - 7);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var hover = CloseRect.Contains(e.Location);
            if (hover != _closeHover)
            {
                _closeHover = hover;
                Invalidate(new Rectangle(0, 0, WinW, HeaderH));
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (CloseRect.Contains(e.Location))
            {
                Close();
                return;
            }

            base.OnMouseClick(e);
        }
    }
}
