using ZenExternal.Game;
using ZenExternal.M;
using ZenExternal.Native;

namespace ZenExternal.Features
{
    public static class Aim
    {
        private static float _carryX;
        private static float _carryY;

        /// <summary>
        /// Aimbot: moves the mouse toward the target with sub-pixel carry and
        /// smoothing. Relative SendInput, so Roblox's raw input mouselook picks
        /// it up exactly like a real mouse movement.
        /// </summary>
        public static void MoveMouse(Snapshot snap, Entity target)
        {
            if (target == null)
            {
                _carryX = 0f;
                _carryY = 0f;
                return;
            }

            Vector2 screen;
            if (!W2S.WorldToScreen(snap.ViewMatrix, snap.AimPoint(target), snap.Dimensions, out screen))
                return;

            var centerX = snap.Dimensions.X * 0.5f;
            var centerY = snap.Dimensions.Y * 0.5f;
            var smooth = F.Clamp(Settings.AimSmooth, 1f, 40f);

            var deltaX = (screen.X - centerX) / smooth + _carryX;
            var deltaY = (screen.Y - centerY) / smooth + _carryY;

            var moveX = (int)deltaX;
            var moveY = (int)deltaY;

            _carryX = deltaX - moveX;
            _carryY = deltaY - moveY;

            if (moveX == 0 && moveY == 0)
                return;

            Win32.MoveMouseRelative(moveX, moveY);
        }

        /// <summary>
        /// Silent aim: rewrites the camera rotation basis so the engine's own
        /// aim ray points at the target while the visible mouse stays where it
        /// is. Only the 3x3 basis is written, the camera position is untouched.
        /// </summary>
        public static bool WriteLookAt(Memory mem, ulong camera, Vector3 eye, Vector3 target, bool writeRenderCopies)
        {
            if (camera < 0x10000)
                return false;

            var forward = target - eye;
            if (forward.Length < 1e-3f)
                return false;

            forward = forward.Normalized();

            var right = Vector3.Cross(forward, new Vector3(0, 1, 0));
            if (right.Length < 1e-4f)
                right = new Vector3(1, 0, 0);
            else
                right = right.Normalized();

            var up = Vector3.Cross(right, forward).Normalized();

            // rows of the 3x3, columns are right / up / -forward
            var basis = new float[9]
            {
                right.X, up.X, -forward.X,
                right.Y, up.Y, -forward.Y,
                right.Z, up.Z, -forward.Z,
            };

            var buffer = new byte[36];
            System.Buffer.BlockCopy(basis, 0, buffer, 0, 36);

            var ok = mem.Write(camera + Offsets.Camera.Rotation, buffer);
            if (writeRenderCopies)
            {
                mem.Write(camera + Offsets.Camera.RotationRender, buffer);
                mem.Write(camera + Offsets.Camera.RotationRender2, buffer);
            }

            return ok;
        }
    }
}
