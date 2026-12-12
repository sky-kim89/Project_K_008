using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 회차 (user 2026-11-19): what one company's win opens for every company after it. Clearing 보통 opens 어려움 (nine
    // floors) and the second bundle of jobs; clearing 어려움 opens 최상 (ten floors) and the third; clearing 최상 the fourth (★5). Only the unlocks carry
    // over — mercenaries, gold, buildings and guild perks start from nothing each time.
    public static class SoulLegacy
    {
        // The jobs a company can meet (founding table, guild hires), bundle by bundle; a job in no bundle is in the first.
        public static readonly string[][] JobBundles =
        {
            new[] { "검사", "수호자", "투사", "길잡이", "마법사", "성직자", "궁수" },
            new[] { "화염마법사", "빙결마법사", "창기사", "암살자", "성기사" },
            new[] { "저주술사", "소환사", "사령술사", "마검사" },
            new[] { "용기사", "영혼술사" }, // 최상 클리어
        };

        // 직업 등급 ★1–5 (user 2026-11-19): how hard a job is to play and what its strength is for — ★1 holds its own with
        // anyone, ★2 one role done well, ★3 shines in the right party or floor, ★4 a high ceiling when its conditions are
        // met, ★5 bends a rule nobody else can. Roughly the bundle it opens in, not exactly (길잡이 ★2 from the start,
        // 사령술사 ★4 among ★3s). Internal only: never shown to the player (user 2026-12-04).
        public static int JobGrade(string job)
        {
            switch (job)
            {
                case "검사": case "수호자": case "궁수": case "성직자": return 1;
                case "투사": case "마법사": case "길잡이": case "창기사": case "화염마법사": return 2;
                case "빙결마법사": case "암살자": case "성기사": case "저주술사": case "소환사": return 3;
                case "사령술사": case "마검사": return 4;
                case "용기사": case "영혼술사": return 5;
                default: return 1;
            }
        }
        public static int BundleCount => JobBundles.Length;

        // The 도감's unlock line: the difficulty whose clear opens the job's bundle (null: open from the start).
        public static string UnlockText(string job)
        {
            int bundle = BundleOf(job);
            return bundle <= 1 ? null : $"{SoulCampaign.DifficultyName((SoulDifficulty)(bundle - 2))} 클리어 시 해금";
        }

        public static int BundleOf(string job)
        {
            for (int i = 0; i < JobBundles.Length; i++)
                if (Array.IndexOf(JobBundles[i], job) >= 0) return i + 1;
            return 1;
        }

        // A job's own skill book turns up only once a job that may learn it is open (shared jobs count).
        public static bool BookOpen(SoulActiveSkillData book, int bundles)
        {
            if (book == null || !book.JobOnly || BundleOf(book.RequiredJob) <= bundles) return book != null;
            if (book.SharedJobs != null) foreach (var job in book.SharedJobs) if (BundleOf(job) <= bundles) return true;
            return false;
        }

        // From the best difficulty ever cleared (-1: none yet): the difficulties a new company may pick, the bundles it meets.
        public static bool DifficultyOpen(SoulDifficulty difficulty, int cleared) => (int)difficulty <= cleared + 1;
        public static int BundlesFor(int cleared) => Mathf.Clamp(cleared + 2, 1, BundleCount);

        // 전승 (user 2026-12-10): what else the wins carry, by how many difficulties were cleared before the company was
        // founded (SoulCampaign.Legacy, 0–3; one past the job bundles' first): each clear opens one more rank on every
        // 능력치 단련 of the guild and makes 정예·전설 a little likelier at the 창단 table and the guild; from the first
        // clear a hire may, very rarely, be born with a talent its job never has (숨은 재능, SoulCampaign.HiddenTalentOf).
        public const int MaxLegacy = 3;
        public static int LegacyFor(int cleared) => Mathf.Clamp(cleared + 1, 0, MaxLegacy);
        public static int Legacy => LegacyFor(Cleared);

        // % per grade (일반 · 정예 · 전설) at the 창단 table: 45/40/15 → 40/42/18 → 35/44/21 → 30/46/24.
        public static int[] FoundingOdds(int legacy)
        {
            int l = Mathf.Clamp(legacy, 0, MaxLegacy);
            return new[] { 45 - 5 * l, 40 + 2 * l, 15 + 3 * l };
        }

        // How much likelier than an 일반 one a 정예 / 전설 recruit is to be among the guild's candidates.
        public static float HireWeight(SoulStyleRarity rarity, int legacy)
        {
            int l = Mathf.Clamp(legacy, 0, MaxLegacy);
            return rarity == SoulStyleRarity.Rare ? 1 + .5f * l : rarity == SoulStyleRarity.Special ? 1 + .25f * l : 1;
        }

        // The chance one person (named or plain) is born with a 숨은 재능: none before the first clear, then 0.5% a clear.
        public static float HiddenTalentChance(int legacy) => .005f * Mathf.Clamp(legacy, 0, MaxLegacy);

        static SoulLegacyData Saved => UserDataManager.Instance?.Get<SoulLegacyData>();
        public static int Cleared => Saved?.Cleared ?? -1;
        public static bool DifficultyOpen(SoulDifficulty difficulty) => DifficultyOpen(difficulty, Cleared);
        public static int Bundles => BundlesFor(Cleared);

        // A win: what it opened, for the ending's line (empty: nothing new).
        public static string RecordClear(SoulDifficulty difficulty)
        {
            var saved = Saved;
            if (saved == null) return "";
            int before = saved.Cleared;
            saved.Win(difficulty);
            UserDataManager.Instance.SaveSection(SaveKey.SoulLegacy);
            return OpenedText(before, saved.Cleared);
        }

        public static string OpenedText(int before, int after)
        {
            var parts = new List<string>();
            for (int d = before + 2; d <= after + 1 && d <= (int)SoulDifficulty.Extreme; d++)
                parts.Add($"{SoulCampaign.DifficultyName((SoulDifficulty)d)}({SoulCampaign.FloorsOf((SoulDifficulty)d)}층)");
            for (int b = BundlesFor(before); b < BundlesFor(after); b++)
                parts.Add(string.Join("·", System.Array.ConvertAll(JobBundles[b], job => job)));
            if (parts.Count == 0) return "";
            // the 전승 on a line of its own
            var perks = new List<string>();
            int was = LegacyFor(before), now = LegacyFor(after);
            if (now > was)
            {
                perks.Add($"능력치 단련 최대 Lv.{SoulCampaign.StatDrillRanks + now}");
                perks.Add("정예·전설 용병 등장 증가");
                if (was == 0) perks.Add("숨은 재능 용병 등장");
            }
            return "새로 열림: " + string.Join(" · ", parts) + (perks.Count > 0 ? "\n" + string.Join(" · ", perks) : "");
        }
    }

    // The save of SoulLegacy (Save_19). Not wiped by a new game: SoulSave.Delete clears only the campaign.
    public sealed class SoulLegacyData : ISaveSection
    {
        [Serializable]
        sealed class Dto { public int cleared = -1; public List<int> wins = new List<int>(); }

        public SaveKey SaveKey => SaveKey.SoulLegacy;
        public int Cleared { get; private set; } = -1;            // the best difficulty won (-1: none)
        public readonly int[] Wins = new int[3];                   // wins by difficulty

        public void Win(SoulDifficulty difficulty)
        {
            int d = Mathf.Clamp((int)difficulty, 0, Wins.Length - 1);
            Wins[d]++;
            Cleared = Mathf.Max(Cleared, d);
        }

        public void Set(int cleared) { Cleared = Mathf.Clamp(cleared, -1, Wins.Length - 1); } // the cheat window

        public string Serialize()
        {
            var dto = new Dto { cleared = Cleared };
            dto.wins.AddRange(Wins);
            return JsonUtility.ToJson(dto);
        }

        public void Deserialize(string json)
        {
            SetDefaults();
            if (string.IsNullOrEmpty(json)) return;
            var dto = JsonUtility.FromJson<Dto>(json);
            if (dto == null) return;
            Cleared = Mathf.Clamp(dto.cleared, -1, Wins.Length - 1);
            for (int i = 0; dto.wins != null && i < dto.wins.Count && i < Wins.Length; i++) Wins[i] = Mathf.Max(0, dto.wins[i]);
        }

        public void SetDefaults()
        {
            Cleared = -1;
            Array.Clear(Wins, 0, Wins.Length);
        }
    }
}
