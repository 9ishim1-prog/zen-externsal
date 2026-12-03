using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ZenExternal.Game;
using ZenExternal.M;

namespace ZenExternal.Features
{
    public static class EspRenderer
    {
        private static readonly Font NameFont = new Font("Consolas", 9f, FontStyle.Bold, GraphicsUnit.Point);
        private static readonly Font SmallFont = new Font("Consolas", 8f, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font WmTitle = new Font("Consolas", 11f, FontStyle.Bold, GraphicsUnit.Point);
        private static readonly Font WmSmall = new Font("Consolas", 8f, FontStyle.Regular, GraphicsUnit.Point);

        // bone -> parent links for R15 and R6 rigs
        private static readonly string[][] Links =
        {
            new[] { "Head", "UpperTorso" },
            new[] { "UpperTorso", "LowerTorso" },
            new[] { "UpperTorso", "LeftUpperArm" },
            new[] { "LeftUpperArm", "LeftLowerArm" },
            new[] { "LeftLowerArm", "LeftHand" },
            new[] { "UpperTorso", "RightUpperArm" },
            new[] { "RightUpperArm", "RightLowerArm" },
            new[] { "RightLowerArm", "RightHand" },
            new[] { "LowerTorso", "LeftUpperLeg" },
            new[] { "LeftUpperLeg", "LeftLowerLeg" },
            new[] { "LeftLowerLeg", "LeftFoot" },
            new[] { "LowerTorso", "RightUpperLeg" },
            new[] { "RightUpperLeg", "RightLowerLeg" },
            new[] { "RightLowerLeg", "RightFoot" },
            new[] { "Head", "Torso" },
            new[] { "Torso", "LeftUpperArm" },
            new[] { "Torso", "RightUpperArm" },
            new[] { "Torso", "LeftUpperLeg" },
            new[] { "Torso", "RightUpperLeg" },
        };

        public static void Draw(Graphics g, Snapshot snap, Entity target, PointF offset, float fps, int attachedPid, bool gameActive)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            if (gameActive && Settings.EspEnabled)
                DrawEntities(g, snap, target, offset);

            if (gameActive && Settings.DrawFovCircle && (Settings.AimbotEnabled || Settings.SilentAimEnabled))
                DrawFov(g, snap, offset);

            if (gameActive)
                DrawWatermark(g, snap, fps, attachedPid);
        }

