using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // The library (서고): a skill book found in the dungeon is spent on one mercenary. A skill it does not know yet is
    // learned (Lv.1); one it knows goes up a level, to the skill's master level (SoulSkillLevels: 1, 3 or 5). The
    // library's building level caps how far books take it (its top level opens the rest). Each mercenary keeps its
    // own levels. A book not wanted can be sold.
    // Lessons (user 2026-12-12): with no book, for four times a book's sale price, the library teaches the very basics, to
    // Lv.1 only — from its Lv.2 the common skills (격려, 응급 처치 …), from its Lv.3 each job's one beginner skill.
    public sealed partial class SoulCampaign
    {
        // Skills registered on the old shelf (older saves): moved onto the mercenaries when the save is read.
        public readonly Dictionary<SoulActiveSkillData, int> Library = new Dictionary<SoulActiveSkillData, int>();
        public readonly List<SoulActiveSkillData> Books = new List<SoulActiveSkillData>();

        public int LibraryLevel => Level(SoulBuildingKind.Library);

        public enum BookUse { Learn, LevelUp }

        // Skills the mercenary knows by itself (not those an item lends).
        public static List<SoulActiveSkillData> KnownSkills(SoulMercenary hero)
        {
            var list = new List<SoulActiveSkillData>();
            foreach (var skill in hero.StartingActives) if (skill != null && !list.Contains(skill)) list.Add(skill);
            foreach (var skill in hero.LearnedActives) if (skill != null && !list.Contains(skill)) list.Add(skill);
            return list;
        }

        // The mercenary's own level of a skill it knows (0: it does not know it).
        public static int HeroSkillLevel(SoulMercenary hero, SoulActiveSkillData skill)
            => skill == null || !KnownSkills(hero).Contains(skill) ? 0 : hero.SkillLevel(skill);

        // What a book would do for this mercenary, and why it cannot (null: it can).
        public string BookBlock(SoulMercenary hero, SoulActiveSkillData book, out BookUse use)
        {
            use = BookUse.Learn;
            if (LibraryLevel <= 0) return "서고를 지어야 합니다";
            if (hero == null || book == null || !Books.Contains(book)) return "없는 책";
            int level = HeroSkillLevel(hero, book);
            if (level == 0) return LearnBlock(hero, book);
            use = BookUse.LevelUp;
            if (level >= book.MaxLevel) return $"최대 레벨입니다 (Lv.{book.MaxLevel})";
            int need = Mathf.Min(level + 1, Mathf.Max(1, MaxLevelOf(SoulBuildingKind.Library)));
            return LibraryLevel >= need ? null : $"서고 Lv.{need} 필요 (지금 Lv.{LibraryLevel})";
        }

        // Spends the book on the mercenary (독서가: a chance it is not used up).
        public bool UseBook(SoulMercenary hero, SoulActiveSkillData book, out string result)
        {
            result = BookBlock(hero, book, out var use);
            if (result != null) return false;
            string id = SoulSkillUsePolicy.Id(book);
            switch (use)
            {
                case BookUse.Learn:
                    hero.LearnSkill(book);
                    hero.SkillLevels[id] = 1;
                    result = $"{hero.Name}: '{book.SkillName}' 습득";
                    break;
                default:
                    int level = HeroSkillLevel(hero, book) + 1;
                    hero.SkillLevels[id] = level;
                    result = $"{hero.Name}: '{book.SkillName}' Lv.{level}";
                    break;
            }
            bool kept = random.NextDouble() < Mathf.Clamp(hero.Stats.Total(StatType.BookDiscount), 0, .8f);
            if (!kept) Books.Remove(book);
            else result += " (책이 남았습니다)";
            hero.Rebuild(Rules);
            Changed("서고: " + result);
            return true;
        }

        public static int BookPrice(SoulActiveSkillData book) => Mathf.RoundToInt(600 * book.BookTier * GoldRate); // ×10 (user 2026-12-12)

        // Whether it may learn the skill at all: its job and talent (the weapon may come later, as at a level-up).
        static string LearnBlock(SoulMercenary hero, SoulActiveSkillData skill)
        {
            if (!skill.AllowsJob(hero.Job)) return $"{skill.JobNames} 전용";
            if (skill.RequiredTalent != null && hero.TalentTier(skill.RequiredTalent) < skill.TalentTier)
                return $"재능 필요: {skill.RequiredTalent.Name}" + (skill.TalentTier > 1 ? $" Lv.{skill.TalentTier}" : "");
            return null;
        }

        // ── lessons: the basics without a book ──
        public const int CommonLessonLevel = 2, JobLessonLevel = 3, LessonPriceTimes = 4;

        // Each job's beginner skill: a 하급 skill of its own that few hires start with (by SoulId). Anyone whose job and
        // talents allow it may learn any of them.
        static readonly Dictionary<string, string> JobLessons = new Dictionary<string, string>
        {
            ["검사"] = "sword_wave", ["궁수"] = "pin_shot", ["길잡이"] = "net_throw", ["마검사"] = "spb_frost_blade",
            ["마법사"] = "slow_spell", ["빙결마법사"] = "frost_touch", ["사령술사"] = "life_drain", ["성기사"] = "pal_light_brand",
            ["성직자"] = "holy_touch", ["소환사"] = "spirit_gust", ["수호자"] = "shoulder_bash", ["암살자"] = "throat_cut",
            ["영혼술사"] = "sbn_soul_bind", ["용기사"] = "drg_rising_thrust", ["저주술사"] = "corrosion_curse", ["창기사"] = "spear_push",
            ["투사"] = "rage_charge", ["화염마법사"] = "ember_arrow",
        };

        public static int LessonPrice(SoulActiveSkillData skill) => BookPrice(skill) * LessonPriceTimes;

        public SoulActiveSkillData JobLesson(string job)
            => !string.IsNullOrEmpty(job) && JobLessons.TryGetValue(job, out var id) ? System.Array.Find(Data.AllSkills, s => s != null && SoulSkillUsePolicy.Id(s) == id) : null;

        // What the library teaches this one: every basic it may learn (job and talent allow it) — the common ones
        // (하급, the training pool's), then its own job's beginner skill, then the other jobs' (user 2026-12-12: all of them, not only its own).
        public List<SoulActiveSkillData> Lessons(SoulMercenary hero)
        {
            var list = new List<SoulActiveSkillData>();
            if (hero == null) return list;
            void Add(SoulActiveSkillData skill) { if (skill != null && !list.Contains(skill) && LearnBlock(hero, skill) == null) list.Add(skill); }
            foreach (var skill in Data.TrainingActives)
                if (CommonSkill(skill) && skill.Grade <= 1 && !skill.Basic) Add(skill);
            Add(JobLesson(hero.Job));
            foreach (var job in JobLessons.Keys) Add(JobLesson(job));
            return list;
        }

        public int LessonLevel(SoulActiveSkillData skill) => CommonSkill(skill) ? CommonLessonLevel : JobLessonLevel;

        public string LessonBlock(SoulMercenary hero, SoulActiveSkillData skill)
        {
            if (hero == null || skill == null || !Lessons(hero).Contains(skill)) return "배울 수 없는 스킬";
            if (KnownSkills(hero).Contains(skill)) return "이미 배운 스킬";
            int need = LessonLevel(skill);
            if (LibraryLevel < need) return $"서고 Lv.{need} 필요";
            string why = LearnBlock(hero, skill);
            if (why != null) return why;
            return Gold < LessonPrice(skill) ? "금화 부족" : null;
        }

        public bool TakeLesson(SoulMercenary hero, SoulActiveSkillData skill, out string result)
        {
            result = LessonBlock(hero, skill);
            if (result != null || !Spend(LessonPrice(skill))) return false;
            hero.LearnSkill(skill);
            hero.SkillLevels[SoulSkillUsePolicy.Id(skill)] = 1;
            hero.Rebuild(Rules);
            result = $"{hero.Name}: '{skill.SkillName}' 습득";
            Changed("서고: " + result);
            return true;
        }

        public bool SellBook(SoulActiveSkillData book)
        {
            if (!Books.Remove(book)) return false;
            Wallet.Add(eItem.Gold, BookPrice(book));
            Changed($"스킬북 '{book.SkillName}' 판매 (+{BookPrice(book)})");
            return true;
        }

        // Forgetting is free: it only frees the slot (and its level goes with it).
        public bool Forget(SoulMercenary hero, SoulActiveSkillData skill)
        {
            bool removed = hero.LearnedActives.Remove(skill) | hero.StartingActives.Remove(skill);
            if (!removed) return false;
            hero.SkillLevels.Remove(SoulSkillUsePolicy.Id(skill));
            hero.Rebuild(Rules);
            Changed($"{hero.Name}: '{skill.SkillName}'을(를) 잊었습니다");
            return true;
        }

        // An older save's shelf: each mercenary who knows a shelved skill takes its level; a shelved skill nobody
        // knows comes back as a book. The shelf is gone after this.
        public void MoveShelfOntoMercenaries()
        {
            if (Library.Count == 0) return;
            var everyone = new List<SoulMercenary>(Roster);
            foreach (var trip in Away) everyone.AddRange(trip.Party);
            foreach (var entry in Library)
            {
                bool known = false;
                foreach (var hero in everyone)
                {
                    if (!KnownSkills(hero).Contains(entry.Key)) continue;
                    hero.SkillLevels[SoulSkillUsePolicy.Id(entry.Key)] = Mathf.Clamp(entry.Value, 1, entry.Key.MaxLevel);
                    known = true;
                }
                if (!known) Books.Add(entry.Key);
            }
            Library.Clear();
        }
    }
}
