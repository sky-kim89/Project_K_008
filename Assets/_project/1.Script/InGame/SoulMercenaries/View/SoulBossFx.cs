using UnityEngine;

namespace SoulMercenaries
{
    public static class SoulBossFx
    {
        static SoulBossEffects Profile(SoulCombatEvent evt, SoulUnitView actor)
            => evt.BossAction != null && evt.BossAction.Effects != null ? evt.BossAction.Effects
                : actor != null && actor.Unit is SoulMonster boss && boss.Data.BossVisual != null ? boss.Data.BossVisual.ArtworkSource.Effects : null;

        public static bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
            => Profile(evt, actor)?.PlaySkill(fx, evt, actor, target) == true;

        public static void Windup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (actor != null && actor.Unit is SoulMonster boss && boss.BossCast != null && boss.BossCast.Action.Skill == evt.Started)
                Profile(evt, actor)?.PlayWindup(fx, evt, actor);
        }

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
            GroundImpact(fx, point, radius, new Color(.8f, .68f, .5f), landing ? 1 : .55f);
            CameraShaker.Impulse(landing ? .65f : .25f, point);
        }

        public static void GroundImpact(Transform fx, Vector3 point, float radius, Color tint, float strength = 1)
        {
            radius = Mathf.Clamp(radius, .5f, 7);
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.88f) }, point, radius, 12, SoulFx.Ground,
                new Color(tint.r, tint.g, tint.b, .5f), loop: .18f)?.Grow(2);
            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + Vector3.up * .12f, radius * 1.5f, 18,
                SoulFx.Air, new Color(tint.r, tint.g, tint.b, .5f))?.Grow(1.2f);
            SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .15f, Mathf.RoundToInt(16 * strength),
                4 * strength, tint, tint * .5f, .6f, 6, .14f, 90, 150, radius * .12f,
                SoulFx.Air, false, spin: true);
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

    // A boss pattern winding up, shown on the boss itself so the strike reads as coming.
    // Gather: motes stream into a point (the mouth, a socket, or the body's middle), a glow swelling there as the strike
    // nears and flickering just before it. Rumble: the ground shakes under a heavy body - dust puffs and pebbles jump
    // round its feet, the camera trembles harder as the wind-up runs out.
    public sealed class SoulBossChargeFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        string anchor;
        bool rumble, glowing;
        Color tint;
        float nextRumble;
        SpriteRenderer glow, core;
        SpriteRenderer[] motes = System.Array.Empty<SpriteRenderer>();

        public static void Gather(Transform parent, SoulUnitView source, string anchor, Color tint, Sprite mote = null, bool glow = true)
            => Spawn(parent, source, anchor, tint, false, mote, glow);

        public static void Rumble(Transform parent, SoulUnitView source, Color dust)
            => Spawn(parent, source, null, dust, true, null, false);

        static void Spawn(Transform parent, SoulUnitView source, string anchor, Color tint, bool rumble, Sprite mote, bool glowing)
        {
            if (source == null || !(source.Unit is SoulMonster boss) || boss.BossCast == null) return;
            var host = new GameObject(rumble ? "Boss Rumble" : "Boss Charge"); host.transform.SetParent(parent, false);
            var charge = host.AddComponent<SoulBossChargeFx>();
            charge.actor = source; charge.cast = boss.BossCast; charge.anchor = anchor; charge.tint = tint; charge.rumble = rumble;
            charge.glowing = glowing;
            if (!rumble)
            {
                bool front = anchor != null;
                int body = source.BodyRenderer.sortingOrder;
                charge.glow = SoulFx.Renderer("Charge Glow", host.transform, SoulFxArt.Glow, Color.clear, front ? SoulFx.High : body - 1, glowing);
                charge.core = SoulFx.Renderer("Charge Core", host.transform, SoulFxArt.Glow, Color.clear, front ? SoulFx.High + 1 : body - 1, glowing);
                charge.motes = new SpriteRenderer[front ? 12 : 18];
                for (int i = 0; i < charge.motes.Length; i++)
                    charge.motes[i] = SoulFx.Renderer("Charge Mote", host.transform, mote != null ? mote : i % 3 == 0 ? SoulFxArt.Shard : SoulFxArt.Mote,
                        Color.clear, front ? SoulFx.High : body + 1, glowing);
            }
            charge.LateUpdate();
        }

        Vector3 Anchor => anchor == null ? actor.BodyRenderer.bounds.center : anchor == "mouth" ? actor.MouthPosition : actor.SocketPosition(anchor);

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || ((SoulMonster)actor.Unit).BossCast != cast || cast.Elapsed > cast.WindUp + .05f)
            { Destroy(gameObject); return; }
            float t = Mathf.Clamp01(cast.Elapsed / Mathf.Max(.05f, cast.WindUp));
            float size = actor.BodyRenderer.bounds.size.x;
            if (rumble)
            {
                if (cast.Elapsed < nextRumble) return;
                nextRumble = cast.Elapsed + Mathf.Lerp(.26f, .12f, t);
                Vector3 feet = SoulWorldView.ToWorld(actor.Unit.Position);
                float angle = Random.value * Mathf.PI * 2, reach = size * Random.Range(.25f, .5f);
                Vector3 spot = feet + new Vector3(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach * .45f);
                SoulFx.Anim(transform.parent, SoulFxArt.Puff(SoulFxPalette.Smoke), spot, Mathf.Lerp(.8f, 1.6f, t), 16, SoulFx.Air,
                    new Color(tint.r, tint.g, tint.b, .45f));
                SoulFx.Particles(transform.parent, SoulFxArt.Rock, spot, 3 + Mathf.RoundToInt(t * 3), 2.5f, tint, tint * .55f,
                    .35f, 7, .1f, 90, 50, .1f, SoulFx.Air, false, spin: true);
                CameraShaker.Impulse(.03f + .07f * t, feet);
                return;
            }
            if (anchor != null) actor.SyncBossPose();
            transform.position = Anchor;
            float flicker = t > .8f ? .75f + .25f * Mathf.Sin(cast.Elapsed * 60) : 1;
            float swell = Mathf.Lerp(.25f, anchor != null ? 1.6f : size * .55f, t * t);
            glow.transform.localScale = Vector3.one * swell / SoulFxArt.Glow.bounds.size.x;
            glow.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(.15f, anchor != null ? .9f : .45f, t) * flicker * (glowing ? 1 : .6f));
            core.transform.localScale = glow.transform.localScale * .4f;
            core.color = new Color(1, 1, 1, Mathf.Lerp(0, anchor != null ? 1 : .5f, t) * flicker * (glowing ? 1 : .4f));
            // each mote falls inward on its own beat: far and faint, near and bright, then round again
            float reachOut = (anchor != null ? .7f : .65f) * size;
            for (int i = 0; i < motes.Length; i++)
            {
                float phase = Mathf.Repeat(cast.Elapsed * (1.2f + t) + i / (float)motes.Length, 1);
                float angle = i * 2.399f + cast.Elapsed * .8f;
                var mote = motes[i];
                mote.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * (anchor != null ? 1 : .75f)) * reachOut * (1 - phase);
                mote.transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg + 90);
                mote.transform.localScale = Vector3.one * (1.5f + phase);
                mote.color = new Color(Mathf.Lerp(1, tint.r, .4f), Mathf.Lerp(1, tint.g, .4f), Mathf.Lerp(1, tint.b, .4f), phase * Mathf.Lerp(.4f, 1, t));
            }
        }
    }

    public static class SoulBossHitFx
    {
        // a crack burnt or broken into the floor: it runs out, then holds a moment and fades
        public static void Scorch(Transform fx, Vector3 point, float size, SoulFxPalette palette, float hold = 1.2f)
        {
            var crack = SoulFxArt.Crack(palette);
            SoulFx.Anim(fx, crack, point, size, 16, SoulFx.Ground, null, false, true);
            SoulFx.Anim(fx, new[] { crack[3] }, point, size, 6, SoulFx.Ground, new Color(1, 1, 1, .85f), false, true, loop: hold)?.FadeIn(.35f);
        }

        // a shock ring racing out over the floor
        public static void Ring(Transform fx, Vector3 point, float radius, Color color, float seconds = .25f)
            => SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.86f) }, point, radius * .8f, 6, SoulFx.Ground, color, true, false, loop: seconds)?.Grow(2.5f);

        // a body struck: a burst on it, a flash for the heavy blows, chips flying, a small jolt
        public static void Victim(Transform fx, Vector3 body, SoulFxPalette palette, Sprite chip, Color from, Color to, bool heavy, bool glowChips = false)
        {
            SoulFx.Anim(fx, SoulFxArt.Impact(palette), body, heavy ? 2f : 1.4f, 26, SoulFx.High, null, true);
            if (heavy) SoulFx.Anim(fx, SoulFxArt.Rays(palette), body, 1.7f, 28, SoulFx.High, new Color(1, 1, 1, .75f), true);
            SoulFx.Particles(fx, chip, body, heavy ? 12 : 6, heavy ? 5 : 3, from, to, .4f, 5, .11f, glow: glowChips, spin: true);
            CameraShaker.Impulse(heavy ? .16f : .06f, body);
        }
    }
}
