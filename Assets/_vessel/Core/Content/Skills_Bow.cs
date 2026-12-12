using Vessel.Core.Skills;
using static Vessel.Core.Content.SkillBuilder;

namespace Vessel.Core.Content
{
    /// <summary>궁수 스킬 3개 (기획서 4.4 표 그대로). 피해·재사용 수치는 (정함).</summary>
    public static class Skills_Bow
    {
        public static SkillDef QuickShot()
        {
            var d = Def("quick_shot", "속사", "skill:quick_shot", "ATK_Archer", "archer", true, false, new[] { "projectile", "arrow" }, new[]
            {
                "가장 가까운 적에게 화살 1발", "2발 연사",
                "A 부채 사격: 3발이 부채꼴로", "B 연발: 한 줄로 4발, 빠르게",
                "A: 5발", "B: 6발 + 뒤로 갈수록 화살이 굵어짐",
                "A: 7발 + 뒤쪽으로도 3발", "B: 마지막 발이 적 사이를 3번 튐",
            });
            // M6: 피해 10 → 14. M7b: 재사용 1.0 → 0.8초 — 적이 두 방이 되면서 한 발씩 쏘는 궁수만 초반에 크게 밀려서
            var l1 = L1(p => { p.Emit = Emit.Nearest; p.Count = 1; p.Damage = 14f; p.Cooldown = 0.8f; p.Range = 10f; p.Speed = 14f; p.Size = 0.2f; p.Pierce = 0; p.Knockback = 0.2f; p.FxKey = "arrow"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.BurstCount = 2; p.BurstGap = 0.12f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Emit = Emit.Fan; p.Count = 3; p.SpreadDeg = 30f; p.BurstCount = 1; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 5; p.SpreadDeg = 50f; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.Count = 7; p.SpreadDeg = 70f; p.BackCount = 3; p.BackSpreadDeg = 40f; });
            d.L3B = Next(l1, d.L2, 3, p => { p.BurstCount = 4; p.BurstGap = 0.07f; p.Speed = 18f; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.BurstCount = 6; p.BurstGrow = 0.15f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.LastBounce = 3; });
            return d;
        }

        public static SkillDef PiercingShot()
        {
            var d = Def("piercing_shot", "관통 사격", "skill:piercing_shot", "SKILL_PiercingDash", "archer", false, false, new[] { "projectile", "arrow" }, new[]
            {
                "굵은 화살 1발이 일직선 관통", "줄기 폭 +50%",
                "A 쌍줄기: 평행 2발", "B 꿰는 화살: 관통한 적을 끝까지 밀고 감",
                "A: 3발", "B: 끝점에서 작은 폭발",
                "A: 지나간 줄기가 1초 남아 닿으면 피해", "B: 벽·기둥에서 1회 튕김",
            });
            var l1 = L1(p => { p.Emit = Emit.Nearest; p.Count = 1; p.Damage = 25f; p.Cooldown = 3f; p.Range = 14f; p.Speed = 22f; p.Size = 0.35f; p.Pierce = -1; p.Knockback = 0.2f; p.FxKey = "pierce"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Size = 0.52f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Count = 2; p.ParallelGap = 0.8f; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 3; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.TrailInterval = 0.06f; p.LingerSeconds = 1.0f; p.LingerRadius = 0.5f; p.LingerDps = 12f; });
            d.L3B = Next(l1, d.L2, 3, p => { p.PushAlong = true; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.Radius = 1.8f; p.ExplodeAtEnd = true; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.WallBounce = 1; });
            return d;
        }

        public static SkillDef ArrowRain()
        {
            var d = Def("arrow_rain", "화살비", "skill:arrow_rain", "SKILL_ArrowRain", "archer", false, false, new[] { "area", "arrow" }, new[]
            {
                "적이 몰린 곳에 원 1곳(반경 2칸), 1초간 쏟아짐", "반경 3칸",
                "A 흩뿌리기: 원 3곳 동시에", "B 따르는 비: 원 1곳이 나를 따라다님, 4초",
                "A: 5곳", "B: 반경 4칸, 안의 적 느려짐",
                "A: 원끼리 겹치면 그 자리 폭발", "B: 비가 멈추지 않음(상시)",
            });
            var l1 = L1(p => { p.Emit = Emit.DensestArea; p.Count = 1; p.Radius = 2f; p.Duration = 1f; p.Damage = 20f; p.Cooldown = 6f; p.Range = 11f; p.FxKey = "arrow_rain"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Radius = 3f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Count = 3; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 5; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.OverlapBlast = true; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Emit = Emit.FollowArea; p.Radius = 3f; p.Duration = 4f; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.Radius = 4f; p.SlowShare = 0.4f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.Persistent = true; p.Cooldown = 1f; }, 0.8f);
            return d;
        }
    }
}
