using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Actions/Dragon Cataclysm")]
    public sealed class SoulDragonCataclysmActionData : SoulBossActionData
    {
        public const int Strikes = 4;
        public const float FollowLead = 1.25f;
        public float StrikeAt(int index) => index == 3 ? 3.2f : index * .9f;
        public float ImpactAt(float windUp, int index) => windUp + StrikeAt(index);
        float Power(int index) => index == 3 ? 2.2f : .85f + index * .2f;

        void Plan(SoulTelegraph first, List<SoulTelegraph> into)
        {
            float radius = first.Size;
            for (int i = 0; i < Strikes; i++)
            {
                float inner = i == 0 ? 0 : i == 1 ? radius * .4f : i == 2 ? radius * .68f : first.Width;
                float outer = i == 0 ? radius * .4f : i == 1 ? radius * .68f : radius;
                var hit = first.Hit; hit.Raw *= Power(i);
                into.Add(new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data,
                    Name = first.Name + (i == 3 ? " · 최종 붕괴" : " · 지각 붕괴 " + (i + 1)),
                    Shape = i == 0 ? SoulAreaShape.Circle : SoulAreaShape.Ring, Anchor = SoulAreaAnchor.Self,
                    Origin = first.Origin, Direction = first.Direction, Size = outer, Width = inner,
                    WindUp = i == 0 ? first.WindUp : i == 3 ? 1.65f : FollowLead,
                    Rest = first.Rest, Hostile = true, Hit = hit, Hits = 1 });
            }
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast;
            var planned = new List<SoulTelegraph>(); Plan(cast.Area, planned);
            foreach (var area in cast.Areas) context.Session.Shared.BossWarnings.Remove(area);
            cast.Areas.Clear();
            for (int i = 0; i < planned.Count; i++)
            {
                var area = planned[i];
                area.Elapsed = area.WindUp - ImpactAt(cast.WindUp, i);
                cast.Areas.Add(area);
                if (area.Elapsed >= 0) context.Session.Shared.BossWarnings.Add(area);
            }
            cast.Area = cast.Areas[0];
        }

        public override float NextPulseAfter(SoulBossCast cast)
            => cast.Pulses < Strikes ? StrikeAt(cast.Pulses) : float.PositiveInfinity;

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast;
            if (cast.Pulses >= Strikes) return true;
            var area = cast.Areas[cast.Pulses];
            cast.Area = area;
            context.Caster.Action = area.Name;
            foreach (var hero in context.Session.Shared.Heroes)
                if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius)) context.Hit(hero, Power(cast.Pulses), area);
            area.Struck = true; context.Session.Shared.BossWarnings.Remove(area);
            context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx,
                Actor = context.Caster, Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land,
                Point = area.Origin, Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width, BossPulse = cast.Pulses });
            return true;
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing,
            IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into) => Plan(first, into);

        public override int FrameAt(float elapsed, float windUp)
        {
            float age = elapsed - windUp;
            if (age < 0 || age >= ActiveTime) return base.FrameAt(elapsed, windUp);
            int strike = 0;
            while (strike + 1 < Strikes && age >= StrikeAt(strike + 1)) strike++;
            float since = age - StrikeAt(strike);
            return since < .12f ? 5 : since < .35f ? 4 : 3;
        }
    }
}
