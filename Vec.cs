using System;

namespace ZenExternal.M
{
    /// <summary>Float math that also exists on .NET Framework 4.8 (no MathF there).</summary>
    public static class F
    {
        public static float Sqrt(float v) { return (float)Math.Sqrt(v); }
        public static float Tan(float v) { return (float)Math.Tan(v); }
        public static float Abs(float v) { return Math.Abs(v); }
        public static float Cos(float v) { return (float)Math.Cos(v); }
        public static float Sin(float v) { return (float)Math.Sin(v); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }

        public static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp(t, 0f, 1f); }

        public static float Rad2Deg(float rad) { return (float)(rad * 57.29577951308232); }
        public static float Deg2Rad(float deg) { return (float)(deg * 0.017453292519943295); }
    }

    public struct Vector2
    {
        public float X;
        public float Y;

        public Vector2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length { get { return F.Sqrt(X * X + Y * Y); } }

        public static float Distance(Vector2 a, Vector2 b)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return F.Sqrt(dx * dx + dy * dy);
        }

        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.X + b.X, a.Y + b.Y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.X - b.X, a.Y - b.Y); }
        public static Vector2 operator *(Vector2 a, float s) { return new Vector2(a.X * s, a.Y * s); }

        public override string ToString() { return string.Format("({0:F1}, {1:F1})", X, Y); }
    }

    public struct Vector3
    {
        public float X;
        public float Y;
        public float Z;

        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float Length { get { return F.Sqrt(X * X + Y * Y + Z * Z); } }

        public Vector3 Normalized()
        {
            var len = Length;
            if (len < 1e-6f)
                return new Vector3(0, 0, 0);
            return new Vector3(X / len, Y / len, Z / len);
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            var dz = a.Z - b.Z;
            return F.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public static float Dot(Vector3 a, Vector3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }

        public static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X);
        }

        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vector3 operator *(Vector3 a, float s) { return new Vector3(a.X * s, a.Y * s, a.Z * s); }

        public override string ToString() { return string.Format("({0:F2}, {1:F2}, {2:F2})", X, Y, Z); }
    }

    /// <summary>
    /// Roblox's VisualEngine stores the view matrix column major:
    /// x row at 0..3, y row at 4..7, depth row at 12..15 (verified live).
    /// </summary>
    public static class W2S
    {
        public static bool WorldToScreen(float[] m, Vector3 world, Vector2 viewport, out Vector2 screen)
        {
            screen = default(Vector2);
            if (m == null || m.Length != 16)
                return false;

            var w = m[12] * world.X + m[13] * world.Y + m[14] * world.Z + m[15];
            if (w <= 0.01f)
                return false;

            var x = m[0] * world.X + m[1] * world.Y + m[2] * world.Z + m[3];
            var y = m[4] * world.X + m[5] * world.Y + m[6] * world.Z + m[7];

            screen = new Vector2(
                (x / w + 1f) * 0.5f * viewport.X,
                (1f - y / w) * 0.5f * viewport.Y);
            return true;
        }

        public static float Depth(float[] m, Vector3 world)
        {
            if (m == null || m.Length != 16)
                return 0f;

            return m[12] * world.X + m[13] * world.Y + m[14] * world.Z + m[15];
        }
    }
}
