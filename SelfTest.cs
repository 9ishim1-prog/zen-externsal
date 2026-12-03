using System;
using System.Threading;
using ZenExternal.Game;
using ZenExternal.M;
using ZenExternal.Native;

namespace ZenExternal
{
    /// <summary>
    /// Headless diagnostic. Attaches, resolves the chain, prints what it sees
    /// and checks that the local character lands in the middle of the viewport.
    /// </summary>
    internal static class SelfTest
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

                Console.WriteLine("attached   pid {0}   module base 0x{1:X}   hwnd 0x{2:X}",
                    mem.Pid, mem.ModuleBase, mem.Window.ToInt64());

                var snap = new Snapshot(mem);
                for (var i = 0; i < 120 && snap.Entities.Length == 0; i++)
                {
                    snap.Refresh(mem);
                    Thread.Sleep(50);
                }

                Console.WriteLine("game       {0}", snap.GameName);
                Console.WriteLine("datamodel  0x{0:X}", snap.DataModel);
                Console.WriteLine("workspace  0x{0:X}", snap.Workspace);
                Console.WriteLine("camera     0x{0:X}  pos {1}", snap.Camera, snap.CameraPosition);
                Console.WriteLine("viewport   {0:F0}x{1:F0}", snap.Dimensions.X, snap.Dimensions.Y);
                Console.WriteLine("local      {0}", snap.LocalPlayerName);
                Console.WriteLine("entities   {0}", snap.Entities.Length);

                var local = Array.Find(snap.Entities, delegate (Entity e) { return e.IsLocal; });
                if (local != null)
                {
                    Vector2 screen;
                    var ok = W2S.WorldToScreen(snap.ViewMatrix, local.HeadPosition, snap.Dimensions, out screen);
                    Console.WriteLine("self head  world {0}  ->  screen ({1:F1}, {2:F1})  projected={3}",
                        local.HeadPosition, screen.X, screen.Y, ok);
                    Console.WriteLine("           viewport centre ({0:F1}, {1:F1})",
                        snap.Dimensions.X * 0.5f, snap.Dimensions.Y * 0.5f);
                }

                var probe = snap.BestTarget(Settings.AimFov, true);
                Console.WriteLine("best aim   {0}", probe == null ? "none" : probe.DisplayName + " @ " + probe.Distance.ToString("F0") + "m");

                Console.WriteLine();
                Console.WriteLine("{0,-22} {1,4} {2,6}  {3}", "name", "hp", "dist", "screen");
                var shown = 0;
                foreach (var e in snap.Entities)
                {
                    if (e.IsLocal)
                        continue;

                    Vector2 sp;
                    var ok = W2S.WorldToScreen(snap.ViewMatrix, e.HeadPosition, snap.Dimensions, out sp);
                    var label = e.DisplayName ?? e.Name ?? "?";
                    Console.WriteLine("{0,-22} {1,4:F0} {2,6:F0}  {3}",
                        label, e.Health, e.Distance, ok ? string.Format("({0:F0}, {1:F0})", sp.X, sp.Y) : "behind");

                    if (++shown >= 30)
                        break;
                }

                Console.WriteLine();
                Console.WriteLine("done");
            }
        }
    }
}
