using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulDragonCastFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer flame;
        SoulBossBreathCone cone;
        int bombVolley = -1;

        public static void Spawn(Transform parent, SoulUnitView source)
        {
            var cast = ((SoulMonster)source.Unit).BossCast;
            if (cast == null) return;
            foreach (var existing in parent.GetComponentsInChildren<SoulDragonCastFx>())
                if (existing.actor == source && existing.cast == cast) return;
            var root = new GameObject("Dragon Cast Effects"); root.transform.SetParent(parent, false);
            var effect = root.AddComponent<SoulDragonCastFx>();
            effect.actor = source; effect.cast = ((SoulMonster)source.Unit).BossCast;
            if (!effect.cast.Action.Airborne)
            {
                var area = effect.cast.Area;
                effect.flame = SoulFx.Renderer("Continuous Dragon Breath", root.transform, SoulFxArt.ConeFlow(SoulFxPalette.Fire)[0],
                    Color.clear, SoulFx.Air, false);
                effect.cone = effect.flame.gameObject.AddComponent<SoulBossBreathCone>();
                effect.cone.Setup(source, SoulWorldView.ToWorld(area.Origin), area.Direction, area.Size, area.Width - effect.cast.Action.SweepAngle);
            }
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || ((SoulMonster)actor.Unit).BossCast != cast)
            { Destroy(gameObject); return; }
            float age = cast.Elapsed - cast.WindUp;
            if (cast.Action.Airborne)
            {
                float due = cast.WindUp + cast.NextPulse;
                if (cast.Action.Skill != null && cast.Action.Skill.SoulId == "boss_dragon_sky_flame") { SkyFlame(due); return; }
                if (cast.Pulses != bombVolley && cast.NextPulse < cast.Action.ActiveTime && cast.Elapsed >= due - .6f && cast.Elapsed < due)
                {
                    bombVolley = cast.Pulses; actor.SyncBossPose();
                    foreach (var area in cast.Areas)
                        SoulDragonFireball.Spawn(transform, actor, actor.MouthPosition, SoulWorldView.ToWorld(area.CircleCenter),
                            due - .6f, due, 1.2f, 1.7f);
                }
                return;
            }
            if (age >= cast.Action.ActiveTime || flame == null) { Destroy(gameObject); return; }
            float angle = Mathf.Lerp(-cast.Action.SweepAngle * .5f, cast.Action.SweepAngle * .5f, cast.Progress) * Mathf.Deg2Rad;
            Vector2 direction = cast.Area.Direction;
            cone.SetDirection(new Vector2(direction.x * Mathf.Cos(angle) - direction.y * Mathf.Sin(angle),
                direction.x * Mathf.Sin(angle) + direction.y * Mathf.Cos(angle)));
            var frames = SoulFxArt.ConeFlow(SoulFxPalette.Fire);
            flame.sprite = frames[Mathf.FloorToInt(Mathf.Max(0, age) * 24) % frames.Length];
            float fade = Mathf.Clamp01(age / .08f) * Mathf.Clamp01((cast.Action.ActiveTime - age) / .12f);
            flame.color = new Color(1, .9f, .8f, fade);
        }

        // 비행 화염: on each pass the fire swells in the gliding dragon's mouth, then it pours fireballs down as it crosses,
        // landing from the side it came in toward the side it leaves, the last of them as the strip burns.
        const float PourFrom = .75f, PourFall = .4f;
        const int PourShots = 24, PourRows = 3;
        SpriteRenderer mouthGlow;
        int pourShots;

        void SkyFlame(float due)
        {
            if (mouthGlow == null) mouthGlow = SoulFx.Renderer("Sky Breath Glow", transform, SoulFxArt.Glow, Color.clear, SoulFx.High + 2, true);
            bool coming = cast.NextPulse < cast.Action.ActiveTime && cast.Elapsed >= due - PourFrom - .45f && cast.Elapsed < due;
            if (!coming) { mouthGlow.color = Color.clear; return; }
            actor.SyncBossPose();
            Vector3 mouth = actor.MouthPosition;
            float t = Mathf.InverseLerp(due - PourFrom - .45f, due - PourFall, cast.Elapsed);
            float flicker = .8f + .2f * Mathf.Sin(cast.Elapsed * 50);
            mouthGlow.transform.position = mouth;
            mouthGlow.transform.localScale = Vector3.one * Mathf.Lerp(.5f, 2.4f, t) / SoulFxArt.Glow.bounds.size.x;
            mouthGlow.color = new Color(1, .6f, .25f, Mathf.Lerp(.25f, .95f, t) * flicker);
            if (cast.Pulses != bombVolley) { bombVolley = cast.Pulses; pourShots = 0; }
            var area = cast.Area;
            int pass = Mathf.FloorToInt((due - cast.WindUp) / cast.Action.FlybyTime);
            bool fromLeft = cast.FlyFromLeft != (pass % 2 == 1);
            float step = (PourFrom - PourFall) / PourShots;
            Vector2 side = new Vector2(-area.Direction.y, area.Direction.x);
            while (pourShots < PourShots && cast.Elapsed >= due - PourFrom + pourShots * step)
            {
                int i = pourShots++;
                // columns from the side it came in, three rows across the strip so the bursts cover its whole width
                int column = i / PourRows, columns = PourShots / PourRows;
                float along = ((column + .5f) / columns - .5f + Random.Range(-.04f, .04f)) * area.Size * (fromLeft ? 1 : -1);
                float across = ((i % PourRows - 1) * .33f + Random.Range(-.05f, .05f)) * area.Width;
                Vector3 spot = SoulWorldView.ToWorld(area.Origin + area.Direction * along + side * across);
                float launch = due - PourFrom + i * step;
                SoulDragonFireball.Spawn(transform, actor, mouth, spot, launch, launch + PourFall, 1.6f, .6f, true);
            }
        }
    }

    public sealed class SoulDragonFireball : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer body, shadow;
        Vector3 from, to;
        float launch, impact, arc, size;
        bool splash;

        // splash: it bursts where it lands (the sky flame's fireballs; the bombs and meteors leave that to their hit).
        public static void Spawn(Transform parent, SoulUnitView source, Vector3 from, Vector3 to,
            float launch, float impact, float size, float arc, bool splash = false)
        {
            var root = new GameObject("Dragon Falling Fireball"); root.transform.SetParent(parent, false);
            var effect = root.AddComponent<SoulDragonFireball>();
            effect.actor = source; effect.cast = ((SoulMonster)source.Unit).BossCast;
            effect.from = from; effect.to = to; effect.launch = launch; effect.impact = impact; effect.arc = arc; effect.size = size;
            effect.splash = splash;
            effect.body = SoulFx.Renderer("Fireball", root.transform, SoulFxArt.Missile(SoulFxPalette.Fire)[0], Color.white, SoulFx.High, false);
            effect.shadow = SoulFx.Renderer("Falling Fire Shadow", root.transform, SoulSprites.Disc, new Color(.08f, .02f, .01f, .3f), SoulFx.Ground, false);
            effect.shadow.transform.position = to;
            effect.shadow.transform.localScale = new Vector3(size, size * .45f, 1) / effect.shadow.sprite.bounds.size.x;
            effect.LateUpdate();
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || ((SoulMonster)actor.Unit).BossCast != cast) { Destroy(gameObject); return; }
            if (cast.Elapsed >= impact)
            {
                if (splash)
                {
                    SoulFx.Anim(transform.parent, SoulFxArt.Blast(SoulFxPalette.Fire), to + Vector3.up * .3f, size * 3.2f, 26, SoulFx.Air,
                        new Color(1, .85f, .6f, .9f));
                    SoulFx.Particles(transform.parent, SoulFxArt.Ember, to, 8, 4.5f, Color.yellow, Color.red, .55f, 3, .12f, 90, 140);
                }
                Destroy(gameObject); return;
            }
            float t = Mathf.InverseLerp(launch, impact, cast.Elapsed);
            Vector3 point = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arc);
            Vector3 tangent = to - from + Vector3.up * (Mathf.Cos(t * Mathf.PI) * Mathf.PI * arc);
            body.transform.position = point;
            body.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
            var frames = SoulFxArt.Missile(SoulFxPalette.Fire);
            body.sprite = frames[Mathf.FloorToInt(t * frames.Length) % frames.Length];
            body.transform.localScale = Vector3.one * size / body.sprite.bounds.size.y;
            shadow.color = new Color(.08f, .02f, .01f, .15f + t * .25f);
        }
    }
}
