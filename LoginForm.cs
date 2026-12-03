using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZenExternal.Ui
{
    /// <summary>ZEN EXTERNAL login screen. Purple on black, draggable, no chrome.</summary>
    public sealed class LoginForm : Form
    {
        private readonly TextBox _user = new TextBox();
        private readonly TextBox _pass = new TextBox();
        private readonly ZenButton _login = new ZenButton();
        private readonly System.Windows.Forms.Timer _cooldown = new System.Windows.Forms.Timer();

        private int _fails;
        private bool _locked;
        private string _error = "";
        private bool _closeHover;

        private Rectangle CloseRect
        {
            get { return new Rectangle(ClientSize.Width - 40, 10, 26, 26); }
        }

        public LoginForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(404, 470);
            BackColor = Theme.Bg;
            Text = "ZEN EXTERNAL";
            ShowInTaskbar = true;
            KeyPreview = true;

            Theme.EnableDrag(this, this);

            Field(_user, 142, false);
            Field(_pass, 208, true);

            _login.Text = "LOGIN";
            _login.SetBounds(30, 286, 344, 40);
            _login.Click += delegate { TryLogin(); };

            _cooldown.Interval = 4000;
            _cooldown.Tick += delegate
            {
                _locked = false;
                _cooldown.Stop();
                _login.Enabled = true;
                _error = "";
                Invalidate();
            };

            Controls.Add(_user);
            Controls.Add(_pass);
            Controls.Add(_login);
        }

        private void Field(TextBox box, int top, bool password)
        {
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.Surface;
            box.ForeColor = Theme.Text;
            box.Font = Theme.Body;
            box.SetBounds(32, top, 340, 22);
            box.ShortcutsEnabled = true;

            if (password)
                box.UseSystemPasswordChar = true;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Cue.Banner(_user, "username");
            Cue.Banner(_pass, "password");
            _user.Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                TryLogin();
                return true;
            }

            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void TryLogin()
        {
            if (_locked)
                return;

            if (Auth.Check(_user.Text, _pass.Text))
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            _fails++;
            _error = _fails >= 3 ? "too many attempts, wait a moment" : "invalid credentials";
            _pass.Text = "";

            if (_fails >= 3)
            {
                _fails = 0;
                _locked = true;
                _login.Enabled = false;
                _cooldown.Start();
            }

            Invalidate();
            _pass.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);

            // soft purple haze behind the card
            using (var glow = new SolidBrush(Color.FromArgb(26, Theme.Accent)))
            {
                g.FillEllipse(glow, -90, -150, 420, 420);
                g.FillEllipse(glow, 190, 300, 380, 380);
            }

            using (var border = new Pen(Theme.Stroke, 1f))
                g.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

            Theme.Fill(g, Theme.Accent, new Rectangle(0, 0, ClientSize.Width, 3), 0);

            Theme.DrawText(g, "ZEN", Theme.H0, Theme.Accent, 28, 30);
            var zen = g.MeasureString("ZEN ", Theme.H0);
            Theme.DrawText(g, "EXTERNAL", Theme.H0, Theme.Text, 28 + (int)zen.Width, 30);
            Theme.DrawText(g, "authentication required", Theme.Small, Theme.TextFaint, 30, 70);

            using (var pen = new Pen(Theme.Stroke, 1f))
                g.DrawLine(pen, 30, 98, ClientSize.Width - 30, 98);

            Theme.DrawText(g, "USERNAME", Theme.Small, Theme.TextFaint, 30, 112);
            DrawField(g, new Rectangle(22, 132, 360, 40), _user.Focused);

            Theme.DrawText(g, "PASSWORD", Theme.Small, Theme.TextFaint, 30, 178);
            DrawField(g, new Rectangle(22, 198, 360, 40), _pass.Focused);

            if (_error.Length > 0)
                Theme.DrawText(g, _error, Theme.Small, Theme.Bad, 30, 248);

            Theme.DrawText(g, "press enter to continue", Theme.Small, Theme.TextFaint, 30, 342);

            using (var pen = new Pen(Theme.Stroke, 1f))
                g.DrawLine(pen, 30, 400, ClientSize.Width - 30, 400);

            Theme.DrawText(g, "zenishim", Theme.Mono, Theme.TextFaint, 30, 412);
            Theme.DrawTextRight(g, "version-a6be0dc9d0dd480e", Theme.Mono, Theme.TextFaint,
                ClientSize.Width - 30, 412);
            Theme.DrawText(g, "build 2.2.5", Theme.Mono, Color.FromArgb(70, 62, 82), 30, 428);

            var close = CloseRect;
            Theme.Fill(g, _closeHover ? Theme.SurfaceHover : Theme.Bg, close, 5);
            using (var pen = new Pen(_closeHover ? Theme.Text : Theme.TextFaint, 1.4f))
            {
                g.DrawLine(pen, close.X + 7, close.Y + 7, close.Right - 7, close.Bottom - 7);
                g.DrawLine(pen, close.Right - 7, close.Y + 7, close.X + 7, close.Bottom - 7);
            }
        }

        private void DrawField(Graphics g, Rectangle rect, bool focused)
        {
            Theme.Fill(g, Theme.Surface, rect, 8);
            Theme.Outline(g, focused ? Theme.Accent : Theme.Stroke, rect, 8);

            if (focused)
                Theme.Fill(g, Theme.Accent, new Rectangle(rect.X, rect.Y + 12, 2, rect.Height - 24), 1);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var hover = CloseRect.Contains(e.Location);
            if (hover != _closeHover)
            {
                _closeHover = hover;
                Invalidate();
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (CloseRect.Contains(e.Location))
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            base.OnMouseClick(e);
        }
    }
}
