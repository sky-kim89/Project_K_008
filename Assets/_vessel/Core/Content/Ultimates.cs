using Vessel.Core.Skills;
using static Vessel.Core.Content.SkillBuilder;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 직업 필살기 3개 (단계 없음, Lv.20 카드 보장, InputFrame.Ultimate 또는 자동 발동).
    /// 기획서에 모양이 없어 (정함): 직업 기본 스킬의 큰 판. 재사용 45초.
    /// </summary>
    public static class Ultimates
    {
        static SkillDef Ult(string id, string name, string icon, string sfx, string job, string text, SkillParams p)
        {
            var d = Def(id, name, icon, sfx, job, false, false, new[] { "ultimate" }, new[] { text });
            d.IsUltimate = true;
            p.ColorTier = 2;
            d.L1 = d.L2 = d.L3A = d.L3B = d.L4A = d.L4B = d.L5A = d.L5B = p;
            return d;
        }

        public static SkillDef SwordStorm()
        {
            return Ult("sword_storm", "검의 폭풍", "skill:blade_storm", "SKILL_Bisect", "swordsman", "사방 12갈래 대검기, 전부 관통",
                L1(p => { p.Emit = Emit.Radial; p.Count = 12; p.Size = 0.9f; p.Pierce = -1; p.Speed = 9f; p.Range = 12f; p.Damage = 40f; p.Cooldown = Balance.UltimateCooldown; p.Knockback = 1f; p.ScreenShake = 0.6f; p.FxKey = "sword_wave"; }));
        }

        public static SkillDef SkyVolley()
        {
            return Ult("sky_volley", "하늘 화살비", "skill:arrow_rain", "SKILL_ArrowRain", "archer", "밀집 지점 6곳에 2초간 화살비",
                L1(p => { p.Emit = Emit.DensestArea; p.Count = 6; p.Radius = 3f; p.Duration = 2f; p.Damage = 30f; p.Range = 14f; p.Cooldown = Balance.UltimateCooldown; p.ScreenShake = 0.4f; p.FxKey = "arrow_rain"; }));
        }

        public static SkillDef GreatMeteor()
        {
            return Ult("great_meteor", "대운석", "skill:meteor", "SKILL_Meteor", "fire_mage", "반경 6칸 거대 운석 + 불 장판 4초",
                L1(p => { p.Emit = Emit.DensestArea; p.Count = 1; p.Radius = 6f; p.Delay = 1.2f; p.Damage = 150f; p.Range = 12f; p.Knockback = 2f; p.LingerSeconds = 4f; p.LingerRadius = 6f; p.LingerDps = 15f; p.Cooldown = Balance.UltimateCooldown; p.ScreenShake = 0.8f; p.FxKey = "meteor"; }));
        }
    }
}
