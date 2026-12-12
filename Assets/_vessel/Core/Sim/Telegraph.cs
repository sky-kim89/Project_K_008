using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 적의 붉은 장판 예고 (기획서 4.5·7.2, 원작 규칙 GAME_DESIGN 11.6): 원형·부채꼴·직선.
    /// 장판 풀(Field)을 그대로 쓰고 Hostile = true로 가름 — 내 장판과 달리 플레이어만 맞고 붉은색으로 그림.
    /// 예고(Delay) 동안은 피해 없음, 예고가 끝나는 틱에 안에 있으면 피해(구르기·무적이면 0), 밖이면 0.
    /// 사건: TelegraphStart(Arg = ArgCircle/ArgCone/ArgLine), TelegraphHit(같은 Arg, Value = 반경).
    /// </summary>
    public static class Telegraph
    {
        public const int ArgCircle = -2, ArgCone = -3, ArgLine = -4;
        const float Dt = Balance.Dt;

        static Field New(RunState s, Vec2 pos, float radius, float delay, float damage, int ownerId, int arg)
        {
            Field f = s.Fields.Add();
            if (f == null) return null;
            f.Id = s.NextId();
            f.Kind = FieldKind.Impact;
            f.SkillIndex = arg;
            f.Slot = -1;
            f.SlotVersion = 0;
            f.ColorTier = 0;
            f.P = null;
            f.Pos = pos;
            f.B = pos;
            f.Radius = f.BaseRadius = radius;
            f.Delay = f.TotalDelay = delay;
            f.TimeLeft = f.Duration = Balance.TelegraphLinger;
            f.Dps = 0f;
            f.TickTimer = 0f;
            f.ImpactDamage = damage;
            f.Knockback = f.Pull = f.SlowShare = 0f;
            f.Follow = false;
            f.Persistent = false;
            f.RepeatsLeft = 0;
            f.RepeatGap = 0f;
            f.ExpandFrom = f.ExpandTo = f.Age = 0f;
            f.Triggered = false;
            f.PullTime = 0f;
            f.Depth = 0;
            f.LastOfSeries = false;
            f.Dead = false;
            f.Hostile = true;
            f.Dir = new Vec2(1f, 0f);
            f.HalfAngleDeg = 0f;
            f.OwnerId = ownerId;
            f.OwnerType = Enemies.Elite;
            s.Events.Add(SimEventType.TelegraphStart, f.Id, pos, radius, arg);
            return f;
        }

        public static Field Circle(RunState s, Vec2 pos, float radius, float delay, float damage, int ownerId)
        {
            return New(s, pos, radius, delay, damage, ownerId, ArgCircle);
        }

        public static Field Cone(RunState s, Vec2 pos, Vec2 dir, float radius, float halfDeg, float delay, float damage, int ownerId)
        {
            Field f = New(s, pos, radius, delay, damage, ownerId, ArgCone);
            if (f == null) return null;
            f.Dir = dir.LengthSq > 1e-6f ? dir.Normalized : new Vec2(1f, 0f);
            f.HalfAngleDeg = halfDeg;
            return f;
        }

        /// <summary>돌격 예고선(멧돼지): 피해 없음(돌진 자체가 접촉 피해), 보이기만.</summary>
        public static Field Line(RunState s, Vec2 a, Vec2 b, float width, float delay, int ownerId)
        {
            Field f = New(s, a, width, delay, 0f, ownerId, ArgLine);
            if (f == null) return null;
            f.Kind = FieldKind.Line;
            f.B = b;
            return f;
        }

        /// <summary>피해가 있는 직선 장판(보스 수정 창·일제사·육방 파쇄 줄). width = 반폭.</summary>
        public static Field LineHit(RunState s, Vec2 a, Vec2 b, float width, float delay, float damage, int ownerId)
        {
            Field f = Line(s, a, b, width, delay, ownerId);
            if (f == null) return null;
            f.ImpactDamage = damage;
            return f;
        }

        /// <summary>점(반지름 pr인 몸)이 장판 안인가. 원: 거리, 부채꼴: 거리 + 각도, 선: 선분과의 거리.</summary>
        public static bool Contains(Field f, Vec2 p, float pr)
        {
            if (f.Kind == FieldKind.Line)
            {
                Vec2 ab = f.B - f.Pos;
                float len2 = ab.LengthSq;
                float t = len2 > 0f ? MathX.Clamp01(Vec2.Dot(p - f.Pos, ab) / len2) : 0f;
                Vec2 q = f.Pos + ab * t;
                float rr = f.Radius + pr;
                return Vec2.DistanceSq(p, q) <= rr * rr;
            }
            Vec2 d = p - f.Pos;
            float r = f.Radius + pr;
            if (d.LengthSq > r * r) return false;
            if (f.HalfAngleDeg <= 0f || f.HalfAngleDeg >= 180f) return true;
            float len = d.Length;
            if (len <= pr) return true; // 꼭짓점에 붙어 있으면 안
            float cos = Vec2.Dot(d / len, f.Dir);
            return cos >= MathX.Cos(f.HalfAngleDeg * MathX.Deg2Rad);
        }

        /// <summary>Fields.Update가 Hostile 장판에 부름.</summary>
        public static void Update(RunState s, Field f)
        {
            if (!f.Triggered)
            {
                if (f.Delay > 0f)
                {
                    f.Delay -= Dt;
                    if (f.Delay > 1e-4f) return;
                }
                f.Delay = 0f;
                f.Triggered = true;
                if (f.ImpactDamage > 0f && Contains(f, s.Player.Pos, s.Player.Radius))
                    Combat.HurtPlayer(s, f.ImpactDamage, f.OwnerId, f.OwnerType);
                s.Events.Add(SimEventType.TelegraphHit, f.Id, f.Pos, f.Radius, f.SkillIndex);
                return;
            }
            f.TimeLeft -= Dt;
            if (f.TimeLeft <= 0f) f.Dead = true;
        }
    }
}
