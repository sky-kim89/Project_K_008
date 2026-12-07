using System;
using System.Linq;
using UnityEngine;

namespace SoulMercenaries
{
    // 6층 납골 거신: a giant's blows land with weight — a shock ring, a dust cloud, a crack and flying bone at the point of
    // impact, a jolt of the camera, and a burst on every body it strikes. Spikes along its lines and under the party,
    // the toll's waves, the skull-boulder it throws and rolls. Pieces drawn for it (Effects.png); others fall back.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Ossuary Colossus")]
    public sealed class SoulOssuaryFx : SoulBossEffects
    {
        public Sprite[] Boulder = Array.Empty<Sprite>();   // whole, turned, cracked, bursting
        public Sprite[] Spikes = Array.Empty<Sprite>();    // a cluster: crack, burst up, full, crumbling
        public Sprite[] Strip = Array.Empty<Sprite>();     // a short row of spikes: emerging, full, cracking, stubs
        public Sprite[] Shards = Array.Empty<Sprite>();    // bone chips and dust from an impact
        public Sprite[] Crack = Array.Empty<Sprite>();     // a crack in the ground, small then large

        static readonly Color Soul = new Color(.55f, .82f, 1f, .45f);
        static readonly Color Bone = new Color(1f, .95f, .82f, .9f);
        const float BoulderSize = 2.8f;

