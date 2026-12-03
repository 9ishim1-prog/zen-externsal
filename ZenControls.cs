using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZenExternal.Ui
{
    /// <summary>Pill switch with a label on the left.</summary>
    public sealed class ZenToggle : Control
    {
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public ZenToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            Height = 34;
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value)
                    return;

                _checked = value;
                Invalidate();
                var handler = CheckedChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Theme.DrawText(g, Text, Theme.Body, _checked || _hover ? Theme.Text : Theme.TextDim, 0, 8);

            var track = new Rectangle(Width - 44, 7, 40, 20);
            var trackColor = _checked ? Theme.Accent : (_hover ? Theme.SurfaceHover : Theme.Surface);
            Theme.Fill(g, trackColor, track, 10);

            if (_checked && _hover)
                Theme.Fill(g, Theme.AccentBright, track, 10);

            var thumbX = _checked ? track.Right - 19 : track.X + 3;
            using (var brush = new SolidBrush(_checked ? Color.White : Theme.TextFaint))
                g.FillEllipse(brush, thumbX, track.Y + 3, 14, 14);
        }
    }

    /// <summary>Drag slider with a label, a value readout and snapping.</summary>
    public sealed class ZenSlider : Control
    {
        private float _min;
        private float _max;
        private float _step = 1f;
        private float _value;
        private string _suffix = "";
        private bool _dragging;
        private bool _hover;

        public event EventHandler ValueChanged;

        public ZenSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Panel;
            Height = 50;
            Cursor = Cursors.Hand;
        }

        public float Min { get { return _min; } set { _min = value; Invalidate(); } }
        public float Max { get { return _max; } set { _max = value; Invalidate(); } }
        public float Step { get { return _step; } set { _step = value <= 0f ? 1f : value; } }
        public string Suffix { get { return _suffix; } set { _suffix = value ?? ""; Invalidate(); } }

        public float Value
        {
            get { return _value; }
            set
            {
                var scaled = _step > 0f ? (float)Math.Round(value / _step) * _step : value;
                if (scaled < _min) scaled = _min;
                if (scaled > _max) scaled = _max;
                if (Math.Abs(scaled - _value) < 0.0001f)
                    return;

                _value = scaled;
                Invalidate();
                var handler = ValueChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        private int ThumbRadius { get { return 6; } }

        private Rectangle TrackRect
        {
            get { return new Rectangle(ThumbRadius, Height - 16, Width - ThumbRadius * 2, 4); }
        }

        private string ValueText
        {
            get
            {
                if (_step >= 1f)
                    return string.Format("{0:F0}{1}", _value, _suffix);
                if (_step >= 0.1f)
                    return string.Format("{0:F1}{1}", _value, _suffix);
                return string.Format("{0:F2}{1}", _value, _suffix);
            }
        }

        private void SetFromMouse(int x)
        {
            var track = TrackRect;
            var t = (float)(x - track.X) / Math.Max(1, track.Width);
            Value = _min + (float)Math.Max(0.0, Math.Min(1.0, t)) * (_max - _min);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                Capture = true;
                SetFromMouse(e.X);
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            _hover = true;
            if (_dragging)
                SetFromMouse(e.X);

            Invalidate();
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            Capture = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Theme.DrawText(g, Text, Theme.Body, _hover || _dragging ? Theme.Text : Theme.TextDim, 0, 4);
            Theme.DrawTextRight(g, ValueText, Theme.Mono, Theme.AccentBright, Width, 5);

            var track = TrackRect;
            Theme.Fill(g, Theme.Surface, track, 2);

            var span = _max - _min;
            var fraction = span <= 0f ? 0f : (_value - _min) / span;
            var filledWidth = (int)(track.Width * fraction);
            if (filledWidth > 0)
                Theme.Fill(g, Theme.Accent, new Rectangle(track.X, track.Y, filledWidth, track.Height), 2);

            var thumbX = track.X + filledWidth - ThumbRadius;
            var radius = _dragging || _hover ? ThumbRadius + 1 : ThumbRadius;

            using (var glow = new SolidBrush(Color.FromArgb(70, Theme.Accent)))
                g.FillEllipse(glow, thumbX - 4, track.Y + 2 - 4 - (radius - ThumbRadius), radius * 2 + 8, radius * 2 + 8);

            using (var brush = new SolidBrush(_dragging ? Theme.AccentBright : Theme.Accent))
                g.FillEllipse(brush, thumbX, track.Y + 2 - radius, radius * 2, radius * 2);

            using (var pen = new Pen(Color.FromArgb(200, 255, 255, 255), 1f))
                g.DrawEllipse(pen, thumbX, track.Y + 2 - radius, radius * 2, radius * 2);
        }
    }

    /// <summary>Label plus a dark field that opens a themed drop down list.</summary>
    public sealed class ZenDropdown : Control
    {
        private string[] _items = new string[0];
        private int _index;
        private bool _hover;

        public event EventHandler SelectedIndexChanged;

        public ZenDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Panel;
            Height = 52;
            Cursor = Cursors.Hand;
        }

        public string[] Items
        {
            get { return _items; }
            set { _items = value ?? new string[0]; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                if (value < 0 || value >= _items.Length || value == _index)
                    return;

                _index = value;
                Invalidate();
                var handler = SelectedIndexChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        public string SelectedItem
        {
            get { return _index >= 0 && _index < _items.Length ? _items[_index] : ""; }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            var menu = new ContextMenuStrip();
            menu.BackColor = Theme.Surface;
            menu.ForeColor = Theme.Text;
            menu.Font = Theme.Body;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.Padding = new Padding(0, 4, 0, 4);
            menu.Renderer = new ToolStripProfessionalRenderer(new ZenColorTable());

            for (var i = 0; i < _items.Length; i++)
            {
                var index = i;
                var text = (i == _index ? "  " + _items[i] : "  " + _items[i]);
                var item = new ToolStripMenuItem(text);
                item.ForeColor = i == _index ? Theme.AccentBright : Theme.Text;
                item.BackColor = Theme.Surface;
                item.Padding = new Padding(6, 2, 6, 2);
                item.Click += delegate { SelectedIndex = index; };
                menu.Items.Add(item);
            }

            menu.Show(this, new Point(0, Height - 8));
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Theme.DrawText(g, Text, Theme.Body, _hover ? Theme.Text : Theme.TextDim, 0, 3);

            var field = new Rectangle(0, 24, Width - 1, 26);
            Theme.Fill(g, _hover ? Theme.SurfaceHover : Theme.Surface, field, 6);
            Theme.Outline(g, _hover ? Theme.AccentDim : Theme.Stroke, field, 6);

            Theme.DrawText(g, SelectedItem, Theme.Body, Theme.Text, field.X + 9, field.Y + 4);

            var cx = field.Right - 13;
            var cy = field.Y + 12;
            using (var pen = new Pen(Theme.Accent, 1.4f))
            {
                g.DrawLine(pen, cx - 4, cy - 1, cx, cy + 3);
                g.DrawLine(pen, cx, cy + 3, cx + 4, cy - 1);
            }
        }
    }

    /// <summary>Flat purple button.</summary>
    public sealed class ZenButton : Control
    {
        private bool _hover;
        private bool _down;

        public ZenButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Panel;
            Height = 34;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _down = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            var color = _down ? Theme.AccentDim : (_hover ? Theme.AccentBright : Theme.Accent);
            Theme.Fill(g, color, rect, 8);

            var size = g.MeasureString(Text, Theme.BodyBold);
            Theme.DrawText(g, Text, Theme.BodyBold, Color.White,
                (int)((Width - size.Width) * 0.5f), (int)((Height - size.Height) * 0.5f));
        }
    }

    /// <summary>Colour chip that opens the standard colour picker.</summary>
    public sealed class ZenSwatch : Control
    {
        private Color _value = Color.White;
        private bool _hover;

        public event EventHandler ValueChanged;

        public ZenSwatch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Panel;
            Height = 40;
            Cursor = Cursors.Hand;
        }

        public Color Value
        {
            get { return _value; }
            set
            {
                _value = value;
                Invalidate();
            }
        }

        public void Raise()
        {
            var handler = ValueChanged;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            using (var dialog = new ColorDialog())
            {
                dialog.Color = _value;
                dialog.FullOpen = true;
                dialog.AnyColor = true;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    Value = dialog.Color;
                    Raise();
                }
            }

            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Theme.DrawText(g, Text, Theme.Body, _hover ? Theme.Text : Theme.TextDim, 0, 3);

            var chip = new Rectangle(0, 22, Width - 1, 16);
            Theme.Fill(g, _value, chip, 4);
            Theme.Outline(g, _hover ? Theme.Accent : Theme.Stroke, chip, 4);

            Theme.DrawTextRight(g, string.Format("#{0:X2}{1:X2}{2:X2}", _value.R, _value.G, _value.B),
                Theme.Mono, Theme.TextFaint, Width, 24);
        }
    }

    /// <summary>Sidebar navigation entry.</summary>
    public sealed class ZenNavItem : Control
    {
        private bool _hover;

        public ZenNavItem()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Panel;
            Height = 42;
            Cursor = Cursors.Hand;
        }

        public bool Active { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Active)
                Theme.Fill(g, Theme.AccentGhost, new Rectangle(8, 2, Width - 16, Height - 4), 7);
            else if (_hover)
                Theme.Fill(g, Theme.SurfaceHover, new Rectangle(8, 2, Width - 16, Height - 4), 7);

            if (Active)
                Theme.Fill(g, Theme.Accent, new Rectangle(8, 10, 3, Height - 20), 2);

            var color = Active ? Theme.Text : (_hover ? Theme.Text : Theme.TextDim);
            Theme.DrawText(g, Text, Active ? Theme.BodyBold : Theme.Body, color, 26, 11);
        }
    }

    /// <summary>Dark colour table so the drop downs match the rest of the UI.</summary>
    internal sealed class ZenColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color MenuBorder { get { return Theme.Stroke; } }
        public override Color MenuItemBorder { get { return Theme.AccentDim; } }
        public override Color MenuItemSelected { get { return Theme.AccentGhost; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.AccentGhost; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.AccentGhost; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color SeparatorDark { get { return Theme.Stroke; } }
        public override Color SeparatorLight { get { return Theme.Stroke; } }
    }

    internal static class Cue
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void Banner(TextBox box, string text)
        {
            try { SendMessage(box.Handle, EM_SETCUEBANNER, (IntPtr)1, text); }
            catch { }
        }
    }
}
