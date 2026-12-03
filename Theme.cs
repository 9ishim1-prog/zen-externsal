using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Drawing.Text;

namespace ZenExternal.Ui
{
    /// <summary>Purple on black. One place for every colour, font and rounded rect.</summary>
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(9, 8, 12);
        public static readonly Color Panel = Color.FromArgb(16, 14, 21);
        public static readonly Color Surface = Color.FromArgb(25, 21, 32);
        public static readonly Color SurfaceHover = Color.FromArgb(33, 28, 42);
        public static readonly Color Stroke = Color.FromArgb(43, 36, 54);
        public static readonly Color Accent = Color.FromArgb(168, 85, 247);
        public static readonly Color AccentBright = Color.FromArgb(192, 122, 255);
        public static readonly Color AccentDim = Color.FromArgb(88, 44, 134);
        public static readonly Color AccentGhost = Color.FromArgb(38, 24, 52);
        public static readonly Color Text = Color.FromArgb(238, 234, 246);
        public static readonly Color TextDim = Color.FromArgb(138, 128, 154);
        public static readonly Color TextFaint = Color.FromArgb(96, 88, 110);
        public static readonly Color Good = Color.FromArgb(74, 222, 128);
        public static readonly Color Bad = Color.FromArgb(248, 113, 113);

        public static readonly Font H0 = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font H1 = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Body = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font BodyBold = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Small = new Font("Segoe UI", 8f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Mono = new Font("Consolas", 8.5f, FontStyle.Regular, GraphicsUnit.Point);

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            var d = radius * 2;
            if (d <= 0 || d > r.Height || d > r.Width)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Fill(Graphics g, Color color, Rectangle r, int radius)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Round(r, radius))
            using (var brush = new SolidBrush(color))
                g.FillPath(brush, path);
        }

        public static void Outline(Graphics g, Color color, Rectangle r, int radius)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Round(r, radius))
            using (var pen = new Pen(color, 1f))
                g.DrawPath(pen, path);
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, int x, int y)
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var brush = new SolidBrush(color))
                g.DrawString(text, font, brush, x, y);
        }

        public static void DrawTextRight(Graphics g, string text, Font font, Color color, int right, int y)
        {
            var size = g.MeasureString(text, font);
            DrawText(g, text, font, color, (int)(right - size.Width), y);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        /// <summary>Makes a borderless window draggable by its header strip.</summary>
        public static void EnableDrag(Form form, Control handle)
        {
            Point start = Point.Empty;
            var dragging = false;

            handle.MouseDown += delegate (object s, System.Windows.Forms.MouseEventArgs e)
            {
                if (e.Button != System.Windows.Forms.MouseButtons.Left)
                    return;

                dragging = true;
                start = e.Location;
                form.Capture = true;
            };

            handle.MouseMove += delegate (object s, System.Windows.Forms.MouseEventArgs e)
            {
                if (!dragging)
                    return;

                var delta = new Point(e.X - start.X, e.Y - start.Y);
                form.Location = new Point(form.Location.X + delta.X, form.Location.Y + delta.Y);
                form.Capture = false;
                form.Capture = true;
            };

            handle.MouseUp += delegate
            {
                dragging = false;
                form.Capture = false;
            };
        }
    }
}