        private static void DrawEntities(Graphics g, Snapshot snap, Entity target, PointF offset)
        {
            var color = Color.FromArgb(Settings.ColorR, Settings.ColorG, Settings.ColorB);
            var aimColor = Color.FromArgb(Settings.AimColorR, Settings.AimColorG, Settings.AimColorB);

            using (var boxPen = new Pen(color, 1.2f))
            using (var shadowPen = new Pen(Color.FromArgb(120, 10, 10, 10), 1.2f))
            using (var aimPen = new Pen(aimColor, 1.4f))
            using (var linePen = new Pen(Color.FromArgb(170, color), 1f))
            using (var bonePen = new Pen(Color.FromArgb(150, color), 1.1f))
            {
                foreach (var entity in snap.Entities)
                {
                    if (entity.IsLocal || entity.Health <= 0f)
                        continue;

                    if (entity.Distance > Settings.MaxDistance)
                        continue;

                    var headTop = new Vector3(
                        entity.HeadPosition.X,
                        entity.HeadPosition.Y + entity.HeadSizeY * 0.5f + 0.15f,
                        entity.HeadPosition.Z);

                    var feet = new Vector3(
                        entity.RootPosition.X,
                        entity.RootPosition.Y - Settings.FeetOffset,
                        entity.RootPosition.Z);

                    Vector2 headScreen, feetScreen;
                    if (!W2S.WorldToScreen(snap.ViewMatrix, headTop, snap.Dimensions, out headScreen))
                        continue;

                    if (!W2S.WorldToScreen(snap.ViewMatrix, feet, snap.Dimensions, out feetScreen))
                        continue;

                    var height = feetScreen.Y - headScreen.Y;
                    if (height < 6f || height > snap.Dimensions.Y * 2.5f)
                        continue;

                    var width = height * Settings.BoxFill;
                    var centerX = (headScreen.X + feetScreen.X) * 0.5f;
                    var left = centerX - width * 0.5f;
                    var top = headScreen.Y;

                    if (left + width < -64 || left > snap.Dimensions.X + 64)
                        continue;

                    var isTarget = target != null && target.Model == entity.Model;
                    var pen = isTarget ? aimPen : boxPen;

                    var rect = new RectangleF(left + offset.X, top + offset.Y, width, height);

                    if (Settings.DrawBox)
                    {
                        g.DrawRectangle(shadowPen, rect.X + 1, rect.Y + 1, rect.Width, rect.Height);
                        g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                    }

                    if (isTarget)
                    {
                        var corner = Math.Max(width * 0.22f, 4f);
                        DrawCorners(g, aimPen, rect, corner);
                    }

                    if (Settings.DrawHealth)
                        DrawHealthBar(g, rect, entity.Health, Math.Max(entity.MaxHealth, 1f));

                    if (Settings.DrawHeadDot)
                    {
                        var radius = F.Clamp(height * 0.05f, 1.5f, 5f);
                        g.FillEllipse(pen.Brush,
                            headScreen.X + offset.X - radius,
                            headScreen.Y + offset.Y - radius,
                            radius * 2f, radius * 2f);
                    }

                    if (Settings.DrawSkeleton)
                        DrawSkeleton(g, snap, entity, bonePen, offset);

                    if (Settings.DrawName)
                    {
                        var label = entity.DisplayName ?? entity.Name ?? "";
                        if (label.Length > 0)
                        {
                            var size = g.MeasureString(label, NameFont);
                            DrawShadowedText(g, label, NameFont, color,
                                centerX + offset.X - size.Width * 0.5f, top + offset.Y - size.Height - 2f);
                        }
                    }

                    if (Settings.DrawDistance)
                    {
                        var label = string.Format("{0}m", (int)Math.Round(entity.Distance));
                        var size = g.MeasureString(label, SmallFont);
                        DrawShadowedText(g, label, SmallFont, Color.FromArgb(200, color),
                            centerX + offset.X - size.Width * 0.5f, top + offset.Y + height + 2f);
                    }

                    if (Settings.DrawSnapline)
                    {
                        g.DrawLine(linePen,
                            snap.Dimensions.X * 0.5f + offset.X,
                            snap.Dimensions.Y + offset.Y,
                            centerX + offset.X,
                            top + offset.Y + height);
                    }
                }
            }
        }

        private static void DrawSkeleton(Graphics g, Snapshot snap, Entity entity, Pen pen, PointF offset)
        {
            foreach (var link in Links)
            {
                Bone a = null, b = null;
                foreach (var bone in entity.Bones)
                {
                    if (bone.Name == link[0])
                        a = bone;
                    else if (bone.Name == link[1])
                        b = bone;
                }

                if (a == null || b == null)
                    continue;

                Vector2 pa, pb;
                if (!W2S.WorldToScreen(snap.ViewMatrix, a.Position, snap.Dimensions, out pa))
                    continue;

                if (!W2S.WorldToScreen(snap.ViewMatrix, b.Position, snap.Dimensions, out pb))
                    continue;

                g.DrawLine(pen,
                    pa.X + offset.X, pa.Y + offset.Y,
                    pb.X + offset.X, pb.Y + offset.Y);
            }
        }

