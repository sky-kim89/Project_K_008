using System;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Meta;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>M4: 보상·각인·윤회·해금·저장·보너스 적용·12분 판 결정론·판 밖 고리.</summary>
    public static class MetaTests
    {
        static RunResult Result(float seconds, int kills, bool victory, int zone = 1, string job = "swordsman")
        {
            var r = new RunResult { JobId = job, Zone = zone, SurvivalSeconds = seconds, Kills = kills, Victory = victory, BossKilled = victory, EndReason = victory ? RunEndReason.TimeUp : RunEndReason.Died, Level = 10 };
            return r;
        }

        [Test]
        public static void Rewards_MatchDesignSamples()
        {
            // 기획서 8.5 표. 처치 수 가정: 6분 사망 = 700마리, 승리 = 2,133마리(12분 처치 약 2,100, 기획서 4.8)
            Check.Equal(65, Rewards.Compute(Result(360f, 700, false), null).Embers, "첫 판 6분 사망 ≈ 65");
            Check.Near(400, Rewards.Compute(Result(720f, 2133, true), null).Embers, 1, "1구역 승리 ≈ 400");
            Check.Near(800, Rewards.Compute(Result(720f, 2133, true, 5), null).Embers, 1, "5구역 승리 ≈ 800");
            var m = new MetaState();
            m.Imprints["ember_scent"] = 5;
            Check.Equal((int)Math.Round(65 * 1.2), Rewards.Compute(Result(360f, 700, false), m).Embers, "혼불 냄새 5단계 +20%");
        }

        [Test]
        public static void Imprints_PriceTablesMatchDesign()
        {
            Check.Equal("40,60,100,160,260", string.Join(",", ImprintTable.CurveA), "곡선 A");
            Check.Equal("60,90,140,200,300,460,680,1030,1540,2310", string.Join(",", ImprintTable.CurveB), "곡선 B");
            Check.Equal("100,180,320,580,1050", string.Join(",", ImprintTable.CurveC), "곡선 C");
            int sumA = 0, sumB = 0, sumC = 0;
            foreach (var p in ImprintTable.CurveA) sumA += p;
            foreach (var p in ImprintTable.CurveB) sumB += p;
            foreach (var p in ImprintTable.CurveC) sumC += p;
            Check.Equal(620, sumA, "A 합계"); Check.Equal(6810, sumB, "B 합계"); Check.Equal(2230, sumC, "C 합계");
            Check.Equal(12 + 1, ImprintTable.All.Length, "각인 12종(깊은 그릇은 액티브·패시브 둘로)");
            int active = 0;
            foreach (var d in ImprintTable.All) if (d.Active) active++;
            Check.Equal(6, active, "첫 플레이어블 활성 6종");
            Check.Equal(10, ImprintTable.Get("tough_skin").MaxLevel, "굳은 살 10단계");
            Check.Equal("40,60,100", string.Join(",", ImprintTable.Get("choose_again").Prices), "다시 고르기 3단계 = A 앞 3개");
        }

        [Test]
        public static void Imprints_BuyRejectAndRefundAll()
        {
            var m = MetaState.NewGame();
            m.Embers = 100;
            Check.True(Imprints.Buy(m, "tough_skin"), "60 구매");
            Check.Equal(40, m.Embers, "남은 40");
            Check.False(Imprints.Buy(m, "tough_skin"), "2단계 90 — 혼불 부족이면 거절");
            Check.True(Imprints.Buy(m, "swift_feet"), "40 구매");
            Check.Equal(0, m.Embers, "0");
            Check.False(Imprints.Buy(m, "long_breath"), "첫 플레이어블에서 막힌 각인은 못 삼");
            m.Embers = 5000;
            Check.False(Imprints.Buy(m, "long_breath"), "혼불이 있어도 막힌 각인은 못 삼");
            for (int i = 0; i < 3; i++) Check.True(Imprints.Buy(m, "choose_again"), "다시 고르기 " + (i + 1));
            Check.False(Imprints.Buy(m, "choose_again"), "최고 단계 뒤엔 거절");
            int before = m.Embers + Imprints.Spent(m);
            int back = Imprints.RefundAll(m);
            Check.Equal(60 + 40 + 40 + 60 + 100, back, "쓴 혼불 전액");
            Check.Equal(before, m.Embers, "환불 뒤 혼불 원복");
            Check.Equal(0, m.ImprintLevel("tough_skin"), "단계 0");
        }

        [Test]
        public static void Rebirth_StageBonusAndPace()
        {
            Check.Near(0.30, Reincarnation.StageBonus(10), 1e-5, "10단계 +30%");
            Check.Near(0.70, Reincarnation.StageBonus(30), 1e-5, "30단계 +70%");
            Check.Near(1.00, Reincarnation.StageBonus(60), 1e-5, "60단계 +100%");
            Check.Near(1.00, Reincarnation.StageBonus(99), 1e-5, "60단계에서 멈춤");
            var m = new MetaState();
            for (int i = 0; i < 10; i++) Reincarnation.AddXp(m, 1);
            Check.Equal(10, m.RebirthStage, "처음 10판 = 1판에 1단계");
            Reincarnation.AddXp(m, 1);
            Check.Equal(10, m.RebirthStage, "11단계는 2판");
            Reincarnation.AddXp(m, 1);
            Check.Equal(11, m.RebirthStage, "2판 뒤 11단계");
        }

        [Test]
        public static void Unlocks_BeforeAndAfter()
        {
            var m = MetaState.NewGame();
            Check.True(Unlocks.JobOpen(m, "swordsman"), "검사는 처음부터");
            Check.False(Unlocks.JobOpen(m, "archer"), "궁수는 첫 환생 전엔 잠김");
            Check.True(m.IsUnlocked("zone:1") && !m.IsUnlocked("zone:2"), "1구역만");
            Rewards.Apply(m, Result(300f, 500, false));
            Check.True(Unlocks.JobOpen(m, "archer") && Unlocks.JobOpen(m, "fire_mage"), "첫 환생 → 궁수·화염마법사");
            Check.False(m.IsUnlocked("talent:splitting_soul"), "갈라지는 혼은 환생 3회");
            Rewards.Apply(m, Result(300f, 500, false));
            var opened = Rewards.Apply(m, Result(300f, 500, false)).NewUnlocks;
            Check.True(opened.Contains("talent:splitting_soul"), "환생 3회 → 갈라지는 혼 (새로 열림 목록에)");
            Check.False(m.IsUnlocked("zone:2"), "보스 전엔 2구역 잠김");
            var win = Rewards.Apply(m, Result(720f, 2000, true));
            Check.True(m.IsUnlocked("zone:2") && m.IsUnlocked("job:fighter") && m.IsUnlocked("talent:lasting_ground"), "1구역 보스(임시: 12:00 생존) → 2구역·직업 묶음 1·식지 않는 자리");
            Check.Equal(1, m.Mastery("swordsman"), "숙달 +1");
            Check.False(m.IsUnlocked("feature:past_life"), "전생의 기억은 환생 5회");
            Rewards.Apply(m, Result(300f, 500, false));
            Check.True(m.IsUnlocked(Unlocks.PastLife), "환생 5회 → 전생의 기억");
            Check.False(m.IsUnlocked("inherit:1"), "계승 1칸은 환생 5회 + 3구역 보스(둘 다)");
            Check.Equal(1, Unlocks.HighestZone(m), "첫 플레이어블은 1구역까지만 도전");
            Check.True(win.Embers > 0, "승리 보상");
        }

        static MetaState Sample()
        {
            var m = MetaState.NewGame();
            m.Embers = 1234;
            Rewards.Apply(m, Result(400f, 900, false, 1, "archer"));
            Rewards.Apply(m, Result(720f, 2200, true, 1, "fire_mage"));
            m.Imprints["tough_skin"] = 3;
            m.Imprints["choose_again"] = 1;
            m.SeenSkillStages.Add("fire_bolt:5B");
            m.SeenSouls.Add("soul_boar");
            m.TutorialShown.Add("move");
            m.Settings["volume"] = "0.8";
            m.Settings["언어"] = "한국어 \"따옴표\"";
            m.BestSurvival[1] = 433.33f;
            m.UnsettledEmbers = 7;
            return m;
        }

        [Test]
        public static void Save_RoundTripIdentical()
        {
            var m = Sample();
            string a = SaveCodec.Save(m);
            var back = SaveCodec.Load(a);
            string b = SaveCodec.Save(back);
            Check.Equal(a, b, "왕복 동일");
            Check.Equal(m.Embers, back.Embers, "혼불");
            Check.Equal(3, back.ImprintLevel("tough_skin"), "각인");
            Check.True(back.IsUnlocked("job:archer") && back.ZonesCleared.Contains(1), "해금·구역");
            Check.Near(433.33f, back.BestSurvival[1], 1e-3, "기록(실수)");
            Check.Equal("한국어 \"따옴표\"", back.Settings["언어"], "설정 한글·따옴표");
            Log.Info("저장 길이 " + a.Length + "자");
        }

        [Test]
        public static void Save_OldOrPartialJsonUsesDefaults()
        {
            var m = SaveCodec.Load("{\"version\":1,\"embers\":12,\"모르는항목\":{\"x\":[1,2]},\"imprints\":{\"tough_skin\":2},\"lastZone\":\"이상한 타입\"}");
            Check.Equal(12, m.Embers, "있는 항목");
            Check.Equal(2, m.ImprintLevel("tough_skin"), "각인");
            Check.Equal(0, m.Reincarnations, "없는 항목 → 기본값");
            Check.Equal(1, m.LastZone, "타입이 틀리면 기본값");
            Check.True(m.IsUnlocked("job:swordsman"), "처음부터 열린 것 채움");
            Check.Equal(MetaState.CurrentVersion, SaveCodec.Load("{}").Version, "빈 객체도 읽힘");
        }

        [Test]
        public static void Save_BrokenJsonThrows()
        {
            Check.Throws<JsonFormatException>(() => SaveCodec.Load("{\"embers\": 12"), "닫히지 않은 JSON");
            Check.Throws<JsonFormatException>(() => SaveCodec.Load(""), "빈 문자열");
            Check.Throws<SaveFormatException>(() => SaveCodec.Load("[1,2,3]"), "객체가 아님");
        }

        [Test]
        public static void Bonuses_ApplyAtRunStart()
        {
            var m = MetaState.NewGame();
            m.Imprints["tough_skin"] = 3;
            m.Imprints["choose_again"] = 2;
            m.Imprints["swift_feet"] = 5;
            var sim = new RunSim(Rewards.MakeConfig(m, "swordsman", 1, 3));
            Check.Near(Balance.PlayerMaxHp * 1.12, sim.State.Player.MaxHp, 1e-3, "굳은 살 3단계 → 최대 HP ×1.12");
            Check.Near(sim.State.Player.MaxHp, sim.State.Player.Hp, 1e-3, "꽉 찬 채로 시작");
            Check.Equal(Balance.RerollsPerRun + 2, sim.State.RerollsLeft, "다시 고르기 2 → 다시 뽑기 4");
            Check.Near(Balance.PlayerSpeed * 1.10, sim.State.Player.MoveSpeed, 1e-4, "빠른 발 5 → 속도 +10%");

            m.RebirthStage = 10;
            m.Unlocked.Add(Unlocks.PastLife);
            m.Imprints["honed_edge"] = 2;
            var sim2 = new RunSim(Rewards.MakeConfig(m, "fire_mage", 1, 3));
            Check.Near(Balance.PlayerMaxHp * 1.12 * 1.30, sim2.State.Player.MaxHp, 1e-3, "윤회 10단계 +30% × 굳은 살");
            Check.Equal(2, sim2.State.Slots[0].Level, "전생의 기억 → 기본 스킬 Lv.2");
            Check.Equal(1, sim2.State.ActiveCount, "시작 스킬은 여전히 1개");
            float baseDmg = SkillCatalog.Get("fire_bolt").L2.Damage;
            Check.Near(baseDmg * (1.06 * 1.30), sim2.State.Slots[0].Current.Damage, 1e-3, "피해: 벼린 날 2(+6%) × 윤회 +30%");
        }

        [Test]
        public static void Run12_DeterministicWithFixedSeedAndPolicy()
        {
            string Run(ulong seed, CardPolicy policy)
            {
                var m = MetaState.NewGame();
                var sim = new RunSim(Rewards.MakeConfig(m, "archer", 1, seed));
                var bot = new RunBot(seed, policy);
                var r = bot.Play(sim);
                return r.SurvivalSeconds + " " + r.Level + " " + r.Kills + " " + r.Souls.Count + " " + r.Fusions.Count + " " + sim.State.RngFingerprint + " " + bot.Minutes.Count;
            }
            foreach (var p in new[] { CardPolicy.FocusBasic, CardPolicy.Spread, CardPolicy.Random })
            {
                string a = Run(17, p), b = Run(17, p);
                Check.Equal(a, b, p + ": 같은 시드·정책 → 같은 12분 판");
                Log.Info("궁수 12분 " + p + ": " + a);
            }
        }

        [Test]
        public static void MetaLoop_TenRunsWithSaveRoundTrip()
        {
            var meta = MetaState.NewGame();
            int bought = 0;
            for (int k = 1; k <= 10; k++)
            {
                var bot = new MetaBot(meta) { PreferredJob = "fire_mage" };
                RunResult r; RunBot rb;
                bot.PlayOne((ulong)(k * 31), out r, out rb);
                bought = 0;
                foreach (var kv in meta.Imprints) bought += kv.Value;
                if (k == 1) Check.Equal("swordsman", r.JobId, "첫 판은 검사(화염마법사 잠김)");
                if (k == 2) Check.Equal("fire_mage", r.JobId, "첫 환생 뒤 화염마법사");
                meta = SaveCodec.Load(SaveCodec.Save(meta)); // 판마다 저장 왕복
            }
            Check.Equal(10, meta.Reincarnations, "환생 10회");
            Check.Equal(10, meta.RebirthStage, "윤회 10단계");
            Check.True(bought > 0, "각인을 샀음");
            Log.Info("10판 뒤: 혼불 " + meta.Embers + ", 각인 단계 합 " + bought + ", 누적 혼불 " + meta.TotalEmbersEarned + ", 승리 " + meta.Counter("wins"));
        }
    }
}
