using Vessel.Core.Content;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 판 하나를 돌리는 진입점. Step 한 번 = 1/30초.
    /// 순서: 입력 → 플레이어 이동 → 스폰 → 격자 → 적 이동 → 스킬 → 발사체 → 접촉 → 구슬 → 사망 정리 → 종료 판정.
    /// </summary>
    public sealed class RunSim
    {
        public readonly RunState State;

        public RunSim(RunConfig config)
        {
            State = new RunState(config);
            Player p = State.Player;
            p.Pos = new Vec2(Balance.MapSize * 0.5f, Balance.MapSize * 0.5f);
            p.PrevPos = p.Pos;
            p.MaxHp = Balance.PlayerMaxHp;
            p.Hp = p.MaxHp;
            p.MoveSpeed = Balance.PlayerSpeed;
            p.PickupRadius = Balance.PlayerPickupRadius;
            p.Weight = Balance.PlayerWeight;
            p.Radius = Balance.PlayerRadius;
            if (config.Pillars) State.Pillars = MakePillars(config.Seed);
            State.Grid.Rebuild(State.Enemies);
        }

        public void Step(in InputFrame input)
        {
            RunState s = State;
            s.Events.Clear();
            if (s.Phase != RunPhase.Playing) return;

            s.Tick++;
            s.TimeSeconds = s.Tick / (float)Balance.TicksPerSecond;
            SavePrevious(s);

            Movement.MovePlayer(s, input);
            Spawner.Update(s);
            s.Grid.Rebuild(s.Enemies);
            Movement.MoveEnemies(s);
            Spawner.RecycleFar(s);
            s.Grid.Rebuild(s.Enemies);        // 움직인 뒤 위치로 다시 담음(질의 정확도)
            BasicAttack.Update(s);
            Combat.UpdateProjectiles(s);
            Combat.Contact(s);
            Pickups.Update(s);
            Combat.RemoveDead(s);
            s.Grid.Rebuild(s.Enemies);        // 다음 틱 전까지 바깥(봇·View)이 질의해도 맞게
            CheckEnd(s);
        }

        static void SavePrevious(RunState s)
        {
            s.Player.PrevPos = s.Player.Pos;
            for (int i = 0; i < s.Enemies.Count; i++) s.Enemies[i].PrevPos = s.Enemies[i].Pos;
            for (int i = 0; i < s.Projectiles.Count; i++) s.Projectiles[i].PrevPos = s.Projectiles[i].Pos;
            for (int i = 0; i < s.Pickups.Count; i++) s.Pickups[i].PrevPos = s.Pickups[i].Pos;
        }

        static void CheckEnd(RunState s)
        {
            if (s.Player.Hp <= 0f) End(s, RunEndReason.Died);
            else if (s.TimeSeconds >= s.Config.DurationSeconds) End(s, RunEndReason.TimeUp);
        }

        static void End(RunState s, RunEndReason reason)
        {
            s.Phase = RunPhase.Ended;
            s.EndReason = reason;
            s.Events.Add(SimEventType.RunEnded, 0, s.Player.Pos, s.TimeSeconds, (int)reason);
        }

        /// <summary>기둥·바위 묶음 6~10개 (기획서 3.1). 시작 지점 주변·가장자리·서로 겹침은 피함.</summary>
        static Pillar[] MakePillars(ulong seed)
        {
            var rng = new Rng(seed).Fork(10);
            int want = rng.Range(Balance.PillarCountMin, Balance.PillarCountMax + 1);
            var list = new Pillar[want];
            int made = 0;
            var mid = new Vec2(Balance.MapSize * 0.5f, Balance.MapSize * 0.5f);
            for (int attempt = 0; attempt < 400 && made < want; attempt++)
            {
                float r = rng.Range(Balance.PillarRadiusMin, Balance.PillarRadiusMax);
                var pos = new Vec2(rng.Range(Balance.PillarEdgeMargin, Balance.MapSize - Balance.PillarEdgeMargin),
                                   rng.Range(Balance.PillarEdgeMargin, Balance.MapSize - Balance.PillarEdgeMargin));
                if (Vec2.Distance(pos, mid) < Balance.PillarClearCenter) continue;
                bool clash = false;
                for (int i = 0; i < made; i++)
                    if (Vec2.Distance(pos, list[i].Pos) < r + list[i].Radius + 4f) { clash = true; break; }
                if (clash) continue;
                list[made].Pos = pos;
                list[made].Radius = r;
                made++;
            }
            if (made == want) return list;
            var trimmed = new Pillar[made];
            for (int i = 0; i < made; i++) trimmed[i] = list[i];
            return trimmed;
        }
    }
}
