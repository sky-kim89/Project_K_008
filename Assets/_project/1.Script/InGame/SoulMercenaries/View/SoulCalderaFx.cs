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
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Fire), point, ultimate ? 2.3f : 1.1f, 28, SoulFx.High, glow: true);
                return true;
            }
            if (evt.Phase != SoulFxPhase.Land) return true;
            actor?.SyncBossPose();
            if (action.Kind == SoulCalderaMove.Vent || action.Kind == SoulCalderaMove.Overdrive || action.Kind == SoulCalderaMove.Open)
            {
                if (actor != null)
                {
                    var jet = SoulFx.Anim(fx, SoulFxArt.ConeFlow(SoulFxPalette.Fire), actor.SocketPosition(evt.Label), evt.Amount, 32, SoulFx.Air, glow: true);
                    jet.gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, point, evt.Direction, evt.Amount, evt.AreaWidth, evt.Label);
                    SoulFx.Particles(fx, SoulFxArt.Ember, actor.SocketPosition(evt.Label), 14, 5, Color.yellow, Color.red, .35f, 1, .12f);
                }
                CameraShaker.Impulse(.18f, point);
                return true;
            }
            if (action.Kind == SoulCalderaMove.Clamp)
            {
                Vector3 centre = point + new Vector3(evt.Direction.x, -evt.Direction.y) * evt.Amount * .5f;
                SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Stone), centre, evt.AreaWidth * 1.4f, 28, SoulFx.Air, angle: 65);
                SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Stone), centre, evt.AreaWidth * 1.4f, 28, SoulFx.Air, angle: -65);
                SoulFx.Particles(fx, SoulFxArt.Rock, centre, 16, 5, Color.white, new Color(.4f, .25f, .2f), .5f, 5, .15f);
                CameraShaker.Impulse(.3f, centre);
                return true;
            }
            SoulFx.Anim(fx, Blast, point, evt.Amount * 2.8f, ultimate ? 11 : 18, SoulFx.Air);
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Fire), point, evt.Amount * 2, 24, SoulFx.Ground, glow: true);
            SoulFx.Particles(fx, SoulFxArt.Rock, point, ultimate ? 36 : 12, ultimate ? 8 : 4,
                new Color(1, .7f, .3f), new Color(.2f, .15f, .1f), ultimate ? 1 : .55f, 6, ultimate ? .25f : .14f);
            if (ultimate)
            {
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, evt.Amount * 2.2f, 12, SoulFx.Air,
                    new Color(.45f, .3f, .2f, .65f));
                SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.94f) }, point, evt.Amount * 2, 8, SoulFx.Ground,
                    new Color(1, .85f, .5f, .7f), loop: .5f)?.Grow(1.15f);
            }
            CameraShaker.Impulse(ultimate ? .65f : .2f, point);
            return true;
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
