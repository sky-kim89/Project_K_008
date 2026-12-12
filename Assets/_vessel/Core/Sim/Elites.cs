using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 정예 (기획서 3.2·7.2, 계획 M3): 3:00 · 6:00 · 9:00(두 마리)에 화면 밖 고리에서 등장. 체력 ×30.
    /// 행동: 천천히 다가오다 패턴 간격마다 붉은 장판 예고 1.2초 → 타격. 예고 중엔 멈춤.
    /// 정예 1 = 원형만, 정예 2·3 = 원형·부채꼴 번갈아(기획서 "패턴 1개 / 2개"). 정예 2는 호위 무리 8마리.
    /// 처치하면 영혼 100% + 영혼로 불씨 100% + 큰 구슬(×40) — Combat.Kill.
    /// </summary>
    public static class Elites
    {
        public static readonly float[] Times = { 180f, 360f, 540f };
        public static readonly int[] Counts = { 1, 1, 2 };

        /// <summary>시간표: 등장 시각을 지난 첫 틱에 등장.</summary>
        public static void Update(RunState s)
        {
            while (s.EliteWave < Times.Length && s.TimeSeconds >= Times[s.EliteWave])
            {
                int tier = s.EliteWave + 1;
                for (int k = 0; k < Counts[s.EliteWave]; k++) Spawn(s, tier, Spawner.RingPoint(s, s.SpawnRng));
                if (tier == 2) Escorts(s);
                s.EliteWave++;
            }
        }

        public static Enemy Spawn(RunState s, int tier, Vec2 pos)
        {
            Enemy e = Spawner.SpawnEnemy(s, Enemies.Elite, pos);
            if (e == null) return null;
            e.MaxHp = Enemies.Get(Enemies.Elite).Hp * Balance.EliteHpScale(s.Minutes) * Balance.ZoneScale(s.Config.ZoneIndex) * Balance.EliteHpMul;
            e.Hp = e.MaxHp;
            e.IsElite = true;
            e.EliteTier = tier;
            e.ActTimer = Balance.EliteFirstPattern;
            s.Events.Add(SimEventType.EliteSpawned, e.Id, pos, e.MaxHp, tier);
            return e;
        }

        static void Escorts(RunState s)
        {
            for (int k = 0; k < Balance.EliteEscorts; k++) Spawner.SpawnEnemy(s, Enemies.SlimeGreen, Spawner.RingPoint(s, s.SpawnRng));
        }

        /// <summary>정예 한 틱 행동. 움직였으면 true(기본 접근을 건너뜀).</summary>
        public static bool Think(RunState s, Enemy e)
        {
            if (e.StateTimer > 0f)
            {
                e.StateTimer = Movement.Countdown(e.StateTimer);
                return true; // 예고 중엔 제자리
            }
            e.ActTimer = Movement.Countdown(e.ActTimer);
            if (e.ActTimer > 0f) return false;
            Vec2 to = s.Player.Pos - e.Pos;
            float dist = to.Length;
            if (dist > Balance.EliteConeRadius + 4f) { e.ActTimer = 0.5f; return false; } // 멀면 다가오기만
            float damage = Balance.EliteSlamDamage * Balance.ZoneScale(s.Config.ZoneIndex);
            bool cone = e.EliteTier >= 2 && e.PatternIndex % 2 == 1;
            if (cone) Telegraph.Cone(s, e.Pos, to, Balance.EliteConeRadius, Balance.EliteConeHalfDeg, Balance.EliteTelegraph, damage, e.Id);
            else Telegraph.Circle(s, e.Pos, Balance.EliteCircleRadius, Balance.EliteTelegraph, damage, e.Id);
            e.PatternIndex++;
            e.StateTimer = Balance.EliteTelegraph;
            e.ActTimer = Balance.ElitePatternGap;
            return true;
        }
    }
}
