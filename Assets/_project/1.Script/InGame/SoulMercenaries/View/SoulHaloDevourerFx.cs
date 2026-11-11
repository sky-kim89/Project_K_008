using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Halo Devourer")]
    public sealed class SoulHaloDevourerFx : SoulBossEffects
    {
        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Skill == null) return false;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            string id = evt.Skill.SoulId;
            if (evt.Phase == SoulFxPhase.Link && (id == "boss_halo_deploy" || id == "boss_halo_resonance"))
            {
                if (actor != null) { actor.SyncBossPose(); SoulBossCommandFx.Spawn(fx, actor); }
                return true;
            }
            if (evt.Phase != SoulFxPhase.Land) return false;
            if ((id == "boss_halo_eye" || id == "boss_halo_resonance") && actor != null)
            {
                actor.SyncBossPose();
                Vector3 end = point + new Vector3(evt.Direction.x, -evt.Direction.y) * evt.Amount;
                var beam = SoulFx.Anim(fx, SoulFxArt.Beam(SoulFxPalette.Holy), actor.MouthPosition,
                    Vector3.Distance(actor.MouthPosition, end), 24, SoulFx.Air, null, true, height: evt.AreaWidth * .6f);
                beam.gameObject.AddComponent<SoulBossMouthLink>().Setup(actor, end);
                return true;
            }
            if (id == "boss_halo_wave")
            {
                SoulFx.Anim(fx, new[] { SoulSprites.Annulus(evt.AreaWidth / evt.Amount) }, point,
                    evt.Amount * 2, 5, SoulFx.Ground, new Color(1, .8f, .4f, .7f), loop: .25f);
                return true;
            }
            if (id == "boss_halo_deploy")
            {
                SoulFx.Anim(fx, SoulFxArt.Sigil(SoulFxPalette.Holy), point, evt.Amount * 2, 24, SoulFx.Ground);
                SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Holy), point, evt.Amount * 2, 26, SoulFx.Air);
                SoulFx.Particles(fx, SoulFxArt.Ember, point, 10, 3, Color.yellow, new Color(.45f, .3f, .65f), .45f, 2, .12f);
                CameraShaker.Impulse(.08f, point);
                return true;
            }
            if (id == "boss_halo_combo" && evt.BossPulse == 2)
            {
                if (actor != null) actor.SyncBossPose();
                SoulFx.Anim(fx, SoulFxArt.Sigil(SoulFxPalette.Holy), point, evt.Amount * 2, 26, SoulFx.Ground);
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Holy), point, evt.Amount * 2.2f, 24, SoulFx.Air);
                SoulFx.Particles(fx, SoulFxArt.Ember, point, 26, 6, Color.white, new Color(.6f, .4f, .15f), .65f, 4, .2f);
                CameraShaker.Impulse(.45f, point);
                return true;
            }
            if (id == "boss_halo_combo" || id == "boss_halo_cross")
            {
                if (actor != null) actor.SyncBossPose();
                float rotation = Mathf.Atan2(-evt.Direction.y, evt.Direction.x) * Mathf.Rad2Deg;
                Vector3 centre = point + new Vector3(evt.Direction.x, -evt.Direction.y) * evt.Amount * .5f;
                if (id == "boss_halo_cross")
                    SoulFx.Anim(fx, SoulFxArt.Beam(SoulFxPalette.Holy), point, evt.Amount, 30, SoulFx.Air,
                        glow: true, angle: rotation, height: evt.AreaWidth * .65f);
                else
                    SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Holy), centre, evt.Amount, 30, SoulFx.Air,
                        angle: rotation + (evt.BossPulse == 0 ? -25 : 25), height: evt.AreaWidth * 1.3f);
                SoulFx.Particles(fx, SoulFxArt.Ember, centre, 10, 4, Color.white, Color.yellow, .3f, 0, .12f);
                if (evt.BossPulse == 0 || id == "boss_halo_combo") CameraShaker.Impulse(id == "boss_halo_cross" ? .35f : .18f, centre);
                return true;
            }
            if (id != "boss_halo_seal" && id != "boss_halo_unbound") return false;
            SoulFx.Anim(fx, SoulFxArt.Sigil(SoulFxPalette.Holy), point, evt.Amount * 2, 20, SoulFx.Ground);
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Arcane), point, evt.Amount * 2, 20, SoulFx.Air,
                new Color(1, .85f, 1, .8f));
            return true;
        }
    }
}
