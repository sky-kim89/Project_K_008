using Vessel.Core.Skills;
using static Vessel.Core.Content.SkillBuilder;

namespace Vessel.Core.Content
{
    /// <summary>화염마법사 스킬 3개 (기획서 4.4 표 그대로). 피해·재사용 수치는 (정함).</summary>
    public static class Skills_Fire
    {
        public static SkillDef FireBolt()
        {
            var d = Def("fire_bolt", "화염탄", "skill:fire_bolt", "ATK_Mage", "fire_mage", true, false, new[] { "projectile", "fire" }, new[]
            {
                "불덩이 1개, 맞으면 작은 폭발(반경 1칸)", "폭발 반경 1.6칸",
                "A 연탄: 2개가 연달아, 서로 다른 적", "B 유도 화구: 큰 불덩이가 느리게 따라가며 지나는 적을 태움",
                "A: 3개 연달아", "B: 화구 뒤에 불길 꼬리",
                "A: 폭발에서 불똥 3개가 튀어 번짐", "B: 화구가 터질 때 반경 3칸 대폭발",
            });
            var l1 = L1(p => { p.Emit = Emit.Nearest; p.Count = 1; p.Damage = 12f; p.Cooldown = 1.1f; p.Range = 10f; p.Speed = 10f; p.Size = 0.3f; p.Pierce = 0; p.Radius = 1.0f; p.Knockback = 0.3f; p.FxKey = "fire_bolt"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Radius = 1.6f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.BurstCount = 2; p.BurstGap = 0.15f; p.DistinctTargets = true; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.BurstCount = 3; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.SplitCount = 3; p.SplitDamageShare = 0.4f; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Homing = true; p.Size = 0.6f; p.Speed = 5.5f; p.Pierce = -1; p.Range = 12f; p.ExplodeAtEnd = true; p.FxKey = "fire_orb"; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.TrailInterval = 0.15f; p.LingerSeconds = 1.5f; p.LingerRadius = 0.7f; p.LingerDps = 10f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.Radius = 3.0f; p.ScreenShake = 0.3f; });
            return d;
        }

        public static SkillDef FlameCloak()
        {
            var d = Def("flame_cloak", "불꽃 두르기", "skill:flame_cloak", "SKILL_Flame", "fire_mage", false, false, new[] { "area", "fire" }, new[]
            {
                "몸 주위 불 고리(반경 1.5칸), 닿는 적 지속 피해", "반경 2.2칸",
                "A 불씨 궤도: 불구슬 3개가 넓게 돎", "B 맥동: 고리가 2초마다 바깥으로 퍼짐",
                "A: 구슬 5개", "B: 퍼진 자리에 불 장판 2초",
                "A: 구슬이 적에 닿으면 떨어져 터지고 다시 생김", "B: 맥동 2겹",
            });
            var l1 = L1(p => { p.Emit = Emit.FollowArea; p.Persistent = true; p.Radius = 1.5f; p.Damage = 10f; p.Cooldown = 1.0f; p.FxKey = "flame_ring"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Radius = 2.2f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Emit = Emit.Orbit; p.Persistent = false; p.Radius = 0f; p.OrbitCount = 3; p.OrbitRadius = 2.6f; p.Size = 0.4f; p.OrbitSpeedDeg = 200f; p.RehitInterval = 0.5f; p.FxKey = "flame_orb"; }, 1.2f);
            d.L4A = Next(l1, d.L3A, 4, p => { p.OrbitCount = 5; }, 1.2f);
            d.L5A = Next(l1, d.L4A, 5, p => { p.OrbitDetach = true; p.Radius = 1.2f; }, 1.6f);
            d.L3B = Next(l1, d.L2, 3, p => { p.PulseRadius = 4.0f; p.PulseCount = 1; p.Cooldown = 2.0f; p.Knockback = 0.4f; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.LingerSeconds = 2f; p.LingerDps = 6f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.PulseCount = 2; });
            return d;
        }

        public static SkillDef Meteor()
        {
            var d = Def("meteor", "메테오", "skill:meteor", "SKILL_Meteor", "fire_mage", false, false, new[] { "area", "fire" }, new[]
            {
                "운석 1개, 그림자 예고 후 착탄(반경 1.5칸)", "반경 2.2칸 + 그을린 자국",
                "A 운석우: 작은 운석 3개가 연달아", "B 거성: 1개, 반경 3.5칸, 화면 흔들림",
                "A: 5개", "B: 착탄 자리에 불 장판 4초",
                "A: 7개 + 착탄점마다 불똥 4방향", "B: 같은 자리에 여진 2번 + 장판 확대",
            });
            var l1 = L1(p => { p.Emit = Emit.DensestArea; p.Count = 1; p.Radius = 1.5f; p.Delay = 0.8f; p.Damage = 40f; p.Cooldown = 6f; p.Range = 11f; p.Knockback = 0.8f; p.FxKey = "meteor"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Radius = 2.2f; p.LingerSeconds = 1.5f; p.LingerRadius = 2.2f; p.LingerDps = 3f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Count = 3; p.BurstGap = 0.25f; p.Radius = 1.5f; p.LingerRadius = 1.5f; }, 0.6f);
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 5; }, 0.6f);
            d.L5A = Next(l1, d.L4A, 5, p => { p.Count = 7; p.SplitCount = 4; p.SplitDamageShare = 0.3f; }, 0.6f);
            d.L3B = Next(l1, d.L2, 3, p => { p.Count = 1; p.Radius = 3.5f; p.Delay = 1.0f; p.ScreenShake = 0.5f; p.LingerRadius = 3.5f; }, 1.4f);
            d.L4B = Next(l1, d.L3B, 4, p => { p.LingerSeconds = 4f; p.LingerRadius = 3.5f; p.LingerDps = 10f; }, 1.4f);
            d.L5B = Next(l1, d.L4B, 5, p => { p.Repeats = 2; p.RepeatGap = 0.6f; p.LingerRadius = 4.5f; }, 1.4f);
            return d;
        }
    }
}