        private static void DrawCorners(Graphics g, Pen pen, RectangleF rect, float len)
        {
            var x = rect.X;
            var y = rect.Y;
            var w = rect.Width;
            var h = rect.Height;

            g.DrawLine(pen, x, y, x + len, y);
            g.DrawLine(pen, x, y, x, y + len);
            g.DrawLine(pen, x + w, y, x + w - len, y);
            g.DrawLine(pen, x + w, y, x + w, y + len);
            g.DrawLine(pen, x, y + h, x + len, y + h);
            g.DrawLine(pen, x, y + h, x, y + h - len);
            g.DrawLine(pen, x + w, y + h, x + w - len, y + h);
            g.DrawLine(pen, x + w, y + h, x + w, y + h - len);
        }

        private static void DrawHealthBar(Graphics g, RectangleF rect, float health, float maxHealth)
        {
            var fraction = F.Clamp(health / maxHealth, 0f, 1f);
            var barWidth = Math.Max(rect.Width * 0.045f, 2.5f);
            var barX = rect.X - barWidth - 3f;

            using (var back = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
                g.FillRectangle(back, barX, rect.Y, barWidth, rect.Height);

            var color = fraction > 0.6f ? Color.FromArgb(90, 220, 110)
                : fraction > 0.3f ? Color.FromArgb(240, 200, 60)
                : Color.FromArgb(240, 70, 70);

            var filled = rect.Height * fraction;
            using (var fill = new SolidBrush(color))
                g.FillRectangle(fill, barX, rect.Y + rect.Height - filled, barWidth, filled);

            using (var border = new Pen(Color.FromArgb(90, 0, 0, 0), 1f))
                g.DrawRectangle(border, barX, rect.Y, barWidth, rect.Height);
        }

        private static void DrawFov(Graphics g, Snapshot snap, PointF offset)
        {
            var centerX = snap.Dimensions.X * 0.5f + offset.X;
            var centerY = snap.Dimensions.Y * 0.5f + offset.Y;
            var radius = Settings.AimFov;

            using (var fovPen = new Pen(Color.FromArgb(70, 235, 235, 245), 1f))
            using (var dotBrush = new SolidBrush(Color.FromArgb(190, 235, 235, 245)))
            {
                g.DrawEllipse(fovPen, centerX - radius, centerY - radius, radius * 2f, radius * 2f);
                g.FillEllipse(dotBrush, centerX - 1.5f, centerY - 1.5f, 3f, 3f);
            }
        }

        /// <summary>Small purple tag, top left of the game view, only while the game is focused.</summary>
        private static void DrawWatermark(Graphics g, Snapshot snap, float fps, int pid)
        {
            const float x = 16f;
            const float y = 16f;
            const float w = 226f;
            const float h = 60f;

            using (var back = new SolidBrush(Color.FromArgb(150, 10, 8, 14)))
            using (var border = new Pen(Color.FromArgb(130, 88, 44, 134), 1f))
            using (var accent = new SolidBrush(Color.FromArgb(255, 168, 85, 247)))
            using (var text = new SolidBrush(Color.FromArgb(235, 238, 234, 246)))
            using (var dim = new SolidBrush(Color.FromArgb(190, 138, 128, 154)))
            {
                g.FillRectangle(back, x, y, w, h);
                g.DrawRectangle(border, x, y, w, h);
                g.FillRectangle(accent, x, y, 3f, h);

                g.DrawString("ZEN", WmTitle, accent, x + 12f, y + 7f);
                var zen = g.MeasureString("ZEN ", WmTitle);
                g.DrawString("EXTERNAL", WmTitle, text, x + 12f + zen.Width, y + 7f);

                g.DrawString(string.Format("{0} models   {1:F0} fps   pid {2}",
                    snap.Entities.Length, fps, pid), WmSmall, dim, x + 12f, y + 28f);
                g.DrawString(snap.GameName ?? "", WmSmall, dim, x + 12f, y + 41f);
            }
        }

        private static void DrawShadowedText(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (var shadow = new SolidBrush(Color.FromArgb(150, 8, 8, 10)))
            using (var brush = new SolidBrush(color))
            {
                g.DrawString(text, font, shadow, x + 1f, y + 1f);
                g.DrawString(text, font, brush, x, y);
            }
        }
    }
}
