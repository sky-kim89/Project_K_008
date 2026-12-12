namespace Vessel.Core.Util
{
    /// <summary>2차원 벡터. 1칸 = 1.0.</summary>
    public struct Vec2
    {
        public float X, Y;

        public Vec2(float x, float y) { X = x; Y = y; }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Y + b.Y); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Y - b.Y); }
        public static Vec2 operator -(Vec2 a) { return new Vec2(-a.X, -a.Y); }
        public static Vec2 operator *(Vec2 a, float s) { return new Vec2(a.X * s, a.Y * s); }
        public static Vec2 operator *(float s, Vec2 a) { return new Vec2(a.X * s, a.Y * s); }
        public static Vec2 operator /(Vec2 a, float s) { return new Vec2(a.X / s, a.Y / s); }

        public float LengthSq { get { return X * X + Y * Y; } }
        public float Length { get { return MathX.Sqrt(X * X + Y * Y); } }

        /// <summary>길이 1로. 길이가 0이면 0벡터.</summary>
        public Vec2 Normalized
        {
            get
            {
                float l = Length;
                return l > 1e-6f ? new Vec2(X / l, Y / l) : Zero;
            }
        }

        public static float Dot(Vec2 a, Vec2 b) { return a.X * b.X + a.Y * b.Y; }
        public static float Distance(Vec2 a, Vec2 b) { return (a - b).Length; }
        public static float DistanceSq(Vec2 a, Vec2 b) { float dx = a.X - b.X, dy = a.Y - b.Y; return dx * dx + dy * dy; }
        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) { t = MathX.Clamp01(t); return new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t); }

        /// <summary>반시계 방향으로 deg도 회전.</summary>
        public Vec2 Rotate(float deg)
        {
            float r = deg * MathX.Deg2Rad, c = MathX.Cos(r), s = MathX.Sin(r);
            return new Vec2(X * c - Y * s, X * s + Y * c);
        }

        /// <summary>각도(도, +X축 기준 반시계) → 단위 벡터.</summary>
        public static Vec2 FromAngle(float deg)
        {
            float r = deg * MathX.Deg2Rad;
            return new Vec2(MathX.Cos(r), MathX.Sin(r));
        }

        /// <summary>길이를 max 이하로 자름.</summary>
        public Vec2 ClampLength(float max)
        {
            float sq = LengthSq;
            if (sq <= max * max || sq < 1e-12f) return this;
            float l = MathX.Sqrt(sq);
            return new Vec2(X / l * max, Y / l * max);
        }

        public override string ToString() { return "(" + X.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ", " + Y.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ")"; }
    }
}
