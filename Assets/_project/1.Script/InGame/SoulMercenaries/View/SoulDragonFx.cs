using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Abyss Dragon")]
    public sealed class SoulDragonFx : SoulBossEffects
    {
        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            string id = evt.Started.SoulId;
            if (id == "boss_dragon_cataclysm") SoulDragonCataclysmFx.Spawn(fx, actor);
            if (id == "boss_dragon_breath" || id == "boss_dragon_sweep" || id == "boss_dragon_sky_bomb" || id == "boss_dragon_sky_flame")
                SoulDragonCastFx.Spawn(fx, actor);
            // fire gathers in the throat before it breathes or spits; the floor shakes under its weight before it strikes
            // (the sky flame swells in its mouth over each pass instead: SoulDragonCastFx - the takeoff frames carry no mouth)
            var fire = new Color(1, .55f, .2f);
            switch (id)
            {
                case "boss_dragon_breath": case "boss_dragon_sweep": case "boss_dragon_pools":
                    SoulBossChargeFx.Gather(fx, actor, "mouth", fire, SoulFxArt.Ember); break;
                case "boss_dragon_meteors": case "boss_dragon_cataclysm":
                    SoulBossChargeFx.Gather(fx, actor, null, fire, SoulFxArt.Ember);
                    SoulBossChargeFx.Rumble(fx, actor, Rubble);
                    break;
                case "boss_dragon_hammer": case "boss_dragon_leap": case "boss_dragon_charge": case "boss_dragon_tail": case "boss_dragon_claw":
                    SoulBossChargeFx.Rumble(fx, actor, Rubble); break;
            }
        }

        static readonly Color Rubble = new Color(.6f, .43f, .3f);
        static readonly Color Ember = new Color(1, .85f, .3f), Char = new Color(.75f, .2f, .05f);

        static bool Fiery(string id) => id is "boss_dragon_pools" or "boss_dragon_breath" or "boss_dragon_sweep" or "boss_dragon_sky_flame"
            or "boss_dragon_sky_bomb" or "boss_dragon_meteors" or "boss_dragon_cataclysm";

        public override bool PlayLift(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            Vector3 point = SoulWorldView.ToWorld(actor.Unit.Position);
            for (int side = -1; side <= 1; side += 2)
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + Vector3.right * side, 2.8f, 20, SoulFx.Air,
                    new Color(.65f, .55f, .45f, .55f));
            CameraShaker.Impulse(.18f, point);
            return true;
        }

        public override bool PlayLanding(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            GroundStrike(fx, SoulWorldView.ToWorld(actor.Unit.Position), evt.Amount);
            return true;
        }

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Skill == null) return false;
            if (evt.Phase == SoulFxPhase.Approach && evt.Skill.SoulId == "boss_dragon_meteors") { Approach(fx, evt, actor); return true; }
            if (evt.Phase == SoulFxPhase.Victim && evt.Skill.SoulId.StartsWith("boss_dragon_") && evt.Skill.SoulId != "boss_dragon_pools") // (the pools burn every tick: left plain)
            {
                // every body struck: a burst of fire or a heavy blow, chips or embers, a jolt
                string id = evt.Skill.SoulId;
                bool fiery = Fiery(id);
                bool heavy = !(id is "boss_dragon_breath" or "boss_dragon_sweep" or "boss_dragon_sky_flame" or "boss_dragon_pools");
                SoulBossHitFx.Victim(fx, target != null ? target.BodyPosition : SoulWorldView.ToWorld(evt.Point),
                    fiery ? SoulFxPalette.Fire : SoulFxPalette.Stone, fiery ? SoulFxArt.Ember : SoulFxArt.Rock,
                    fiery ? Ember : Rubble, fiery ? Char : Rubble * .4f, heavy, fiery);
                return true;
            }
            return evt.Phase == SoulFxPhase.Land && Land(fx, evt.Skill, evt, actor);
        }

        static void Approach(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            if (actor == null || !(actor.Unit is SoulMonster boss) || boss.BossCast == null) return;
            var cast = boss.BossCast;
            float due = cast.WindUp + evt.BossPulse * cast.Action.PulseInterval;
            if (cast.Elapsed >= due) return;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            SoulDragonFireball.Spawn(fx, actor, point + new Vector3(-2.5f, 9), point, due - cast.Action.ApproachLead, due, 1.4f, 0);
        }
        static bool Land(Transform fx, SoulActiveSkillData skill, SoulCombatEvent evt, SoulUnitView actor)
        {
            Vector3 ground = SoulWorldView.ToWorld(evt.Point);
            Vector3 way = new Vector3(evt.Direction.x, -evt.Direction.y);
            if (skill.SoulId == "boss_dragon_pools")
            {
                SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), ground + Vector3.up * .35f, evt.Amount * 1.3f, 24, SoulFx.Air);
                SoulBossHitFx.Ring(fx, ground, evt.Amount * .6f, new Color(1, .65f, .3f, .8f));
                SoulBossHitFx.Scorch(fx, ground, evt.Amount * 1.4f, SoulFxPalette.Fire, 1.4f);
                SoulFx.Particles(fx, SoulFxArt.Ember, ground, 18, 4, Color.yellow, Color.red, .7f, -1.5f, .13f);
                CameraShaker.Impulse(.2f, ground);
                return true;
            }
            if (skill.SoulId == "boss_dragon_hammer" || skill.SoulId == "boss_dragon_leap")
            {
                GroundStrike(fx, ground, evt.Amount);
                return true;
            }
            if (skill.SoulId == "boss_dragon_charge")
            {
                Vector3 at = actor != null ? SoulWorldView.ToWorld(actor.Unit.Position) : ground;
                float heading = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), at, evt.AreaWidth, 20, SoulFx.Air,
                    new Color(.65f, .55f, .45f, .65f));
                SoulFx.Anim(fx, SoulFxArt.Gust(SoulFxPalette.Smoke), at + way.normalized * 1.5f, evt.AreaWidth * 1.2f, 22, SoulFx.Air,
                    new Color(.8f, .7f, .55f, .7f), angle: heading);
                SoulBossFx.GroundImpact(fx, at, evt.AreaWidth * .6f, Rubble, 1.1f);
                SoulFx.Particles(fx, SoulFxArt.Rock, at, 16, 5, new Color(.55f, .4f, .3f), new Color(.2f, .15f, .12f),
                    .5f, 5, .14f, heading, 100, glow: false, spin: true);
                CameraShaker.Impulse(.42f, at);
                return true;
            }
            if (skill.SoulId == "boss_dragon_gust")
            {
                float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                for (int i = -1; i <= 1; i++)
                    SoulFx.Anim(fx, SoulFxArt.Gust(SoulFxPalette.Wind), ground + way * evt.Amount * .45f + Vector3.up * i,
                        evt.Amount * .9f, 20, SoulFx.Air, new Color(.85f, .9f, 1, .55f), angle: angle + i * 25);
                SoulFx.Particles(fx, SoulFxArt.Mote, ground, 16, 7, new Color(.85f, .85f, .75f),
                    new Color(.5f, .5f, .45f), .45f, 0, .1f, angle, evt.AreaWidth, glow: false);
                return true;
            }
            if (skill.SoulId == "boss_dragon_bite" || skill.SoulId == "boss_dragon_claw" || skill.SoulId == "boss_dragon_tail")
            {
                float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                Vector3 contact = ground + way * evt.Amount * .55f;
                if (skill.SoulId == "boss_dragon_bite")
                    SoulFx.Anim(fx, SoulFxArt.Bite(SoulFxPalette.Beast), contact + Vector3.up * .5f, 2.8f, 36, SoulFx.Air, angle: angle);
                else if (skill.SoulId == "boss_dragon_claw")
                {
                    SoulFx.Anim(fx, SoulFxArt.Claw(SoulFxPalette.Beast), contact, evt.Amount * .8f, 32, SoulFx.Air, angle: angle + 126);
                    SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Stone), contact, 3, 24, SoulFx.Ground);
                }
                else
                    for (int i = -1; i <= 1; i++)
                        SoulFx.Anim(fx, SoulFxArt.Wave(SoulFxPalette.Beast), ground + way * evt.Amount * .2f,
                            evt.Amount * 1.4f, 24, SoulFx.Air, new Color(1, .9f, .7f, .55f), angle: angle + i * 50);
                if (skill.SoulId != "boss_dragon_bite")
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), contact, 2.5f, 22, SoulFx.Air,
                        new Color(.7f, .6f, .45f, .5f));
                // the blow lands with a flash and grit thrown its way
                SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Stone), contact + Vector3.up * .4f, 2.4f, 26, SoulFx.High, new Color(1, .9f, .75f), true);
                SoulFx.Particles(fx, SoulFxArt.Rock, contact, 10, 5, Rubble, Rubble * .4f, .45f, 6, .13f, angle, 80, glow: false, spin: true);
                if (skill.SoulId == "boss_dragon_claw") SoulBossHitFx.Scorch(fx, contact, 3, SoulFxPalette.Stone, .8f);
                CameraShaker.Impulse(skill.SoulId == "boss_dragon_tail" ? .35f : .28f, contact);
                return true;
            }
            if ((skill.SoulId == "boss_dragon_breath" || skill.SoulId == "boss_dragon_sweep") && actor != null)
            {
                SoulDragonCastFx.Spawn(fx, actor);
                return true;
            }
            if (skill.SoulId == "boss_dragon_cataclysm")
            {
                if (actor != null) SoulDragonCataclysmFx.Spawn(fx, actor);
                return true;
            }
            if (skill.SoulId == "boss_dragon_meteors")
            {
                // a meteor: a column of fire where it strikes, the blast, a burnt crack, embers rising
                Vector3 impact = SoulWorldView.ToWorld(evt.Point);
                SoulFx.Anim(fx, SoulFxArt.Pillar(SoulFxPalette.Fire), impact, evt.Amount * 1.4f, 20, SoulFx.Air, null, true);
                SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), impact, evt.Amount * 2.2f, 24, SoulFx.Air);
                SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Fire), impact + Vector3.up * .4f, evt.Amount * 2, 24, SoulFx.High, null, true);
                GroundStrike(fx, impact, evt.Amount);
                SoulBossHitFx.Scorch(fx, impact, evt.Amount * 2.2f, SoulFxPalette.Fire, 1.6f);
                SoulFx.Particles(fx, SoulFxArt.Ember, impact, 20, 5, Color.yellow, Color.red, .8f, -2, .14f);
                return true;
            }
            if (skill.SoulId != "boss_dragon_sky_flame" && skill.SoulId != "boss_dragon_sky_bomb") return false;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            if (skill.SoulId == "boss_dragon_sky_flame")
            {
                // the fireballs it poured on the way across have landed (SoulDragonCastFx): the strip is left scorched and
                // burning low - flames lying on the ground, not columns rising out of it
                Vector3 side = new Vector3(-way.y, way.x);
                // the whole strip glows as the warning did, so the fire fills exactly what was marked
                SoulFx.Anim(fx, new[] { SoulSprites.Pixel }, point, evt.Amount, 8, SoulFx.Ground,
                    new Color(1, .25f, .03f, .28f), false, false, 0, .7f, null, evt.AreaWidth);
                for (int row = -1; row <= 1; row++)
                    for (int i = 0; i < 9; i++)
                    {
                        Vector3 spot = point + way * (((i + .5f) / 9 - .5f) * evt.Amount) + side * (row * evt.AreaWidth * .33f)
                            + new Vector3(Random.Range(-.6f, .6f), Random.Range(-.4f, .4f));
                        SoulBossHitFx.Scorch(fx, spot, 3.6f, SoulFxPalette.Fire, 1.6f);
                        SoulFx.Anim(fx, SoulFxArt.Flame(SoulFxPalette.Fire), spot, 1.6f + i % 3 * .2f, 14, SoulFx.Air,
                            new Color(1, .85f, .65f, .75f), loop: .5f, height: .9f + (i + row + 2) % 3 * .2f);
                    }
                SoulFx.Particles(fx, SoulFxArt.Ember, point, 40, 4, Color.yellow, Color.red, .9f, -1.2f, .13f, 90, 360);
            }
            else
            {
                SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), point, evt.Amount * 2.2f, 20, SoulFx.Air);
                SoulFx.Anim(fx, SoulFxArt.Rays(SoulFxPalette.Fire), point + Vector3.up * .4f, evt.Amount * 1.8f, 24, SoulFx.High, null, true);
                SoulBossHitFx.Ring(fx, point, evt.Amount, new Color(1, .65f, .3f, .85f));
                SoulBossHitFx.Scorch(fx, point, evt.Amount * 2.2f, SoulFxPalette.Fire, 1.4f);
                SoulFx.Particles(fx, SoulFxArt.Ember, point, 26, 5, Color.yellow, Color.red, .8f, 2, .16f);
            }
            CameraShaker.Impulse(skill.SoulId == "boss_dragon_sky_bomb" ? .38f : .25f, point);
            return true;
        }

        static void GroundStrike(Transform fx, Vector3 point, float radius)
        {
            SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Stone), point, radius * 2, 18, SoulFx.Ground);
            SoulFx.Anim(fx, SoulFxArt.Impact(SoulFxPalette.Stone), point, radius * 1.4f, 28, SoulFx.Air,
                new Color(1, .85f, .65f, .7f));
            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point, radius * 1.6f, 18, SoulFx.Air,
                new Color(.7f, .6f, .5f, .7f));
            SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .2f, 20, 5, new Color(.6f, .43f, .3f),
                new Color(.2f, .15f, .13f), .65f, 6, .2f, 90, 150, order: SoulFx.Air, glow: false, spin: true);
            // a shock ring over the floor and the crack held a moment, so the weight of the landing stays visible
            SoulBossHitFx.Ring(fx, point, radius, new Color(.95f, .8f, .6f, .8f), .3f);
            SoulBossHitFx.Scorch(fx, point, radius * 2.2f, SoulFxPalette.Stone, 1.4f);
            CameraShaker.Impulse(.6f, point);
        }
    }
}
