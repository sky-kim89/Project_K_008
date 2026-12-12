using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 성향: who the mercenary is, for good (saved as a number — keep the order, new ones at the end).
    public enum SoulNature { Reckless, Eager, Passive, Leader, Calm, Coward, Cautious, Fierce, Devoted, Loner, Cheerful, Cold }

    // 전투 스타일: how the guild tells it to fight, one choice an axis (saved as numbers — keep the order).
    public enum SoulStyleAxis { Defense, Attack, Position, Engage, Entry }
    public enum SoulDefenseStyle { Evade, Guard }
    public enum SoulAttackStyle { Skill, Balanced, Basic }
    // 전방: first in · 탱커 뒤: in once the front has closed · 측면: around the enemy's side · 중위: between the lines ·
    // 후방: from range, or guarding the rear · 호위: between a threatened backliner and its attacker.
    public enum SoulStance { Front, BehindTank, Flank, Middle, Back, Escort }
    // 교전: what it does between blows. 맞붙기: stays on the enemy and swings whenever it can · 치고 빠지기: a few blows,
    // then out of the enemy's reach until it is ready again · 받아치기: waits at the edge of the enemy's reach for it to
    // swing, gets out of the way, then punishes the opening · 견제: circles at the edge, strikes when its back is turned.
    public enum SoulEngageStyle { Press, HitAndRun, Counter, Harass }
    // 진입: how it goes in on an enemy (the first time, and every time it goes back in). 곧장: walks up · 돌진: from a
    // few cells out with its 이동 스킬 (돌진기 · 도약), or a dash when it has none · 간 보기: stops at the edge of the
    // enemy's reach, sways and feints in and out until the enemy swings at nothing or turns away, then goes in.
    public enum SoulEntryStyle { Straight, Rush, Probe }

    // A nature's habits in a fight (SoulTemper.Habit): the same style plays out a little differently for each one.
    public struct SoulHabit
    {
        public float Patience;  // × how long it waits for an opening before it goes in anyway
        public int Burst;       // blows before it backs off (치고 빠지기) or stops pressing an opening (받아치기 · 견제)
        public float Breather;  // × how long it stays out (치고 빠지기)
        public float Margin;    // cells further out than the enemy's reach it keeps
        public float Restless;  // × how fast it circles while it waits
        public float Punish;    // 치명타 확률 added to a blow into an opening
        public string Text;
    }

    // Natures, combat styles and what comes of them (mood, 몰입, 숙련). Every rule that reads them asks here.
    public static class SoulTemper
    {
        // ── natures ──────────────────────────────────────────────

        sealed class Nature
        {
            public string Name, Effect;
            public SoulDefenseStyle Defense;
            public SoulAttackStyle Attack;
            public SoulStance Position;
            public SoulEngageStyle Engage;
            public SoulEntryStyle Entry;
            public float Resolve;   // its own nerve (crisis call, covering a comrade)
            public float Aura;      // what it does to the rest of the party's nerve
            public SoulHabit Habit;
        }

        static SoulHabit Habit(string text, float patience, int burst, float breather, float margin, float restless, float punish = 0)
            => new SoulHabit { Text = text, Patience = patience, Burst = burst, Breather = breather, Margin = margin, Restless = restless, Punish = punish };

        static readonly Nature[] Natures =
        {
            new Nature { Name = "저돌적", Effect = "처음 보는 공격도 웬만하면 버팁니다 · 결의 높음", Defense = SoulDefenseStyle.Guard, Attack = SoulAttackStyle.Basic, Position = SoulStance.Front, Engage = SoulEngageStyle.Press, Entry = SoulEntryStyle.Rush, Resolve = .15f,
                Habit = Habit("기다리지 못하고 먼저 들어가 길게 몰아침", .4f, 3, .6f, 0, 1f) },
            new Nature { Name = "적극적", Effect = "행동 속도 +4%", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Skill, Position = SoulStance.Flank, Engage = SoulEngageStyle.HitAndRun, Entry = SoulEntryStyle.Rush,
                Habit = Habit("쉬지 않고 움직이며 금방 다시 들어감", .7f, 2, .7f, .1f, 1.4f) },
            new Nature { Name = "수동적", Effect = "받는 물리 피해 -5%", Defense = SoulDefenseStyle.Guard, Attack = SoulAttackStyle.Basic, Position = SoulStance.BehindTank, Engage = SoulEngageStyle.Counter, Entry = SoulEntryStyle.Probe,
                Habit = Habit("상대가 먼저 움직일 때까지 꿈쩍 않고 버팀", 1.6f, 1, 1.2f, .3f, .5f) },
            new Nature { Name = "리더십", Effect = "공포 저항 +10% · 파티원 결의 +", Defense = SoulDefenseStyle.Guard, Attack = SoulAttackStyle.Skill, Position = SoulStance.Middle, Engage = SoulEngageStyle.Press, Entry = SoulEntryStyle.Straight, Aura = .08f,
                Habit = Habit("동료와 박자를 맞춰 고르게 들고 남", 1f, 2, 1f, .2f, 1f) },
            new Nature { Name = "침착함", Effect = "공격을 0.08초 빨리 읽음 · 공포 저항 +20%", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Skill, Position = SoulStance.Middle, Engage = SoulEngageStyle.Counter, Entry = SoulEntryStyle.Probe, Resolve = .05f,
                Habit = Habit("빈틈을 끝까지 지켜보다 정확히 찌름", 1.4f, 2, 1f, .3f, .8f, .1f) },
            new Nature { Name = "겁쟁이", Effect = "회피 대시 +10% · 처음 보는 공격은 거의 다 피함 · 결의 낮음", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Basic, Position = SoulStance.Back, Engage = SoulEngageStyle.HitAndRun, Entry = SoulEntryStyle.Probe, Resolve = -.15f, Aura = -.03f,
                Habit = Habit("한 번 치고 멀찍이 물러나 한참 망설임", 1.6f, 1, 1.7f, .8f, 1.2f) },
            new Nature { Name = "신중함", Effect = "몬스터 공격을 1.5배 빨리 익힘 · 위기를 일찍 판단", Defense = SoulDefenseStyle.Guard, Attack = SoulAttackStyle.Basic, Position = SoulStance.BehindTank, Engage = SoulEngageStyle.Counter, Entry = SoulEntryStyle.Probe, Resolve = -.05f,
                Habit = Habit("충분히 거리를 두고 확실할 때만 들어감", 1.5f, 1, 1.3f, .5f, .8f) },
            new Nature { Name = "호전적", Effect = "주는 피해 +5% · 결의 높음", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Skill, Position = SoulStance.Front, Engage = SoulEngageStyle.Press, Entry = SoulEntryStyle.Rush, Resolve = .1f,
                Habit = Habit("빈틈이 보이면 쉬지 않고 끝까지 몰아침", .5f, 3, .6f, 0, 1.1f, .05f) },
            new Nature { Name = "헌신적", Effect = "막기 피해 경감 +10% · 파티원 결의 +", Defense = SoulDefenseStyle.Guard, Attack = SoulAttackStyle.Basic, Position = SoulStance.Escort, Engage = SoulEngageStyle.Press, Entry = SoulEntryStyle.Straight, Aura = .04f,
                Habit = Habit("멀리 빠지지 않고 늘 가까이서 자리를 지킴", 1f, 2, .8f, 0, .7f) },
            new Nature { Name = "독불장군", Effect = $"아군과 {LonerGap:0}칸 넘게 떨어지면 주는 피해 +10% · 리더십을 따르지 않음", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Skill, Position = SoulStance.Flank, Engage = SoulEngageStyle.Harass, Entry = SoulEntryStyle.Rush, Aura = -.02f,
                Habit = Habit("혼자 크게 돌며 제 박자로 빈틈을 찾음", .8f, 2, .9f, .4f, 1.5f) },
            new Nature { Name = "낙천적", Effect = "피로 증가 -15% · 파티원 결의 +", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Basic, Position = SoulStance.Middle, Engage = SoulEngageStyle.Harass, Entry = SoulEntryStyle.Straight, Aura = .04f,
                Habit = Habit("가볍게 들락날락하며 툭툭 건드림", .9f, 2, .9f, .2f, 1.2f) },
            new Nature { Name = "냉철함", Effect = "치명타 확률 +5% · 스킬 소모 -10%", Defense = SoulDefenseStyle.Evade, Attack = SoulAttackStyle.Skill, Position = SoulStance.Back, Engage = SoulEngageStyle.Harass, Entry = SoulEntryStyle.Probe,
                Habit = Habit("빈틈에만 단 한 번, 가장 아프게", 1.2f, 1, 1f, .3f, .9f, .15f) },
        };

        public static SoulHabit Habit(SoulMercenary hero) => Of(hero.Nature).Habit;
        public static string HabitText(SoulNature nature) => Of(nature).Habit.Text;

        public const float LonerGap = 3f;

        static Nature Of(SoulNature nature) => Natures[Mathf.Clamp((int)nature, 0, Natures.Length - 1)];
        public static string Name(SoulNature nature) => Of(nature).Name;
        public static string Effect(SoulNature nature) => Of(nature).Effect;
        public static float ResolveShift(SoulNature nature) => Of(nature).Resolve;

        public static int Preferred(SoulNature nature, SoulStyleAxis axis)
        {
            var info = Of(nature);
            switch (axis)
            {
                case SoulStyleAxis.Defense: return (int)info.Defense;
                case SoulStyleAxis.Attack: return (int)info.Attack;
                case SoulStyleAxis.Position: return (int)info.Position;
                case SoulStyleAxis.Entry: return (int)info.Entry;
                default: return (int)info.Engage;
            }
        }

        // 궁합: pairs that steady each other, pairs that grate.
        static readonly (SoulNature, SoulNature)[] Friends =
        {
            (SoulNature.Leader, SoulNature.Coward), (SoulNature.Leader, SoulNature.Eager), (SoulNature.Devoted, SoulNature.Coward),
            (SoulNature.Calm, SoulNature.Reckless), (SoulNature.Cheerful, SoulNature.Passive), (SoulNature.Cautious, SoulNature.Calm),
        };
        static readonly (SoulNature, SoulNature)[] Rivals =
        {
            (SoulNature.Loner, SoulNature.Leader), (SoulNature.Reckless, SoulNature.Cautious), (SoulNature.Fierce, SoulNature.Passive),
            (SoulNature.Cold, SoulNature.Cheerful), (SoulNature.Fierce, SoulNature.Coward),
        };
        public const float BondShare = .05f;

        // +1 friends, -1 rivals, 0 neither.
        public static int Bond(SoulNature a, SoulNature b)
        {
            foreach (var (x, y) in Friends) if ((x == a && y == b) || (x == b && y == a)) return 1;
            foreach (var (x, y) in Rivals) if ((x == a && y == b) || (x == b && y == a)) return -1;
            return 0;
        }

        public static List<SoulNature> Bonds(SoulNature nature, int sign)
        {
            var result = new List<SoulNature>();
            foreach (SoulNature other in System.Enum.GetValues(typeof(SoulNature))) if (Bond(nature, other) == sign) result.Add(other);
            return result;
        }

        // The party's share of a mercenary's nerve: the others' auras (a 독불장군 follows no 리더십) and every bond.
        public static float Morale(SoulMercenary hero, IEnumerable<SoulMercenary> party)
        {
            float morale = 0;
            foreach (var other in party)
            {
                if (other == hero || other == null || !other.Alive) continue;
                float aura = Of(other.Nature).Aura;
                if (!(hero.Nature == SoulNature.Loner && other.Nature == SoulNature.Leader)) morale += aura;
                morale += Bond(hero.Nature, other.Nature) * BondShare;
            }
            return morale;
        }

        // Born with it: drawn once from its id, leaning the way its role leans (a tank is rarely a coward).
        public static SoulNature Roll(SoulMercenary hero)
        {
            float[] weights = new float[Natures.Length];
            for (int i = 0; i < weights.Length; i++) weights[i] = 1;
            void Lean(SoulNature nature, float weight) => weights[(int)nature] += weight;
            switch (hero.Role)
            {
                case SoulRole.Tank: Lean(SoulNature.Devoted, 2); Lean(SoulNature.Reckless, 1); Lean(SoulNature.Leader, 1); Lean(SoulNature.Passive, 1); weights[(int)SoulNature.Coward] = .3f; break;
                case SoulRole.Melee: Lean(SoulNature.Reckless, 1); Lean(SoulNature.Fierce, 1.5f); Lean(SoulNature.Eager, 1); Lean(SoulNature.Loner, 1); break;
                case SoulRole.Ranged: Lean(SoulNature.Calm, 1.5f); Lean(SoulNature.Cold, 1); Lean(SoulNature.Cautious, 1); Lean(SoulNature.Coward, .5f); break;
                case SoulRole.Support: Lean(SoulNature.Cautious, 1); Lean(SoulNature.Cheerful, 1.5f); Lean(SoulNature.Devoted, 1); Lean(SoulNature.Calm, 1); break;
            }
            uint hash = 2166136261; // FNV-1a, salted apart from Temperament
            foreach (char c in "nature:" + (hero.Id ?? "")) hash = (hash ^ c) * 16777619;
            float total = 0;
            foreach (float weight in weights) total += weight;
            float roll = hash % 10000 / 10000f * total;
            for (int i = 0; i < weights.Length; i++) { roll -= weights[i]; if (roll < 0) return (SoulNature)i; }
            return (SoulNature)(weights.Length - 1);
        }

        // ── combat styles ────────────────────────────────────────

        public static readonly int[] OptionCounts = { 2, 3, 6, 4, 3 };

        public static string AxisName(SoulStyleAxis axis)
            => axis == SoulStyleAxis.Defense ? "방어" : axis == SoulStyleAxis.Attack ? "공격" : axis == SoulStyleAxis.Position ? "포지션" : axis == SoulStyleAxis.Entry ? "진입" : "교전";

        public static string OptionName(SoulStyleAxis axis, int value)
        {
            switch (axis)
            {
                case SoulStyleAxis.Defense: return (SoulDefenseStyle)value == SoulDefenseStyle.Guard ? "막기 먼저" : "회피 먼저";
                case SoulStyleAxis.Attack: return (SoulAttackStyle)value == SoulAttackStyle.Skill ? "스킬 위주" : (SoulAttackStyle)value == SoulAttackStyle.Basic ? "평타 위주" : "균형";
                case SoulStyleAxis.Entry:
                    return (SoulEntryStyle)value == SoulEntryStyle.Rush ? "돌진" : (SoulEntryStyle)value == SoulEntryStyle.Probe ? "간 보기" : "곧장";
                case SoulStyleAxis.Engage:
                    switch ((SoulEngageStyle)value)
                    {
                        case SoulEngageStyle.HitAndRun: return "치고 빠지기";
                        case SoulEngageStyle.Counter: return "받아치기";
                        case SoulEngageStyle.Harass: return "견제";
                        default: return "맞붙기";
                    }
                default:
                    switch ((SoulStance)value)
                    {
                        case SoulStance.Front: return "전방";
                        case SoulStance.BehindTank: return "탱커 뒤";
                        case SoulStance.Flank: return "측면";
                        case SoulStance.Middle: return "중위";
                        case SoulStance.Back: return "후방";
                        default: return "호위";
                    }
            }
        }

        public static string OptionName(SoulStyleAxis axis, SoulMercenary hero) => OptionName(axis, Chosen(hero, axis));

        // A body that can block (막기 or 받아치기 among its actions): 막기 먼저 is open to it. Anyone can evade — it is movement.
        public static bool CanGuard(SoulCombatant unit)
            => unit.Patterns().Exists(p => p != null && p.Category == SoulPatternCategory.Defense && (p.DefenseMode == SoulDefenseMode.Guard || p.DefenseMode == SoulDefenseMode.Counter));

        public static bool Allowed(SoulMercenary hero, SoulStyleAxis axis, int value)
            => value >= 0 && value < OptionCounts[(int)axis] && !(axis == SoulStyleAxis.Defense && value == (int)SoulDefenseStyle.Guard && !CanGuard(hero));

        // What the job would do (추천): how it fought before styles could be set.
        public static int Recommended(SoulMercenary hero, SoulStyleAxis axis)
        {
            int a = (int)axis;
            if (a >= 0 && a < hero.RecommendCache.Length)
            {
                if (hero.RecommendCache[a] < 0) hero.RecommendCache[a] = WorkOutRecommended(hero, axis);
                return hero.RecommendCache[a];
            }
            return WorkOutRecommended(hero, axis);
        }

        static int WorkOutRecommended(SoulMercenary hero, SoulStyleAxis axis)
        {
            switch (axis)
            {
                case SoulStyleAxis.Defense:
                    return (int)((hero.Role == SoulRole.Tank || hero.Role == SoulRole.Melee) && CanGuard(hero) ? SoulDefenseStyle.Guard : SoulDefenseStyle.Evade);
                case SoulStyleAxis.Attack:
                    return (int)(hero.ActiveSkills().Exists(skill => skill != null && skill.Trigger == SoulTrigger.Cast) ? SoulAttackStyle.Skill : SoulAttackStyle.Balanced);
                case SoulStyleAxis.Engage:
                    // the tank holds the enemy (all-out: it minds no blow); the healer keeps to its place; the ones who
                    // live by their damage stay alive by their feet: a fighter with a block waits for the swing, one
                    // without goes in and out, a shooter or a caster circles and picks its moments
                    if (hero.Role == SoulRole.Tank || SoulDungeonSession.Backliner(hero, true)) return (int)SoulEngageStyle.Press;
                    if (hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support || SoulDungeonSession.CasterBehind(hero, true)) return (int)SoulEngageStyle.Harass;
                    return (int)(CanGuard(hero) ? SoulEngageStyle.Counter : SoulEngageStyle.HitAndRun);
                case SoulStyleAxis.Entry:
                    // the one who opens the fight, or one with a way to close in (돌진기 · 도약), goes in at speed; the
                    // other fighters feel the enemy out first; a shooter or the healer never has to go in
                    if (!SoulDungeonSession.Melee(hero) || SoulDungeonSession.Backliner(hero, true) || SoulDungeonSession.CasterBehind(hero, true))
                        return (int)SoulEntryStyle.Straight;
                    if (hero.Role == SoulRole.Tank || hero.ActiveSkills().Exists(SoulDungeonSession.Mobility)) return (int)SoulEntryStyle.Rush;
                    return (int)SoulEntryStyle.Probe;
                default:
                    if (hero.Role == SoulRole.Tank) return (int)SoulStance.Front;
                    if (hero.Recruit != null && hero.Recruit.Frontline) return (int)SoulStance.BehindTank;
                    // a backliner with nothing to strike from range with still walks up to fight (중위), as before
                    if (hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support)
                        return (int)(SoulDungeonSession.AttackReach(hero) >= SoulDungeonSession.RangedReach || SoulDungeonSession.Backliner(hero, true) || SoulDungeonSession.CasterBehind(hero, true)
                            ? SoulStance.Back : SoulStance.Middle);
                    SoulPatternData best = null;
                    foreach (var pattern in hero.Patterns())
                        if (pattern != null && pattern.Category == SoulPatternCategory.Movement && pattern.MoveStyle != SoulMoveStyle.KeepDistance && pattern.MoveStyle != SoulMoveStyle.Kite
                            && (best == null || pattern.Priority > best.Priority)) best = pattern;
                    if (best != null && best.MoveStyle == SoulMoveStyle.Flank) return (int)SoulStance.Flank;
                    if (best != null && best.MoveStyle == SoulMoveStyle.Escort) return (int)SoulStance.Escort;
                    return (int)SoulStance.BehindTank;
            }
        }

        // The guild's choice, or the job's while it made none (막기 without a block to make: 회피).
        public static int Chosen(SoulMercenary hero, SoulStyleAxis axis)
        {
            int cached = hero.StyleCache[(int)axis];
            if (cached >= 0) return cached;
            int value = hero.StyleChoice[(int)axis];
            if (value < 0 || !Allowed(hero, axis, value)) value = Recommended(hero, axis);
            return hero.StyleCache[(int)axis] = Allowed(hero, axis, value) ? value : 0;
        }

        public static SoulDefenseStyle Defense(SoulMercenary hero) => (SoulDefenseStyle)Chosen(hero, SoulStyleAxis.Defense);
        public static SoulAttackStyle Attack(SoulMercenary hero) => (SoulAttackStyle)Chosen(hero, SoulStyleAxis.Attack);
        public static SoulStance Stance(SoulMercenary hero) => (SoulStance)Chosen(hero, SoulStyleAxis.Position);
        // (the core checks measure the rules themselves: Steady fights them all as 맞붙기)
        public static SoulEngageStyle Engage(SoulMercenary hero) => Steady ? SoulEngageStyle.Press : (SoulEngageStyle)Chosen(hero, SoulStyleAxis.Engage);
        public static SoulEntryStyle Entry(SoulMercenary hero) => Steady ? SoulEntryStyle.Straight : (SoulEntryStyle)Chosen(hero, SoulStyleAxis.Entry);

        // ── 숙련: how quickly it decides in a style ──────────────
        // A style its nature prefers, or one it has used long enough (능숙), it acts in at once (몰입). Any other it
        // hesitates in — it stops and thinks (머뭇거림) before it reads an attack, before a blow, before it moves to a
        // new place — and now and then gets it wrong (a block raised too late, a swing that goes nowhere). The
        // hesitation shrinks as it practises; the job's own style (추천) starts half learned.

        public const float ProficientTime = 1200f; // seconds of fighting in that style
        public const float JobPractice = .5f;      // the job's recommendation: trained in it before it was hired

        // "Defense:1" …: made once (an enum's name is slow to make, and this is asked on every decision in a fight)
        static string UseKey(SoulStyleAxis axis, int value)
        {
            int a = (int)axis;
            return a >= 0 && a < useKeys.Length && value >= 0 && value < useKeys[a].Length ? useKeys[a][value] : $"{axis}:{value}";
        }
        static readonly SoulStyleAxis[] Axes = (SoulStyleAxis[])System.Enum.GetValues(typeof(SoulStyleAxis));
        static readonly string[][] useKeys = BuildUseKeys();
        static string[][] BuildUseKeys()
        {
            int top = 0;
            foreach (var axis in Axes) top = Mathf.Max(top, (int)axis);
            var keys = new string[top + 1][];
            for (int a = 0; a <= top; a++) keys[a] = new string[0];
            foreach (var axis in Axes)
            {
                var row = keys[(int)axis] = new string[16];
                for (int v = 0; v < row.Length; v++) row[v] = $"{axis}:{v}";
            }
            return keys;
        }

        public static float Practice(SoulMercenary hero, SoulStyleAxis axis, int value)
        {
            if (value == Preferred(hero.Nature, axis)) return 1;
            hero.StyleUse.TryGetValue(UseKey(axis, value), out float time);
            return Mathf.Clamp01(time / ProficientTime + (value == Recommended(hero, axis) ? JobPractice : 0));
        }

        public static bool Proficient(SoulMercenary hero, SoulStyleAxis axis, int value) => Practice(hero, axis, value) >= 1;

        // Seconds of fighting in its styles; the names of those it just became 능숙 in.
        public static List<string> Train(SoulMercenary hero, float seconds)
        {
            List<string> learned = null;
            foreach (var axis in Axes)
            {
                int value = Chosen(hero, axis);
                if (Proficient(hero, axis, value)) continue;
                string key = UseKey(axis, value);
                hero.StyleUse.TryGetValue(key, out float time);
                hero.StyleUse[key] = time + seconds * SoulAptitude.GrowthScale(hero);
                if (Proficient(hero, axis, value)) (learned ??= new List<string>()).Add(OptionName(axis, value));
            }
            return learned;
        }

        // 몰입: no hesitation at all in this axis.
        public static bool Fits(SoulMercenary hero, SoulStyleAxis axis) => Proficient(hero, axis, Chosen(hero, axis));

        // At no practice: 방어 reads an attack this much later, 공격 stops this long before a blow, 포지션 stops this
        // long before it heads somewhere new. Mistakes: a block raised too late (막기 먼저), a swing that goes nowhere.
        // 교전: before it goes back in. 진입: before it goes in.
        static readonly float[] Pause = { .35f, .45f, .7f, .5f, .5f };
        public const float GuardSlip = .3f, SwingSlip = .1f;

        // The core checks measure the rules, not hesitation nor the 교전 rhythm: they turn both off.
        public static bool Steady;

        // A worn-down mercenary (컨디션 low, SoulCondition.Slump) hesitates on top of that, mastered style or not.
        public static float Hesitation(SoulCombatant unit, SoulStyleAxis axis)
            => unit is SoulMercenary hero && !Steady ? Mathf.Min(Pause[(int)axis], Hesitation(hero, axis, Chosen(hero, axis)) + Pause[(int)axis] * SoulCondition.Slump(hero)) : 0;

        // …in a given style, chosen or not (UI).
        public static float Hesitation(SoulMercenary hero, SoulStyleAxis axis, int value) => Pause[(int)axis] * (1 - Practice(hero, axis, value));

        public static float SlipChance(SoulMercenary hero, SoulStyleAxis axis, int value)
            => axis == SoulStyleAxis.Position || axis == SoulStyleAxis.Engage || axis == SoulStyleAxis.Entry || axis == SoulStyleAxis.Defense && value != (int)SoulDefenseStyle.Guard ? 0
               : (axis == SoulStyleAxis.Defense ? GuardSlip : SwingSlip) * (1 - Practice(hero, axis, value));

        public static float Slip(SoulCombatant unit, SoulStyleAxis axis)
        {
            if (!(unit is SoulMercenary hero) || axis == SoulStyleAxis.Position || axis == SoulStyleAxis.Engage || axis == SoulStyleAxis.Entry || Steady) return 0;
            return SlipChance(hero, axis, Chosen(hero, axis)); // 회피 먼저 makes no mistake: it just reads late
        }

        // ── effects of the nature ────────────────────────────────

        // Stats that come with the nature (HeroStatPipeline; nothing before a nature is drawn).
        public static void AddStats(SoulMercenary hero, UnitStat combat)
        {
            if (hero.NatureId < 0) return;
            const string key = "nature";
            switch (hero.Nature)
            {
                case SoulNature.Eager: combat.Add(StatType.ActionSpeed, .04f, key); break;
                case SoulNature.Passive: combat.Add(StatType.PhysicalResist, .05f, key); break;
                case SoulNature.Leader: combat.Add(StatType.FearResist, .1f, key); break;
                case SoulNature.Calm: combat.Add(StatType.FearResist, .2f, key); break;
                case SoulNature.Cold: combat.Add(StatType.CritChance, .05f, key); break;
            }
        }

        // 냉철함 pays less for its skills (SoulMercenary.Boost).
        public static void AddBoost(SoulMercenary hero, SoulActiveSkillData skill, ref SoulTalentBoost boost)
        {
            if (hero.NatureId >= 0 && skill != null && !skill.Basic && hero.Nature == SoulNature.Cold) boost.Cost += .1f;
        }

        // 호전적 hits a little harder, a 독불장군 alone harder still.
        public static float BlowScale(SoulCombatant actor, bool alone)
        {
            if (!(actor is SoulMercenary hero)) return 1;
            float scale = 1;
            if (hero.Nature == SoulNature.Fierce) scale *= 1.05f;
            if (alone && hero.Nature == SoulNature.Loner) scale *= 1.1f;
            return scale;
        }

        // How a skill-like attack ranks against a plain one (PickAttack): 스킬 위주 reaches for skills, 평타 위주 keeps them back.
        public static float AttackBias(SoulCombatant actor, bool basic)
        {
            if (!(actor is SoulMercenary hero) || basic) return 0;
            var style = Attack(hero);
            return style == SoulAttackStyle.Skill ? 3 : style == SoulAttackStyle.Basic ? -3 : 0;
        }

        // The MP a spell must leave behind unless the moment is worth it (BestSpell).
        public static float ManaReserve(SoulCombatant actor, float usual)
        {
            if (!(actor is SoulMercenary hero)) return usual;
            var style = Attack(hero);
            return style == SoulAttackStyle.Skill ? usual * .4f : style == SoulAttackStyle.Basic ? Mathf.Min(.8f, usual * 1.7f) : usual;
        }

        public static float DashScale(SoulCombatant unit) => unit is SoulMercenary hero && hero.Nature == SoulNature.Coward ? 1.1f : 1;

        // A block's share of the blow that still lands (lower: more blocked): 헌신적 blocks more.
        public static float GuardScale(SoulCombatant unit) => unit is SoulMercenary hero && hero.Nature == SoulNature.Devoted ? .9f : 1;

        // Seconds sooner it reads an attack (침착함, a monster it knows well) — or later, hesitating (회피 먼저 unpractised).
        public static float ReadBonus(SoulCombatant unit, SoulCombatant caster)
        {
            if (!(unit is SoulMercenary hero)) return 0;
            float bonus = hero.Nature == SoulNature.Calm ? .08f : 0;
            if (caster is SoulMonster monster) bonus += MasteryRead * Mastery(hero, monster.Data);
            return bonus - Hesitation(hero, SoulStyleAxis.Defense);
        }

        public static float FatigueScale(SoulMercenary hero) => hero.Nature == SoulNature.Cheerful ? .85f : 1;

        // ── 반응: whether it sees an attack coming at all ────────
        // Dodging and blocking both start here (SoulDungeonSession.Reacted). Lv.1 20% → max level 40%, then up to +20% each
        // from trainings, 숙련 against that kind of monster and how at home it is in its 방어 style (its nature's own or
        // 능숙: all of it · the job's own: half to begin with · one it never used: none); never surely: 95% at most.

        public const float ReactStart = .2f, ReactPart = .2f, ReactCap = .95f;

        public static float ReactLevel(SoulMercenary hero) => ReactStart + ReactPart * (hero.Level - 1f) / (SoulMercenary.MaxLevel - 1);
        public static float ReactTraining(SoulMercenary hero) => ReactPart * Mathf.Clamp01(hero.Trained / (float)SoulCampaign.MaxTrainings);
        public static float ReactStyle(SoulMercenary hero, int value) => ReactPart * Practice(hero, SoulStyleAxis.Defense, value);
        public static float ReactStyle(SoulMercenary hero) => ReactStyle(hero, Chosen(hero, SoulStyleAxis.Defense));
        public static float ReactMastery(SoulMercenary hero, SoulMonsterData monster) => ReactPart * Mastery(hero, monster) / MasteryPoints.Length;

        // Against a kind it knows nothing of (no monster: what it brings by itself).
        public static float ReactChance(SoulMercenary hero, SoulMonsterData monster = null)
            => Mathf.Min(ReactCap, ReactLevel(hero) + ReactTraining(hero) + ReactStyle(hero) + ReactMastery(hero, monster) + hero.GuildReact + SoulCareer.React(hero));

        // (정찰병 마스터: the first attack of a fight is always met)
        public static bool Reacts(SoulCombatant unit, SoulCombatant attacker, System.Random random)
            => !(unit is SoulMercenary hero) || Steady || SoulCareer.FirstReact(hero) || random.NextDouble() < ReactChance(hero, (attacker as SoulMonster)?.Data);

        // ── 숙련 against a monster: one number a kind ────────────
        // What it knows of a kind of monster = how many it has fought down (the codex) + how hard that kind has hit it
        // (HitsTaken: a hit +1, a hit that cost a fifth of its health or more +3; 신중함 +1 more each time). At 익숙 it
        // knows what that kind's attacks cost and judges them by it; the higher, the sooner it reads them and the
        // better it fares against them.

        public static readonly int[] MasteryPoints = { 10, 30, 80 };
        public const float MasteryDamage = .04f, MasteryRead = .03f, HeavyHit = .2f;

        public static int Experience(SoulMercenary hero, SoulMonsterData monster)
        {
            if (monster == null) return 0;
            hero.Codex.TryGetValue(monster.Id, out var entry);
            hero.HitsTaken.TryGetValue(monster, out int hits);
            return Mathf.RoundToInt(((entry != null ? entry.Defeated : 0) + hits) * SoulAptitude.GrowthScale(hero) * (1 + hero.GuildMastery + SoulCareer.Exp(hero)));
        }

        public static int Mastery(SoulMercenary hero, SoulMonsterData monster)
        {
            int points = Experience(hero, monster), tier = 0;
            foreach (int need in MasteryPoints) if (points >= need) tier++;
            return tier;
        }

        public static string MasteryName(int tier) => tier >= 3 ? "숙달" : tier == 2 ? "능숙" : tier == 1 ? "익숙" : "미숙";

        // A hit from that kind (taken: its share of the max HP).
        public static void Learn(SoulMercenary hero, SoulMonsterData monster, float taken)
        {
            if (monster == null) return;
            hero.HitsTaken.TryGetValue(monster, out int hits);
            hero.HitsTaken[monster] = hits + (taken >= HeavyHit ? 3 : 1) + (hero.Nature == SoulNature.Cautious ? 1 : 0);
        }

        // A blow between a mercenary and a kind it knows: it hits that kind harder and is hit less by it.
        public static float VersusScale(SoulCombatant attacker, SoulCombatant target)
        {
            if (attacker is SoulMercenary hero && target is SoulMonster prey) return 1 + MasteryDamage * Mastery(hero, prey.Data);
            if (target is SoulMercenary victim && attacker is SoulMonster foe) return 1 - MasteryDamage * Mastery(victim, foe.Data);
            return 1;
        }

        public const float LightBlow = .2f, GuardBlow = .25f, LightHealth = .4f, UnknownBlow = .08f, BraveBlow = .5f;

        // Stays in an area that is about to land (true) or gets out (false). taken: what the blow will cost, its share
        // of the max HP (after the block, when it blocks). Knowing the kind (익숙): it takes what it can afford — a
        // light blow, a little more behind a block. Not yet: 회피 먼저 leaves all but the lightest; 막기 먼저 behind its
        // block trusts it with up to half what it has left (less for a named boss move) — never a blow that fells it.
        public static bool Accept(SoulMercenary hero, SoulMonsterData monster, float taken, float health, bool signature, bool guarding)
        {
            if (health < LightHealth) return false;
            bool guardFirst = guarding && Defense(hero) == SoulDefenseStyle.Guard;
            if (Mastery(hero, monster) >= 1) return taken < (guardFirst ? GuardBlow : LightBlow);
            float limit = guardFirst ? BraveBlow * health * (signature ? .7f : 1) : signature ? 0 : UnknownBlow;
            if (hero.Nature == SoulNature.Reckless) limit = Mathf.Max(limit, signature ? .15f : .25f);
            if (hero.Nature == SoulNature.Coward) limit *= .5f;
            return taken < limit;
        }

        // ── what it does now (UI) ────────────────────────────────

        public static List<string> Behaviors(SoulMercenary hero)
        {
            var lines = new List<string>();
            if (SoulDungeonSession.Backliner(hero)) lines.Add("후열에서 치유·지원 · 직접 공격하지 않음");
            else if (SoulDungeonSession.CasterBehind(hero)) lines.Add("후열에서 주문 · MP가 없으면 뒤에서 대기");
            else switch (Stance(hero))
            {
                case SoulStance.Front: lines.Add("가장 먼저 적에게 붙음"); break;
                case SoulStance.BehindTank: lines.Add("탱커가 붙을 때까지 뒤에서 대기"); break;
                case SoulStance.Flank: lines.Add("적의 측면으로 돌아 들어감"); break;
                case SoulStance.Middle: lines.Add("전열과 후열 사이에서 싸움"); break;
                case SoulStance.Back: lines.Add("후열에서 거리를 두고 싸움"); break;
                case SoulStance.Escort: lines.Add("위협받는 후열 아군 앞을 막음"); break;
            }
            var stance = Stance(hero);
            lines.Add(stance == SoulStance.Back || stance == SoulStance.Middle ? "이동 중 리더 뒤 후열" : "이동 중 리더 뒤 전열");
            foreach (var pattern in hero.Patterns())
            {
                if (pattern == null) continue;
                if (pattern.Category == SoulPatternCategory.Movement)
                {
                    if (pattern.MoveStyle == SoulMoveStyle.Kite) lines.Add("공격 직후 한 걸음 물러남");
                    else if (pattern.MoveStyle == SoulMoveStyle.Rush) lines.Add("멀리서 빠르게 돌입");
                    else if (pattern.MoveStyle == SoulMoveStyle.KeepDistance && stance != SoulStance.Back) lines.Add("사거리 끝에서 거리 유지");
                }
                else if (pattern.Category == SoulPatternCategory.Defense)
                {
                    if (pattern.DefenseMode == SoulDefenseMode.Roll) lines.Add("범위 밖으로 구르기");
                    else if (pattern.DefenseMode == SoulDefenseMode.Dodge) lines.Add("범위 밖으로 회피 대시");
                    else if (pattern.DefenseMode == SoulDefenseMode.Cover) lines.Add("아군 대신 공격을 받아냄");
                    else if (pattern.DefenseMode == SoulDefenseMode.Counter) lines.Add("근접 공격을 받아침");
                }
            }
            lines.Add(Defense(hero) == SoulDefenseStyle.Guard ? "처음 보는 공격은 막고 버팀" : "처음 보는 공격은 피함");
            if (!SoulDungeonSession.Backliner(hero))
                switch (Engage(hero))
                {
                    case SoulEngageStyle.HitAndRun: lines.Add($"{Habit(hero).Burst}번 치고 사거리 밖으로 빠져 주시"); break;
                    case SoulEngageStyle.Counter: lines.Add("적의 사거리 끝에서 공격을 기다렸다 빈틈에 반격"); break;
                    case SoulEngageStyle.Harass: lines.Add("주위를 돌며 등을 보이면 공격"); break;
                    default: lines.Add("붙어서 쉬지 않고 공격"); break;
                }
            if (!SoulDungeonSession.Backliner(hero) && SoulDungeonSession.Melee(hero))
                switch (Entry(hero))
                {
                    case SoulEntryStyle.Rush: lines.Add(hero.ActiveSkills().Exists(SoulDungeonSession.Mobility) ? "이동 스킬을 아꼈다 진입할 때 사용" : "몇 칸 밖에서 대시로 파고듦"); break;
                    case SoulEntryStyle.Probe: lines.Add("사거리 끝에서 들어가는 척하며 빈틈을 봄"); break;
                }
            lines.Add("버릇: " + Habit(hero).Text);
            var attack = Attack(hero);
            if (attack == SoulAttackStyle.Skill) lines.Add("스킬을 먼저 · MP를 아끼지 않음");
            else if (attack == SoulAttackStyle.Basic) lines.Add("평타를 먼저 · MP를 아낌");
            var result = new List<string>();
            foreach (string line in lines) if (!result.Contains(line)) result.Add(line);
            return result;
        }
    }
}
