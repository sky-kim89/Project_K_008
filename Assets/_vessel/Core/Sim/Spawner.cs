using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 잡몹 스폰 (기획서 3.2·8.2·12.9). 초당 1.0 + 0.45×분, 동시 상한(넘는 몫은 버림),
    /// 화면 밖 2~4칸 직사각형 고리 위(맵 밖으로 나가는 부분은 빼고 고름).
    /// </summary>
    public static class Spawner
    {
        public static void Update(RunState s)
        {
            if (!s.Config.AutoSpawn) return;
            if (s.BossId != 0 || s.BossKilled) return; // 12:00 보스부터 잡몹 스폰 멈춤 (기획서 3.2)
            float rate = Balance.SpawnPerSecond(s.Minutes);
            if (s.Config.Events && s.TimeSeconds >= Balance.FinalWaveFrom && s.TimeSeconds < Balance.FinalWaveFrom + Balance.FinalWaveSeconds)
                rate *= Balance.FinalWaveMul; // 10:30 최종 물결 30초
            s.SpawnAccumulator += rate * Balance.Dt;
            while (s.SpawnAccumulator >= 1f)
            {
                s.SpawnAccumulator -= 1f;
                if (s.Enemies.Count >= s.Config.EnemyCap) continue;
                int type = PickType(s);
                SpawnEnemy(s, type, RingPoint(s, s.SpawnRng));
            }
        }

        static int PickType(RunState s)
        {
            var entries = Zone1Timeline.Entries;
            float[] weights = s.SpawnWeights;
            for (int i = 0; i < entries.Length; i++) weights[i] = s.TimeSeconds >= entries[i].FromSeconds ? entries[i].Weight : 0f;
            int pick = s.SpawnRng.PickWeighted(weights, entries.Length);
            return pick < 0 ? entries[0].TypeIndex : entries[pick].TypeIndex;
        }

        /// <summary>종류·위치를 정해 적 하나를 놓음. 체력은 지금 분·구역 배율 적용. 가득 차면 null.</summary>
        public static Enemy SpawnEnemy(RunState s, int typeIndex, Vec2 pos)
        {
            Enemy e = s.Enemies.Add();
            if (e == null) return null;
            EnemyDef def = Enemies.Get(typeIndex);
            float zone = Balance.ZoneScale(s.Config.ZoneIndex);
            e.Id = s.NextId();
            e.TypeIndex = typeIndex;
            e.Pos = pos;
            e.PrevPos = pos;
            e.MaxHp = def.Hp * Balance.EnemyHpScale(s.Minutes) * zone;
            e.Hp = e.MaxHp;
            e.Radius = def.Radius;
            e.Speed = def.Speed;
            e.Weight = def.Weight;
            e.ContactDamage = def.ContactDamage * zone * Balance.ContactDamageMul;
            e.XpMul = def.XpMul;
            e.HitFlash = 0f;
            e.KnockVel = Vec2.Zero;
            e.KnockTime = 0f;
            e.ContactTimer = 0f;
            e.AttackWindup = def.AttackWindup;
            e.AttackCharge = 0f;
            e.TouchTick = -10;
            e.IsElite = false;
            e.IsBoss = false;
            e.Role = def.Role;
            e.State = 0;
            e.StateTimer = 0f;
            e.ActTimer = 0f;
            e.Dir = Vec2.Zero;
            e.EliteTier = 0;
            e.PatternIndex = 0;
            e.Small = false;
            e.SlowShare = 0f;
            e.SlowTime = 0f;
            s.TotalSpawned++;
            s.Events.Add(SimEventType.EnemySpawned, e.Id, pos, e.MaxHp, typeIndex);
            return e;
        }

        /// <summary>화면에서 너무 멀어진 잡몹을 다시 화면 밖 고리로 옮김 (기획서 12.9). 정예·보스 제외.</summary>
        public static void RecycleFar(RunState s)
        {
            float limitSq = Balance.FarRecycleDistance * Balance.FarRecycleDistance;
            Vec2 p = s.Player.Pos;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy e = s.Enemies[i];
                if (!e.Alive || e.IsElite || e.IsBoss) continue;
                if (Vec2.DistanceSq(e.Pos, p) <= limitSq) continue;
                e.Pos = RingPoint(s, s.SpawnRng);
                e.PrevPos = e.Pos;
                e.KnockTime = 0f;
            }
        }

        /// <summary>
        /// 카메라 사각형을 2~4칸 넓힌 테두리 위의 한 점. 맵 안쪽(가장자리 여유 1칸)에 있는 부분만 고른다.
        /// 카메라는 맵 가장자리에서 멈추고 맵(64)이 시야+고리(30+8)보다 넓어서, 쓸 수 있는 변이 항상 하나 이상 있다.
        /// </summary>
        public static Vec2 RingPoint(RunState s, Rng rng)
        {
            Vec2 c = s.ViewCenter;
            float d = rng.Range(Balance.SpawnRingMin, Balance.SpawnRingMax);
            float hw = Balance.ViewHalfWidth + d, hh = Balance.ViewHalfHeight + d;
            float lo = Balance.MapEdgeMargin + 1f, hi = Balance.MapSize - lo;

            // 변 0 아래(y 고정), 1 위, 2 왼쪽(x 고정), 3 오른쪽. 각 변의 쓸 수 있는 구간 [from, from+len)
            float from0, len0, from1, len1, from2, len2, from3, len3;
            SideSpan(c.Y - hh, c.X - hw, c.X + hw, lo, hi, out from0, out len0);
            SideSpan(c.Y + hh, c.X - hw, c.X + hw, lo, hi, out from1, out len1);
            SideSpan(c.X - hw, c.Y - hh, c.Y + hh, lo, hi, out from2, out len2);
            SideSpan(c.X + hw, c.Y - hh, c.Y + hh, lo, hi, out from3, out len3);
            float total = len0 + len1 + len2 + len3;
            if (total <= 0f)
            {
                // 일어나지 않아야 함: 카메라에서 가장 먼 맵 모서리
                return new Vec2(c.X < Balance.MapSize * 0.5f ? hi : lo, c.Y < Balance.MapSize * 0.5f ? hi : lo);
            }

            float t = rng.Float01() * total;
            if (len0 > 0f && (t < len0 || len1 + len2 + len3 <= 0f)) return new Vec2(from0 + MathX.Min(t, len0), c.Y - hh);
            t -= len0;
            if (len1 > 0f && (t < len1 || len2 + len3 <= 0f)) return new Vec2(from1 + MathX.Clamp(t, 0f, len1), c.Y + hh);
            t -= len1;
            if (len2 > 0f && (t < len2 || len3 <= 0f)) return new Vec2(c.X - hw, from2 + MathX.Clamp(t, 0f, len2));
            t -= len2;
            return new Vec2(c.X + hw, from3 + MathX.Clamp(t, 0f, len3));
        }

        static void SideSpan(float fixedV, float a, float b, float lo, float hi, out float from, out float len)
        {
            if (a < lo) a = lo;
            if (b > hi) b = hi;
            from = a;
            len = fixedV >= lo && fixedV <= hi && b > a ? b - a : 0f;
        }
    }
}
