using System;
using System.Drawing;
using System.Windows.Forms;

namespace ZenExternal.Ui
{
    /// <summary>Rounded settings group: surface fill, hairline border, section label.</summary>
    public sealed class ZenCard : Panel
    {
        public string Title = "";

        public ZenCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Bg;
            DoubleBuffered = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, Theme.Panel, rect, 10);
            Theme.Outline(g, Theme.Stroke, rect, 10);

            if (!string.IsNullOrEmpty(Title))
            {
                Theme.DrawText(g, Title.ToUpperInvariant(), Theme.Small, Theme.TextFaint, 14, 12);
                Theme.Fill(g, Theme.Accent, new Rectangle(14, 30, 20, 2), 1);
            }
        }
    }
}
