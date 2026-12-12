using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 구역 보스 (계획 M6, 기획서 3.2·7.1·12.3 S12). 1구역 = 결정 골렘(Content.CrystalGolem).
    /// - 12:00: 잡몹 스폰 멈춤(Spawner) → 보스가 화면 안(플레이어에서 8칸) 등장 → Phase = BossIntro 1.5초(판 정지, 이름 띠) → 보스전.
    /// - 행동: 걸어서 다가오다 10칸 안이면 정해진 차례로 붉은 장판 예고 → 타격(예고 중엔 제자리, 예고 중 피해 없음 — Telegraph).
    /// - 광폭 1: 체력 50% 이하 → 예고 20% 단축 + 차례 끝에 육방 파쇄. 광폭 2: 등장 3분 뒤 → 간격 ×0.6 · 피해 ×1.5 · 속도 ×1.3.
    /// - 처치 = 승리(Combat.Kill → RunSim.CheckEnd → RunEndReason.Won). 등장 6분 뒤엔 시간 초과(패배).
    /// 할당 없음.
    /// </summary>
    public static class Boss
    {
        /// <summary>RunSim.Step이 정예 시간표 옆에서 부름(Config.Events일 때만).</summary>
        public static void Update(RunState s)
        {
            if (s.BossId != 0 || s.BossKilled || s.TimeSeconds < Balance.BossSpawnSeconds) return;
            Vec2 off = Vec2.FromAngle(s.SpawnRng.Range(0f, 360f)) * 8f;
            if (Spawn(s, Movement.ClampToMap(s.Player.Pos + off, Balance.BossRadius + 1f)) == null) return;
            s.Phase = RunPhase.BossIntro;
            s.BossIntroTicks = MathX.RoundToInt(Balance.BossIntroSeconds * Balance.TicksPerSecond);
        }

        /// <summary>보스를 놓음. 적 풀이 가득 찼으면 끝의 잡몹 하나를 비우고 놓음.</summary>
        public static Enemy Spawn(RunState s, Vec2 pos)
        {
            if (s.Enemies.Count >= s.Enemies.Capacity)
            {
                for (int i = s.Enemies.Count - 1; i >= 0; i--)
                    if (!s.Enemies[i].IsElite) { s.Enemies.RemoveAt(i); break; }
            }
            Enemy e = Spawner.SpawnEnemy(s, Enemies.Boss, pos);
            if (e == null) return null;
            e.MaxHp = Balance.BossHp * Balance.ZoneScale(s.Config.ZoneIndex);
            e.Hp = e.MaxHp;
            e.IsBoss = true;
            e.ActTimer = Balance.BossFirstPattern;
            e.PatternIndex = 0;
            s.BossId = e.Id;
            s.BossSpawnTime = s.TimeSeconds;
            s.BossEnrage = 0;
            s.Events.Add(SimEventType.BossSpawned, e.Id, pos, e.MaxHp, Enemies.Boss);
            return e;
        }

        /// <summary>이번 차례에 쓸 패턴 번호(광폭 1부터 차례 끝에 육방 파쇄).</summary>
        public static int PatternAt(int index, int enrage)
        {
            int[] order = CrystalGolem.Order;
            int n = order.Length + (enrage >= 1 ? 1 : 0);
            int k = index % n;
            return k < order.Length ? order[k] : CrystalGolem.Shatter;
        }

        public static float TelegraphMul(int enrage) { return enrage >= 1 ? Balance.BossEnrageTelegraphMul : 1f; }

        /// <summary>보스 한 틱 행동. 직접 움직였으면(제자리 포함) true.</summary>
        public static bool Think(RunState s, Enemy e)
        {
            // 광폭 전환
            if (s.BossEnrage < 1 && e.Hp <= e.MaxHp * Balance.BossEnrageHpShare)
            {
                s.BossEnrage = 1;
                s.Events.Add(SimEventType.BossEnraged, e.Id, e.Pos, e.Hp, 1);
            }
            if (s.BossEnrage < 2 && s.BossSpawnTime >= 0f && s.TimeSeconds >= s.BossSpawnTime + Balance.BossTimeLimit)
            {
                s.BossEnrage = 2;
                e.Speed *= Balance.BossEnrage2SpeedMul;
                s.Events.Add(SimEventType.BossEnraged, e.Id, e.Pos, e.Hp, 2);
            }

            if (e.StateTimer > 0f)
            {
                e.StateTimer = Movement.Countdown(e.StateTimer);
                return true; // 예고 중엔 제자리
            }
            e.ActTimer = Movement.Countdown(e.ActTimer);
            if (e.ActTimer > 0f) return false;
            Vec2 to = s.Player.Pos - e.Pos;
            if (to.Length > Balance.BossReach) { e.ActTimer = 0.25f; return false; } // 멀면 걸어오기만

            int pattern = PatternAt(e.PatternIndex, s.BossEnrage);
            BossPatternDef def = CrystalGolem.Patterns[pattern];
            float tele = def.Telegraph * TelegraphMul(s.BossEnrage);
            float damage = Balance.BossDamage * def.DamageShare * Balance.ZoneScale(s.Config.ZoneIndex) * (s.BossEnrage >= 2 ? Balance.BossEnrage2DamageMul : 1f);
            Cast(s, e, def, to, tele, damage);
            s.Events.Add(SimEventType.BossPattern, e.Id, e.Pos, tele, pattern);
            e.PatternIndex++;
            e.StateTimer = tele;
            e.ActTimer = Balance.BossPatternGap * (s.BossEnrage >= 2 ? Balance.BossEnrage2GapMul : 1f);
            return true;
        }

        /// <summary>패턴 하나의 붉은 장판들을 깜. 방향은 예고 때 고정(이후 플레이어를 안 따라감).</summary>
        static void Cast(RunState s, Enemy e, BossPatternDef def, Vec2 to, float tele, float damage)
        {
            Vec2 dir = to.LengthSq > 1e-6f ? to.Normalized : new Vec2(1f, 0f);
            float baseDeg = MathX.Atan2(dir.Y, dir.X) * MathX.Rad2Deg;
            switch (def.Shape)
            {
                case BossShape.Cone:
                    Mark(Telegraph.Cone(s, e.Pos, dir, def.Length, def.AngleDeg, tele, damage, e.Id));
                    break;
                case BossShape.Line:
                    Mark(Telegraph.LineHit(s, e.Pos, Movement.ClampToMap(e.Pos + dir * def.Length, 0.5f), def.Width, tele, damage, e.Id));
                    break;
                case BossShape.Fan3:
                    for (int k = -1; k <= 1; k++)
                    {
                        Vec2 d = Vec2.FromAngle(baseDeg + k * def.AngleDeg);
                        Mark(Telegraph.LineHit(s, e.Pos, Movement.ClampToMap(e.Pos + d * def.Length, 0.5f), def.Width, tele, damage, e.Id));
                    }
                    break;
                case BossShape.Points2:
                {
                    // 지금 자리 + 움직이는 쪽(서 있으면 보스→나의 옆쪽) 3칸 앞
                    Player pl = s.Player;
                    Vec2 lead = pl.Vel.LengthSq > 0.01f ? pl.Vel.Normalized : new Vec2(-dir.Y, dir.X);
                    Mark(Telegraph.Circle(s, pl.Pos, def.Width, tele, damage, e.Id));
                    Mark(Telegraph.Circle(s, Movement.ClampToMap(pl.Pos + lead * 3f, 0.5f), def.Width, tele, damage, e.Id));
                    break;
                }
                case BossShape.Hexa:
                    Mark(Telegraph.Circle(s, e.Pos, def.CenterRadius, tele, damage, e.Id));
                    for (int k = 0; k < 6; k++)
                    {
                        Vec2 d = Vec2.FromAngle(baseDeg + k * def.AngleDeg);
                        Mark(Telegraph.LineHit(s, e.Pos, Movement.ClampToMap(e.Pos + d * def.Length, 0.5f), def.Width, tele, damage, e.Id));
                    }
                    break;
            }
        }

        static void Mark(Field f)
        {
            if (f != null) f.OwnerType = Enemies.Boss;
        }
    }
}
