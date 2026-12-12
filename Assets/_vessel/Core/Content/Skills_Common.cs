using Vessel.Core.Skills;
using static Vessel.Core.Content.SkillBuilder;

namespace Vessel.Core.Content
{
    /// <summary>공통 스킬 3개 (기획서 4.4 표 그대로). 피해·재사용 수치는 (정함).</summary>
    public static class Skills_Common
    {
        public static SkillDef ThrowingKnife()
        {
            var d = Def("throwing_knife", "투척 단검", "pattern:ThrowingKnife", "ATK_Archer", "", false, false, new[] { "projectile", "steel" }, new[]
            {
                "이동 방향으로 단검 1개", "2개",
                "A 칼부채: 5개 부채꼴", "B 회귀 단검: 2개가 갔다가 손으로 돌아옴",
                "A: 7개", "B: 3개, 돌아올 때 굵어짐",
                "A: 전방위 12개 한 번에", "B: 몸 주위를 한 바퀴 돌고 돌아옴",
            });
            var l1 = L1(p => { p.Emit = Emit.MoveDir; p.Count = 1; p.Damage = 9f; p.Cooldown = 1.5f; p.Range = 8f; p.Speed = 13f; p.Size = 0.2f; p.Pierce = 0; p.Knockback = 0.2f; p.FxKey = "knife"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Count = 2; p.SpreadDeg = 15f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Count = 5; p.SpreadDeg = 60f; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 7; p.SpreadDeg = 80f; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.Emit = Emit.Radial; p.Count = 12; p.SpreadDeg = 0f; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Returns = true; p.Pierce = -1; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.Count = 3; p.SpreadDeg = 25f; p.ReturnGrow = 1.6f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.OrbitBeforeReturn = true; });
            return d;
        }

        public static SkillDef PowderTrap()
        {
            var d = Def("powder_trap", "화약 덫", "skill:powder_trap", "SKILL_Shockwave", "", false, false, new[] { "area", "fire" }, new[]
            {
                "발밑에 덫 1개, 밟으면 폭발(반경 1.5칸)", "덫 2개(걸은 길에 차례로)",
                "A 지뢰밭: 한 번에 4개 흩뿌림", "B 큰 통: 1개, 반경 3칸, 불 장판 3초",
                "A: 6개", "B: 폭발이 옆 통을 연쇄로 터뜨림",
                "A: 터진 자리에 작은 덫 2개 다시 생김", "B: 적을 끌어당긴 뒤 폭발",
            });
            var l1 = L1(p => { p.Emit = Emit.TrailDrop; p.Count = 1; p.Radius = 1.5f; p.Damage = 30f; p.Cooldown = 3f; p.TrapLife = 10f; p.Knockback = 0.6f; p.FxKey = "trap"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.BurstCount = 2; p.BurstGap = 0.5f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.BurstCount = 1; p.Count = 4; p.ScatterRadius = 2.5f; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 6; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.RespawnTraps = 2; });
            d.L3B = Next(l1, d.L2, 3, p => { p.BurstCount = 1; p.Count = 1; p.Radius = 3f; p.LingerSeconds = 3f; p.LingerRadius = 3f; p.LingerDps = 8f; p.FxKey = "barrel"; }, 1.5f);
            d.L4B = Next(l1, d.L3B, 4, p => { p.ChainRadius = 5f; }, 1.5f);
            d.L5B = Next(l1, d.L4B, 5, p => { p.PullBeforeBlast = true; }, 1.5f);
            return d;
        }

        public static SkillDef LeapShockwave()
        {
            var d = Def("leap_shockwave", "도약 충격파", "skill:leap_shockwave", "SKILL_LeapStrike", "", false, true, new[] { "movement", "area" }, new[]
            {
                "분신이 적 밀집 지점으로 뛰어 착지, 고리 충격파 반경 2칸", "반경 3칸, 밀쳐 냄",
                "A 연속 도약: 분신이 3번 튀며 착지마다 충격", "B 지진: 1번, 반경 4.5칸, 금 간 땅 2초",
                "A: 5번", "B: 금에서 돌기둥이 솟음",
                "A: 마지막 착지에 분신 2개 추가", "B: 금이 바깥으로 한 번 더 퍼짐",
            });
            var l1 = L1(p => { p.Emit = Emit.CloneLeap; p.Radius = 2f; p.Damage = 30f; p.Cooldown = 6f; p.Range = 10f; p.Knockback = 0.5f; p.FxKey = "leap"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Radius = 3f; p.Knockback = 1.5f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Repeats = 2; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Repeats = 4; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.ExtraClonesOnLast = 2; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Radius = 4.5f; p.CrackSeconds = 2f; p.LingerDps = 6f; p.ScreenShake = 0.3f; }, 1.3f);
            d.L4B = Next(l1, d.L3B, 4, p => { p.CrackSpikes = 4; }, 1.3f);
            d.L5B = Next(l1, d.L4B, 5, p => { p.ExpandTo = 7f; }, 1.3f);
            return d;
        }
    }
}
