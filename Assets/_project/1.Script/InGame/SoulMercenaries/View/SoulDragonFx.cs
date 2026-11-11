using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Abyss Dragon")]
    public sealed class SoulDragonFx : SoulBossEffects
    {
        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Skill == null) return false;
            if (evt.Phase == SoulFxPhase.Approach && evt.Skill.SoulId == "boss_dragon_meteors") { Approach(fx, evt.Skill, evt); return true; }
            return evt.Phase == SoulFxPhase.Land && Land(fx, evt.Skill, evt, actor);
        }

        static void Approach(Transform fx, SoulActiveSkillData skill, SoulCombatEvent evt)
        {
            if (skill.SoulId != "boss_dragon_meteors") return;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            SoulFxFall.Spawn(fx, point + new Vector3(-1.1f, 3.35f), point, 1.9f, SoulFxPalette.Fire, null);
        }
        static bool Land(Transform fx, SoulActiveSkillData skill, SoulCombatEvent evt, SoulUnitView actor)
        {
            if ((skill.SoulId == "boss_dragon_breath" || skill.SoulId == "boss_dragon_sweep") && actor != null)
            {
                actor.SyncBossPose();
                float angle = evt.AreaWidth > 0 ? evt.AreaWidth : skill.SoulId.EndsWith("sweep") ? 55 : 85;
                Vector3 origin = SoulWorldView.ToWorld(evt.Point);
                var flame = SoulFx.Anim(fx, SoulFxArt.ConeFlow(SoulFxPalette.Fire), actor.MouthPosition, evt.Amount, 24, SoulFx.Air);
                flame.gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, origin, evt.Direction, evt.Amount, angle);
                return true;
            }
            if (skill.SoulId == "boss_dragon_cataclysm")
            {
                Vector3 origin = SoulWorldView.ToWorld(evt.Point);
                float outer = Mathf.Max(.1f, evt.Amount);
                SoulFx.Anim(fx, new[] { SoulSprites.Annulus(evt.AreaWidth / outer) }, origin, outer * 2,
                    4, SoulFx.Ground, new Color(1f, .3f, .07f, .7f), false, false, 0, .4f);
                return true;
            }
            if (skill.SoulId == "boss_dragon_meteors")
            {
                Vector3 impact = SoulWorldView.ToWorld(evt.Point);
                SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), impact, evt.Amount * 2, 24, SoulFx.Air);
                SoulBossFx.GroundBurst(fx, impact, evt.Amount, true);
                return true;
            }
            if (skill.SoulId != "boss_dragon_sky_flame" && skill.SoulId != "boss_dragon_sky_bomb") return false;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            if (actor != null)
            {
                actor.SyncBossPose();
                Vector3 mouth = actor.MouthPosition;
                Vector3 gap = point - mouth;
                var breath = SoulFx.Anim(fx, SoulFxArt.Beam(SoulFxPalette.Fire), mouth, gap.magnitude, 24, SoulFx.Air,
                    new Color(1, .65f, .35f, .8f), true, false, Mathf.Atan2(gap.y, gap.x) * Mathf.Rad2Deg, 0, null, .9f);
                breath.gameObject.AddComponent<SoulBossMouthLink>().Setup(actor, point);
            }
            if (skill.SoulId == "boss_dragon_sky_flame")
            {
                // Match the warning rectangle exactly: this flame layer has no perspective squash.
                SoulFx.Anim(fx, new[] { SoulSprites.Pixel }, point, evt.Amount, 8, SoulFx.Ground,
                    new Color(1, .15f, .015f, .22f), false, false, 0, .55f, null, skill.Width);
                for (int i = -4; i <= 4; i++)
                {
                    Vector3 spot = point + Vector3.right * (i * evt.Amount / 9);
                    SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), spot, skill.Width, 20, SoulFx.Air,
                        new Color(1, .8f, .6f, .85f));
                    SoulFx.Particles(fx, SoulFxArt.Ember, spot, 8, 3, Color.yellow, Color.red, .7f, -1, .14f);
                }
            }
            else
            {
                SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), point, evt.Amount * 2, 20, SoulFx.Air);
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Fire), point, evt.Amount * 2, 18, SoulFx.Ground);
                SoulFx.Particles(fx, SoulFxArt.Ember, point, 22, 5, Color.yellow, Color.red, .8f, 2, .16f);
            }
            CameraShaker.Impulse(.25f, point);
            return true;
        }
    }
}
