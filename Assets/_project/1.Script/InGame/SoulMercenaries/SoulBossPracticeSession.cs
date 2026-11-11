using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public sealed partial class SoulDungeonSession
    {
        // Only the practice controller opts in; dungeon encounters keep their authored opener and tactical choice.
        public bool PracticeRandomBossPatterns;

        // Practice runs use the real boss action engine while leaving the observers stationary.
        public bool PlayPracticePattern(SoulTelegraphData pattern, SoulCombatant target)
        {
            var boss = Monsters[0];
            if (boss.BossCast != null) FinishBossAction(boss, true);
            boss.Cooldown = 0;
            Shared.RefreshHeroes();
            return StartBossAction(boss, target, pattern, 0);
        }

        public void TickPracticePattern(float delta)
        {
            SoulMeter.Feed = CombatEvents;
            Shared.RefreshHeroes();
            foreach (var hero in Mercenaries) SoulCombat.TickResources(hero, delta);
            SoulCombat.TickResources(Monsters[0], delta);
            TickBossActions(delta);
            TickBossDrops();
            TickTelegraphs(delta);
            foreach (var minion in Monsters)
                if (minion.Alive && minion.Summoner != null)
                {
                    SoulCombat.TickResources(minion, delta);
                    Act(minion, Threatened(minion, ActiveRadius), delta);
                }
            TickFields(delta);
            if (Monsters[0].BossCast == null)
            {
                if (!MoveBossBetweenActions(Monsters[0], delta) && (fields.Exists(f => f.Owner == Monsters[0]) || bossAftermath.Count > 0))
                {
                    PlanBossReposition(Monsters[0], Mercenaries[0]);
                    MoveBossBetweenActions(Monsters[0], delta);
                }
            }
        }

        // Practice (the skill preview): a monster set on someone as if just struck by it — it comes for it from
        // beyond its sight, and the party sees a fight it is in.
        public void PracticeProvoke(SoulMonster monster, SoulCombatant attacker)
        {
            provoked[monster] = (attacker, clock);
            monster.CurrentTarget = attacker;
        }

        // Practice (the skill preview's 강제 시전): the skill goes off now, through the same paths the AI uses (its
        // warning, its motion, its bolt, its impact), whatever its trigger, cooldown, cost or range. What its trigger
        // waits for is set up first: the hurt or afflicted ally, the caster's low health, a target low enough to execute.
        // A rescue needs someone down: PracticeFell first, then this once the fall has played. Null: it went off.
        public string PracticeCast(SoulCombatant actor, SoulActiveSkillData skill, SoulCombatant target)
        {
            if (actor == null || !actor.Alive) return "시전자 쓰러짐";
            // ready: no cooldown, full resources, nothing stopping it, its own warning (if any) dropped
            actor.Cooldown = 0; actor.MoveTime = 0;
            actor.SkillCooldowns.Clear();
            // full, and never short of the cost (a monster's pool may be smaller than what its skill asks)
            SoulSkillUsePolicy.Costs(actor, skill, out float staminaCost, out float manaCost);
            actor.Mp = Mathf.Max(actor.Stats.Total(StatType.MaxMp), manaCost);
            actor.Stamina = Mathf.Max(actor.Stats.Total(StatType.MaxStamina), staminaCost);
            actor.Statuses.RemoveAll(s => SoulCombat.IsControl(s.Kind) || s.Kind == SoulStatus.Fear || s.Kind == SoulStatus.Silence);
            actor.DownTime = 0;
            Telegraphs.RemoveAll(t => t.Caster == actor && !t.Struck);
            if (actor is SoulMercenary hero && hero.SkillBlock(skill) is string blocked) return blocked;
            var random = new System.Random(Mathf.RoundToInt(clock * 1000));
            // its own side: the party for a mercenary, the monsters around for a monster
            var allies = actor is SoulMercenary ? Mercenaries.FindAll(h => h != actor && h.Alive).ConvertAll(h => (SoulCombatant)h)
                : Monsters.FindAll(m => m != actor && m.Alive).ConvertAll(m => (SoulCombatant)m);
            if (skill.Trigger == SoulTrigger.LowHealth) actor.Hp = Mathf.Min(actor.Hp, actor.Stats.Total(StatType.MaxHp) * .3f);
            if (skill.Cleanse)
                foreach (var unit in skill.Trigger == SoulTrigger.AllyHurt ? allies : new List<SoulCombatant> { actor })
                    SoulCombat.ApplyStatus(unit, SoulStatus.Poison, 1, 6, 1, random);
            if (target != null && skill.ExecuteBelow > 0) target.Hp = Mathf.Min(target.Hp, target.Stats.Total(StatType.MaxHp) * skill.ExecuteBelow * .9f);
            SoulSkillUsePolicy.AnyRange = true;
            try
            {
                if (skill.Motion != null) return PracticeMotion(actor, skill, target, allies);
                if (skill.Trigger == SoulTrigger.AllyHurt || skill.Trigger == SoulTrigger.AllySupport || skill.Trigger == SoulTrigger.AllyFallen)
                {
                    // the ones it is for: hurt (a heal waits for that), without the blessing already on them
                    foreach (var ally in allies) ally.Hp = Mathf.Min(ally.Hp, ally.Stats.Total(StatType.MaxHp) * .4f);
                    actor.AddTimedBuff(SkillKey(skill), null, 0);
                    foreach (var unit in allies) unit.AddTimedBuff(SkillKey(skill), null, 0);
                    usedThisFloor.Remove((actor, skill));
                    bool was = partyFighting;
                    partyFighting = true;
                    bool went = TryAutomaticSkill(actor, target);
                    partyFighting = was;
                    return went ? null : skill.Trigger == SoulTrigger.AllyFallen ? "쓰러진 아군 없음" : "대상 아군 없음";
                }
                if (target == null || !target.Alive) return "대상 없음";
                var hit = CastSkill(actor, target, skill, out bool cast);
                if (!cast) return "시전 실패";
                actor.Action = skill.SkillName;
                if (skill.Trigger == SoulTrigger.Cast)
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Skill, Actor = actor, Target = target, Label = skill.SkillName, Magic = true, Started = skill });
                else EmitSkill(actor, target, skill);
                AfterHit(actor, target, hit);
                return null;
            }
            finally { SoulSkillUsePolicy.AnyRange = false; }
        }

        // An action skill: its blow (the warning, then the strike) or its help (on whoever it is for, or itself).
        string PracticeMotion(SoulCombatant actor, SoulActiveSkillData skill, SoulCombatant target, List<SoulCombatant> allies)
        {
            var pattern = skill.Motion;
            if (pattern.Category == SoulPatternCategory.Support)
            {
                foreach (var ally in allies) ally.Hp = Mathf.Min(ally.Hp, ally.Stats.Total(StatType.MaxHp) * .4f);
                actor.Hp = Mathf.Min(actor.Hp, actor.Stats.Total(StatType.MaxHp) * .4f);
                actor.Mp = Mathf.Min(actor.Mp, actor.Stats.Total(StatType.MaxMp) * .2f);       // a breather has something to restore
                actor.Stamina = Mathf.Min(actor.Stamina, actor.Stats.Total(StatType.MaxStamina) * .2f);
                var targets = SupportTargets(actor, target, pattern);
                if (targets.Count == 0)
                {
                    targets.Add(actor);
                    if (pattern.SupportTarget == SoulSupportTarget.Allies) targets.AddRange(allies);
                }
                var boost = actor.Boost(pattern);
                actor.Cooldown = pattern.ActionTime / (SoulCombat.ActionSpeed(actor) * boost.SpeedScale);
                foreach (var unit in targets) ApplySupport(actor, unit, pattern);
                actor.Action = skill.SkillName;
                CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Skill, Actor = actor, Target = targets[0] == actor ? null : targets[0], Pattern = pattern, Label = skill.SkillName, Support = true, Started = skill });
                return null;
            }
            if (target == null || !target.Alive) return "대상 없음";
            if (!SoulCombat.TryBeginAttack(actor, target, pattern, out SoulHit hit, 1f, false, true)) return "시전 실패";
            CastPattern(actor, target, pattern, hit, false);
            actor.Action = skill.SkillName;
            return null;
        }

        // Practice: a monster's named pattern (not a boss action) goes off now on the target, its rest and turn aside.
        public string PracticePattern(SoulMonster caster, SoulTelegraphData data, SoulCombatant target)
        {
            if (caster == null || !caster.Alive) return "시전자 쓰러짐";
            if (target == null || !target.Alive) return "대상 없음";
            caster.Cooldown = 0; caster.MoveTime = 0; caster.DownTime = 0;
            caster.Statuses.RemoveAll(s => SoulCombat.IsControl(s.Kind));
            telegraphRest.Remove(caster);
            Telegraphs.RemoveAll(t => t.Caster == caster && !t.Struck);
            CastNamedPattern(caster, target, data);
            return null;
        }

        // A rescue's practice: someone falls first (the fall plays), then PracticeCast raises them.
        public bool PracticeFell(SoulMercenary actor)
        {
            if (Mercenaries.Exists(h => h != actor && !h.Alive)) return true;
            var ally = Mercenaries.Find(h => h != actor && h.Alive);
            if (ally == null) return false;
            ally.PreventDeath = false;
            ally.Hp = 0; // the next tick lays it down (Death)
            return true;
        }

        public void SetPracticeEnrage(bool value)
        {
            var boss = Monsters[0];
            if (value && !boss.Enraged) Enrage(boss);
            else if (!value)
            {
                boss.Enraged = false;
                boss.Stats.Combat.RemoveKey("enrage");
                telegraphTurn[boss] = 0;
            }
        }
    }
}
