using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Burrower")]
    public sealed class SoulBurrowerFx : SoulBossEffects
    {
        public Sprite[] Dust = Array.Empty<Sprite>(), Rock = Array.Empty<Sprite>(), Rift = Array.Empty<Sprite>(), Slab = Array.Empty<Sprite>();
        public Rect[] Crops = Array.Empty<Rect>();
        [Min(.1f)] public float CeilingHeight = 12, SlabFallTime = .45f;

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (!(evt.BossAction is SoulBurrowerActionData action)) return false;
            if (evt.Phase == SoulFxPhase.Link)
            {
                if (actor != null) SoulBurrowerSequenceFx.Spawn(fx, actor, this);
                return true;
            }
            if (evt.Phase == SoulFxPhase.Victim)
            {
                bool heavy = action.Kind != SoulBurrowerMove.Dust && action.Kind != SoulBurrowerMove.Combo;
                SoulBossHitFx.Victim(fx, target != null ? target.BodyPosition : SoulWorldView.ToWorld(evt.Point), SoulFxPalette.Stone, SoulFxArt.Rock,
                    Earth, Earth * .5f, heavy);
                return true;
            }
            if (evt.Phase == SoulFxPhase.Land)
            {
                Vector3 point = SoulWorldView.ToWorld(evt.Point);
                Vector3 way = new Vector3(evt.Direction.x, -evt.Direction.y).normalized;
                float rotation = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                switch (action.Kind)
                {
                    case SoulBurrowerMove.Combo:
                        // a digging claw rakes the floor: gashes, a burst of grit, a crack
                        point += way * evt.Amount * .55f;
                        SoulBossFx.GroundImpact(fx, point, 2, Earth, 1);
                        SoulFx.Anim(fx, SoulFxArt.Claw(SoulFxPalette.Stone), point + Vector3.up * .3f, 2.8f, 26, SoulFx.High, new Color(1, .95f, .85f), true, angle: rotation);
                        SoulBossHitFx.Scorch(fx, point, 2.4f, SoulFxPalette.Stone, .7f);
                        CameraShaker.Impulse(.28f, point);
                        break;
                    case SoulBurrowerMove.Plough:
                        // the body ploughs ahead through rock: a bow wave of rubble and dust
                        if (actor != null) point = SoulWorldView.ToWorld(actor.Unit.Position);
                        SoulBossFx.GroundImpact(fx, point + way, 2.2f, Earth, 1.2f);
                        SoulFx.Anim(fx, SoulFxArt.Gust(SoulFxPalette.Smoke), point + way * 1.5f, 3.4f, 22, SoulFx.Air, new Color(.8f, .7f, .55f, .8f), angle: rotation);
                        SoulFx.Particles(fx, SoulFxArt.Rock, point + way, 16, 6, Earth, Earth * .5f, .5f, 6, .14f, rotation, 90, spin: true);
                        CameraShaker.Impulse(.35f, point);
                        break;
                    case SoulBurrowerMove.Throw:
                        // the boulder smashes down: shock ring, crack, rock chips flung wide
                        SoulBossFx.GroundImpact(fx, point, evt.Amount * 1.2f, Earth, 1.4f);
                        SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), point, evt.Amount * 2.4f, 22, SoulFx.Air, new Color(1, .95f, .85f, .9f), true);
                        SoulBossHitFx.Ring(fx, point, evt.Amount, new Color(.85f, .75f, .55f, .8f));
                        SoulBossHitFx.Scorch(fx, point, evt.Amount * 2.4f, SoulFxPalette.Stone);
                        CameraShaker.Impulse(.42f, point);
                        break;
                    case SoulBurrowerMove.Rift:
                        // the ground vein bursts along its stretch: a crack runs it, stone spikes jut up, dust hangs
                        SoulFx.Anim(fx, SoulFxArt.Fissure(SoulFxPalette.Stone), point, evt.Amount, 18, SoulFx.Ground, null, false, angle: rotation, height: evt.AreaWidth);
                        for (float along = .6f; along < evt.Amount; along += 1.3f)
                        {
                            SoulFx.Anim(fx, SoulFxArt.Spikes(SoulFxPalette.Stone), point + way * along, evt.AreaWidth * 1.3f, 16, SoulFx.Air);
                            SoulFx.Particles(fx, SoulFxArt.Rock, point + way * along, 3, 4, Earth, Earth * .5f, .45f, 7, .11f, 90, 60, spin: true);
                        }
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * evt.Amount * .5f, evt.Amount, 12, SoulFx.Air, new Color(.85f, .75f, .6f, .55f));
                        CameraShaker.Impulse(.3f + evt.BossPulse * .05f, point);
                        break;
                    case SoulBurrowerMove.Burrow:
                        // it bursts up out of the floor: the ground erupts, a ring, rubble thrown high
                        SoulBossFx.GroundImpact(fx, point, Mathf.Min(3, evt.Amount) * 1.2f, Earth, 1.5f);
                        SoulFx.Anim(fx, SoulFxArt.Spikes(SoulFxPalette.Stone), point, evt.Amount * 1.6f, 16, SoulFx.Air);
                        SoulBossHitFx.Ring(fx, point, evt.Amount, new Color(.85f, .75f, .55f, .8f), .3f);
                        SoulBossHitFx.Scorch(fx, point, evt.Amount * 2.4f, SoulFxPalette.Stone, 1.4f);
                        SoulFx.Particles(fx, SoulFxArt.Rock, point, 18, 7, Earth, Earth * .5f, .7f, 9, .14f, 90, 70, spin: true);
                        CameraShaker.Impulse(.5f, point);
                        break;
                    case SoulBurrowerMove.Dust:
                        // petrifying dust billows where the breath reaches
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * evt.Amount * .6f, evt.Amount * .7f, 12, SoulFx.Air, new Color(.8f, .78f, .7f, .55f))?.Rise(.2f);
                        CameraShaker.Impulse(.08f, point);
                        break;
                    case SoulBurrowerMove.Collapse:
                        // a slab of ceiling crashes down: the floor breaks, dust rolls out, each slab heavier than the last
                        point += way * evt.Amount * .5f;
                        SoulBossFx.GroundImpact(fx, point, evt.AreaWidth * 1.3f, Earth, 1.6f);
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, evt.Amount * 1.1f, 10, SoulFx.Air, new Color(.85f, .75f, .6f, .7f))?.Grow(1.3f);
                        SoulBossHitFx.Ring(fx, point, evt.AreaWidth * 1.2f, new Color(.85f, .75f, .55f, .85f), .3f);
                        SoulBossHitFx.Scorch(fx, point, evt.Amount * 1.1f, SoulFxPalette.Stone, 1.6f);
                        SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .5f, 20, 6, Earth, Earth * .5f, .7f, 8, .15f, spin: true);
                        CameraShaker.Impulse(.55f + evt.BossPulse * .1f, point);
                        break;
                }
            }
            return true;
        }

        static readonly Color Earth = new Color(.65f, .53f, .38f);

        // the floor rumbles before the heavy moves; the boulder and the dust gather first
        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (!(actor?.Unit is SoulMonster boss) || !(boss.BossCast?.Action is SoulBurrowerActionData action)) return;
            if (action.Kind == SoulBurrowerMove.Throw) SoulBossChargeFx.Gather(fx, actor, "claw", Earth, SoulFxArt.Rock, false);
            else if (action.Kind == SoulBurrowerMove.Dust) SoulBossChargeFx.Gather(fx, actor, "mouth", new Color(.85f, .82f, .72f), SoulFxArt.Mote, false);
            else SoulBossChargeFx.Rumble(fx, actor, Earth);
        }
    }

    // Authored effects share the action clock, so pause, control and cancellation affect the entire sequence.
    sealed class SoulBurrowerSequenceFx : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulBurrowerActionData action; SoulBurrowerFx art;
        SpriteRenderer[] pieces; MeshRenderer dustSurface; Vector3 launchPoint; bool launched;
        Vector3 lastTrail; bool trailed;
        public static void Spawn(Transform parent, SoulUnitView actor, SoulBurrowerFx art)
        {
            var root = new GameObject("Burrower Sequence"); root.transform.SetParent(parent, false);
            var view = root.AddComponent<SoulBurrowerSequenceFx>();
            view.actor = actor; view.cast = ((SoulMonster)actor.Unit).BossCast;
            view.action = (SoulBurrowerActionData)view.cast.Action; view.art = art;
            view.pieces = new SpriteRenderer[view.cast.Areas.Count];
            for (int i = 0; i < view.pieces.Length; i++) view.pieces[i] = SoulFx.Renderer("Burrower " + view.action.Kind + " " + i, root.transform,
                art.Dust[0], Color.white, SoulFx.Air, false);
            if (view.action.Kind == SoulBurrowerMove.Dust)
            {
                var area = view.cast.Area;
                view.pieces[0].gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, SoulWorldView.ToWorld(area.Origin), area.Direction, area.Size, area.Width);
                view.dustSurface = view.pieces[0].GetComponentInChildren<MeshRenderer>();
            }
            view.LateUpdate();
        }

        void Draw(SpriteRenderer render, Sprite[] frames, int row, int frame, Vector3 point, Vector2 size, Vector2 direction, float alpha = 1)
        {
            frame = Mathf.Clamp(frame, 0, frames.Length - 1); render.sprite = frames[frame];
            Rect crop = art.Crops[row * 4 + frame];
            var bounds = render.sprite.bounds.size;
            var scale = new Vector3(size.x / (bounds.x * Mathf.Max(.01f, crop.width)), size.y / (bounds.y * Mathf.Max(.01f, crop.height)), 1);
            Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg);
            render.transform.rotation = rotation; render.transform.localScale = scale;
            render.transform.position = point - rotation * new Vector3((crop.center.x - .5f) * bounds.x * scale.x, (crop.center.y - .5f) * bounds.y * scale.y);
            render.color = new Color(1, 1, 1, alpha); render.enabled = true;
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || ((SoulMonster)actor.Unit).BossCast != cast) { Destroy(gameObject); return; }
            if (dustSurface != null) dustSurface.enabled = false;
            float elapsed = cast.Elapsed;
            if (action.Kind == SoulBurrowerMove.Burrow
                && elapsed >= cast.WindUp && elapsed < cast.WindUp + action.ActiveTime)
            {
                Vector3 point = SoulWorldView.ToWorld(actor.Unit.Position);
                if (!trailed || Vector3.Distance(lastTrail, point) >= .7f)
                {
                    SoulFx.Anim(transform.parent, SoulFxArt.Puff(SoulFxPalette.Smoke), point, 2, 20, SoulFx.Ground + 1,
                        new Color(.65f, .55f, .4f, .4f));
                    lastTrail = point; trailed = true;
                }
            }
            for (int i = 0; i < pieces.Length; i++)
            {
                var render = pieces[i];
                if (render == null) continue;
                render.enabled = false;
                var area = cast.Areas[i];
                float impact = action.ImpactAt(cast.WindUp, i), age = elapsed - impact;
                Vector2 direction = area.Direction;
                Vector3 centre = SoulWorldView.ToWorld(area.Shape == SoulAreaShape.Circle ? area.CircleCenter : area.Origin + direction * area.Size * .5f);
                if (action.Kind == SoulBurrowerMove.Collapse)
                {
                    if (age < -art.SlabFallTime || age > .65f) continue;
                    float height = age < 0 ? art.CeilingHeight * Mathf.Pow(-age / art.SlabFallTime, 2) : 0;
                    int frame = age < .035f ? 0 : age < .12f ? 1 : age < .3f ? 2 : 3;
                    Draw(render, art.Slab, 3, frame, centre + Vector3.up * height, new Vector2(area.Size, area.Width), direction, Mathf.Clamp01((.65f - age) * 4));
                }
                else if (action.Kind == SoulBurrowerMove.Throw)
                {
                    float launch = cast.WindUp - action.RockFlightTime;
                    if (elapsed < launch || age > .5f) continue;
                    if (!launched) { actor.SyncBossPose(); launchPoint = actor.SocketPosition("claw"); launched = true; }
                    float t = Mathf.Clamp01((elapsed - launch) / action.RockFlightTime);
                    var point = Vector3.Lerp(launchPoint, centre, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 3);
                    int frame = age < 0 ? Mathf.Min(1, Mathf.FloorToInt(t * 2)) : age < .12f ? 2 : 3;
                    Draw(render, art.Rock, 1, frame, point, Vector2.one * (age < 0 ? 2.3f : area.Size * 2), Vector2.right, age < 0 ? 1 : Mathf.Clamp01((.5f - age) * 4));
                }
                else if (action.Kind == SoulBurrowerMove.Burrow || action.Kind == SoulBurrowerMove.Plough)
                {
                    float start = cast.WindUp, end = start + (action.Kind == SoulBurrowerMove.Burrow ? action.BurrowTravelTime : action.ActiveTime);
                    if (elapsed < start || action.Kind == SoulBurrowerMove.Plough && elapsed > end + .5f || age > .5f) continue;
                    Vector3 point = age >= 0 && action.Kind == SoulBurrowerMove.Burrow ? centre : SoulWorldView.ToWorld(actor.Unit.Position);
                    Draw(render, art.Dust, 0, Mathf.FloorToInt(Mathf.Max(0, elapsed - start) * 12) % 4, point + Vector3.up * .15f,
                        new Vector2(age >= 0 && action.Kind == SoulBurrowerMove.Burrow ? area.Size * 2 : 3.3f, 1.8f), Vector2.right, .7f);
                }
                else if (action.Kind == SoulBurrowerMove.Dust)
                {
                    if (age < 0 || age >= action.ActiveTime || dustSurface == null) continue;
                    var flow = SoulFxArt.ConeFlow(SoulFxPalette.Stone);
                    render.sprite = flow[Mathf.Min(flow.Length - 1, Mathf.FloorToInt(age / action.ActiveTime * flow.Length))];
                    render.color = new Color(1, 1, 1, .8f);
                    dustSurface.enabled = true;
                }
                else
                {
                    if (age < 0 || age > .55f) continue;
                    bool rift = action.Kind == SoulBurrowerMove.Rift;
                    if (action.Kind == SoulBurrowerMove.Combo)
                        centre = SoulWorldView.ToWorld(area.Origin + direction * area.Size * .55f);
                    Draw(render, rift ? art.Rift : art.Dust, rift ? 2 : 0, Mathf.Min(3, Mathf.FloorToInt(age * 8)), centre,
                        new Vector2(rift ? area.Size : 3.2f, rift ? area.Width : 2), direction, Mathf.Clamp01((.55f - age) * 4));
                }
            }
        }
    }
}
