using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Crystal Golem")]
    public sealed class SoulCrystalGolemFx : SoulBossEffects
    {
        public Sprite[] Frames = Array.Empty<Sprite>();
        public Rect[] Crops = Array.Empty<Rect>();
        [Min(1)] public float ShatterFps = 20;
        [Min(.1f)] public float LanceSize = 2.6f, ShardSize = 1.35f;

        static readonly Color Frost = new Color(.6f, .9f, 1), Deep = new Color(.2f, .45f, .7f), Rubble = new Color(.5f, .75f, .85f);

        // crystal splinters stream into the core before each blow; the shoulder charge rumbles the floor instead
        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (!(actor?.Unit is SoulMonster boss) || !(boss.BossCast?.Action is SoulCrystalGolemActionData action)) return;
            if (action.Kind == SoulCrystalMove.Shove || action.Kind == SoulCrystalMove.Hammer) SoulBossChargeFx.Rumble(fx, actor, Rubble);
            if (action.Kind != SoulCrystalMove.Shove) SoulBossChargeFx.Gather(fx, actor, "core", Frost, SoulFxArt.Shard);
        }

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (!(evt.BossAction is SoulCrystalGolemActionData action)) return false;
            if (evt.Phase == SoulFxPhase.Link && actor != null) SoulCrystalSequenceFx.Spawn(fx, actor, this);
            if (evt.Phase == SoulFxPhase.Victim)
            {
                bool heavy = action.Kind == SoulCrystalMove.Hammer || action.Kind == SoulCrystalMove.Shove || action.Kind == SoulCrystalMove.Sixfold;
                SoulBossHitFx.Victim(fx, target != null ? target.BodyPosition : SoulWorldView.ToWorld(evt.Point) + Vector3.up * .35f,
                    SoulFxPalette.Ice, Frames.Length > 5 ? Frames[5] : SoulFxArt.Shard, Frost, Deep, heavy);
            }
            if (evt.Phase == SoulFxPhase.Land && action.Kind == SoulCrystalMove.Reform && actor != null)
            {
                actor.SyncBossPose();
                Vector3 core = actor.SocketPosition("core");
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Ice), core, 3, 26, SoulFx.Air, new Color(.6f, .9f, 1, .8f), true);
                SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Ice), core, 3.2f, 24, SoulFx.High, null, true);
                SoulFx.Particles(fx, SoulFxArt.Shard, core, 14, 3, Color.white, Frost, .5f, 0, .12f);
                CameraShaker.Impulse(.12f, core);
            }
            if (evt.Phase == SoulFxPhase.Land && action.Kind != SoulCrystalMove.Reform)
            {
                Vector3 point = SoulWorldView.ToWorld(evt.Point);
                Vector3 way = new Vector3(evt.Direction.x, -evt.Direction.y).normalized;
                float rotation = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                switch (action.Kind)
                {
                    case SoulCrystalMove.Hammer:
                        // the crystal hammer comes down: a shock ring, ice flash, a crack that stays, splinters everywhere
                        point += way * evt.Amount * .55f;
                        SoulBossFx.GroundImpact(fx, point, evt.Amount * .7f, Rubble, 1.3f);
                        SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Ice), point, evt.Amount * 1.6f, 22, SoulFx.Air, new Color(.8f, .95f, 1, .9f), true);
                        SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Ice), point + Vector3.up * .3f, evt.Amount * 1.3f, 24, SoulFx.High, null, true);
                        SoulBossHitFx.Ring(fx, point, evt.Amount * .6f, new Color(.75f, .95f, 1, .8f));
                        SoulBossHitFx.Scorch(fx, point, evt.Amount * 1.6f, SoulFxPalette.Ice);
                        SoulFx.Particles(fx, SoulFxArt.Shard, point + Vector3.up * .25f, 22, 6, Color.white, Deep, .6f, 6, .14f, spin: true);
                        CameraShaker.Impulse(.5f, point);
                        break;
                    case SoulCrystalMove.Lance:
                    case SoulCrystalMove.Volley:
                        // the spear or shard shatters where its flight ends, splinters thrown on along its way
                        bool lance = action.Kind == SoulCrystalMove.Lance;
                        point += way * evt.Amount;
                        SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Ice), point, lance ? 2.6f : 1.8f, 26, SoulFx.High, null, true);
                        SoulFx.Anim(fx, SoulFxArt.Pierce(SoulFxPalette.Ice), point - way * .6f, lance ? 2.4f : 1.6f, 26, SoulFx.Air, null, true, angle: rotation);
                        SoulBossFx.GroundImpact(fx, point, lance ? 1.2f : .8f, Rubble, lance ? .8f : .5f);
                        if (lance) SoulBossHitFx.Scorch(fx, point, 2.2f, SoulFxPalette.Ice, .8f);
                        SoulFx.Particles(fx, SoulFxArt.Shard, point + Vector3.up * .25f, lance ? 14 : 8, 5, Color.white, Deep, .45f, 5, .12f,
                            rotation, 90, spin: true);
                        CameraShaker.Impulse(lance ? .3f : .14f, point);
                        break;
                    case SoulCrystalMove.Growth:
                        // a vein of crystal bursts up: a ring of frost, the floor cracking open, splinters flung high
                        SoulBossFx.GroundImpact(fx, point, evt.Amount, Rubble, 1);
                        SoulFx.Anim(fx, SoulFxArt.Spikes(SoulFxPalette.Ice), point, evt.Amount * 1.8f, 16, SoulFx.Air, null, true);
                        SoulBossHitFx.Ring(fx, point, evt.Amount, new Color(.75f, .95f, 1, .8f));
                        SoulBossHitFx.Scorch(fx, point, evt.Amount * 2.4f, SoulFxPalette.Ice);
                        SoulFx.Particles(fx, SoulFxArt.Shard, point, 16, 6, Color.white, Deep, .6f, 8, .13f, 90, 70, spin: true);
                        CameraShaker.Impulse(.3f, point);
                        break;
                    case SoulCrystalMove.Shove:
                        // the shell slams into whoever it reaches: a burst at the shoulder, dust thrown ahead
                        if (actor != null) point = SoulWorldView.ToWorld(actor.Unit.Position);
                        SoulBossFx.GroundImpact(fx, point, evt.AreaWidth * .8f, Rubble, 1.2f);
                        SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), point + way * 1.2f, 3.4f, 24, SoulFx.Air, new Color(1, 1, 1, .9f), true);
                        SoulFx.Anim(fx, SoulFxArt.Gust(SoulFxPalette.Smoke), point + way * 1.6f, 3, 22, SoulFx.Air, new Color(.85f, .9f, 1, .7f), angle: rotation);
                        SoulFx.Particles(fx, SoulFxArt.Rock, point + way, 14, 6, Rubble, Rubble * .5f, .5f, 6, .13f, rotation, 70, spin: true);
                        CameraShaker.Impulse(.4f, point);
                        break;
                    case SoulCrystalMove.Sixfold:
                        // the centre disc lands on the golem's own spot; the six arms' points lie out along them
                        if (actor != null ? Vector2.Distance(evt.Point, actor.Unit.Position) < .05f : evt.AreaWidth <= 1.01f)
                        {
                            // the heart of the burst: a blinding ice flash, a ring, the floor cracked wide
                            SoulBossFx.GroundImpact(fx, point, evt.Amount, Rubble, 1.4f);
                            SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Ice), point + Vector3.up * .4f, evt.Amount * 3, 22, SoulFx.High, null, true);
                            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Ice), point, evt.Amount * 2.6f, 22, SoulFx.Air, new Color(.85f, .97f, 1, .95f), true);
                            SoulBossHitFx.Ring(fx, point, evt.Amount * 1.2f, new Color(.8f, .97f, 1, .9f), .35f);
                            SoulBossHitFx.Scorch(fx, point, evt.Amount * 2.6f, SoulFxPalette.Ice, 1.6f);
                            CameraShaker.Impulse(.7f, point);
                        }
                        else
                        {
                            // each of the six arms: a crack racing along it, crystal spikes and splinters on the way
                            Vector3 start = point - way * evt.Amount * .5f;
                            SoulFx.Anim(fx, SoulFxArt.Fissure(SoulFxPalette.Ice), start, evt.Amount, 18, SoulFx.Ground, null, true, angle: rotation, height: evt.AreaWidth * .9f);
                            for (float along = 1; along < evt.Amount; along += 2)
                                SoulFx.Particles(fx, SoulFxArt.Shard, start + way * along, 4, 4, Color.white, Deep, .4f, 6, .11f, 90, 80, spin: true);
                            SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Ice), start + way * evt.Amount, 1.8f, 26, SoulFx.High, null, true);
                            CameraShaker.Impulse(.12f, point);
                        }
                        break;
                }
            }
            return true;
        }
    }

    sealed class SoulCrystalSequenceFx : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulCrystalGolemActionData action; SoulCrystalGolemFx art;
        SpriteRenderer[] pieces; Vector3 launch; bool launched; float motionStart;

        public static void Spawn(Transform parent, SoulUnitView actor, SoulCrystalGolemFx art)
        {
            var root = new GameObject("Crystal Golem Sequence"); root.transform.SetParent(parent, false);
            var view = root.AddComponent<SoulCrystalSequenceFx>();
            view.actor = actor; view.cast = ((SoulMonster)actor.Unit).BossCast;
            view.action = (SoulCrystalGolemActionData)view.cast.Action; view.art = art;
            view.motionStart = ((SoulMonster)actor.Unit).BossMotionTime;
            view.pieces = new SpriteRenderer[view.action.Kind == SoulCrystalMove.Reform ? 6 : view.cast.Areas.Count];
            for (int i = 0; i < view.pieces.Length; i++) view.pieces[i] = SoulFx.Renderer("Crystal " + view.action.Kind + " " + i,
                root.transform, art.Frames[0], Color.white, SoulFx.Air, false);
            view.LateUpdate();
        }

        void Draw(SpriteRenderer render, int index, Vector3 centre, Vector2 size, Vector2 direction, float alpha = 1)
        {
            render.sprite = art.Frames[index]; Rect crop = art.Crops[index]; var bounds = render.sprite.bounds.size;
            var scale = new Vector3(size.x / (bounds.x * Mathf.Max(.01f, crop.width)), size.y / (bounds.y * Mathf.Max(.01f, crop.height)), 1);
            var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg);
            render.transform.rotation = rotation; render.transform.localScale = scale;
            render.transform.position = centre - rotation * new Vector3((crop.center.x - .5f) * bounds.x * scale.x, (crop.center.y - .5f) * bounds.y * scale.y);
            render.color = new Color(1, 1, 1, alpha); render.enabled = true;
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || ((SoulCrystalGolemActionData.Execution)cast.Context.State).Cancelled) { Destroy(gameObject); return; }
            bool casting = ((SoulMonster)actor.Unit).BossCast == cast;
            bool reformed = action.Kind == SoulCrystalMove.Reform && actor.Unit.TimedBuffs.Exists(b => b.Id == action.Skill.SoulId && b.Remaining > 0);
            if (!casting && !reformed) { Destroy(gameObject); return; }
            foreach (var render in pieces) render.enabled = false;
            float age = cast.Elapsed - cast.WindUp;
            actor.SyncBossPose();
            if (action.Kind == SoulCrystalMove.Reform)
            {
                float clock = casting ? cast.Elapsed : ((SoulMonster)actor.Unit).BossMotionTime - motionStart;
                float t = Mathf.Clamp01(clock / Mathf.Max(.01f, cast.WindUp + action.ActiveTime));
                Vector3 core = actor.SocketPosition("core");
                for (int i = 0; i < pieces.Length; i++)
                {
                    float angle = i * Mathf.PI / 3;
                    Vector3 plate = actor.SocketPosition(i % 2 == 0 ? "shoulder" : "fore");
                    if (i >= 3) plate.x = core.x * 2 - plate.x;
                    var start = core + new Vector3(Mathf.Cos(angle) * 4, Mathf.Sin(angle) * 2.5f);
                    var point = Vector3.Lerp(start, plate, t);
                    Draw(pieces[i], 4, point, new Vector2(.65f, .24f), Vector2.right, .8f + Mathf.Sin(clock * 7 + i) * .15f);
                }
                return;
            }
            if (action.Travels)
            {
                if (age < 0 || age > action.ActiveTime + .1f) return;
                if (!launched) { launch = actor.SocketPosition(action.Kind == SoulCrystalMove.Lance ? "core" : "shoulder"); launched = true; }
                float t = Mathf.Clamp01(age / action.ActiveTime);
                for (int i = 0; i < pieces.Length; i++)
                {
                    var area = cast.Areas[i]; var end = SoulWorldView.ToWorld(area.Origin + area.Direction * area.Size);
                    var point = Vector3.Lerp(launch, end, t);
                    bool lance = action.Kind == SoulCrystalMove.Lance;
                    int index = (lance ? 0 : 4) + (t < 1 ? 1 : age < action.ActiveTime + .05f ? 2 : 3);
                    float width = lance ? art.LanceSize : art.ShardSize;
                    Rect crop = art.Crops[index]; var r = art.Frames[index].rect;
                    float height = width * crop.height * r.height / (crop.width * r.width);
                    var delta = end - launch; var direction = new Vector2(delta.x, -delta.y).normalized;
                    Draw(pieces[i], index, point, new Vector2(width, height), direction);
                }
                return;
            }
            float impact = action.Kind == SoulCrystalMove.Hammer ? action.ActiveTime : 0;
            float since = age - impact;
            float life = action.Kind == SoulCrystalMove.Growth ? 8 / art.ShatterFps : .5f;
            if (since < 0 || since >= life) return;
            for (int i = 0; i < pieces.Length; i++)
            {
                var area = cast.Areas[i]; var centre = SoulWorldView.ToWorld(area.Shape == SoulAreaShape.Circle ? area.CircleCenter : area.Origin + area.Direction * area.Size * .5f);
                if (action.Kind == SoulCrystalMove.Growth)
                {
                    int frame = Mathf.Min(7, Mathf.FloorToInt(since * art.ShatterFps));
                    float width = area.Size * 2, height = width * .9f;
                    Draw(pieces[i], 12 + frame, centre + Vector3.up * (height * .5f), new Vector2(width, height), Vector2.right);
                }
                else if (action.Kind == SoulCrystalMove.Sixfold && area.Shape == SoulAreaShape.Box)
                    Draw(pieces[i], 20 + Mathf.Min(3, Mathf.FloorToInt(since * 8)), centre + Vector3.up * .35f,
                        new Vector2(area.Size, area.Width + .9f), area.Direction, Mathf.Clamp01((.5f - since) * 6));
                else
                {
                    if (action.Kind == SoulCrystalMove.Hammer) centre = SoulWorldView.ToWorld(area.Origin + area.Direction * area.Size * .55f);
                    if (action.Kind == SoulCrystalMove.Shove) centre = SoulWorldView.ToWorld(actor.Unit.Position);
                    float width = action.Kind == SoulCrystalMove.Sixfold ? area.Size * 2 : action.Kind == SoulCrystalMove.Hammer ? 4.5f : 3;
                    Draw(pieces[i], 8 + Mathf.Min(3, Mathf.FloorToInt(since * 9)), centre + Vector3.up * .4f,
                        new Vector2(width, width * .5f), Vector2.right, Mathf.Clamp01((.5f - since) * 6));
                }
            }
        }
    }
}
