using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Deep Boss Action")]
    public sealed class SoulDeepBossActionData : SoulBossActionData
    {
        public SoulActiveSkillData Pool;
        [Min(1)] public int PoolLimit = 5;
        public SoulMonsterData Minion;
        [Min(1)] public int SummonCount = 3, MaxAlive = 6;
        [Min(0)] public float AftershockDelay;
        [Min(1)] public float AftershockScale = 1.35f;

        // A summons strikes no one: weighed as a pattern on itself (기여도 counted no one inside its small circle, so it
        // was almost never chosen).
        public override bool TargetsSelf => Minion != null;

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast;
            if (Minion != null)
            {
                for (int i = 0; i < SummonCount; i++)
                {
                    float angle = (i + .5f) * Mathf.PI * 2 / SummonCount;
                    var point = cast.Start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.8f;
                    var minion = context.SpawnMinion(Minion, point, MaxAlive);
                    if (minion != null) Impact(context, cast.Area, minion.Position);
                }
                return true;
            }
            if (Pool == null && AftershockDelay <= 0) return false;
            var hit = new HashSet<SoulCombatant>();
            foreach (var area in cast.Areas)
            {
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius) && hit.Add(hero)) context.Hit(hero, 1, area);
                Impact(context, area, area.CircleCenter);
                // Only the first volley leaves pools; repeated rain must preserve room to evade.
                if (cast.Pulses == 0 && Pool != null)
                {
                    context.Session.TrimBossFields(context.Caster, Pool, PoolLimit - 1);
                    context.LeaveField(area.CircleCenter, Pool).Pulse = 1;
                }
                if (cast.Pulses == 0 && AftershockDelay > 0)
                {
                    var pending = context.Session.ScheduleBossImpact(context, new SoulTelegraph { Caster = context.Caster, Data = area.Data,
                        Name = area.Name + " · 잔향 폭발", Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target,
                        Origin = area.CircleCenter, Size = area.Size * AftershockScale, Hit = area.Hit, Hostile = true }, AftershockDelay, 1.3f);
                    pending.Elapsed = Mathf.Max(0, cast.Elapsed - cast.WindUp - (HitAtEnd ? ActiveTime : cast.NextPulse));
                    pending.Area.Elapsed = pending.Elapsed;
                }
            }
            return true;
        }

        public override void OnFinish(SoulBossActionContext context, bool interrupted)
        { if (interrupted) context.Session.CancelBossImpacts(context); }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            into.Add(first);
            if (AftershockDelay > 0) into.Add(new SoulTelegraph { Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target,
                Origin = first.CircleCenter, Size = first.Size * AftershockScale });
        }

        void Impact(SoulBossActionContext context, SoulTelegraph area, Vector2 point)
            => context.Session.CombatEvents.Add(new SoulCombatEvent {
                Kind = SoulEventKind.SkillFx, Actor = context.Caster, Target = area.Target,
                Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land,
                Point = point, Direction = area.Direction, Amount = area.Size,
                AreaWidth = area.Width, BossPulse = context.Cast.Pulses });
    }
}
