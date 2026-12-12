using System;
using System.Collections.Generic;
using System.Reflection;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// M3: 그릇·직업 재능, 패시브, 영혼 흡수, 합성. 재능·합성은 "화면에서 보이는 변화"를 플레이로 확인한다
    /// (값만이 아니라 실제로 나간 발사체 수·맞은 적 수·폭발 반경·사건 수가 달라지는지).
    /// </summary>
    public static class GrowthTests
    {
        // ---------- 도우미 ----------

        static RunSim Lab(string job = "swordsman", bool god = true)
        {
            var sim = new RunSim(new RunConfig { Seed = 3, JobId = job, AutoSpawn = false, Pillars = false, MapObjects = false, GodMode = god });
            var s = sim.State;
            for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear();
            return sim;
        }

        static void Give(RunState s, string talentId, int level)
        {
            var t = Talents.Get(talentId);
            Check.True(t != null, "재능 " + talentId);
            while (Talents.LevelOf(s, t) < level) Check.True(Talents.Raise(s, t), talentId + " 올림");
            Build.Refresh(s);
        }

        static void GivePassive(RunState s, string id, int level)
        {
            var p = Passives.Get(id);
            while (PassiveRules.LevelOf(s, p) < level) Check.True(PassiveRules.Raise(s, p), id + " 올림");
            Build.Refresh(s);
        }

        static Enemy Dummy(RunState s, Vec2 pos, int type = Enemies.SlimeGreen)
        {
            var e = Spawner.SpawnEnemy(s, type, pos);
            e.Hp = e.MaxHp = 1e6f;
            e.Speed = 0f;
            e.Weight = 1000f; // 안 밀려남(사거리 밖으로 밀려나 발동 횟수가 줄지 않게)
            return e;
        }

        /// <summary>한 번 쏘고(CastNow) 재사용을 막은 채 ticks 돌림. 사건·새 발사체를 셈.</summary>
        sealed class Play
        {
            public int Shots, Explosions, Impacts, Fired, LifeDrops;
            public float MaxExplosionRadius, MaxShotRadius;
            public readonly HashSet<int> HitIds = new HashSet<int>();
        }

        static Play Watch(RunSim sim, int ticks, bool once = true)
        {
            var s = sim.State;
            var pl = new Play();
            var seen = new HashSet<int>();
            SkillSystem.CastNow(s, 0);
            Collect(s, pl, seen);
            for (int t = 0; t < ticks; t++)
            {
                if (once && s.Slots[0].VolleysLeft == 0) s.Slots[0].CooldownLeft = 99f;
                sim.Step(new InputFrame(Vec2.Zero));
                Collect(s, pl, seen);
            }
            return pl;
        }

        static void Collect(RunState s, Play pl, HashSet<int> seen)
        {
            for (int k = 0; k < s.Events.Count; k++)
            {
                var ev = s.Events[k];
                switch (ev.Type)
                {
                    case SimEventType.Explosion: pl.Explosions++; pl.MaxExplosionRadius = Math.Max(pl.MaxExplosionRadius, ev.Value); break;
                    case SimEventType.TelegraphHit: pl.Impacts++; break;
                    case SimEventType.EnemyHit: pl.HitIds.Add(ev.Id); break;
                    case SimEventType.SkillFired: pl.Fired++; break;
                    case SimEventType.LifeDrop: pl.LifeDrops++; break;
                }
            }
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                var p = s.Projectiles[i];
                if (p.P == null || p.Hostile) continue;
                if (seen.Add(p.Id)) pl.Shots++;
                pl.MaxShotRadius = Math.Max(pl.MaxShotRadius, p.Radius);
            }
        }

        // ---------- 수정치 ----------

        [Test]
        public static void Talent_PiercingBreathThreeAddsPierceToAllProjectiles()
        {
            var sim = Lab("archer");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("quick_shot"), 1, Branch.None);
            s.Learn(1, SkillCatalog.Get("sword_wave"), 2, Branch.None);
            s.Learn(2, SkillCatalog.Get("piercing_shot"), 1, Branch.None);
            s.Learn(3, SkillCatalog.Get("meteor"), 1, Branch.None);
            Give(s, "piercing_breath", 3);
            Check.Equal(0 + 3, s.Slots[0].Current.Pierce, "속사 관통 +3");
            Check.Equal(2 + 3, s.Slots[1].Current.Pierce, "검기 Lv.2 관통 2 → 5");
            Check.Equal(-1, s.Slots[2].Current.Pierce, "무한 관통은 그대로");
            Check.Equal(SkillCatalog.Get("meteor").L1.Pierce, s.Slots[3].Current.Pierce, "범위 스킬(발사체 아님)은 안 바뀜");
        }

        [Test]
        public static void Talent_WideVesselRadiusTimesOnePointFive()
        {
            var sim = Lab("fire_mage");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("meteor"), 2, Branch.None);
            s.Learn(1, SkillCatalog.Get("flame_cloak"), 1, Branch.None);
            Give(s, "wide_vessel", 3);
            Check.Near(2.2 * 1.5, s.Slots[0].Current.Radius, 1e-4, "메테오 반경 ×1.5");
            Check.Near(2.2 * 1.5, s.Slots[0].Current.LingerRadius, 1e-4, "그을린 자국도 ×1.5");
            Check.Near(1.5 * 1.5, s.Slots[1].Current.Radius, 1e-4, "불 고리 반경 ×1.5");
        }

        [Test]
        public static void Talent_JobTalentOnlyThatJobsSkills()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("sword_wave"), 1, Branch.None);
            s.Learn(1, SkillCatalog.Get("throwing_knife"), 1, Branch.None); // 공통 스킬(태그는 같은 steel)
            Give(s, "blade_edge", 3);
            Check.Near(0.45 * 1.6, s.Slots[0].Current.Size, 1e-4, "검기 폭 +60%");
            Check.Near(SkillCatalog.Get("throwing_knife").L1.Size, s.Slots[1].Current.Size, 1e-6, "공통 단검은 그대로");
            var other = Talents.Get("hawk_eye");
            Check.False(Talents.InPool(s, other), "다른 직업 재능은 풀에 없음");
        }

        [Test]
        public static void Talent_FifthVesselTalentNeverOffered()
        {
            var sim = Lab("fire_mage");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("fire_bolt"), 3, Branch.A);
            foreach (var id in new[] { "piercing_breath", "thick_soul", "wide_vessel", "quick_pulse" }) Give(s, id, 1);
            Check.Equal(4, Talents.VesselCount(s), "그릇 재능 4칸 참");
            for (int round = 0; round < 300; round++)
            {
                s.Level = 10; s.PendingLevelUps = 1; s.Phase = RunPhase.ChoosingCard;
                CardGenerator.Generate(s);
                for (int i = 0; i < s.OfferCount; i++)
                {
                    var c = s.Offer[i];
                    if (c.Kind == CardKind.Talent && c.Talent.Kind == TalentKind.Vessel)
                        Check.True(c.FromLevel >= 1, "새 그릇 재능(5번째)은 안 나옴: " + c.Talent.Id);
                }
            }
            Check.False(Talents.Raise(s, Talents.Get("pulling_hand")), "5번째는 얻기도 안 됨");
        }

        [Test]
        public static void Talent_LockedAndOutOfScopeNotOffered()
        {
            var sw = Lab("swordsman").State;
            var split = Talents.Get("splitting_soul");
            var echo = Talents.Get("echo");
            Check.False(Talents.InPool(sw, split), "갈라지는 혼: 검사는 해금 전엔 없음");
            Check.True(Talents.InPool(Lab("archer").State, split), "궁수는 궁합이라 해금 없이 나옴");
            var opened = new RunSim(new RunConfig { Seed = 3, JobId = "swordsman", AutoSpawn = false, UnlockedTalents = new[] { "talent:splitting_soul", "talent:echo" } }).State;
            Check.True(Talents.InPool(opened, split), "해금하면 나옴");
            Check.False(Talents.InPool(opened, echo), "첫 플레이어블 밖(메아리)은 해금해도 안 나옴");
            int inPool = 0;
            foreach (var t in Talents.All) if (t.Kind == TalentKind.Vessel && Talents.InPool(Lab("fire_mage").State, t)) inPool++;
            Check.Equal(7, inPool, "화염마법사 첫 판 그릇 재능 풀 = 처음부터 6 + 여진(궁합)");
        }

        // ---------- 재능이 화면에서 보이는 변화 (단계 0 → 1 → 2 → 3이 플레이에서 매번 달라짐) ----------

        static float Probe(string talentId, int level)
        {
            switch (talentId)
            {
                case "piercing_breath":
                {
                    // 검기 1발이 한 줄로 선 적 몇 마리를 꿰뚫나
                    var sim = Lab("swordsman"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("sword_wave"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    for (int i = 0; i < 6; i++) Dummy(s, s.Player.Pos + new Vec2(1.5f + i * 0.9f, 0f));
                    s.Grid.Rebuild(s.Enemies);
                    return Watch(sim, 30).HitIds.Count;
                }
                case "thick_soul":
                {
                    var sim = Lab("swordsman"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("sword_wave"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    return Watch(sim, 3).MaxShotRadius;
                }
                case "wide_vessel":
                {
                    var sim = Lab("fire_mage"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("meteor"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    Dummy(s, s.Player.Pos + new Vec2(4f, 0f)); s.Grid.Rebuild(s.Enemies);
                    return Watch(sim, 40).MaxExplosionRadius;
                }
                case "quick_pulse":
                {
                    var sim = Lab("fire_mage"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("fire_bolt"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    Dummy(s, s.Player.Pos + new Vec2(2f, 0f)); s.Grid.Rebuild(s.Enemies); // M7a: 검사 기본 = 근거리 베기(반경 2.2)라 2칸에
                    return Watch(sim, 900, false).Fired; // 30초 동안 몇 번 나가나
                }
                case "pulling_hand":
                {
                    // 몇 칸 떨어진 구슬까지 끌려오나(0.5칸 간격 구슬 줄)
                    var sim = Lab("swordsman"); var s = sim.State;
                    if (level > 0) Give(s, talentId, level);
                    for (int i = 0; i < 10; i++) Pickups.Drop(s, s.Player.Pos + new Vec2(1f + i * 0.5f, 0f), 0.001f);
                    for (int t = 0; t < 20; t++) sim.Step(new InputFrame(Vec2.Zero));
                    return 10 - s.Pickups.Count;
                }
                case "second_look":
                {
                    var sim = Lab("swordsman"); var s = sim.State;
                    if (level > 0) Give(s, talentId, level);
                    return s.RerollsLeft;
                }
                case "splitting_soul":
                {
                    var sim = Lab("archer"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("quick_shot"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    Dummy(s, s.Player.Pos + new Vec2(5f, 0f)); s.Grid.Rebuild(s.Enemies);
                    return Watch(sim, 2).Shots; // 한 번에 나간 화살 수
                }
                case "aftershock":
                {
                    var sim = Lab("fire_mage"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("meteor"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    Dummy(s, s.Player.Pos + new Vec2(4f, 0f)); s.Grid.Rebuild(s.Enemies);
                    return Watch(sim, 60).Explosions; // 운석 1 + 2차 폭발 n
                }
                case "blade_edge":
                {
                    var sim = Lab("swordsman"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("sword_wave"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    return Watch(sim, 3).MaxShotRadius;
                }
                case "hawk_eye":
                {
                    var sim = Lab("archer"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("quick_shot"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    return Watch(sim, 3).MaxShotRadius;
                }
                case "spreading_fire":
                {
                    var sim = Lab("fire_mage"); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get("meteor"), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    Dummy(s, s.Player.Pos + new Vec2(4f, 0f)); s.Grid.Rebuild(s.Enemies);
                    return Watch(sim, 40).MaxExplosionRadius;
                }
                default:
                {
                    // 재사용 재능(검의 호흡·화살통·불씨): 30초 동안 기본 스킬이 몇 번 나가나
                    var t = Talents.Get(talentId);
                    var sim = Lab(t.Job); var s = sim.State;
                    s.Learn(0, SkillCatalog.Get(Jobs.Get(t.Job).BasicSkill), 1, Branch.None);
                    if (level > 0) Give(s, talentId, level);
                    Dummy(s, s.Player.Pos + new Vec2(2f, 0f)); s.Grid.Rebuild(s.Enemies); // M7a: 검사 기본 = 근거리 베기(반경 2.2)라 2칸에
                    return Watch(sim, 900, false).Fired;
                }
            }
        }

        [Test]
        public static void Talent_EveryStageLooksDifferentInPlay()
        {
            var problems = new List<string>();
            foreach (var t in Talents.All)
            {
                if (!t.InFirstPlayable) continue;
                var v = new float[4];
                for (int lv = 0; lv <= 3; lv++) v[lv] = Probe(t.Id, lv);
                Log.Info(t.Name + " 단계 0~3: " + string.Join(" → ", v));
                for (int lv = 1; lv <= 3; lv++) if (!(v[lv] > v[lv - 1])) problems.Add(t.Id + " " + (lv - 1) + "→" + lv + " (" + v[lv - 1] + " → " + v[lv] + ")");
            }
            Check.True(problems.Count == 0, "플레이에서 안 달라지는 재능 단계: " + string.Join("; ", problems));
        }

        // ---------- 패시브 ----------

        [Test]
        public static void Passive_StatsApply()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            GivePassive(s, "tough_body", 3);
            Check.Near(150, s.Player.MaxHp, 1e-3, "질긴 몸 3 → 최대 체력 ×1.5");
            Check.Near(150, s.Player.Hp, 1e-3, "늘어난 만큼 채움");
            GivePassive(s, "sturdy_legs", 2);
            Check.Near(Balance.PlayerSpeed * 1.12, s.Player.MoveSpeed, 1e-4, "굳센 다리 2 → 속도 +12%");
            GivePassive(s, "hunter_sense", 3);
            Pickups.Drop(s, s.Player.Pos, 4f);
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Near(5.0, s.TotalXp, 1e-3, "사냥꾼의 감 3 → 경험치 ×1.25");
            Check.False(Talents.Raise(s, Talents.Get("quick_pulse")) == false, "재능은 따로");
            Check.Equal(3, s.PassiveCount, "패시브 3칸 사용");
            GivePassive(s, "vampiric", 1);
            Check.False(PassiveRules.Raise(s, Passives.Get("sharp_eye")), "5번째 패시브는 못 얻음(칸 4)");
        }

        [Test]
        public static void Passive_CritExecuteAndKillHeal()
        {
            var sim = Lab("swordsman", false);
            var s = sim.State;
            GivePassive(s, "sharp_eye", 3); // 25%
            var e = Dummy(s, s.Player.Pos + new Vec2(5f, 0f));
            int crits = 0;
            const int N = 4000;
            for (int i = 0; i < N; i++)
            {
                float before = e.Hp;
                Combat.DamageEnemy(s, e, 10f, Vec2.Zero, 0f, -1);
                if (before - e.Hp > 10.5f) crits++;
            }
            Check.Near(0.25, crits / (double)N, 0.03, "치명타 25%");

            var sim2 = Lab("swordsman", false);
            var s2 = sim2.State;
            GivePassive(s2, "finishing_blow", 2);
            var low = Dummy(s2, s2.Player.Pos + new Vec2(5f, 0f));
            low.Hp = low.MaxHp * 0.2f;
            float h = low.Hp;
            Combat.DamageEnemy(s2, low, 10f, Vec2.Zero, 0f, -1);
            Check.Near(15, h - low.Hp, 1e-2, "마무리 일격 2 → 30% 아래 적에게 +50%");

            GivePassive(s2, "vampiric", 3);
            s2.Player.Hp = 50f;
            var weak = Spawner.SpawnEnemy(s2, Enemies.SlimeGreen, s2.Player.Pos + new Vec2(6f, 0f));
            Combat.DamageEnemy(s2, weak, 1000f, Vec2.Zero, 0f, -1);
            Check.Near(51, s2.Player.Hp, 1e-3, "흡혈 본능 3 → 처치마다 +1");
        }

        // ---------- 영혼 ----------

        /// <summary>그 창이 뜰 때까지 진행(사이에 뜬 레벨업 카드는 건너뜀 — 큰 구슬로 레벨이 오르므로).</summary>
        static void Until(RunSim sim, RunPhase want)
        {
            for (int guard = 0; guard < 300 && sim.State.Phase != want; guard++)
            {
                if (sim.State.Phase == RunPhase.ChoosingCard) sim.Skip();
                else sim.Step(new InputFrame(Vec2.Zero));
            }
        }

        static void Pick(RunSim sim, string soulId)
        {
            SoulRules.Enqueue(sim.State, Souls.IndexOf(soulId));
            Pending.Resume(sim.State);
            Check.Equal(RunPhase.ChoosingSoul, sim.State.Phase, "영혼 창");
        }

        [Test]
        public static void Soul_EliteDropsSoulAndEmberAndPickupStopsGame()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            var elite = Elites.Spawn(s, 1, s.Player.Pos + new Vec2(1.2f, 0f));
            Check.Near(10 * Balance.EliteHpMul, elite.MaxHp, 1e-3, "정예 체력 = 10 × EliteHpMul (0분)");
            Combat.DamageEnemy(s, elite, 1e6f, Vec2.Zero, 0f, -1);
            int souls = 0, embers = 0, orbs = 0;
            for (int i = 0; i < s.Pickups.Count; i++)
            {
                if (s.Pickups[i].Kind == PickupKind.Soul) { souls++; Check.Equal(Souls.IndexOf("soul_berserker"), s.Pickups[i].SoulIndex, "정예 영혼"); }
                if (s.Pickups[i].Kind == PickupKind.Ember) embers++;
                if (s.Pickups[i].Kind == PickupKind.Xp) orbs++;
            }
            Check.Equal(1, souls, "영혼 1");
            Check.Equal(1, embers, "불씨 1");
            Check.Equal(1, orbs, "큰 구슬 1");
            Check.Equal(1, s.EliteKills, "정예 처치 수");
            // 영혼·불씨를 줍는 순서대로 창이 뜸(둘 다 정지)
            bool sawSoul = false, sawFusion = false;
            for (int guard = 0; guard < 400 && !(sawSoul && sawFusion); guard++)
            {
                if (s.Phase == RunPhase.ChoosingCard) { sim.Skip(); continue; }
                if (s.Phase == RunPhase.ChoosingSoul || s.Phase == RunPhase.ChoosingFusion)
                {
                    int tick = s.Tick;
                    sim.Step(new InputFrame(Vec2.Zero));
                    Check.Equal(tick, s.Tick, "고르는 동안 시간 안 감");
                    if (s.Phase == RunPhase.ChoosingSoul) { sawSoul = true; Check.True(sim.ChooseSoul(SoulAction.Absorb), "담기"); }
                    else { sawFusion = true; Check.Equal(0, s.FusionOfferCount, "가능한 합성 없음"); Check.True(sim.SkipFusion(), "넘기기"); }
                    continue;
                }
                sim.Step(new InputFrame(Vec2.Zero));
            }
            Check.True(sawSoul, "영혼을 주우면 영혼 창");
            Check.True(sawFusion, "불씨를 주우면 합성 창");
            Check.True(SoulRules.Has(s, "soul_berserker"), "광전사 영혼 담음");
        }

        [Test]
        public static void Soul_NormalDropRateMatchesBalance()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            int drops = 0;
            const int N = 20000;
            for (int i = 0; i < N; i++)
            {
                var e = Spawner.SpawnEnemy(s, Enemies.SlimeGreen, s.Player.Pos + new Vec2(8f, 0f));
                int before = s.SoulsDropped;
                Combat.DamageEnemy(s, e, 1e6f, Vec2.Zero, 0f, -1);
                drops += s.SoulsDropped - before;
                Combat.RemoveDead(s);
                if (s.Pickups.Count > 900) { s.Pickups.Clear(); s.SpecialPickups = 0; }
            }
            Check.Near(Balance.SoulDropNormal, drops / (double)N, 0.0012, "일반 적 영혼 (기획서 0.4% → M6 0.2%)");
        }

        [Test]
        public static void Soul_AbsorbChangesBodyAndBonuses()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("sword_wave"), 1, Branch.None);
            float knock0 = s.Slots[0].Current.Knockback, r0 = s.Player.Radius, w0 = s.Player.Weight;
            Pick(sim, "soul_boar");
            Check.True(sim.ChooseSoul(SoulAction.Absorb), "담기");
            Check.Equal(RunPhase.Playing, s.Phase, "판으로");
            Check.Near(w0 + 0.35, s.Player.Weight, 1e-4, "몸무게 +0.35");
            Check.True(s.Player.Radius > r0, "몸이 커짐(피격 판정 ↑)");
            Check.Near(knock0 * 1.3, s.Slots[0].Current.Knockback, 1e-4, "밀쳐 냄 +30% (스킬 변형)");
            Check.Near(105, s.Player.MaxHp, 1e-3, "특징 보너스 최대 체력 +5%");
            Check.Equal("boar", s.LookKey, "외형 키");
            bool ev = false;
            for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.SoulAbsorbed) ev = true;
            Check.True(ev, "SoulAbsorbed 사건");

            // 보이는 변화: 같은 검기에 맞은 적이 더 멀리 밀려남(몸무게 비율 × 밀쳐 냄 배율)
            var plain = Lab("swordsman").State;
            plain.Learn(0, SkillCatalog.Get("sword_wave"), 1, Branch.None);
            var a = Dummy(plain, plain.Player.Pos + new Vec2(5f, 0f));
            Combat.DamageEnemy(plain, a, 1f, new Vec2(1f, 0f), plain.Slots[0].Current.Knockback, 0);
            var b = Dummy(s, s.Player.Pos + new Vec2(5f, 0f));
            Combat.DamageEnemy(s, b, 1f, new Vec2(1f, 0f), s.Slots[0].Current.Knockback, 0);
            Check.True(b.KnockVel.Length > a.KnockVel.Length * 1.5f, "멧돼지 영혼 → 밀쳐 내는 힘이 눈에 띄게 큼");
        }

        [Test]
        public static void Soul_SameSoulLevelsUpWithoutSlot()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            Pick(sim, "soul_wolf"); sim.ChooseSoul(SoulAction.Absorb);
            Pick(sim, "soul_wolf"); sim.ChooseSoul(SoulAction.Absorb);
            Check.Equal(1, s.SoulCount, "칸 1개");
            Check.Equal(2, s.Souls[0].Level, "영혼 Lv.2");
            Check.Near(Balance.PlayerSpeed * 1.12, s.Player.MoveSpeed, 1e-4, "보너스 ×Lv (+6% × 2)");
        }

        [Test]
        public static void Soul_FullSlotsNeedReplaceOrBurn()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            foreach (var id in new[] { "soul_wolf", "soul_boar", "soul_void_eye" }) { Pick(sim, id); Check.True(sim.ChooseSoul(SoulAction.Absorb), id); }
            Check.Equal(3, s.SoulCount, "칸 3 참");
            Pick(sim, "soul_slime_green");
            Check.True(SoulRules.NeedsReplace(s), "교체 필요");
            Check.False(sim.ChooseSoul(SoulAction.Absorb), "그냥 담기는 안 됨");
            Check.True(sim.ChooseSoul(SoulAction.Replace, 1), "1번 칸과 교체");
            Check.Equal("soul_slime_green", s.Souls[1].Def.Id, "교체됨");
            Check.False(SoulRules.Has(s, "soul_boar"), "멧돼지 빠짐");
            Pick(sim, "soul_slime_blue");
            float xp = s.Xp;
            Check.True(sim.ChooseSoul(SoulAction.Burn), "태우기");
            Check.True(s.Xp > xp, "태우면 경험치");
            Check.Equal(3, s.SoulCount, "칸 그대로");
        }

        // ---------- 합성 ----------

        static void Ember(RunSim sim)
        {
            sim.State.PendingEmbers++;
            Pending.Resume(sim.State);
            Check.Equal(RunPhase.ChoosingFusion, sim.State.Phase, "합성 창");
        }

        [Test]
        public static void Fusion_ConditionsMetOrFallback()
        {
            var sim = Lab("swordsman", false);
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("sword_wave"), 3, Branch.A);
            s.Learn(1, SkillCatalog.Get("whirl"), 5, Branch.B);
            Ember(sim);
            Check.Equal(0, s.FusionOfferCount, "짝 패시브가 없으면 합성 없음");
            s.Player.Hp = 20f;
            Check.True(sim.SkipFusion(), "넘기기");
            Check.Equal(4, s.Slots[0].Level, "스킬 강화 1 (검기 Lv.3 → 4)");
            Check.Near(20 + 30, s.Player.Hp, 1e-3, "HP 30%");
            Check.Equal(RunPhase.Playing, s.Phase, "판으로");

            GivePassive(s, "vampiric", 1);
            Ember(sim);
            Check.Equal(1, s.FusionOfferCount, "흡혈 본능 + 회전 베기 Lv.5 → 피안개 선풍");
            Check.Equal("blood_mist_cyclone", s.FusionOffer[0].Def.Id, "합성 id");
            int active = s.ActiveCount;
            Check.True(sim.ChooseFusion(0), "합성");
            Check.Equal(active, s.ActiveCount, "각성은 같은 칸");
            Check.Equal("blood_mist_cyclone_b", s.Slots[1].Def.Id, "B 갈래 결과");
            Check.Equal(1, s.FusionsDone.Count, "합성 1회");
            Ember(sim);
            Check.Equal(0, s.FusionOfferCount, "합성 결과는 다시 재료가 못 됨");
            sim.SkipFusion();
            // 회전 베기가 새 스킬 카드로 다시 나오지 않음
            for (int round = 0; round < 200; round++)
            {
                s.Level = 9; s.PendingLevelUps = 1; s.Phase = RunPhase.ChoosingCard;
                CardGenerator.Generate(s);
                for (int i = 0; i < s.OfferCount; i++) Check.False(s.Offer[i].Skill != null && s.Offer[i].Skill.Id == "whirl", "회전 베기 다시 안 나옴");
            }
        }

        [Test]
        public static void Fusion_MergeReturnsASlot()
        {
            var sim = Lab("archer");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("quick_shot"), 5, Branch.A);
            s.Learn(1, SkillCatalog.Get("arrow_rain"), 2, Branch.None);
            s.Learn(2, SkillCatalog.Get("powder_trap"), 5, Branch.B); // M6: 혼불 연사 = 속사 + 화약 덫(둘 다 궁수 풀)
            Ember(sim);
            Check.Equal(1, s.FusionOfferCount, "혼불 연사 가능");
            Check.True(sim.ChooseFusion(0), "융합");
            Check.Equal(2, s.ActiveCount, "칸 1개 반환(3 → 2)");
            Check.True(s.Slots[2].IsEmpty, "화약 덫 칸 비움");
            Check.Equal("soulfire_volley_a", s.Slots[0].Def.Id, "A 갈래 결과");
            Check.True(s.SkillTaken(SkillCatalog.Get("powder_trap")), "재료 B도 다시 안 나옴");
        }

        [Test]
        public static void Fusion_EveryFusionCanBeBuiltInsideOneJob()
        {
            // M6: 첫 플레이어블은 계승 재능이 없음 → 합성마다 재료(스킬)가 한 직업의 카드 풀 안에 다 있어야 함
            foreach (var f in Fusions.All)
            {
                bool ok = false;
                foreach (var j in Jobs.All)
                {
                    bool a = System.Array.IndexOf(j.SkillPool, f.SkillA) >= 0;
                    bool b = f.Kind != FusionKind.Merge || System.Array.IndexOf(j.SkillPool, f.MaterialB) >= 0;
                    if (a && b) ok = true;
                }
                Check.True(ok, f.Name + ": 한 직업 안에서 재료를 모을 수 있음");
            }
        }

        [Test]
        public static void Cards_FusionMaterialsWeighMore()
        {
            // M6: 검사가 회전 베기를 가졌으면 흡혈 본능(짝) 패시브가 다른 패시브보다 자주 나옴
            var sim = Lab("swordsman");
            var s = sim.State;
            s.Learn(1, SkillCatalog.Get("whirl"), 2, Branch.None);
            Check.Equal(Balance.CardWeightFusionPair, FusionRules.MaterialWeight(s, "vampiric"), "짝을 가졌으면 ×8");
            Check.Equal(1f, FusionRules.MaterialWeight(s, "sharp_eye"), "재료 아님 ×1");
            Check.Equal(1f, FusionRules.MaterialWeight(s, "deep_breath"), "다른 직업 합성 재료는 ×1(불꽃 두르기가 검사 풀에 없음)");
            var arch = Lab("archer").State;
            Check.Equal(Balance.CardWeightFusionMaterial, FusionRules.MaterialWeight(arch, "powder_trap"), "궁수: 화약 덫은 혼불 연사 재료 ×3");
            int vamp = 0, sharp = 0;
            for (int round = 0; round < 3000; round++)
            {
                s.Level = 9; s.PendingLevelUps = 1; s.Phase = RunPhase.ChoosingCard;
                CardGenerator.Generate(s);
                for (int i = 0; i < s.OfferCount; i++)
                {
                    if (s.Offer[i].Kind != CardKind.Passive) continue;
                    if (s.Offer[i].Passive.Id == "vampiric") vamp++;
                    if (s.Offer[i].Passive.Id == "sharp_eye") sharp++;
                }
            }
            Log.Info("패시브 카드 3,000번: 흡혈 본능 " + vamp + " · 날카로운 눈 " + sharp);
            Check.True(vamp > sharp * 2, "짝 패시브가 2배 넘게 자주(×8)");
        }

        static readonly HashSet<string> NotVisible = new HashSet<string> { "Damage", "Cooldown", "ColorTier", "FxKey", "ScreenShake" };

        [Test]
        public static void Fusion_KeepsBranchShapeAndAddsVisibleChange()
        {
            var fields = typeof(SkillParams).GetFields(BindingFlags.Public | BindingFlags.Instance);
            string[] keep = { "Emit", "Count", "BurstCount", "BackCount", "OrbitCount", "Repeats", "Returns", "Homing", "PulseCount", "ExtraClonesOnLast", "CrackSpikes", "LastBounce", "Persistent" };
            foreach (var f in Fusions.All)
            {
                var a = SkillCatalog.Get(f.SkillA);
                foreach (var b in new[] { Branch.A, Branch.B })
                {
                    var before = a.Stage(5, b);
                    var after = f.ResultFor(b).Stage(5, b);
                    foreach (var name in keep)
                    {
                        var fi = typeof(SkillParams).GetField(name);
                        Check.Equal(fi.GetValue(before), fi.GetValue(after), f.Id + " " + b + " 갈래 모양 유지: " + name);
                    }
                    var changed = new List<string>();
                    foreach (var fi in fields)
                        if (!NotVisible.Contains(fi.Name) && !Equals(fi.GetValue(before), fi.GetValue(after))) changed.Add(fi.Name);
                    Check.True(changed.Count > 0, f.Id + " " + b + ": 피해 말고 보이는 값이 하나 이상 바뀜");
                    Check.True(after.Damage >= before.Damage * 1.5f - 1e-3, f.Id + " 위력 ×1.5 이상");
                    Check.Equal(Fusions.ColorTierFusion, after.ColorTier, "합성 색 단계");
                }
            }
        }

        static RunSim FusedLab(string job, string fusion, Branch b)
        {
            var sim = Lab(job, false);
            var f = Fusions.Get(fusion);
            sim.State.Learn(0, f.ResultFor(b), 5, b);
            return sim;
        }

        static void Ring(RunState s, int n, float r)
        {
            for (int i = 0; i < n; i++) Dummy(s, s.Player.Pos + Vec2.FromAngle(i * 360f / n + 5f) * r);
            s.Grid.Rebuild(s.Enemies);
        }

        [Test]
        public static void Fusion_ResultsLookDifferentInPlay()
        {
            // 피안개 선풍: 맞힐 때마다 핏방울(회복) — 회전 베기 Lv.5에는 없음
            foreach (var b in new[] { Branch.A, Branch.B })
            {
                var plain = Lab("swordsman", false); plain.State.Learn(0, SkillCatalog.Get("whirl"), 5, b);
                plain.State.Player.Hp = 10f; Ring(plain.State, 8, 1.8f);
                var fused = FusedLab("swordsman", "blood_mist_cyclone", b);
                fused.State.Player.Hp = 10f; Ring(fused.State, 8, 1.8f);
                int p0 = Watch(plain, 45).LifeDrops, p1 = Watch(fused, 45).LifeDrops;
                Log.Info("피안개 선풍 " + b + ": 핏방울 " + p0 + " → " + p1 + ", 체력 " + plain.State.Player.Hp + " → " + fused.State.Player.Hp);
                Check.True(p0 == 0 && p1 > 0 && fused.State.Player.Hp > plain.State.Player.Hp, "피안개 선풍 " + b + ": 핏방울로 회복");
            }

            // 잿불 심장 B: 고리 반경이 숨 쉬듯 바뀜 / A·B: 안에서 죽은 적이 재가 되어 터짐
            {
                var sim = FusedLab("fire_mage", "ember_heart", Branch.B);
                var s = sim.State;
                SkillSystem.CastNow(s, 0);
                float min = float.MaxValue, max = 0f;
                for (int t = 0; t < 60; t++)
                {
                    sim.Step(new InputFrame(Vec2.Zero));
                    for (int i = 0; i < s.Fields.Count; i++)
                        if (s.Fields[i].Kind == FieldKind.Area && s.Fields[i].Follow) { min = Math.Min(min, s.Fields[i].Radius); max = Math.Max(max, s.Fields[i].Radius); }
                }
                Log.Info("잿불 심장 B 고리 반경 " + min.ToString("0.00") + " ~ " + max.ToString("0.00"));
                Check.True(max - min > 0.5f, "고리가 커졌다 작아짐");
            }
            foreach (var b in new[] { Branch.A, Branch.B })
            {
                int Bursts(RunSim sim)
                {
                    var s = sim.State;
                    for (int i = 0; i < 10; i++) Spawner.SpawnEnemy(s, Enemies.SlimeGreen, s.Player.Pos + Vec2.FromAngle(i * 36f) * 2.2f).Speed = 0f;
                    s.Grid.Rebuild(s.Enemies);
                    int n = 0;
                    SkillSystem.CastNow(s, 0);
                    for (int t = 0; t < 90; t++)
                    {
                        sim.Step(new InputFrame(Vec2.Zero));
                        for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.Explosion && Math.Abs(s.Events[k].Value - 1.8f) < 0.01f) n++; // 재 터짐 반경 1.8
                    }
                    return n;
                }
                var plain = Lab("fire_mage", false); plain.State.Learn(0, SkillCatalog.Get("flame_cloak"), 5, b);
                int n0 = Bursts(plain), n1 = Bursts(FusedLab("fire_mage", "ember_heart", b));
                Log.Info("잿불 심장 " + b + ": 재 터짐 " + n0 + " → " + n1);
                Check.True(n0 == 0 && n1 > 0, "잿불 심장 " + b + ": 죽은 적이 재가 되어 터짐");
            }

            // 혼불 연사: 화살이 맞을 때마다 폭발
            foreach (var b in new[] { Branch.A, Branch.B })
            {
                var plain = Lab("archer", false); plain.State.Learn(0, SkillCatalog.Get("quick_shot"), 5, b); Ring(plain.State, 12, 4f);
                var fused = FusedLab("archer", "soulfire_volley", b); Ring(fused.State, 12, 4f);
                int e0 = Watch(plain, 30).Explosions, e1 = Watch(fused, 30).Explosions;
                Log.Info("혼불 연사 " + b + ": 폭발 " + e0 + " → " + e1);
                Check.True(e1 >= e0 + 3, "혼불 연사 " + b + ": 맞을 때마다 폭발");
            }

            // 엄니 질주: 분신이 날아가는 길 위 적도 맞고 양옆으로 튕김(착지 전)
            foreach (var b in new[] { Branch.A, Branch.B })
            {
                int Path(RunSim sim)
                {
                    var s = sim.State;
                    for (int i = 0; i < 6; i++) Dummy(s, s.Player.Pos + new Vec2(8f, 0f) + Vec2.FromAngle(i * 60f) * 0.4f); // 착지점 무리
                    var mid = Dummy(s, s.Player.Pos + new Vec2(4f, 0.2f));                                               // 가는 길 위 1마리
                    s.Grid.Rebuild(s.Enemies);
                    SkillSystem.CastNow(s, 0);
                    for (int t = 0; t < 8; t++) sim.Step(new InputFrame(Vec2.Zero)); // 착지 전
                    return mid.Hp < mid.MaxHp ? 1 : 0;
                }
                var plain = Lab("swordsman", false); plain.State.Learn(0, SkillCatalog.Get("leap_shockwave"), 5, b);
                int h0 = Path(plain), h1 = Path(FusedLab("swordsman", "tusk_rush", b));
                Check.True(h0 == 0 && h1 == 1, "엄니 질주 " + b + ": 길 위 적이 착지 전에 맞음 (" + h0 + " → " + h1 + ")");
            }
        }

        [Test]
        public static void Fusion_CardShowsPairRing()
        {
            var sim = Lab("swordsman");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("whirl"), 4, Branch.A);
            bool sawPair = false;
            for (int round = 0; round < 300 && !sawPair; round++)
            {
                s.Level = 9; s.PendingLevelUps = 1; s.Phase = RunPhase.ChoosingCard;
                CardGenerator.Generate(s);
                for (int i = 0; i < s.OfferCount; i++)
                {
                    var c = s.Offer[i];
                    if (c.Kind == CardKind.Passive && c.Passive.Id == "vampiric") { Check.True(c.FusionPair, "흡혈 본능 카드에 짝 표시"); sawPair = true; }
                    if (c.Kind == CardKind.Passive && c.Passive.Id == "sharp_eye") Check.False(c.FusionPair, "짝 아닌 패시브는 표시 없음");
                }
            }
            Check.True(sawPair, "흡혈 본능 카드가 나옴");
        }

        // ---------- 봉인·보류·네 번째 장 (풀 밖이라 코드만) ----------

        [Test]
        public static void Cards_SealHoldAndFourthCard()
        {
            var sim = Lab("fire_mage");
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("fire_bolt"), 3, Branch.A);
            s.Level = 9; s.PendingLevelUps = 2; s.Phase = RunPhase.ChoosingCard;
            CardGenerator.Generate(s);
            Check.False(sim.Seal(0), "봉인 재능 없으면 안 됨");
            Check.False(sim.Hold(0), "보류 재능 없으면 안 됨");
            Give(s, "seal", 1); Give(s, "hold", 1); Give(s, "fourth_card", 1);
            CardGenerator.Generate(s);
            Check.Equal(4, s.OfferCount, "네 번째 장 → 4장");
            string sealedKey = s.Offer[0].Key;
            Check.True(sim.Seal(0), "봉인");
            for (int round = 0; round < 100; round++)
            {
                CardGenerator.Generate(s);
                for (int i = 0; i < s.OfferCount; i++) Check.True(s.Offer[i].Key != sealedKey, "봉인한 것은 다시 안 나옴");
            }
            int heldIdx = -1;
            for (int i = 0; i < s.OfferCount; i++) if (!s.Offer[i].IsBranch && s.Offer[i].Kind != CardKind.Stat) heldIdx = i;
            string heldKey = s.Offer[heldIdx].Key;
            Check.True(sim.Hold(heldIdx), "보류");
            Check.Equal(3, s.OfferCount, "보류한 카드는 이번엔 빠짐");
            int other = 0;
            while (s.Offer[other].Key == heldKey) other++;
            sim.Choose(other);
            Check.Equal(RunPhase.ChoosingCard, s.Phase, "다음 레벨업");
            Check.Equal(heldKey, s.Offer[0].Key, "보류한 카드가 다음 레벨업 맨 앞에");
        }

        // ---------- 공터 오브젝트 ----------

        [Test]
        public static void MapObjects_FountainHealsAltarBoostsXp()
        {
            var sim = new RunSim(new RunConfig { Seed = 8, AutoSpawn = false, GodMode = false });
            var s = sim.State;
            Check.Equal(2, s.ObjectCount, "샘·제단 2개");
            MapObject fountain = null, altar = null;
            for (int i = 0; i < s.ObjectCount; i++) { if (s.Objects[i].Kind == MapObjectKind.Fountain) fountain = s.Objects[i]; else altar = s.Objects[i]; }
            Check.True(Vec2.Distance(fountain.Pos, s.Player.Pos) >= 8f, "시작점에서 떨어져 있음");
            s.Player.Hp = 10f;
            s.Player.Pos = fountain.Pos;
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Near(s.Player.MaxHp, s.Player.Hp, 1e-3, "샘 → 체력 전부");
            Check.True(fountain.Used, "한 번만");
            s.Player.Pos = altar.Pos;
            sim.Step(new InputFrame(Vec2.Zero));
            Check.True(s.XpBoostLeft > 59f, "제단 60초");
            float xp = s.TotalXp;
            Pickups.Drop(s, s.Player.Pos, 2f);
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Near(3.0, s.TotalXp - xp, 1e-3, "경험치 ×1.5");
        }

        // ---------- 결정론·성능 (재능 4 + 합성 1) ----------

        static RunSim Built(ulong seed)
        {
            var sim = new RunSim(new RunConfig { Seed = seed, JobId = "fire_mage", GodMode = true, AutoSpawn = false });
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("fire_bolt"), 5, Branch.A);
            s.Learn(1, SkillCatalog.Get("meteor"), 5, Branch.A);
            s.Learn(2, Fusions.Get("ember_heart").ResultFor(Branch.B), 5, Branch.B);
            s.Learn(3, SkillCatalog.Get("throwing_knife"), 5, Branch.A);
            s.Learn(4, SkillCatalog.Get("leap_shockwave"), 5, Branch.A);
            foreach (var id in new[] { "splitting_soul", "wide_vessel", "quick_pulse", "aftershock" }) Give(s, id, 3);
            GivePassive(s, "sharp_eye", 3);
            return sim;
        }

        [Test]
        public static void Performance_FourTalentsAndFusion()
        {
            var sim = Built(9);
            var s = sim.State;
            var rng = new Rng(4321);
            var bot = new SimpleBot(9);
            void TopUp()
            {
                while (s.Enemies.Count < 300)
                {
                    var e = Spawner.SpawnEnemy(s, rng.Range(0, Enemies.Count - 1), new Vec2(rng.Range(2f, 62f), rng.Range(2f, 62f)));
                    e.Hp = e.MaxHp = 1e9f;
                }
                while (s.Pickups.Count < 400) Pickups.Drop(s, new Vec2(rng.Range(1f, 63f), rng.Range(1f, 63f)), 1f);
                while (bot.Resolve(sim)) { }
            }
            int tick = 0;
            for (int i = 0; i < 300; i++) { TopUp(); sim.Step(new InputFrame(Vec2.FromAngle(tick++ * 2f))); }
            long allocated = 0;
            var sw = new System.Diagnostics.Stopwatch();
            double sum = 0, max = 0;
            for (int i = 0; i < 2000; i++)
            {
                TopUp();
                var input = new InputFrame(Vec2.FromAngle(tick++ * 2f));
                long before = GC.GetAllocatedBytesForCurrentThread();
                sw.Restart();
                sim.Step(input);
                sw.Stop();
                if (i < 1000) allocated += GC.GetAllocatedBytesForCurrentThread() - before;
                double ms = sw.Elapsed.TotalMilliseconds;
                sum += ms;
                if (ms > max) max = ms;
            }
            double avg = sum / 2000;
            Log.Info("재능 4(3단계) + 합성 1 + 패시브 + Lv.5 스킬 5 + 적 300: 틱 평균 " + avg.ToString("0.000") + "ms, 최악 " + max.ToString("0.000") + "ms, 할당 " + allocated + "B");
            Check.Equal(0L, allocated, "1,000틱 할당 0바이트");
            Check.True(avg <= 1.0, "평균 ≤ 1.0ms (" + avg + ")");
            Check.True(max <= 3.0, "최악 ≤ 3ms (" + max + ")");
        }

        [Test]
        public static void Determinism_TenMinutesWithElitesSoulsFusion()
        {
            string Run(ulong seed, string job)
            {
                var sim = new RunSim(new RunConfig { Seed = seed, JobId = job, AutoUltimate = true, DurationSeconds = 600f });
                var bot = new SimpleBot(seed);
                while (sim.State.Phase != RunPhase.Ended) bot.Play(sim);
                var s = sim.State;
                return s.Tick + " " + s.Kills + " " + s.Level + " " + s.Player.Pos + " " + s.RngFingerprint + " souls " + string.Join(",", s.SoulsTaken) + " fus " + s.FusionsDone.Count + " tal " + s.TalentCount + " elite " + s.EliteKills;
            }
            string a = Run(31, "swordsman"), b = Run(31, "swordsman"), c = Run(32, "swordsman");
            Log.Info("검사 10분: " + a);
            Check.Equal(a, b, "같은 시드 같은 결과");
            Check.NotEqual(a, c, "다른 시드 다른 결과");
        }
    }
}
