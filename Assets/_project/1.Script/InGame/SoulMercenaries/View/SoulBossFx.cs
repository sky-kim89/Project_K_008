using UnityEngine;

namespace SoulMercenaries
{
    public static class SoulBossFx
    {
        static SoulBossEffects Profile(SoulCombatEvent evt, SoulUnitView actor)
            => evt.BossAction != null && evt.BossAction.Effects != null ? evt.BossAction.Effects
                : actor != null && actor.Unit is SoulMonster boss && boss.Data.BossVisual != null ? boss.Data.BossVisual.Effects : null;

        public static bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
            => Profile(evt, actor)?.PlaySkill(fx, evt, actor, target) == true;

        public static void Lift(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (actor == null || Profile(evt, actor)?.PlayLift(fx, evt, actor) == true) return;
            GroundBurst(fx, SoulWorldView.ToWorld(evt.Actor.Position), evt.Amount, false);
        }

        public static void Landing(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (actor == null || Profile(evt, actor)?.PlayLanding(fx, evt, actor) == true) return;
            GroundBurst(fx, SoulWorldView.ToWorld(evt.Actor.Position), evt.Amount, true);
        }

        public static void GroundBurst(Transform fx, Vector3 point, float radius, bool landing)
        {
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), point, radius * 2, 18, SoulFx.Ground,
                new Color(1, .75f, .5f, .8f), false, false);
            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, radius * 1.5f, 15, SoulFx.Air,
                new Color(1, .85f, .7f, .7f));
            SoulFx.Particles(fx, SoulFxArt.Rock, point, landing ? 28 : 12, landing ? 6 : 3,
                new Color(1, .65f, .35f), new Color(.3f, .2f, .15f), .8f, 5, .18f);
            CameraShaker.Impulse(landing ? .65f : .25f, point);
        }
    }

    sealed class SoulBossMouthLink : MonoBehaviour
    {
        SoulUnitView actor;
        Vector3 point;
        SpriteRenderer sprite;
        public void Setup(SoulUnitView source, Vector3 target) { actor = source; point = target; sprite = GetComponent<SpriteRenderer>(); }
        void LateUpdate()
        {
            if (actor == null) return;
            Vector3 start = actor.MouthPosition, gap = point - start;
            transform.position = start;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(gap.y, gap.x) * Mathf.Rad2Deg);
            var scale = transform.localScale;
            transform.localScale = new Vector3(gap.magnitude / Mathf.Max(.01f, sprite.sprite.bounds.size.x), scale.y, 1);
        }
    }
}
