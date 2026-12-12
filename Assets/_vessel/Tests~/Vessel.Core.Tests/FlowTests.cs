using System.Collections.Generic;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Meta;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>M5: 화면 흐름(기획서 12.2) · 저장 시점(12.8) · 설정 왕복 · 빌드 요약 · 튜토리얼 · 다음 사건 · 피해 숫자 합산.</summary>
    public static class FlowTests
    {
        static void Step(SimpleBot bot, RunSim sim)
        {
            if (!bot.Resolve(sim)) sim.Step(bot.Decide(sim.State));
        }

        /// <summary>판을 빨리 끝냄: 봇으로 seconds까지 돌리고 포기(또는 시간 끝). 결과 반환.</summary>
        static RunResult PlayRun(MetaState m, Flow f, float seconds, bool die = false)
        {
            Check.True(f.ConsumeRunStart(), "판 시작 요청");
            var sim = new RunSim(Rewards.MakeConfig(m, f.Job, f.Zone, (ulong)(f.RunSerial * 7 + 1)));
            var bot = new SimpleBot((ulong)f.RunSerial) { Policy = CardPolicy.FocusBasic };
            int ticks = (int)(seconds * Balance.TicksPerSecond);
            for (int t = 0; t < ticks && sim.State.Phase != RunPhase.Ended; t++) Step(bot, sim);
            if (sim.State.Phase != RunPhase.Ended)
            {
                if (die) sim.State.Player.Hp = 0f;
                if (die) sim.Step(new InputFrame());
                else sim.GiveUp();
            }
            Check.True(sim.State.Phase == RunPhase.Ended, "판이 끝남");
            return RunResult.From(sim.State);
        }

        [Test]
        public static void Flow_FirstLaunch_GoesStraightToTutorialRun_ThenResultThenSanctum()
        {
            var m = MetaState.NewGame();
            var f = new Flow();
            f.Booted(SaveLoadOutcome.New);
            Check.Equal(VesselScreen.Title, f.Current, "부팅 → 타이틀");
            Check.False(f.HasProgress(m), "새 저장: 시작 버튼");
            f.TitleStart(m);
            Check.Equal(VesselScreen.Run, f.Current, "첫 실행: 타이틀에서 판으로 직행");
            Check.Equal("swordsman", f.Job, "첫 판은 검사");
            Check.Equal(1, f.Zone, "1구역");
            Check.True(f.Tutorial, "튜토리얼 판");

            RunResult r = PlayRun(m, f, 20f, die: true);
            RewardSummary sum = f.FinishRun(m, r);
            Check.True(sum != null, "보상");
            Check.Equal(VesselScreen.Result, f.Current, "판 끝 → 결과");
            Check.True(f.ConsumeSave(), "결과가 뜨는 순간 저장(기획서 12.8)");
            Check.Equal(1, m.Reincarnations, "환생 1");
            Check.True(sum.NewUnlocks.Contains("job:archer") && sum.NewUnlocks.Contains("feature:imprints"), "첫 환생 해금: 궁수·각인");

            f.ToSanctum(m);
            Check.Equal(VesselScreen.Sanctum, f.Current, "결과 → 성소");
            Check.Equal("혼불로 각인을 새겨.", f.SanctumHint, "첫 사망 뒤 성소 말풍선");
            Check.True(m.TutorialShown.Contains(FlowRules.SanctumHintKey), "말풍선 본 표시");
            List<string> band = f.TakeUnlockBand();
            Check.True(band.Count >= 2, "성소 새로 열림 띠");
            Check.Equal(0, f.TakeUnlockBand().Count, "띠는 한 번만");

            // 다음 실행: 이어하기 → 성소
            var f2 = new Flow();
            f2.Booted(SaveLoadOutcome.Loaded);
            Check.True(f2.HasProgress(m), "이어하기");
            f2.TitleStart(m);
            Check.Equal(VesselScreen.Sanctum, f2.Current, "두 번째부터 타이틀 → 성소");
        }

        [Test]
        public static void Flow_SanctumToRun_LockedJobsAndZonesCannotBePicked()
        {
            var m = MetaState.NewGame();
            m.Reincarnations = 1;
            Unlocks.Evaluate(m);
            var f = new Flow();
            f.Booted(SaveLoadOutcome.Loaded);
            f.TitleStart(m);
            f.Depart(m);
            Check.Equal(VesselScreen.VesselSelect, f.Current, "출정 → 그릇 선택");
            Check.Equal("swordsman", f.Job, "마지막 직업 기본 선택");
            Check.True(f.PickJob(m, "fire_mage"), "화염마법사는 열림");
            Check.False(f.PickJob(m, "ice_mage"), "빙결마법사는 잠김");
            Check.Equal(JobState.Locked, FlowRules.StateOf(m, "ice_mage"), "잠김 상태");
            Check.Equal("4구역 보스 처치", FlowRules.LockText("job:ice_mage"), "잠김 문구");
            Check.Equal(JobState.NotInBuild, FlowRules.StateOf(m, "guardian"), "수호자는 열렸지만 이 빌드에 없음");
            Check.False(f.PickJob(m, "guardian"), "빌드에 없는 직업은 못 고름");
            Check.Equal("fire_mage", f.Job, "고른 것 유지");
            Check.True(f.ConfirmJob(m), "다음");
            Check.Equal("fire_mage", m.LastJob, "마지막 직업 기억");
            Check.True(f.ConsumeSave(), "그릇 선택 확정 때 저장");
            Check.Equal(VesselScreen.ZoneSelect, f.Current, "→ 구역 선택");
            Check.False(f.PickZone(m, 2), "2구역 잠김");
            Check.False(f.PickZone(m, 0), "0구역 없음");
            Check.True(f.PickZone(m, 1), "1구역");
            f.Back(m);
            Check.Equal(VesselScreen.VesselSelect, f.Current, "뒤로 → 그릇 선택");
            f.ConfirmJob(m);
            f.ConsumeSave();
            Check.True(f.ConfirmZone(m), "출발");
            Check.True(f.ConsumeSave(), "구역 선택 확정 때 저장");
            Check.Equal(VesselScreen.Run, f.Current, "판");
            Check.False(f.Tutorial, "튜토리얼 아님");
            int serial = f.RunSerial;

            // 판 안: Esc → 일시정지 → 포기 확인 → 판 끝 → 결과 → 바로 다시
            f.Back(m);
            Check.True(f.Paused, "Esc = 일시정지");
            Check.True(f.OpenSettings(), "일시정지 → 설정");
            Check.False(f.EraseSave(), "판 도중엔 저장 지우기 안 됨");
            f.Back(m);
            Check.Equal(VesselScreen.Run, f.Current, "설정 뒤로 → 판(일시정지 그대로)");
            Check.True(f.Paused, "일시정지 유지");
            f.RequestGiveUp();
            Check.True(f.ConfirmGiveUp, "포기 확인 창");
            f.Back(m);
            Check.False(f.ConfirmGiveUp, "Esc = 확인 창 닫기");
            Check.True(f.Paused, "일시정지는 그대로");
            f.RequestGiveUp();
            Check.True(f.ConfirmGiveUpNow(), "포기");
            RunResult r = PlayRun(m, f, 5f);
            Check.Equal(RunEndReason.GaveUp, r.EndReason, "포기로 끝남");
            f.FinishRun(m, r);
            Check.True(f.RetrySame(m), "같은 그릇으로 바로 다시");
            Check.Equal(VesselScreen.Run, f.Current, "바로 판");
            Check.Equal(serial + 1, f.RunSerial, "새 판 번호(시드)");
            Check.Equal("fire_mage", f.Job, "같은 직업");
        }

        [Test]
        public static void Flow_Imprints_LockedBeforeFirstRebirth_SavesOnBuyAndRefund()
        {
            var m = MetaState.NewGame();
            var f = new Flow();
            f.Booted(SaveLoadOutcome.Loaded);
            f.Current = VesselScreen.Sanctum;
            Check.False(f.OpenImprints(m), "첫 환생 전 각인 잠김");
            m.Reincarnations = 1;
            Unlocks.Evaluate(m);
            m.Embers = 100;
            Check.True(FlowRules.CanBuyAnyImprint(m), "살 수 있는 각인 점");
            Check.True(f.OpenImprints(m), "각인 열림");
            Check.False(f.BuyImprint(m, "long_breath"), "첫 플레이어블에 없는 각인은 못 삼");
            Check.False(f.ConsumeSave(), "실패는 저장 안 함");
            Check.True(f.BuyImprint(m, "tough_skin"), "굳은 살 1단계");
            Check.True(f.ConsumeSave(), "구매 때 저장");
            Check.Equal(40, m.Embers, "혼불 −60");
            Check.Equal(60, f.RefundImprints(m), "전부 되돌리기");
            Check.True(f.ConsumeSave(), "환불 때 저장");
            Check.Equal(100, m.Embers, "혼불 원복");
            f.Back(m);
            Check.Equal(VesselScreen.Sanctum, f.Current, "각인 뒤로 → 성소");
            f.OpenCodex(CodexTab.Fusions);
            Check.Equal(VesselScreen.Codex, f.Current, "도감");
            Check.Equal(CodexTab.Fusions, f.Codex, "합성 탭");
            f.Back(m);
            f.Back(m);
            Check.Equal(VesselScreen.Title, f.Current, "성소 뒤로 → 타이틀");
        }

        [Test]
        public static void Flow_BrokenSave_TwoChoices_And_EraseNeedsTwoConfirms()
        {
            var f = new Flow();
            f.Booted(SaveLoadOutcome.MainBrokenBackupOk);
            Check.True(f.ProblemOpen, "백업 복구 / 새로 시작 창");
            var m = MetaState.NewGame();
            f.TitleStart(m);
            Check.Equal(VesselScreen.Title, f.Current, "창이 떠 있으면 시작 막힘");
            Check.False(f.ResolveProblem(true), "백업으로 복구 → 새 저장 아님");
            Check.True(f.ConsumeSave(), "복구한 것을 저장");

            var g = new Flow();
            g.Booted(SaveLoadOutcome.AllBroken);
            Check.True(g.ResolveProblem(true), "백업도 깨짐 → 새로 시작");

            var h = new Flow();
            h.Booted(SaveLoadOutcome.Loaded);
            Check.True(h.OpenSettings(), "타이틀 → 설정");
            Check.False(h.EraseSave(), "첫 확인");
            Check.True(h.EraseSave(), "두 번째 확인 → 지움");
            Check.Equal(VesselScreen.Title, h.Current, "지운 뒤 타이틀");
            Check.True(h.ConsumeSave(), "새 저장을 씀");
            h.OpenSettings();
            h.SettingsChanged();
            Check.True(h.ConsumeSave(), "설정 바꾸면 저장");
            h.Back(m);
            Check.Equal(VesselScreen.Title, h.Current, "설정 뒤로 → 연 곳(타이틀)");
            h.Quit();
            Check.True(h.QuitRequested, "종료");
        }

        [Test]
        public static void Flow_FocusLoss_PausesOnlyInRun()
        {
            var f = new Flow();
            f.Booted(SaveLoadOutcome.New);
            f.FocusLost();
            Check.False(f.Paused, "타이틀에선 일시정지 없음");
            f.TitleStart(MetaState.NewGame());
            f.FocusLost();
            Check.True(f.Paused, "판에서 포커스 잃으면 일시정지");
            f.TogglePause();
            Check.False(f.Paused, "계속");
        }

        [Test]
        public static void Settings_RoundTripThroughSave_AndBadValuesFallBack()
        {
            var m = MetaState.NewGame();
            var g = GameSettings.Read(m);
            Check.Equal(100, g.Master, "기본 전체 음량");
            Check.Equal(2, g.Shake, "기본 흔들림 보통");
            g.Master = 50; g.Music = GameSettings.StepVolume(g.Music, -1); g.Sfx = GameSettings.StepVolume(100, 1);
            g.CycleShake(); g.CycleBrightness(); g.DamageNumbers = false; g.AutoUltimate = true; g.ColorAssist = true; g.CycleLanguage();
            g.Write(m);
            MetaState back = SaveCodec.Load(SaveCodec.Save(m));
            var h = GameSettings.Read(back);
            Check.Equal(50, h.Master, "전체");
            Check.Equal(60, h.Music, "배경음 70 → 60");
            Check.Equal(100, h.Sfx, "효과음 상한 100");
            Check.Equal(0, h.Shake, "흔들림 보통 → 끔");
            Check.Equal(70, h.FxBrightness, "밝기 100 → 70");
            Check.False(h.DamageNumbers, "피해 숫자 끔");
            Check.True(h.AutoUltimate, "필살기 자동");
            Check.True(h.ColorAssist, "색 보조");
            Check.Equal("en", h.Language, "언어");
            back.Settings[GameSettings.KShake] = "9";
            back.Settings[GameSettings.KMaster] = "abc";
            back.Settings[GameSettings.KFx] = "55";
            var bad = GameSettings.Read(back);
            Check.Equal(2, bad.Shake, "모르는 값 → 기본");
            Check.Equal(100, bad.Master, "깨진 값 → 기본");
            Check.Equal(100, bad.FxBrightness, "밝기는 100/70/40만");
        }

        [Test]
        public static void BuildSummary_ShowsStagesBranchesDamageAndFusionHints()
        {
            var m = MetaState.NewGame();
            var sim = new RunSim(Rewards.MakeConfig(m, "swordsman", 1, 5));
            RunState s = sim.State;
            s.Learn(0, SkillCatalog.Get("sword_wave"), 4, Branch.B);
            s.Slots[0].DamageDealt = 1234f;
            s.Learn(1, SkillCatalog.Get("whirl"), 2, Branch.None);
            List<BuildLine> skills = BuildSummary.Skills(s);
            Check.Equal(2, skills.Count, "스킬 2줄");
            Check.Equal(4, skills[0].Level, "Lv.4");
            Check.Equal(Branch.B, skills[0].Branch, "B 갈래");
            Check.Equal("B 대검기", skills[0].BranchName, "갈래 이름");
            Check.Near(1234, skills[0].Damage, 0.01, "준 피해");
            Check.Equal("1.2k", BuildSummary.Damage(skills[0].Damage), "피해 표기");
            Check.True(skills[0].Next.Contains("되돌아옴"), "다음 단계(Lv.5 B) 한 줄: " + skills[0].Next);
            Check.True(skills[1].Next.Contains(" / "), "Lv.2 → 다음은 두 갈래 미리보기");
            List<string> hints = BuildSummary.FusionHints(s);
            Check.True(hints.Count == 1 && hints[0].Contains("피안개 선풍") && hints[0].Contains("필요"), "회전 베기 합성 힌트: " + (hints.Count > 0 ? hints[0] : "없음"));
            s.Learn(1, SkillCatalog.Get("whirl"), 5, Branch.A);
            PassiveRules.Raise(s, Passives.Get("vampiric"));
            hints = BuildSummary.FusionHints(s);
            Check.True(hints[0].Contains("불씨를 주우면 합성"), "재료가 다 모임: " + hints[0]);
            List<BuildLine> others = BuildSummary.Others(s);
            Check.True(others.Count == 1 && others[0].Kind == "passive" && others[0].Level == 1, "패시브 1줄");
        }

        [Test]
        public static void UnlockText_DescribesEveryRuleTarget()
        {
            foreach (var r in UnlockTable.All)
            {
                string t = UnlockText.Describe(r.Target);
                Check.True(t.Length > 0 && t != r.Target, "해금 문구: " + r.Target + " → " + t);
            }
            Check.Equal("직업 · 궁수", UnlockText.Describe("job:archer"), "직업");
            Check.Equal("구역 2 · 이끼 동굴", UnlockText.Describe("zone:2"), "구역");
            Check.Equal("그릇 재능 · 갈라지는 혼", UnlockText.Describe("talent:splitting_soul"), "재능");
            Check.Equal(18, Names.AllJobs.Length, "직업 18");
            foreach (var j in Names.AllJobs) Check.True(Unlocks.RuleFor("job:" + j) != null, "직업마다 해금 규칙: " + j);
        }

        [Test]
        public static void Tutorial_FiresOncePerConditionInOrder()
        {
            var shown = new SortedSet<string>();
            var m = MetaState.NewGame();
            var cfg = Rewards.MakeConfig(m, "swordsman", 1, 9);
            cfg.GodMode = true; // 말풍선 차례만 봄 — 밸런스와 떼어 놓음(M7b: 적이 단단해져 이 시드의 간단한 봇이 2:49에 죽음)
            var sim = new RunSim(cfg);
            var bot = new SimpleBot(9) { Policy = CardPolicy.FocusBasic };
            var seen = new List<string>();
            var seenAt = new Dictionary<string, float>();
            for (int t = 0; t < 30 * 200 && sim.State.Phase != RunPhase.Ended; t++)
            {
                string k = Tutorial.Next(sim.State, shown);
                if (k != null) { seen.Add(k); seenAt[k] = sim.State.TimeSeconds; }
                Step(bot, sim);
            }
            Check.True(seen.Contains(Tutorial.Move) && seenAt[Tutorial.Move] >= 2f && seenAt[Tutorial.Move] < 2.2f, "시작 2초에 이동 말풍선");
            Check.True(seen.Contains(Tutorial.Orb), "구슬 말풍선");
            Check.True(seen.Contains(Tutorial.LevelUp), "첫 레벨업 말풍선");
            Check.True(seen.Contains(Tutorial.Telegraph), "정예 붉은 장판 말풍선(3:00 정예)");
            var unique = new HashSet<string>(seen);
            Check.Equal(seen.Count, unique.Count, "한 번씩만");
            Check.True(Tutorial.Next(sim.State, shown) == null || !seen.Contains(Tutorial.Next(sim.State, shown)), "본 것은 다시 안 뜸");
            Log.Info("말풍선: " + string.Join(", ", seen));
        }

        [Test]
        public static void Upcoming_NextEventAndWarnWindow()
        {
            float at;
            Check.Equal(Upcoming.Kind.Elite, Upcoming.Next(0f, out at), "처음 사건 = 3:00 정예");
            Check.Near(180, at, 0.01, "3:00");
            Check.Equal(Upcoming.Kind.Wave, Upcoming.Next(200f, out at), "3:20 → 4:30 포위 물결");
            Check.Equal(Upcoming.Kind.Boss, Upcoming.Next(600f, out at), "10:00 → 12:00 보스");
            Check.False(Upcoming.Warn(140f), "40초 전은 안 깜빡임");
            Check.True(Upcoming.Warn(155f), "25초 전 깜빡임");
            Check.False(Upcoming.Warn(250f), "포위 물결 앞은 안 깜빡임");
            Check.Equal(Upcoming.Kind.None, Upcoming.Next(720f, out at), "보스 뒤엔 없음");
        }

        [Test]
        public static void Flow_TenRuns_FromNewSave_WithBossVictory_AndSaveRoundTrip()
        {
            // M6 "전체 한 바퀴": 새 저장 → 판(봇) → 결과 → 성소 → 각인 구매 → 다음 판 … 10판. 3번째 판은 보스가 나오면 바로 잡아 승리 경로까지.
            var m = MetaState.NewGame();
            var f = new Flow();
            f.Booted(SaveLoadOutcome.New);
            f.TitleStart(m);
            int wins = 0;
            for (int run = 1; run <= 10; run++)
            {
                Check.Equal(VesselScreen.Run, f.Current, run + "판: 판 화면");
                Check.True(f.ConsumeRunStart(), run + "판 시작 요청");
                var sim = new RunSim(Rewards.MakeConfig(m, f.Job, f.Zone, (ulong)(run * 31 + 7)));
                var bot = new SimpleBot((ulong)run) { Policy = (CardPolicy)(run % 3) };
                bool forceWin = run == 3;
                if (forceWin) sim.State.Config.GodMode = true;
                int guard = 0;
                while (sim.State.Phase != RunPhase.Ended && guard++ < 30 * 60 * 20)
                {
                    Step(bot, sim);
                    if (forceWin && sim.State.BossId != 0 && sim.State.Phase == RunPhase.Playing)
                        for (int i = 0; i < sim.State.Enemies.Count; i++)
                            if (sim.State.Enemies[i].IsBoss) Combat.DamageEnemy(sim.State, sim.State.Enemies[i], 1e9f, Vec2.Zero, 0f);
                }
                Check.True(sim.State.Phase == RunPhase.Ended, run + "판이 끝남");
                RunResult r = RunResult.From(sim.State);
                if (forceWin) Check.True(r.Victory && r.BossKilled, "보스 처치 = 승리");
                if (r.Victory) wins++;
                RewardSummary sum = f.FinishRun(m, r);
                Check.True(sum != null && sum.Embers > 0, run + "판 혼불");
                Check.True(f.ConsumeSave(), run + "판 결과 저장");
                // 저장 왕복: 쓴 것을 다시 읽어도 같은 줄
                string saved = SaveCodec.Save(m);
                m = SaveCodec.Load(saved);
                Check.Equal(saved, SaveCodec.Save(m), run + "판 저장 왕복");
                if (forceWin)
                {
                    Check.True(m.ZonesCleared.Contains(1), "1구역 돌파 기록");
                    Check.True(m.IsUnlocked("zone:2") && m.IsUnlocked("feature:fusion_codex"), "1구역 보스 해금: 2구역·합성 도감");
                    Check.Equal(JobState.NotInBuild, FlowRules.StateOf(m, "fighter"), "투사: 열렸지만 이 빌드엔 없음");
                    Check.False(FlowRules.ZoneSelectable(m, 2), "2구역은 첫 플레이어블에 없음");
                }
                f.ToSanctum(m);
                Check.Equal(VesselScreen.Sanctum, f.Current, run + "판 → 성소");
                if (f.OpenImprints(m))
                {
                    foreach (var def in ImprintTable.All) while (Imprints.CanBuy(m, def) && f.BuyImprint(m, def.Id)) { }
                    f.Back(m);
                }
                f.Depart(m);
                string job = run % 3 == 0 ? "swordsman" : run % 3 == 1 ? "archer" : "fire_mage";
                f.PickJob(m, job);
                Check.True(f.ConfirmJob(m), run + "판 그릇 확정");
                Check.True(f.ConfirmZone(m), run + "판 출발");
            }
            Check.True(wins >= 1, "승리 1번 이상");
            Check.Equal(10, m.Reincarnations, "환생 10");
            Log.Info("10판: 승리 " + wins + " · 혼불 " + m.Embers + " · 윤회 " + m.RebirthStage + " · 각인 단계 합 " + ImprintSum(m));
        }

        static int ImprintSum(MetaState m)
        {
            int n = 0;
            foreach (var kv in m.Imprints) n += kv.Value;
            return n;
        }

        [Test]
        public static void HitTally_SumsPerEnemyFor02Seconds()
        {
            var tally = new HitTally(4);
            var outs = new TallyOut[8];
            tally.Add(1, new Vec2(1, 1), 10f, false, 0f);
            tally.Add(1, new Vec2(2, 2), 5f, true, 0.1f);
            tally.Add(2, new Vec2(3, 3), 7f, false, 0.15f);
            Check.Equal(0, tally.Flush(0.19f, outs), "0.2초 전엔 안 나옴");
            Check.Equal(1, tally.Flush(0.2f, outs), "적 1의 합산 1개");
            Check.Near(15, outs[0].Amount, 1e-4, "10 + 5");
            Check.True(outs[0].Big, "큰 숫자 표시 유지");
            Check.Near(2, outs[0].Pos.X, 1e-4, "마지막 맞은 자리");
            Check.Equal(1, tally.Flush(0.4f, outs), "적 2");
            for (int i = 0; i < 6; i++) tally.Add(10 + i, Vec2.Zero, 1f, false, 1f);
            Check.Equal(4, tally.Count, "칸이 차면 버림");
        }
    }
}
