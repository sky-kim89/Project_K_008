using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Caldera Maw")]
    public sealed class SoulCalderaFx : SoulBossEffects
    {
        public Sprite[] Ball = Array.Empty<Sprite>(), Plate = Array.Empty<Sprite>(), Blast = Array.Empty<Sprite>();

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (!(evt.BossAction is SoulCalderaActionData action)) return false;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            bool ultimate = action.Kind == SoulCalderaMove.Ultimate;
            bool projectile = ultimate || action.Kind == SoulCalderaMove.Shot;
            if (evt.Phase == SoulFxPhase.Link)
            {
                if (projectile && actor != null) SoulCalderaCharge.Spawn(fx, actor, Ball, action);
                return true;
            }
            if (evt.Phase == SoulFxPhase.Approach)
            {
                if (actor != null)
                {
                    actor.SyncBossPose();
                    if (projectile) SoulCalderaProjectile.Spawn(fx, actor, Ball, actor.MouthPosition, point, action,
                        ultimate ? 2.4f : 1.2f, ultimate ? 2 : 1);
                    else if (action.Kind == SoulCalderaMove.Shed)
                        SoulCalderaPlate.Spawn(fx, actor, Plate, actor.SocketPosition("back_center"), point, action);
                }
                return true;
            }
            if (evt.Phase == SoulFxPhase.Victim)
            {
                bool heavy = ultimate || action.Kind == SoulCalderaMove.Clamp || action.Kind == SoulCalderaMove.Shot;
                SoulBossHitFx.Victim(fx, target != null ? target.BodyPosition : point, SoulFxPalette.Fire, SoulFxArt.Ember,
                    new Color(1, .85f, .3f), new Color(.8f, .2f, .05f), heavy, true);
                return true;
            }
            if (evt.Phase != SoulFxPhase.Land) return true;
            actor?.SyncBossPose();
            Vector3 way = new Vector3(evt.Direction.x, -evt.Direction.y).normalized;
            if (action.Kind == SoulCalderaMove.Vent || action.Kind == SoulCalderaMove.Overdrive || action.Kind == SoulCalderaMove.Open)
            {
                if (actor != null)
                {
                    var vent = actor.SocketPosition(evt.Label);
                    var jet = SoulFx.Anim(fx, SoulFxArt.ConeFlow(SoulFxPalette.Fire), vent, evt.Amount, 32, SoulFx.Air, glow: true);
                    jet.gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, point, evt.Direction, evt.Amount, evt.AreaWidth, evt.Label);
                    SoulFx.Particles(fx, SoulFxArt.Ember, vent, 20, 6, Color.yellow, Color.red, .45f, 1, .13f);
                    SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), vent, 1.8f, 28, SoulFx.High, null, true);
                }
                // the blast scorches the floor where it rolls out
                SoulBossHitFx.Scorch(fx, point + way * evt.Amount * .6f, evt.Amount * .8f, SoulFxPalette.Fire, .9f);
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * evt.Amount * .7f, evt.Amount * .6f, 12, SoulFx.Air,
                    new Color(.45f, .3f, .2f, .5f))?.Rise(.4f);
                CameraShaker.Impulse(.26f, point);
                return true;
            }
            if (action.Kind == SoulCalderaMove.Clamp)
            {
                // the jaws snap shut: two crossing gashes, a molten flash, the floor cracked and glowing
                Vector3 centre = point + way * evt.Amount * .5f;
                SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Stone), centre, evt.AreaWidth * 1.6f, 28, SoulFx.Air, angle: 65);
                SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Stone), centre, evt.AreaWidth * 1.6f, 28, SoulFx.Air, angle: -65);
                SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Fire), centre + Vector3.up * .3f, evt.AreaWidth * 1.4f, 26, SoulFx.High, null, true);
                SoulBossFx.GroundImpact(fx, centre, evt.AreaWidth, new Color(.65f, .45f, .3f), 1.2f);
                SoulBossHitFx.Scorch(fx, centre, evt.AreaWidth * 2, SoulFxPalette.Fire);
                SoulFx.Particles(fx, SoulFxArt.Ember, centre, 16, 5, Color.yellow, Color.red, .5f, -1, .12f);
                CameraShaker.Impulse(.42f, centre);
                return true;
            }
            // molten core / hot shell landing: the blast, a column of fire for the great one, a burnt glowing crack,
            // a shock ring, embers rising
            SoulFx.Anim(fx, Blast, point, evt.Amount * 2.8f, ultimate ? 11 : 18, SoulFx.Air);
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Fire), point, evt.Amount * 2, 24, SoulFx.Ground, glow: true);
            SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Fire), point + Vector3.up * .4f, evt.Amount * (ultimate ? 2.6f : 1.8f), 24, SoulFx.High, null, true);
            SoulBossFx.GroundImpact(fx, point, evt.Amount, new Color(.7f, .45f, .28f), ultimate ? 1.6f : 1);
            SoulBossHitFx.Ring(fx, point, evt.Amount, new Color(1, .7f, .35f, .85f), ultimate ? .4f : .25f);
            SoulBossHitFx.Scorch(fx, point, evt.Amount * 2.2f, SoulFxPalette.Fire, ultimate ? 1.8f : 1.2f);
            SoulFx.Particles(fx, SoulFxArt.Ember, point, ultimate ? 36 : 16, 5, Color.yellow, Color.red, .9f, -2, .14f);
            if (ultimate)
            {
                SoulFx.Anim(fx, SoulFxArt.Pillar(SoulFxPalette.Fire), point, evt.Amount * 1.6f, 18, SoulFx.Air, null, true);
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, evt.Amount * 2.2f, 12, SoulFx.Air,
                    new Color(.45f, .3f, .2f, .65f));
                SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.94f) }, point, evt.Amount * 2, 8, SoulFx.Ground,
                    new Color(1, .85f, .5f, .7f), loop: .5f)?.Grow(1.15f);
            }
            CameraShaker.Impulse(ultimate ? .75f : action.Kind == SoulCalderaMove.Shot ? .35f : .24f, point);
            return true;
        }

        // the vents glow and the crater rumbles before it erupts; the clamp's weight shakes the floor
        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (!(actor?.Unit is SoulMonster boss) || !(boss.BossCast?.Action is SoulCalderaActionData action)) return;
            var heat = new Color(1, .6f, .2f);
            switch (action.Kind)
            {
                case SoulCalderaMove.Vent: case SoulCalderaMove.Open: case SoulCalderaMove.Overdrive:
                    SoulBossChargeFx.Gather(fx, actor, "vent_near", heat, SoulFxArt.Ember); break;
                case SoulCalderaMove.Shed: SoulBossChargeFx.Gather(fx, actor, "back_center", heat, SoulFxArt.Ember); break;
                case SoulCalderaMove.Clamp: SoulBossChargeFx.Rumble(fx, actor, new Color(.65f, .45f, .3f)); break;
                case SoulCalderaMove.Ultimate: SoulBossChargeFx.Rumble(fx, actor, new Color(.7f, .45f, .28f)); break;
            }
        }
    }

    // Flight and charge use the cast's clock, so pause, control and large observation steps stay aligned with damage.
    sealed class SoulCalderaProjectile : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulCalderaActionData action;
        Vector3 from, to; float arc;
        public static void Spawn(Transform parent, SoulUnitView source, Sprite[] sprites, Vector3 from, Vector3 to,
            SoulCalderaActionData action, float size, float arc)
        {
            var render = SoulFx.Renderer("Molten Core", parent, sprites[0], Color.white, SoulFx.High, false);
            render.transform.localScale = Vector3.one * size / sprites[0].bounds.size.x;
            var flight = render.gameObject.AddComponent<SoulCalderaProjectile>();
            flight.actor = source; flight.cast = ((SoulMonster)source.Unit).BossCast; flight.action = action;
            flight.from = from; flight.to = to; flight.arc = arc; flight.frames = sprites; flight.body = render;
            flight.LateUpdate();
        }
        Sprite[] frames; SpriteRenderer body;
        void LateUpdate()
        {
            if (actor == null || ((SoulMonster)actor.Unit).BossCast != cast) { Destroy(gameObject); return; }
            float progress = Mathf.Clamp01((cast.Elapsed - action.LaunchAt(cast.WindUp)) / action.FlightTime);
            transform.position = Vector3.Lerp(from, to, progress) + Vector3.up * (arc * 4 * progress * (1 - progress));
            body.sprite = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(progress * frames.Length))];
            if (cast.Elapsed >= cast.WindUp) Destroy(gameObject);
        }
    }

    sealed class SoulCalderaCharge : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulCalderaActionData action; SpriteRenderer body;
        public static void Spawn(Transform parent, SoulUnitView source, Sprite[] sprites, SoulCalderaActionData action)
        {
            var render = SoulFx.Renderer("Charging Core", parent, sprites[sprites.Length - 1], new Color(1, .8f, .35f, .7f), SoulFx.High, true);
            var glow = render.gameObject.AddComponent<SoulCalderaCharge>();
            glow.actor = source; glow.cast = ((SoulMonster)source.Unit).BossCast; glow.action = action; glow.body = render;
            glow.LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || ((SoulMonster)actor.Unit).BossCast != cast || cast.Elapsed >= action.LaunchAt(cast.WindUp))
            { Destroy(gameObject); return; }
            transform.position = actor.MouthPosition;
            float progress = Mathf.Clamp01(cast.Elapsed / action.LaunchAt(cast.WindUp));
            float size = Mathf.Lerp(.15f, action.Kind == SoulCalderaMove.Ultimate ? 1.6f : .7f, progress * progress);
            transform.localScale = Vector3.one * size / body.sprite.bounds.size.x;
        }
    }

    sealed class SoulCalderaPlate : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulCalderaActionData action;
        Vector3 from, to; SpriteRenderer body; Sprite[] frames;
        public static void Spawn(Transform parent, SoulUnitView source, Sprite[] sprites, Vector3 from, Vector3 to, SoulCalderaActionData action)
        {
            var render = SoulFx.Renderer("Hot Shell", parent, sprites[0], Color.white, SoulFx.Ground + 1, false);
            render.transform.localScale = Vector3.one * 1.5f / sprites[0].bounds.size.x;
            var shell = render.gameObject.AddComponent<SoulCalderaPlate>();
            shell.actor = source; shell.cast = ((SoulMonster)source.Unit).BossCast; shell.action = action;
            shell.from = from; shell.to = to; shell.body = render; shell.frames = sprites; shell.LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || ((SoulMonster)actor.Unit).BossCast != cast || cast.Elapsed >= cast.WindUp)
            { Destroy(gameObject); return; }
            float age = cast.Elapsed - action.LaunchAt(cast.WindUp);
            float flight = Mathf.Clamp01(age / action.FlightTime);
            transform.position = Vector3.Lerp(from, to, flight) + Vector3.up * (1.2f * 4 * flight * (1 - flight));
            float warm = Mathf.Clamp01(age / (cast.WindUp - action.LaunchAt(cast.WindUp)));
            body.sprite = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(warm * frames.Length))];
        }
    }
}
