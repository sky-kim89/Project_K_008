using System.Collections.Generic;
using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Meta
{
    /// <summary>화면 (기획서 12.1). 판 위에 겹치는 창(카드·영혼·합성)은 RunPhase, 일시정지는 Flow.Paused.</summary>
    public enum VesselScreen { Boot, Title, Sanctum, VesselSelect, ZoneSelect, Run, Result, Imprints, Codex, Settings }

    /// <summary>저장 읽기 결과 (View/SaveFile이 알려 줌).</summary>
    public enum SaveLoadOutcome { New, Loaded, MainBrokenBackupOk, AllBroken }

    public enum CodexTab { Skills, Fusions, Records }

    public enum JobState { Open, Locked, NotInBuild }

    /// <summary>화면 전환에 쓰는 판단(순수 함수, 테스트 대상 — 계획 M5 "FlowRules").</summary>
    public static class FlowRules
    {
        public const string FirstJob = "swordsman";
        public const string SanctumHintKey = "sanctum_imprint";
        public const string ImprintsFeature = "feature:imprints";

        /// <summary>첫 실행 = 아직 끝낸 판이 없음 → 타이틀에서 바로 판(검사·1구역·튜토리얼, 기획서 12.2).</summary>
        public static bool IsFirstRun(MetaState m) { return m.Reincarnations == 0; }

        /// <summary>이 빌드에 들어 있는 직업인가(첫 플레이어블 3개).</summary>
        public static bool JobBuilt(string id)
        {
            for (int i = 0; i < Jobs.All.Length; i++) if (Jobs.All[i].Id == id) return true;
            return false;
        }

        public static JobState StateOf(MetaState m, string job)
        {
            if (!m.IsUnlocked("job:" + job)) return JobState.Locked;
            return JobBuilt(job) ? JobState.Open : JobState.NotInBuild;
        }

        public static bool JobSelectable(MetaState m, string job) { return StateOf(m, job) == JobState.Open; }

        /// <summary>잠긴 직업·구역의 조건 문구("4구역 보스 처치"). 규칙이 없으면 빈 문자열.</summary>
        public static string LockText(string target)
        {
            UnlockRule r = Unlocks.RuleFor(target);
            return r != null ? r.Text : "";
        }

        public static bool ZoneSelectable(MetaState m, int zone)
        {
            return zone >= 1 && zone <= Balance.PlayableZones && m.IsUnlocked("zone:" + zone);
        }

        public static bool ImprintsOpen(MetaState m) { return m.IsUnlocked(ImprintsFeature); }

        /// <summary>성소의 각인 버튼 점: 지금 살 수 있는 각인이 하나라도 있나.</summary>
        public static bool CanBuyAnyImprint(MetaState m)
        {
            if (!ImprintsOpen(m)) return false;
            var all = ImprintTable.All;
            for (int i = 0; i < all.Length; i++) if (Imprints.CanBuy(m, all[i])) return true;
            return false;
        }

        /// <summary>"같은 그릇으로 바로 다시": 그 직업·구역이 아직 열려 있으면.</summary>
        public static bool CanRetry(MetaState m, string job, int zone) { return JobSelectable(m, job) && ZoneSelectable(m, zone); }

        public static string DefaultJob(MetaState m) { return JobSelectable(m, m.LastJob) ? m.LastJob : FirstJob; }

        public static int DefaultZone(MetaState m) { return ZoneSelectable(m, m.LastZone) ? m.LastZone : 1; }
    }

    /// <summary>
    /// 화면 전환 상태 기계 (기획서 12.2). 화면은 전부 한 장면 안의 패널 — View(VesselGame)가 Current를 보고 그리고,
    /// 버튼을 누르면 여기 메서드를 부른다. 잘못된 화면에서 부르면 아무 일도 안 함(방어).
    /// 저장 시점(기획서 12.8)은 SaveNeeded로 알림 → View가 저장하고 ConsumeSave.
    /// 새 판을 시작할 때는 RunStartPending → View가 RunSim을 만들고 ConsumeRunStart.
    /// </summary>
    public sealed class Flow
    {
        public VesselScreen Current = VesselScreen.Boot;
        public VesselScreen SettingsReturn = VesselScreen.Title;
        public SaveLoadOutcome LoadOutcome = SaveLoadOutcome.New;
        /// <summary>타이틀의 "저장을 읽지 못함" 창이 떠 있음(다른 버튼 막힘).</summary>
        public bool ProblemOpen;

        // ---- 판 ----
        public string Job = FlowRules.FirstJob;
        public int Zone = 1;
        public bool Tutorial;
        public int RunSerial;
        public bool RunStartPending;
        public bool Paused;
        public bool ConfirmGiveUp;

        // ---- 결과·성소 ----
        public RunResult LastResult;
        public RewardSummary LastSummary;
        readonly List<string> unlockBand = new List<string>();
        bool hintPending;
        /// <summary>성소에서 한 번 띄울 말풍선(첫 사망 뒤 "혼불로 각인을 새겨.", 기획서 12.3 S17).</summary>
        public string SanctumHint;

        public CodexTab Codex = CodexTab.Skills;
        public int EraseConfirms;
        public bool SaveNeeded;
        public bool QuitRequested;

        // ---------- 부팅·타이틀 ----------

        public void Booted(SaveLoadOutcome outcome)
        {
            LoadOutcome = outcome;
            ProblemOpen = outcome == SaveLoadOutcome.MainBrokenBackupOk || outcome == SaveLoadOutcome.AllBroken;
            Current = VesselScreen.Title;
        }

        /// <summary>저장 문제 창의 답. true를 돌려주면 View가 MetaState를 새 저장으로 바꿔야 함.</summary>
        public bool ResolveProblem(bool restoreBackup)
        {
            if (!ProblemOpen) return false;
            ProblemOpen = false;
            SaveNeeded = true;
            bool fresh = !(restoreBackup && LoadOutcome == SaveLoadOutcome.MainBrokenBackupOk);
            LoadOutcome = fresh ? SaveLoadOutcome.New : SaveLoadOutcome.Loaded;
            return fresh;
        }

        /// <summary>타이틀 첫 버튼 이름: 저장이 있으면 "이어하기".</summary>
        public bool HasProgress(MetaState m) { return m.Reincarnations > 0 || m.UnsettledEmbers > 0; }

        /// <summary>시작/이어하기: 첫 실행이면 판으로 직행(검사·1구역·튜토리얼), 아니면 성소.</summary>
        public void TitleStart(MetaState m)
        {
            if (Current != VesselScreen.Title || ProblemOpen) return;
            if (FlowRules.IsFirstRun(m)) BeginRun(FlowRules.FirstJob, 1, true);
            else EnterSanctum();
        }

        public void Quit()
        {
            if (Current == VesselScreen.Title && !ProblemOpen) QuitRequested = true;
        }

        // ---------- 설정 ----------

        /// <summary>타이틀·성소·판(일시정지 중)에서 연다. 뒤로 가면 연 곳으로.</summary>
        public bool OpenSettings()
        {
            bool from = Current == VesselScreen.Title || Current == VesselScreen.Sanctum || (Current == VesselScreen.Run && Paused);
            if (!from || ProblemOpen) return false;
            SettingsReturn = Current;
            Current = VesselScreen.Settings;
            EraseConfirms = 0;
            return true;
        }

        public void SettingsChanged()
        {
            if (Current == VesselScreen.Settings) SaveNeeded = true;
        }

        /// <summary>저장 지우기(확인 2번). 두 번째에 true → View가 새 저장으로 바꿈, 타이틀로. 판 도중엔 안 됨.</summary>
        public bool EraseSave()
        {
            if (Current != VesselScreen.Settings || SettingsReturn == VesselScreen.Run) return false;
            EraseConfirms++;
            if (EraseConfirms < 2) return false;
            EraseConfirms = 0;
            LoadOutcome = SaveLoadOutcome.New;
            unlockBand.Clear();
            hintPending = false;
            SanctumHint = null;
            Current = VesselScreen.Title;
            SaveNeeded = true;
            return true;
        }

        // ---------- 뒤로 (Esc / 패드 B, 기획서 12.2) ----------

        public void Back(MetaState m)
        {
            switch (Current)
            {
                case VesselScreen.Settings: Current = SettingsReturn; EraseConfirms = 0; break;
                case VesselScreen.Imprints:
                case VesselScreen.Codex:
                case VesselScreen.VesselSelect: Current = VesselScreen.Sanctum; break;
                case VesselScreen.ZoneSelect: Current = VesselScreen.VesselSelect; break;
                case VesselScreen.Sanctum: Current = VesselScreen.Title; break;
                case VesselScreen.Result: ToSanctum(m); break;
                case VesselScreen.Run:
                    // 판 안: 일시정지를 열고, 열려 있으면 확인 창 → 일시정지 → 판 순으로 닫음
                    if (ConfirmGiveUp) ConfirmGiveUp = false;
                    else Paused = !Paused;
                    break;
            }
        }

        // ---------- 성소 ----------

        public void Depart(MetaState m)
        {
            if (Current != VesselScreen.Sanctum) return;
            Job = FlowRules.DefaultJob(m);
            Current = VesselScreen.VesselSelect;
        }

        public bool OpenImprints(MetaState m)
        {
            if (Current != VesselScreen.Sanctum || !FlowRules.ImprintsOpen(m)) return false;
            Current = VesselScreen.Imprints;
            return true;
        }

        public void OpenCodex(CodexTab tab)
        {
            if (Current != VesselScreen.Sanctum) return;
            Codex = tab;
            Current = VesselScreen.Codex;
        }

        /// <summary>성소에 들어올 때 한 번 띄울 "새로 열림" 목록(꺼내면 비워짐).</summary>
        public List<string> TakeUnlockBand()
        {
            var list = new List<string>(unlockBand);
            unlockBand.Clear();
            return list;
        }

        void EnterSanctum()
        {
            Current = VesselScreen.Sanctum;
            Paused = false;
            ConfirmGiveUp = false;
        }

        // ---------- 그릇·구역 선택 ----------

        /// <summary>격자에서 고름. 잠긴 직업·빌드에 없는 직업은 못 고름(false).</summary>
        public bool PickJob(MetaState m, string job)
        {
            if (Current != VesselScreen.VesselSelect || !FlowRules.JobSelectable(m, job)) return false;
            Job = job;
            return true;
        }

        /// <summary>다음: 마지막 선택을 기억(저장 시점 "그릇·구역 선택 확정") → 구역 선택.</summary>
        public bool ConfirmJob(MetaState m)
        {
            if (Current != VesselScreen.VesselSelect || !FlowRules.JobSelectable(m, Job)) return false;
            m.LastJob = Job;
            SaveNeeded = true;
            Zone = FlowRules.DefaultZone(m);
            Current = VesselScreen.ZoneSelect;
            return true;
        }

        public bool PickZone(MetaState m, int zone)
        {
            if (Current != VesselScreen.ZoneSelect || !FlowRules.ZoneSelectable(m, zone)) return false;
            Zone = zone;
            return true;
        }

        /// <summary>출발: 판 시작.</summary>
        public bool ConfirmZone(MetaState m)
        {
            if (Current != VesselScreen.ZoneSelect || !FlowRules.ZoneSelectable(m, Zone) || !FlowRules.JobSelectable(m, Job)) return false;
            m.LastZone = Zone;
            SaveNeeded = true;
            BeginRun(Job, Zone, false);
            return true;
        }

        // ---------- 각인 (저장 시점 "구매·환불할 때마다") ----------

        public bool BuyImprint(MetaState m, string id)
        {
            if (Current != VesselScreen.Imprints) return false;
            bool ok = Imprints.Buy(m, id);
            if (ok) SaveNeeded = true;
            return ok;
        }

        public int RefundImprints(MetaState m)
        {
            if (Current != VesselScreen.Imprints) return 0;
            int back = Imprints.RefundAll(m);
            if (back > 0) SaveNeeded = true;
            return back;
        }

        // ---------- 판 ----------

        public void TogglePause()
        {
            if (Current != VesselScreen.Run) return;
            Paused = !Paused;
            ConfirmGiveUp = false;
        }

        /// <summary>창이 포커스를 잃으면 자동 일시정지 (기획서 12.3 S11).</summary>
        public void FocusLost()
        {
            if (Current == VesselScreen.Run) Paused = true;
        }

        public void RequestGiveUp()
        {
            if (Current == VesselScreen.Run && Paused) ConfirmGiveUp = true;
        }

        /// <summary>"포기하고 환생" 확인. true면 View가 sim.GiveUp() → 판 끝 → FinishRun.</summary>
        public bool ConfirmGiveUpNow()
        {
            if (Current != VesselScreen.Run || !ConfirmGiveUp) return false;
            ConfirmGiveUp = false;
            Paused = false;
            return true;
        }

        /// <summary>
        /// 판 끝 → 보상 반영 → 결과 화면. 저장 시점 "판 종료(S13이 뜰 때)" (기획서 12.8).
        /// 첫 사망이면 성소 말풍선 예약, 새 해금은 성소 띠로.
        /// </summary>
        public RewardSummary FinishRun(MetaState m, RunResult r)
        {
            if (Current != VesselScreen.Run) return null;
            m.UnsettledEmbers = 0;
            RewardSummary sum = Rewards.Apply(m, r);
            LastResult = r;
            LastSummary = sum;
            unlockBand.Clear();
            unlockBand.AddRange(sum.NewUnlocks);
            if (r.EndReason == RunEndReason.Died && !m.TutorialShown.Contains(FlowRules.SanctumHintKey)) hintPending = true;
            Paused = false;
            ConfirmGiveUp = false;
            Tutorial = false;
            Current = VesselScreen.Result;
            SaveNeeded = true;
            return sum;
        }

        /// <summary>결과 → 성소(기본 버튼).</summary>
        public void ToSanctum(MetaState m)
        {
            if (Current != VesselScreen.Result) return;
            EnterSanctum();
            if (hintPending && FlowRules.ImprintsOpen(m))
            {
                hintPending = false;
                SanctumHint = "혼불로 각인을 새겨.";
                m.TutorialShown.Add(FlowRules.SanctumHintKey);
                SaveNeeded = true;
            }
        }

        /// <summary>결과 → 같은 그릇으로 바로 다시(기다림 0, 기획서 6장).</summary>
        public bool RetrySame(MetaState m)
        {
            if (Current != VesselScreen.Result || !FlowRules.CanRetry(m, Job, Zone)) return false;
            BeginRun(Job, Zone, false);
            return true;
        }

        void BeginRun(string job, int zone, bool tutorial)
        {
            Job = job;
            Zone = zone;
            Tutorial = tutorial;
            Paused = false;
            ConfirmGiveUp = false;
            RunSerial++;
            RunStartPending = true;
            Current = VesselScreen.Run;
        }

        public bool ConsumeSave()
        {
            bool v = SaveNeeded;
            SaveNeeded = false;
            return v;
        }

        public bool ConsumeRunStart()
        {
            bool v = RunStartPending;
            RunStartPending = false;
            return v;
        }
    }
}