        // the giant's weight shakes the floor before every blow; the bell gathers ghost-light in the ribcage before it tolls,
        // and the bone it throws or sheds glows a moment in its fist
        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (actor == null || evt.Started == null || !evt.Started.SoulId.StartsWith("boss_ossuary_")) return;
            string id = evt.Started.SoulId.Substring("boss_ossuary_".Length);
            var bone = new Color(.8f, .75f, .65f);
            if (id.StartsWith("toll")) { SoulBossChargeFx.Gather(fx, actor, null, new Color(.55f, .82f, 1f), SoulFxArt.Mote); SoulBossChargeFx.Rumble(fx, actor, bone); }
            else if (id.StartsWith("hurl")) SoulBossChargeFx.Gather(fx, actor, "mouth", new Color(.55f, .82f, 1f), SoulFxArt.Mote, false);
            else if (id != "shed") SoulBossChargeFx.Rumble(fx, actor, bone);
        }

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Skill == null || !evt.Skill.SoulId.StartsWith("boss_ossuary_")) return false;
            string id = evt.Skill.SoulId.Substring("boss_ossuary_".Length);
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            Vector3 way = new Vector3(evt.Direction.x, -evt.Direction.y, 0).normalized;
            switch (evt.Phase)
            {
                case SoulFxPhase.Approach:
                    if (id != "hurl" || actor == null) return false;
                    var sequence = evt.BossAction as SoulBossSequenceActionData;
                    // one boulder: the cue comes for every warned area, only the landing spot's draws it
                    if (sequence != null && sequence.Steps.Length > 0 && !Mathf.Approximately(evt.Amount, sequence.Steps[0].Size)) return true;
                    // the boulder leaves the fist and drops on the middle of the landing warning
                    float flight = sequence != null && sequence.HitTimes.Length > 0 ? sequence.HitTimes[0] : .5f;
                    actor.SyncBossPose();
                    SoulOssuaryThrown.Spawn(fx, actor, Boulder.Take(2), actor.MouthPosition, point - way * evt.Amount * .5f, BoulderSize, flight, 2.2f);
                    return true;
                case SoulFxPhase.Victim:
                    // every body it strikes: a white burst, bone chips, a small jolt
                    bool heavy = id == "slam" || id == "collapse" || id == "leap" || id == "hurl";
                    SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), point, heavy ? 2.2f : 1.5f, 24, SoulFx.High, new Color(1, 1, 1, .85f), true);
                    SoulFx.Anim(fx, Shards, point + Vector3.up * .3f, heavy ? 1.8f : 1.2f, 12, SoulFx.High);
                    SoulFx.Particles(fx, SoulFxArt.Rock, point, heavy ? 12 : 6, heavy ? 5 : 3, Bone, new Color(.4f, .35f, .3f), .6f, 6, .14f);
                    CameraShaker.Impulse(heavy ? .25f : .1f, point);
                    return true;
                case SoulFxPhase.Land: break;
                default: return false;
            }
            switch (id)
            {
                case "stomp":
                    Impact(fx, point, evt.Amount, .5f);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 45 * Mathf.Deg2Rad;
                        SoulFx.Anim(fx, Spikes, point + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * evt.Amount * .7f, 2.2f, 10, SoulFx.Air);
                    }
                    return true;
                case "toll":
                    Toll(fx, actor, point, Mathf.Max(1.2f, evt.AreaWidth), evt.Amount);
                    return true;
                case "spikes":
                    // spikes all along the struck line, from where it starts to its far end
                    float step = Mathf.Max(1f, evt.AreaWidth * .8f);
                    for (float along = step * .5f; along < evt.Amount; along += step)
                        SoulFx.Anim(fx, Spikes, point + way * along, evt.AreaWidth * 1.5f, 10, SoulFx.Air);
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * evt.Amount * .5f, evt.Amount * .6f, 12, SoulFx.Air, new Color(1, .95f, .85f, .5f));
                    CameraShaker.Impulse(.3f, point);
                    return true;
                case "eruption":
                    Ground(fx, point, evt.Amount * 2.2f);
                    SoulFx.Anim(fx, Spikes, point, evt.Amount * 1.8f, 10, SoulFx.Air);
                    SoulFx.Particles(fx, SoulFxArt.Rock, point, 10, 4, Bone, new Color(.4f, .35f, .3f), .6f, 6, .16f);
                    CameraShaker.Impulse(.2f, point);
                    return true;
                case "slam":
                    Impact(fx, point, evt.Amount * 1.2f, .6f);
                    return true;
                case "leap":
                    Impact(fx, point, evt.Amount, .7f);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = (i * 60 + 30) * Mathf.Deg2Rad;
                        SoulFx.Anim(fx, Spikes, point + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * evt.Amount * .8f, 2.4f, 10, SoulFx.Air);
                    }
                    return true;
                case "collapse":
                    // the body ploughs forward: dust and bone along where it slid
                    for (float along = .5f; along < evt.Amount; along += 1.5f)
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * along, evt.AreaWidth * .9f, 12, SoulFx.Air, new Color(1, .95f, .85f, .7f));
                    Impact(fx, point + way * evt.Amount * .5f, evt.AreaWidth * .8f, .45f);
                    return true;
                case "hurl":
                    if (evt.BossPulse == 0)
                    {
                        // the landing: the boulder slams the floor and at once rolls on down the path warned with it,
                        // crossing the middle of that path when the path strikes
                        Vector3 middle = point + way * evt.Amount * .5f;
                        Impact(fx, middle, evt.Amount, .5f);
                        if (evt.BossAction is SoulBossSequenceActionData thrown && thrown.Steps.Length > 1)
                        {
                            var path = thrown.Steps[1];
                            Vector3 from = point + way * (path.Offset.x - thrown.Steps[0].Offset.x);
                            float rolling = Mathf.Max(.2f, (thrown.HitAt(1) - thrown.HitAt(0)) * 2);
                            SoulOssuaryThrown.Spawn(fx, actor, Boulder.Take(2), middle, from + way * path.Size, BoulderSize * .9f, rolling, 0);
                        }
                    }
                    else
                        // the path struck: dust thrown up along it
                        for (float along = 1; along < evt.Amount; along += 2)
                            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * along, evt.AreaWidth * 1.1f, 12, SoulFx.Air, new Color(1, .95f, .85f, .6f));
                    return true;
                case "shed":
                    // a chunk of bone breaks off the giant and lands in a heap, where a skeleton gets up
                    if (actor != null) SoulOssuaryThrown.Spawn(fx, actor, Boulder.Take(1), actor.BodyPosition, point, 1.1f, .35f, 1.2f);
                    SoulFx.Anim(fx, Shards, point + Vector3.up * .2f, 1.4f, 8, SoulFx.Air);
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, 1.6f, 10, SoulFx.Air, new Color(1, .95f, .85f, .6f));
                    SoulFx.Particles(fx, SoulFxArt.Rock, point, 8, 3, Bone, new Color(.45f, .4f, .32f), .5f, 6, .14f);
                    return true;
                case "sweep":
                    Sweep(fx, point, way, evt.Amount, evt.AreaWidth);
                    return true;
                default: return false;
            }
        }

        // 늑골 휩쓸기: the rib claw rakes exactly the warned wedge — the wedge flares, claw marks run along its arc,
        // and bone dust is thrown off its rim.
        void Sweep(Transform fx, Vector3 apex, Vector3 way, float length, float degrees)
        {
            float facing = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            // the warning's own wedge (radius-1 sprite scaled by the length, drawn flat like the warning)
            SoulFx.Anim(fx, new[] { SoulSprites.Cone(degrees) }, apex, length * 2, 6, SoulFx.Ground, new Color(1, .95f, .85f, .35f), false, false, facing, .18f);
            int marks = Mathf.Clamp(Mathf.RoundToInt(degrees / 30), 3, 7);
            for (int i = 0; i < marks; i++)
            {
                float angle = (facing - degrees / 2 + degrees * (i + .5f) / marks) * Mathf.Deg2Rad;
                var along = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Stone), apex + along * length * .65f, length * .55f, 22, SoulFx.Air,
                    new Color(1, .96f, .88f, .95f), false, false, angle * Mathf.Rad2Deg + 90);
                SoulFx.Particles(fx, SoulFxArt.Rock, apex + along * length * .95f, 3, 3, Bone, new Color(.45f, .4f, .32f), .45f, 6, .12f,
                    angle * Mathf.Rad2Deg, 50);
            }
            CameraShaker.Impulse(.3f, apex + way * length * .5f);
        }

        // 조종: the bell rings in the ribcage (a flash at the body), a sound wave runs out across the struck band from its
        // inner edge to its outer one, the band itself flares, bone dust jumps along it, and the camera jolts.
        void Toll(Transform fx, SoulUnitView actor, Vector3 point, float inner, float outer)
        {
            if (actor != null)
            {
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Water), actor.BodyPosition, 3.2f, 22, SoulFx.High, new Color(.75f, .92f, 1, .95f), true);
                SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, actor.BodyPosition, 2.6f, 8, SoulFx.High, new Color(.6f, .85f, 1, .8f), true, false, 0, .25f);
            }
            // the wave: two thin rings racing from the inner edge to the outer one, the second a beat thinner
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.86f) }, point, inner * 2, 5, SoulFx.Ground, new Color(.8f, .95f, 1, .9f), true, false, loop: .28f)?.Grow(outer / inner);
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.93f) }, point, inner * 1.6f, 5, SoulFx.Ground, new Color(.6f, .85f, 1, .7f), true, false, loop: .36f)?.Grow(outer / (inner * .8f));
            // the struck band flares and fades
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(Mathf.Clamp(inner / outer, 0, .95f)) }, point, outer * 2, 5, SoulFx.Ground, Soul, false, false, loop: .35f);
            // bone dust jumping along the middle of the band
            float middle = (inner + outer) * .5f;
            int spots = Mathf.Clamp(Mathf.RoundToInt(middle * 1.6f), 6, 18);
            for (int i = 0; i < spots; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2 / spots;
                var spot = point + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * middle;
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), spot, 1.4f, 14, SoulFx.Air, new Color(.9f, .95f, 1, .55f));
                if (i % 2 == 0) SoulFx.Particles(fx, SoulFxArt.Rock, spot, 3, 3, Bone, new Color(.45f, .4f, .32f), .45f, 6, .12f);
            }
            CameraShaker.Impulse(.45f, point);
        }

        // a giant's blow on the floor: shock ring, dust, a crack that stays a moment, flying bone, the camera jolted
        void Impact(Transform fx, Vector3 point, float radius, float shake)
        {
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), point, radius * 2.2f, 20, SoulFx.Ground, new Color(1, .9f, .75f, .9f), false, true);
            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, radius * 1.4f, 12, SoulFx.Air, new Color(1, .95f, .85f, .75f));
            Ground(fx, point, radius * 1.8f);
            SoulFx.Anim(fx, Shards, point + Vector3.up * .4f, Mathf.Max(1.6f, radius * .9f), 10, SoulFx.Air);
            SoulFx.Particles(fx, SoulFxArt.Rock, point, 24, 6, Bone, new Color(.45f, .4f, .32f), .9f, 6, .2f);
            CameraShaker.Impulse(shake, point);
        }

        // a crack stays a moment on the floor, then fades
        void Ground(Transform fx, Vector3 point, float size)
        {
            if (Crack.Length == 0) return;
            SoulFx.Anim(fx, new[] { Crack[Crack.Length - 1] }, point, size, 6, SoulFx.Ground, new Color(1, 1, 1, .9f), false, true, loop: 1.4f)?.Grow(1.1f);
        }
    }

    // A thrown or rolled piece: from → to in `seconds`, spinning, over an arc `arc` high, then gone.
    sealed class SoulOssuaryThrown : MonoBehaviour
    {
        Vector3 from, to;
        float seconds, started, arc;
        SoulMonster actor;
        SoulBossCast cast;
        SpriteRenderer body;
        Sprite[] frames;

        public static void Spawn(Transform parent, SoulUnitView source, System.Collections.Generic.IEnumerable<Sprite> pieces, Vector3 from, Vector3 to, float size, float seconds, float arc)
        {
            var frames = pieces?.ToArray();
            if (source == null || frames == null || frames.Length == 0) return;
            var body = SoulFx.Renderer("Ossuary Boulder", parent, frames[0], Color.white, SoulFx.High, false);
            body.transform.position = from; body.transform.localScale = Vector3.one * size / frames[0].bounds.size.x;
            var thrown = body.gameObject.AddComponent<SoulOssuaryThrown>();
            thrown.from = from; thrown.to = to; thrown.seconds = Mathf.Max(.05f, seconds); thrown.arc = arc;
            thrown.actor = (SoulMonster)source.Unit; thrown.cast = thrown.actor.BossCast;
            thrown.started = thrown.cast != null ? thrown.cast.Elapsed : thrown.actor.BossMotionTime;
            thrown.body = body; thrown.frames = frames;
        }

        void Update()
        {
            if (!actor.Alive || actor.BossCast != cast) { Destroy(gameObject); return; }
            float age = (cast != null ? cast.Elapsed : actor.BossMotionTime) - started;
            float t = Mathf.Clamp01(age / seconds);
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * arc * 4 * t * (1 - t);
            body.sprite = frames[Mathf.FloorToInt(age * 8) % frames.Length];
            transform.rotation = Quaternion.Euler(0, 0, (to.x >= from.x ? -1 : 1) * 420 * age);
            if (t >= 1) Destroy(gameObject);
        }
    }
}
