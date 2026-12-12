using System;

namespace Vessel.Core.Util
{
    /// <summary>float 수학 도우미. 엔진 수학 대신 쓴다.</summary>
    public static class MathX
    {
        public const float Pi = 3.14159265358979f;
        public const float Deg2Rad = Pi / 180f;
        public const float Rad2Deg = 180f / Pi;

        public static float Clamp(float v, float min, float max) { return v < min ? min : (v > max ? max : v); }
        public static int Clamp(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }
        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Abs(float v) { return v < 0f ? -v : v; }
        public static float Sqrt(float v) { return (float)Math.Sqrt(v); }
        public static float Sin(float rad) { return (float)Math.Sin(rad); }
        public static float Cos(float rad) { return (float)Math.Cos(rad); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        public static float Acos(float v) { return (float)Math.Acos(v); }
        public static float Pow(float b, float e) { return (float)Math.Pow(b, e); }

        /// <summary>반올림. 0.5는 위로(+무한 쪽).</summary>
        public static int RoundToInt(float v) { return (int)Math.Floor(v + 0.5f); }
        public static int FloorToInt(float v) { return (int)Math.Floor(v); }
    }
}
