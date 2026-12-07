using UnityEngine;

namespace SoulMercenaries
{
    // 7층 성환의 포식자: holy judgement with weight. Every pattern visibly gathers light first (into the eye for the
    // beams, around the body for the rest), then lands as a column of light, a blinding flash, a glowing crack burnt into
    // the floor and a jolt of the camera; each body it strikes gets a burst of its own.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Halo Devourer")]
    public sealed class SoulHaloDevourerFx : SoulBossEffects
    {
        static readonly Color Gold = new Color(1, .86f, .45f);
        static readonly Color Ash = new Color(.6f, .4f, .18f);
        static readonly Color Dust = new Color(1, .9f, .7f, .6f);

        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (actor == null || evt.Started == null) return;
            switch (evt.Started.SoulId)
            {
                case "boss_halo_eye": case "boss_halo_resonance": SoulBossChargeFx.Gather(fx, actor, "mouth", Gold); break;
                case "boss_halo_wave": case "boss_halo_seal": case "boss_halo_unbound": case "boss_halo_cross": case "boss_halo_combo":
                    SoulBossChargeFx.Gather(fx, actor, null, Gold); break;
            }
        }

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Skill == null || !evt.Skill.SoulId.StartsWith("boss_halo_")) return false;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            Vector3 way = new Vector3(evt.Direction.x, -evt.Direction.y).normalized;
            string id = evt.Skill.SoulId;
            if (evt.Phase == SoulFxPhase.Link && (id == "boss_halo_deploy" || id == "boss_halo_resonance"))
            {
                if (actor != null) { actor.SyncBossPose(); SoulBossCommandFx.Spawn(fx, actor); }
                return true;
            }
            if (evt.Phase == SoulFxPhase.Victim)
            {
                Victim(fx, id, target != null ? target.BodyPosition : point + Vector3.up * .4f);
                return true;
            }
            if (evt.Phase != SoulFxPhase.Land) return false;
            switch (id)
            {
                case "boss_halo_eye":
                case "boss_halo_resonance":
                    if (actor == null) return false;
                    Beam(fx, actor, point, way, evt.Amount, evt.AreaWidth);
                    return true;
                case "boss_halo_wave":
                    Wave(fx, actor, point, Mathf.Max(1.2f, evt.AreaWidth), evt.Amount);
                    return true;
                case "boss_halo_deploy":
                    // one shard of the swarm drops from the sky: a thin shaft of light, a burst, a ring of dust
                    SoulFx.Anim(fx, SoulFxArt.Pillar(SoulFxPalette.Holy), point, evt.Amount * 1.6f + .6f, 22, SoulFx.Air, null, true);
                    SoulFx.Anim(fx, SoulFxArt.Sigil(SoulFxPalette.Holy), point, evt.Amount * 2.4f, 24, SoulFx.Ground);
                    SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Holy), point, evt.Amount * 2.2f, 26, SoulFx.Air);
                    SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.86f) }, point, evt.Amount * 1.6f, 6, SoulFx.Ground, Dust, false, false, loop: .2f)?.Grow(2.2f);
                    SoulFx.Particles(fx, SoulFxArt.Ember, point, 12, 4, Color.white, Ash, .5f, 2, .12f);
                    CameraShaker.Impulse(.12f, point);
                    return true;
                case "boss_halo_combo":
                    if (actor != null) actor.SyncBossPose();
                    if (evt.BossPulse == 2) Smite(fx, point, evt.Amount, 1.25f, .65f);
                    else Swipe(fx, point, way, evt.Amount, evt.AreaWidth, evt.BossPulse == 0 ? -25 : 25);
                    return true;
                case "boss_halo_cross":
                    if (actor != null) actor.SyncBossPose();
                    Cut(fx, point, way, evt.Amount, evt.AreaWidth, evt.BossPulse > 0);
                    return true;
                case "boss_halo_seal":
                    Smite(fx, point, evt.Amount, 1, .3f);
                    return true;
                case "boss_halo_unbound":
                    Smite(fx, point, evt.Amount, 1.2f, .4f);
                    SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Arcane), point, evt.Amount * 2.6f, 20, SoulFx.Air, new Color(1, .8f, 1, .75f), true);
                    return true;
                default: return false;
            }
        }

        // every body struck: a holy burst on it and sparks; the heavy blows jolt the camera a little more
        static void Victim(Transform fx, string id, Vector3 body)
        {
            bool heavy = id is "boss_halo_combo" or "boss_halo_cross" or "boss_halo_unbound" or "boss_halo_seal" or "boss_halo_wave";
            SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Holy), body, heavy ? 2f : 1.3f, 26, SoulFx.High, null, true);
            if (heavy) SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Holy), body, 1.8f, 28, SoulFx.High, new Color(1, 1, 1, .8f), true);
            SoulFx.Particles(fx, SoulFxArt.Spark, body, heavy ? 12 : 5, heavy ? 5 : 3, Color.white, Gold, .35f, 3, .1f);
            CameraShaker.Impulse(heavy ? .14f : .05f, body);
        }

        // 심판의 안광 / 군체 동조 사격: a soft wide glow, the beam and a white-hot core leave the eye together; where it ends
        // the light flashes. The boss's own first pulse burns a glowing scar along the floor and shakes the screen;
        // a drone's thin beam stays light.
        static void Beam(Transform fx, SoulUnitView actor, Vector3 point, Vector3 way, float length, float width)
        {
            actor.SyncBossPose();
            var caster = actor.Unit as SoulMonster;
            bool drone = caster != null && caster.Summoned;
            bool first = caster != null && caster.BossCast != null && caster.BossCast.Pulses <= 1;
            Vector3 end = point + way * length;
            Vector3 mouth = actor.MouthPosition;
            float reach = Vector3.Distance(mouth, end);
            var frames = SoulFxArt.Beam(SoulFxPalette.Holy);
            if (!drone) Link(SoulFx.Anim(fx, frames, mouth, reach, 24, SoulFx.Air, new Color(1, .75f, .35f, .45f), true, height: width * 1.4f), actor, end);
            Link(SoulFx.Anim(fx, frames, mouth, reach, 24, SoulFx.Air, null, true, height: width * .7f), actor, end);
            Link(SoulFx.Anim(fx, frames, mouth, reach, 24, SoulFx.High, Color.white, true, height: width * .28f), actor, end);
            SoulFx.Particles(fx, SoulFxArt.Spark, end, drone ? 4 : 10, drone ? 2 : 4, Color.white, new Color(1, .7f, .25f), .3f, 0, .09f);
            if (drone) return;
            SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Holy), end, 2.4f, 26, SoulFx.High, null, true);
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, mouth, 1.8f, 8, SoulFx.High, new Color(1, .9f, .6f, .8f), true, loop: .12f);
            if (!first) { CameraShaker.Impulse(.06f, end); return; }
            float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            SoulFx.Anim(fx, SoulFxArt.Fissure(SoulFxPalette.Holy), point, length, 16, SoulFx.Ground, null, true, angle: angle, height: width * .9f);
            for (float along = .8f; along < length; along += 1.6f)
            {
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + way * along, width * 1.1f, 14, SoulFx.Air, Dust);
                SoulFx.Particles(fx, SoulFxArt.Ember, point + way * along, 4, 2.5f, Color.white, Ash, .55f, -2, .1f);
            }
            CameraShaker.Impulse(.28f, point + way * length * .5f);
        }

        static void Link(SoulFxAnim beam, SoulUnitView actor, Vector3 end)
        {
            if (beam != null) beam.gameObject.AddComponent<SoulBossMouthLink>().Setup(actor, end);
        }

        // 성환의 파동: the halo flares on the body, two rings race out from the band's inner edge to its outer one, the
        // band itself blazes, cracks and dust jump along it, and the camera jolts hard.
        static void Wave(Transform fx, SoulUnitView actor, Vector3 point, float inner, float outer)
        {
            Vector3 body = actor != null ? actor.BodyPosition : point + Vector3.up;
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Holy), body, 4.5f, 22, SoulFx.High, new Color(1, .95f, .8f, .95f), true);
            SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Holy), body, 5, 22, SoulFx.High, null, true);
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.86f) }, point, inner * 2, 5, SoulFx.Ground, new Color(1, .95f, .7f, .95f), true, false, loop: .26f)?.Grow(outer / inner);
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.93f) }, point, inner * 1.6f, 5, SoulFx.Ground, new Color(1, .75f, .35f, .8f), true, false, loop: .34f)?.Grow(outer / (inner * .8f));
            SoulFx.Anim(fx, new[] { SoulSprites.Annulus(Mathf.Clamp(inner / outer, 0, .95f)) }, point, outer * 2, 5, SoulFx.Ground,
                new Color(1, .82f, .4f, .55f), true, false, loop: .4f);
            float middle = (inner + outer) * .5f;
            int spots = Mathf.Clamp(Mathf.RoundToInt(middle * 1.8f), 8, 20);
            var crack = SoulFxArt.Crack(SoulFxPalette.Holy);
            for (int i = 0; i < spots; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2 / spots;
                var spot = point + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * middle;
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), spot, 1.5f, 14, SoulFx.Air, Dust);
                if (i % 2 == 0) SoulFx.Anim(fx, crack, spot, outer - inner + .6f, 14, SoulFx.Ground, null, false, true);
                SoulFx.Particles(fx, SoulFxArt.Ember, spot, 3, 3, Color.white, Ash, .5f, -3, .1f);
            }
            CameraShaker.Impulse(.55f, point);
        }

        // judgement falling on a spot (봉인, 해방된 성소, 삼연격's last blow): a column of light, a blinding flash, the sigil,
        // a burst, a glowing crack burnt into the floor that stays a moment, rising embers
        static void Smite(Transform fx, Vector3 point, float radius, float scale, float shake)
        {
            SoulFx.Anim(fx, SoulFxArt.Pillar(SoulFxPalette.Holy), point, radius * 1.5f * scale, 20, SoulFx.Air, null, true);
            SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Holy), point + Vector3.up * .5f, radius * 2.4f * scale, 24, SoulFx.High, null, true);
            SoulFx.Anim(fx, SoulFxArt.Sigil(SoulFxPalette.Holy), point, radius * 2.2f, 22, SoulFx.Ground);
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Holy), point, radius * 2.2f * scale, 22, SoulFx.Air, new Color(1, .95f, .85f, .9f), true);
            SoulBossHitFx.Scorch(fx, point, radius * 2.2f * scale, SoulFxPalette.Holy);
            SoulFx.Particles(fx, SoulFxArt.Ember, point, Mathf.RoundToInt(22 * scale), 5, Color.white, Ash, .8f, -2, .14f);
            SoulFx.Particles(fx, SoulFxArt.Rock, point, Mathf.RoundToInt(10 * scale), 4, new Color(.95f, .85f, .65f), Ash, .55f, 6, .13f,
                90, 150, .2f, SoulFx.Air, false, spin: true);
            CameraShaker.Impulse(shake, point);
        }

        // 봉인팔 삼연격, first two blows: a wide gold slash with a white edge, a hit flash where it ends, dust thrown its way
        static void Swipe(Transform fx, Vector3 point, Vector3 way, float length, float width, float tilt)
        {
            float rotation = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            Vector3 centre = point + way * length * .5f;
            SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Holy), centre, length * 1.1f, 30, SoulFx.Air, null, true, angle: rotation + tilt, height: width * 1.5f);
            SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Holy), centre, length * .9f, 30, SoulFx.High, Color.white, true, angle: rotation + tilt, height: width * .6f);
            SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Holy), point + way * length * .8f, width * 1.2f, 26, SoulFx.High, null, true);
            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), centre, width * 1.4f, 14, SoulFx.Air, Dust);
            SoulFx.Particles(fx, SoulFxArt.Ember, centre, 14, 5, Color.white, Gold, .35f, 0, .12f, rotation, 70);
            CameraShaker.Impulse(.25f, centre);
        }

        // 성환 교차절단: each cut is a blade of light (glow, edge, core) that burns a glowing scar along its line; when the
        // second lands the X flashes where the two cross and the screen shakes hard.
        static void Cut(Transform fx, Vector3 point, Vector3 way, float length, float width, bool second)
        {
            float rotation = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            Vector3 centre = point + way * length * .5f;
            var frames = SoulFxArt.Beam(SoulFxPalette.Holy);
            SoulFx.Anim(fx, frames, point, length, 30, SoulFx.Air, new Color(1, .75f, .35f, .5f), true, angle: rotation, height: width * 1.3f);
            SoulFx.Anim(fx, frames, point, length, 30, SoulFx.Air, null, true, angle: rotation, height: width * .65f);
            SoulFx.Anim(fx, frames, point, length, 30, SoulFx.High, Color.white, true, angle: rotation, height: width * .22f);
            SoulFx.Anim(fx, SoulFxArt.Fissure(SoulFxPalette.Holy), point, length, 18, SoulFx.Ground, null, true, angle: rotation, height: width * .8f);
            for (float along = 1; along < length; along += 1.8f)
                SoulFx.Particles(fx, SoulFxArt.Ember, point + way * along, 4, 3, Color.white, Gold, .4f, -1, .1f);
            if (!second) { CameraShaker.Impulse(.3f, centre); return; }
            SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Holy), centre, width * 2.6f, 22, SoulFx.High, null, true);
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Holy), centre, width * 2.2f, 22, SoulFx.High, new Color(1, 1, 1, .9f), true);
            SoulBossHitFx.Scorch(fx, centre, width * 2, SoulFxPalette.Holy);
            SoulFx.Particles(fx, SoulFxArt.Spark, centre, 18, 6, Color.white, Gold, .45f, 0, .12f);
            CameraShaker.Impulse(.55f, centre);
        }
    }
}
