using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 판 하나를 돌리는 진입점. Step 한 번 = 1/30초.
    /// 순서: 입력 → 플레이어 이동 → 정예·포위 물결·보스(M6) → 스폰 → 격자 → 적 이동(역할별 행동) → 스킬 → 발사체 → 분신 → 장판(+붉은 장판)
    /// → 재 터짐 → 접촉 → 구슬(영혼·불씨) → 오브젝트 → 사망 정리 → 종료 판정 → 레벨업 카드 → 영혼 → 합성
    /// (선택 창이 뜨면 Phase가 바뀌고 고를 때까지 Step은 멈춤). 12:00 보스 등장 때 Phase = BossIntro 1.5초 — 그동안 Step은
    /// 남은 틱만 세고 판 시간·엔티티는 안 움직임(S12 이름 띠).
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
            // 시작은 직업 기본 스킬 1개(Lv.1)뿐 (기획서 4.1). 전생의 기억(M4 각인·환생)이면 Lv.2
            MetaBonuses mb = config.MetaBonuses;
            SkillDef basic = SkillCatalog.Get(State.Job.BasicSkill);
            if (basic != null) State.Learn(0, basic, mb.StartBasicLevel >= 2 ? 2 : 1, Branch.None);
            MapObjects.Place(State);
            Build.Refresh(State); // 각인·윤회 보너스(최대 체력·피해·속도·반경 …)
            if (mb.StartLevels > 0)
            {
                // 첫 숨(각인): 시작 레벨 +n → 그만큼 카드를 먼저 고름
                State.Level += mb.StartLevels;
                State.PendingLevelUps += mb.StartLevels;
                Pending.Resume(State);
            }
        }

        // ---------- 영혼·합성·봉인·보류 (계획 M3) ----------
        public bool ChooseSoul(SoulAction action, int replaceSlot = -1) { return SoulRules.Choose(State, action, replaceSlot); }
        public bool ChooseFusion(int index) { return FusionRules.Choose(State, index); }
        public bool SkipFusion() { return FusionRules.Skip(State); }
        public bool Seal(int index) { return Leveling.Seal(State, index); }
        public bool Hold(int index) { return Leveling.Hold(State, index); }

        /// <summary>중도 포기(기획서 3.2: 얻은 혼불 100% 유지). 판이 끝남.</summary>
        public void GiveUp()
        {
            if (State.Phase == RunPhase.Ended) return;
            End(State, RunEndReason.GaveUp);
        }

        /// <summary>
        /// 개발용 시간 건너뛰기(기획서 12.9 치트, M6: 보스를 바로 보려고). seconds 직전으로 판 시간을 옮김 — 그 사이 정예·포위 물결은
        /// 건너뜀(한꺼번에 안 나오게). 판 중(Playing)에만, 앞으로만. 옮겼으면 true.
        /// </summary>
        public bool DebugSkipTo(float seconds)
        {
            RunState s = State;
            int tick = (int)(seconds * Balance.TicksPerSecond) - 1;
            if (s.Phase != RunPhase.Playing || tick <= s.Tick) return false;
            s.Tick = tick;
            s.TimeSeconds = tick / (float)Balance.TicksPerSecond;
            while (s.EliteWave < Elites.Times.Length && Elites.Times[s.EliteWave] < seconds) s.EliteWave++;
            while (s.WaveIndex < EnemyBehaviors.WaveTimes.Length && EnemyBehaviors.WaveTimes[s.WaveIndex] < seconds) s.WaveIndex++;
            return true;
        }

        // ---------- 카드 (계획 M2: Choose/Reroll/Skip) ----------
        public bool Choose(int index) { return Leveling.Choose(State, index); }
        public bool Reroll() { return Leveling.Reroll(State); }
        public bool Skip() { return Leveling.Skip(State); }

        /// <summary>Lv.5 이동형 스킬을 회피 버튼에 낌(기획서 4.6 ③). slot = -1이면 구르기로 되돌림.</summary>
        public bool EquipDodge(int slot)
        {
            if (slot < 0) { State.DodgeSkillSlot = -1; return true; }
            SkillRuntime rt = State.SlotAt(slot);
            if (rt == null || rt.IsEmpty || !rt.Def.IsMovement || rt.Level < Balance.MaxSkillLevel || slot >= Balance.MaxSlots) return false;
            State.DodgeSkillSlot = slot;
            return true;
        }

        /// <summary>회피 버튼에 낄 수 있는 칸(없으면 -1).</summary>
        public int DodgeEquipCandidate()
        {
            for (int i = 0; i < Balance.MaxSlots; i++)
            {
                SkillRuntime rt = State.Slots[i];
                if (!rt.IsEmpty && rt.Def.IsMovement && rt.Level >= Balance.MaxSkillLevel) return i;
            }
            return -1;
        }

        public void Step(in InputFrame input)
        {
            RunState s = State;
            s.Events.Clear();
            if (s.Phase == RunPhase.BossIntro)
            {
                if (--s.BossIntroTicks <= 0) { s.BossIntroTicks = 0; s.Phase = RunPhase.Playing; }
                return;
            }
            if (s.Phase != RunPhase.Playing) return;

            s.Tick++;
            s.TimeSeconds = s.Tick / (float)Balance.TicksPerSecond;
            SavePrevious(s);

            Movement.MovePlayer(s, input);
            if (s.Config.AutoSpawn && s.Config.Events)
            {
                Elites.Update(s);              // 3:00 · 6:00 · 9:00 정예
                EnemyBehaviors.UpdateWaves(s); // 4:30 · 7:30 포위 물결
                Boss.Update(s);                // 12:00 구역 보스 (M6) — 나오면 Phase = BossIntro
            }
            Spawner.Update(s);
            s.Grid.Rebuild(s.Enemies);
            Movement.MoveEnemies(s);
            Spawner.RecycleFar(s);
            s.Grid.Rebuild(s.Enemies);        // 움직인 뒤 위치로 다시 담음(질의 정확도)
            SkillSystem.Update(s, input);
            Combat.UpdateProjectiles(s);
            Clones.Update(s);
            Fields.Update(s);
            Combat.FlushBursts(s);
            Combat.Contact(s);
            Pickups.Update(s);
            MapObjects.Update(s);
            Combat.RemoveDead(s);
            s.Grid.Rebuild(s.Enemies);        // 다음 틱 전까지 바깥(봇·View)이 질의해도 맞게
            CheckEnd(s);
            if (s.Phase == RunPhase.Playing) Leveling.Check(s); // 보스 등장 틱(BossIntro)엔 미룸 → 띠가 끝난 다음 틱
            if (s.Phase == RunPhase.Playing) Pending.Resume(s); // 주운 영혼·불씨 → 선택 창
        }

        static void SavePrevious(RunState s)
        {
            s.Player.PrevPos = s.Player.Pos;
            for (int i = 0; i < s.Enemies.Count; i++) s.Enemies[i].PrevPos = s.Enemies[i].Pos;
            for (int i = 0; i < s.Projectiles.Count; i++) s.Projectiles[i].PrevPos = s.Projectiles[i].Pos;
            for (int i = 0; i < s.Pickups.Count; i++) s.Pickups[i].PrevPos = s.Pickups[i].Pos;
            for (int i = 0; i < s.Clones.Count; i++) s.Clones[i].PrevPos = s.Clones[i].Pos;
        }

        static void CheckEnd(RunState s)
        {
            if (s.BossKilled) End(s, RunEndReason.Won);   // 같은 틱에 쓰러져도 보스를 잡았으면 승리
            else if (s.Player.Hp <= 0f) End(s, RunEndReason.Died);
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
