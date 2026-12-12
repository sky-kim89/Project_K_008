using System.Collections.Generic;

namespace Vessel.Core.Meta
{
    /// <summary>
    /// 판 밖에 남는 것 전부 (기획서 5.1 "남음", 12.8 저장 내용, 계획 M4).
    /// 순회 순서가 저장·결정론에 드러나는 모음은 전부 정렬 모음(SortedDictionary·SortedSet)을 씀.
    /// 파일 IO 없음 — 문자열 변환은 SaveCodec, 파일은 View/SaveFile.
    /// </summary>
    public sealed class MetaState
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Embers;                  // 혼불(재화)
        public int TotalEmbersEarned;
        public int Reincarnations;          // 환생 횟수 = 끝난 판 수
        public int RebirthStage;            // 윤회 단계 0~60
        public int RebirthXp;               // 다음 단계까지 모은 윤회 경험치

        /// <summary>각인 id → 단계.</summary>
        public readonly SortedDictionary<string, int> Imprints = new SortedDictionary<string, int>();
        /// <summary>열린 것 id("job:archer", "zone:2", "talent:splitting_soul", "inherit:1", "soulslot:4", "feature:past_life" …).</summary>
        public readonly SortedSet<string> Unlocked = new SortedSet<string>();
        /// <summary>보스를 잡은 구역 번호.</summary>
        public readonly SortedSet<int> ZonesCleared = new SortedSet<int>();
        /// <summary>직업 숙달: 직업 id → 그 직업으로 잡은 구역 보스 수.</summary>
        public readonly SortedDictionary<string, int> JobMastery = new SortedDictionary<string, int>();
        /// <summary>계승 칸에 꽂은 재능 id (첫 플레이어블에선 빈 채로).</summary>
        public readonly List<string> InheritedTalents = new List<string>();

        // ---- 도감 (기획서 5.6) ----
        public readonly SortedSet<string> SeenSkillStages = new SortedSet<string>(); // "fire_bolt:5B"
        public readonly SortedSet<string> SeenFusions = new SortedSet<string>();
        public readonly SortedSet<string> SeenSouls = new SortedSet<string>();
        public readonly SortedDictionary<string, int> EnemyKills = new SortedDictionary<string, int>();

        // ---- 기록·누적 (해금 조건에도 씀) ----
        /// <summary>누적·최대 수치: runs, wins, deaths, kills, elite_kills, clone_kills, max_kills_run, max_level_run, max_orbs_run, max_fusions_run …</summary>
        public readonly SortedDictionary<string, int> Counters = new SortedDictionary<string, int>();
        /// <summary>구역 번호 → 가장 오래 버틴 시간(초).</summary>
        public readonly SortedDictionary<int, float> BestSurvival = new SortedDictionary<int, float>();

        // ---- 마지막 선택·튜토리얼·설정 ----
        public string LastJob = "swordsman";
        public int LastZone = 1;
        public readonly SortedSet<string> TutorialShown = new SortedSet<string>();
        /// <summary>설정(문자열 값). 항목은 M5 화면에서 정함.</summary>
        public readonly SortedDictionary<string, string> Settings = new SortedDictionary<string, string>();

        /// <summary>판 도중 꺼졌을 때 지킬 혼불(기획서 12.8: 30초마다 기록, 다음 실행 때 정산).</summary>
        public int UnsettledEmbers;

        public int Counter(string key)
        {
            int v;
            return Counters.TryGetValue(key, out v) ? v : 0;
        }

        public void Add(string key, int amount)
        {
            Counters[key] = Counter(key) + amount;
        }

        public void Max(string key, int value)
        {
            if (value > Counter(key)) Counters[key] = value;
        }

        public int ImprintLevel(string id)
        {
            int v;
            return Imprints.TryGetValue(id, out v) ? v : 0;
        }

        public int Mastery(string job)
        {
            int v;
            return JobMastery.TryGetValue(job, out v) ? v : 0;
        }

        public bool IsUnlocked(string id) { return Unlocked.Contains(id); }

        /// <summary>판 도중 꺼진 판의 혼불을 정산(다음 실행 때 한 번). 정산한 양 반환.</summary>
        public int SettleInterrupted()
        {
            int v = UnsettledEmbers;
            if (v <= 0) return 0;
            Embers += v;
            TotalEmbersEarned += v;
            UnsettledEmbers = 0;
            return v;
        }

        /// <summary>새 저장: 처음부터 열린 것(검사·1구역)만.</summary>
        public static MetaState NewGame()
        {
            var m = new MetaState();
            Unlocks.Evaluate(m); // 조건 없는 것(검사·1구역)
            return m;
        }
    }
}
