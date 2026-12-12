using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public sealed partial class SoulDungeonSession
    {
        // No boss goes through its list in order (user 2026-12-10: "행동에 따른 기여도와 아군 병사의 거리 같은걸 참고해서").
        // Each time it is free to start one, it weighs every pattern against every mercenary it could aim at, by where
        // the party stands now and by what each one has done to it:
        //   Worth × (share of the party its actual areas would catch + its Favor, 0–1
        //            + ChoiceContribution × the aimed one's share of its 위협도 — damage dealt, heals and blows kept off, 0–1)
        //   + ChoiceIdle × g × (1 + g / kinds), g = patterns since it was last used — the longer unused, the faster it rises
        //   (a finishing blow: + twice each mercenary on the ground it would catch), halved for the last two used; the very
        //   last one is never repeated.
        // No pattern is left out (user 2026-12-10): one not used for its MaxGap — by default as many patterns as the list
        // has kinds — comes first as soon as it can catch someone; a Worth of 0 still weighs ChoiceMinWorth.
        // A list with no Worth at all weighs every pattern 1; a pattern with no Favor is judged by its reach (close
        // or far, ChoiceShortReach / ChoiceFar) against where the party stands.
        // The list's first pattern still opens when it can reach (the fight, and again at 광폭화), a pattern with a MaxGap comes at the
        // latest after that many others, and a pattern that would catch nobody is not cast — the boss closes in instead.
        public const float ChoiceClose = 4.5f, ChoiceFar = 7f, ChoiceSpread = 6f, ChoiceIdle = .25f, ChoiceRecent = .5f, ChoiceJitter = .05f;
        public const float ChoiceContribution = .6f, ChoiceShortReach = 3.5f, ChoiceMinWorth = .3f;

        // How many patterns may pass before this one must come.
        static int MaxGap(SoulTelegraphData[] list, SoulTelegraphData pattern) => pattern.MaxGap > 0 ? pattern.MaxGap : Mathf.Max(1, Distinct(list));
        const int ChoiceMemory = 16;

        // Whether the list carries Worths of its own (else every pattern weighs 1).
        static bool Weighted(SoulTelegraphData[] list)
        {
            foreach (var pattern in list) if (pattern != null && pattern.Worth > 0) return true;
            return false;
        }

        // The aimed one's share of the boss's 위협도 (0–1: the top contributor 1).
        static float Contribution(SoulMonster caster, SoulCombatant hero)
        {
            float top = 0;
            foreach (var pair in caster.Hate) top = Mathf.Max(top, pair.Value);
            return top > 0 && caster.Hate.TryGetValue(hero, out float earned) ? earned / top : 0;
        }

        // turn: patterns started since the fight (or 광폭화) began. Null: nothing worth casting now.
        SoulTelegraphData ChoosePattern(SoulMonster caster, SoulTelegraphData[] list, int turn, ref SoulCombatant target)
        {
            var history = caster.PatternHistory;
            // the opener when it can catch someone; a party out of its reach must not stall the boss
            if (!PracticeRandomBossPatterns && turn == 0 && list[0] != null && Aimed(caster, list[0], ref target)) return list[0];
            // the most overdue first (2026-11-23): taking the first overdue one in list order let the front of a long list
            // with many MaxGaps take every turn, and the patterns behind it never came at all
            SoulTelegraphData overdue = null; SoulCombatant overdueTarget = null; int most = 0;
            foreach (var pattern in list)
            {
                if (pattern == null) continue;
                int late = Gap(caster, pattern) - MaxGap(list, pattern);
                var aim = target;
                if (late > most && Aimed(caster, pattern, ref aim)) { overdue = pattern; overdueTarget = aim; most = late; }
            }
            if (overdue != null) { target = overdueTarget; return overdue; }
            SoulTelegraphData best = null;
            SoulCombatant bestTarget = null;
            float bestScore = 0, totalScore = 0;
            var last = history.Count > 0 ? history[history.Count - 1] : null;
            bool weighted = Weighted(list);
            int kinds = Mathf.Max(1, Distinct(list));
            int alive = 0;
            foreach (var hero in Shared.Heroes) if (hero.Alive) alive++;
            foreach (var pattern in list)
            {
                if (pattern == null || pattern == last && kinds > 1) continue;
                float worth = weighted ? Mathf.Max(ChoiceMinWorth, pattern.Worth) : 1;
                bool recent = history.Count > 1 && history[history.Count - 2] == pattern;
                // waiting raises it faster and faster (and past its MaxGap it comes first, above): none is left out
                int gap = Mathf.Min(Gap(caster, pattern), 4 * kinds); // (never used: counts as long unused, not without bound)
                float favor = Favor(caster, pattern), idle = ChoiceIdle * gap * (1 + (float)gap / kinds);
                foreach (var hero in Shared.Heroes)
                {
                    if (!InReach(caster, hero, pattern)) continue;
                    int caught = Catch(caster, hero, pattern);
                    if (caught == 0) continue;
                    // on one scale: the share of the party it would catch, and how well the situation suits it (each 0–1)
                    float score = worth * ((float)caught / Mathf.Max(1, alive) + (pattern.Favor == SoulPatternFavor.Downed ? 2 * caughtDown : favor)
                        + ChoiceContribution * Contribution(caster, hero)) + idle;
                    if (recent) score *= ChoiceRecent;
                    score += (float)random.NextDouble() * ChoiceJitter;
                    if (PracticeRandomBossPatterns)
                    {
                        totalScore += score;
                        if (random.NextDouble() * totalScore < score) { best = pattern; bestTarget = hero; }
                    }
                    else if (score > bestScore) { best = pattern; bestTarget = hero; bestScore = score; }
                }
            }
            if (best != null) target = bestTarget;
            return best;
        }

        void RememberPattern(SoulMonster caster, SoulTelegraphData data)
        {
            caster.PatternLastUsed[data] = caster.PatternsUsed++;
            caster.PatternHistory.Add(data);
            if (caster.PatternHistory.Count > ChoiceMemory) caster.PatternHistory.RemoveAt(0);
        }

        static int Distinct(SoulTelegraphData[] list)
        {
            var seen = new HashSet<SoulTelegraphData>();
            foreach (var pattern in list) if (pattern != null) seen.Add(pattern);
            return seen.Count;
        }

        // Patterns started since this one last was (never: one more than all of them).
        static int Gap(SoulMonster caster, SoulTelegraphData pattern)
            => caster.PatternLastUsed.TryGetValue(pattern, out int at) ? caster.PatternsUsed - 1 - at : caster.PatternsUsed + 1;

        bool InReach(SoulMonster caster, SoulCombatant hero, SoulTelegraphData pattern)
            => hero.Alive && !hero.Invulnerable && Vector2.Distance(caster.Position, hero.Position) <= pattern.TriggerRange + hero.Stats.Radius
               && Map.Sight(caster.Position, hero.Position)
               && (pattern.Action == null || SoulSkillUsePolicy.CanUse(caster, pattern.Action.Skill, hero));

        // Keeps the current target when the pattern catches it; otherwise the mercenary it would catch most around.
        bool Aimed(SoulMonster caster, SoulTelegraphData pattern, ref SoulCombatant target)
        {
            if (target != null && InReach(caster, target, pattern) && Catch(caster, target, pattern) > 0) return true;
            SoulCombatant best = null; int most = 0;
            foreach (var hero in Shared.Heroes)
                if (InReach(caster, hero, pattern)) { int caught = Catch(caster, hero, pattern); if (caught > most) { best = hero; most = caught; } }
            if (best == null) return false;
            target = best;
            return true;
        }

        // How well the party's stance suits the pattern, 0–1: the share hugging the boss (Close), the share keeping away
        // (Far), how scattered it is (Spread: the mean distance between them against ChoiceSpread).
        float Favor(SoulMonster caster, SoulTelegraphData pattern)
        {
            int count = 0, alive = 0;
            foreach (var hero in Shared.Heroes) if (hero.Alive) alive++;
            if (alive == 0) return 0;
            var favor = pattern.Favor;
            // no Favor of its own: its reach says what it is for — a short one for those hugging it, a long one for those away
            if (favor == SoulPatternFavor.None)
                favor = pattern.TriggerRange <= ChoiceShortReach ? SoulPatternFavor.Close : pattern.TriggerRange >= ChoiceFar ? SoulPatternFavor.Far : SoulPatternFavor.None;
            switch (favor)
            {
                case SoulPatternFavor.Close:
                    foreach (var hero in Shared.Heroes)
                        if (hero.Alive && Vector2.Distance(caster.Position, hero.Position) <= ChoiceClose + caster.Stats.Radius + hero.Stats.Radius) count++;
                    return (float)count / alive;
                case SoulPatternFavor.Far:
                    foreach (var hero in Shared.Heroes)
                        if (hero.Alive && Vector2.Distance(caster.Position, hero.Position) > ChoiceFar && InReach(caster, hero, pattern)) count++;
                    return (float)count / alive;
                case SoulPatternFavor.Spread:
                    float sum = 0;
                    foreach (var a in Shared.Heroes)
                        foreach (var b in Shared.Heroes)
                            if (a != b && a.Alive && b.Alive) { sum += Vector2.Distance(a.Position, b.Position); count++; }
                    return count > 0 ? Mathf.Clamp01(sum / count / ChoiceSpread) : 0;
                default: return 0;
            }
        }

        readonly List<SoulTelegraph> predicted = new List<SoulTelegraph>();
        int caughtDown; // of the last Catch: how many of those caught are on the ground
        readonly SoulTelegraph predictedFirst = new SoulTelegraph(); // reused: weighing runs every tick the boss is free

        // How many mercenaries the pattern's areas would catch, cast now at this target — the same placement the cast makes.
        int Catch(SoulMonster caster, SoulCombatant target, SoulTelegraphData data)
        {
            var action = data.Action;
            caughtDown = 0;
            if (action != null && action.TargetsSelf) return 1;
            if (data.Shape == SoulAreaShape.Circle && data.Zones > 1)
            {
                // the zones fall on the party first: one body each, as many as there are zones
                int near = 0;
                foreach (var hero in Shared.Heroes) if (InReach(caster, hero, data)) { near++; if (hero.DownTime > 0) caughtDown++; }
                caughtDown = Mathf.Min(caughtDown, data.Zones);
                return Mathf.Min(data.Zones, near);
            }
            Vector2 facing = target.Position - caster.Position;
            facing = facing.sqrMagnitude > .0001f ? facing.normalized : caster.Facing;
            var first = predictedFirst;
            first.Caster = caster; first.Target = target; first.Data = data;
            first.Shape = data.Shape; first.Anchor = data.Anchor; first.Size = data.Size; first.Width = data.Width; first.Direction = facing;
            first.Origin = data.Anchor == SoulAreaAnchor.Target && data.Shape == SoulAreaShape.Circle ? target.Position
                : caster.Position + facing * (action != null ? action.OriginForward : 0);
            if (action != null && (action.Airborne || action.Move == SoulBossMove.Leap)) first.Origin = target.Position;
            if (action != null && action.Move == SoulBossMove.Charge)
            {
                first.Origin = caster.Position - facing * action.ContactReach;
                first.Size = action.Travel + action.ContactReach * 2;
            }
            if (action != null && action.Airborne && data.Shape == SoulAreaShape.Box) first.Direction = Vector2.right;
            predicted.Clear();
            if (action != null) action.PredictAreas(first, caster.Position, facing, Shared.Heroes, predicted); else predicted.Add(first);
            int caught = 0;
            foreach (var hero in Shared.Heroes)
            {
                if (!hero.Alive || hero.Invulnerable) continue;
                foreach (var area in predicted)
                    if (area.Contains(hero.Position, hero.Stats.Radius)) { caught++; if (hero.DownTime > 0) caughtDown++; break; }
            }
            return caught;
        }
    }
}
