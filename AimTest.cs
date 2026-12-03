using System;
using System.Threading;
using ZenExternal.Features;
using ZenExternal.Game;
using ZenExternal.M;
using ZenExternal.Native;

namespace ZenExternal
{
    /// <summary>
    /// Verifies the two aim paths without touching the mouse or leaving the
    /// camera twisted: writes a look-at at the nearest player, measures where
    /// the engine's own view now points, then restores the original basis.
    /// </summary>
    internal static class AimTest
    {
        public static void Run()
        {
            using (var mem = new Memory())
            {
                if (!mem.Attach())
                {
                    Console.WriteLine("attach failed - is RobloxPlayerBeta in a game?");
                    return;
                }

                var snap = new Snapshot(mem);
                for (var i = 0; i < 80 && snap.Entities.Length == 0; i++)
                {
                    snap.Refresh(mem);
                    Thread.Sleep(100);
                }

                snap.Refresh(mem);

                Entity target = null;
                var best = float.MaxValue;
                foreach (var e in snap.Entities)
                {
                    if (e.IsLocal || e.Health <= 0f)
                        continue;

                    if (e.Distance < best)
                    {
                        best = e.Distance;
                        target = e;
                    }
                }

                if (target == null)
                {
                    Console.WriteLine("no other players in the game - aim test needs a target");
                    return;
                }

                Console.WriteLine("target      {0}  hp {1:F0}  dist {2:F0}m", target.DisplayName, target.Health, target.Distance);

                var eye = snap.CameraPosition;
                var aim = snap.AimPoint(target);
                var want = (aim - eye).Normalized();

                var original = mem.ReadFloats(snap.Camera + Offsets.Camera.Rotation, 9);
                if (original == null)
                {
                    Console.WriteLine("camera basis unreadable");
                    return;
                }

                var before = Forward(original);
                Console.WriteLine("view before {0}  (angle to target {1:F2} deg)",
                    before, Angle(before, want));

                // --- aimbot math (no mouse movement) ---
                Vector2 screen;
                if (W2S.WorldToScreen(snap.ViewMatrix, aim, snap.Dimensions, out screen))
                {
                    var smooth = F.Clamp(Settings.AimSmooth, 1f, 40f);
                    Console.WriteLine("aimbot      target at ({0:F0}, {1:F0})  centre ({2:F0}, {3:F0})  step ({4:F1}, {5:F1}) px  smooth {6:F1}",
                        screen.X, screen.Y,
                        snap.Dimensions.X * 0.5f, snap.Dimensions.Y * 0.5f,
                        (screen.X - snap.Dimensions.X * 0.5f) / smooth,
                        (screen.Y - snap.Dimensions.Y * 0.5f) / smooth,
                        smooth);
                }

                // --- mouse input path: send a relative move, confirm the cursor obeyed ---
                Win32.POINT cursorBefore, cursorAfter;
                Win32.GetCursorPos(out cursorBefore);
                Win32.MoveMouseRelative(6, 6);
                Thread.Sleep(60);
                Win32.GetCursorPos(out cursorAfter);
                Win32.MoveMouseRelative(cursorBefore.X - cursorAfter.X, cursorBefore.Y - cursorAfter.Y);
                Console.WriteLine("mouse input cursor ({0}, {1}) -> ({2}, {3})  delta ({4}, {5})",
                    cursorBefore.X, cursorBefore.Y, cursorAfter.X, cursorAfter.Y,
                    cursorAfter.X - cursorBefore.X, cursorAfter.Y - cursorBefore.Y);

                // --- silent aim: write look-at, measure, restore ---
                var wrote = Aim.WriteLookAt(mem, snap.Camera, eye, aim, false);
                Thread.Sleep(40);

                var after = mem.ReadFloats(snap.Camera + Offsets.Camera.Rotation, 9);
                if (after == null)
                {
                    Console.WriteLine("camera basis unreadable after write");
                    return;
                }

                var view = Forward(after);
                Console.WriteLine("silent aim  write={0}  view now {1}  (angle to target {2:F2} deg)",
                    wrote, view, Angle(view, want));

                var matrix = mem.ReadFloats(snap.VisualEngine + Offsets.VisualEngineFields.ViewMatrix, 16);
                if (matrix != null)
                {
                    Vector2 projected;
                    if (W2S.WorldToScreen(matrix, aim, snap.Dimensions, out projected))
                    {
                        Console.WriteLine("            engine view matrix now places the target at ({0:F0}, {1:F0})  centre ({2:F0}, {3:F0})",
                            projected.X, projected.Y, snap.Dimensions.X * 0.5f, snap.Dimensions.Y * 0.5f);
                    }
                }

                // restore
                var restore = new byte[36];
                Buffer.BlockCopy(original, 0, restore, 0, 36);
                mem.Write(snap.Camera + Offsets.Camera.Rotation, restore);
                Thread.Sleep(40);

                var back = mem.ReadFloats(snap.Camera + Offsets.Camera.Rotation, 9);
                if (back != null)
                    Console.WriteLine("restored    view back to {0}", Forward(back));

                Console.WriteLine("done");
            }
        }

        private static Vector3 Forward(float[] basis)
        {
            return new Vector3(-basis[2], -basis[5], -basis[8]).Normalized();
        }

        private static float Angle(Vector3 a, Vector3 b)
        {
            var dot = F.Clamp(Vector3.Dot(a.Normalized(), b.Normalized()), -1f, 1f);
            return F.Rad2Deg((float)Math.Acos(dot));
        }
    }
}
