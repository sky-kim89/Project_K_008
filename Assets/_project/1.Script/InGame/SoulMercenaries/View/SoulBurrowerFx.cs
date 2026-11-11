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
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), SoulWorldView.ToWorld(evt.Point), 1.1f, 24, SoulFx.High);
                return true;
            }
            if (evt.Phase == SoulFxPhase.Land)
            {
                Vector3 point = SoulWorldView.ToWorld(evt.Point);
                if (action.Kind == SoulBurrowerMove.Combo) point += new Vector3(evt.Direction.x, -evt.Direction.y) * evt.Amount * .55f;
                if (action.Kind == SoulBurrowerMove.Plough && actor != null) point = SoulWorldView.ToWorld(actor.Unit.Position);
                SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .3f,
                    action.Kind == SoulBurrowerMove.Collapse ? 28 : 12, 5, new Color(.6f, .48f, .3f), new Color(.3f, .28f, .25f), .5f, 5, .2f);
                CameraShaker.Impulse(action.Kind == SoulBurrowerMove.Collapse ? .45f + evt.BossPulse * .1f : .18f, point);
            }
            return true;
        }
    }

    // Authored effects share the action clock, so pause, control and cancellation affect the entire sequence.
    sealed class SoulBurrowerSequenceFx : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulBurrowerActionData action; SoulBurrowerFx art;
        SpriteRenderer[] pieces; MeshRenderer dustSurface; Vector3 launchPoint; bool launched;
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
                    Draw(render, rift ? art.Rift : art.Dust, rift ? 2 : 0, Mathf.Min(3, Mathf.FloorToInt(age * 8)), centre,
                        new Vector2(rift ? area.Size : 3.2f, rift ? area.Width : 2), direction, Mathf.Clamp01((.55f - age) * 4));
                }
            }
        }
    }
}
