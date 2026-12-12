using Vessel.Core.Skills;
using static Vessel.Core.Content.SkillBuilder;

namespace Vessel.Core.Content
{
    /// <summary>검사 스킬 3개 (기획서 4.4 표 그대로). 피해·재사용 수치는 (정함).</summary>
    public static class Skills_Sword
    {
        public static SkillDef SwordWave()
        {
            var d = Def("sword_wave", "검기", "skill:sword_wave", "ATK_Knight", "swordsman", true, false, new[] { "projectile", "steel" }, new[]
            {
                "초승달 검기 1개가 앞으로 날아감, 첫 적에서 사라짐", "검기 폭 +40%, 적 2마리 관통",
                "A 쌍검기: 앞·뒤로 1개씩", "B 대검기: 폭 2배, 전부 관통, 느리게",
                "A: 앞 2·뒤 1, 부채꼴로 퍼짐", "B: 지나간 길에 베인 자국 1.5초",
                "A: 4방향 십자 발사", "B: 화면 끝에서 되돌아옴",
            });
            var l1 = L1(p => { p.Emit = Emit.Fan; p.Count = 1; p.Damage = 12f; p.Cooldown = 1.0f; p.Range = 8f; p.Speed = 10f; p.Size = 0.45f; p.Pierce = 0; p.Knockback = 0.4f; p.FxKey = "sword_wave"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Size = 0.63f; p.Pierce = 2; });
            d.L3A = Next(l1, d.L2, 3, p => { p.BackCount = 1; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 2; p.SpreadDeg = 30f; p.BackCount = 1; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.Emit = Emit.Radial; p.Count = 4; p.SpreadDeg = 0f; p.BackCount = 0; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Size = 0.9f; p.Pierce = -1; p.Speed = 6f; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.TrailInterval = 0.12f; p.LingerSeconds = 1.5f; p.LingerRadius = 0.6f; p.LingerDps = 8f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.Returns = true; p.Range = 14f; });
            return d;
        }

        public static SkillDef Whirl()
        {
            var d = Def("whirl", "회전 베기", "pattern:Whirl", "SKILL_Bisect", "swordsman", false, false, new[] { "area", "steel" }, new[]
            {
                "몸 주위 원 1바퀴, 반경 1.5칸", "반경 2.2칸",
                "A 연속 회전: 3바퀴 연달아", "B 칼날 고리: 칼날 2개가 몸 주위를 계속 돎",
                "A: 도는 동안 적을 안으로 끌어당김", "B: 칼날 4개",
                "A: 마지막 바퀴가 바깥으로 고리째 퍼져 나감", "B: 칼날 6개 + 궤도가 넓어졌다 좁아졌다",
            });
            var l1 = L1(p => { p.Emit = Emit.AroundSelf; p.Radius = 1.5f; p.Damage = 15f; p.Cooldown = 3f; p.Duration = 0.3f; p.Knockback = 0.5f; p.FxKey = "whirl"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Radius = 2.2f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Repeats = 2; p.RepeatGap = 0.3f; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Pull = 4f; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.ExpandTo = 5f; p.ScreenShake = 0.2f; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Emit = Emit.Orbit; p.OrbitCount = 2; p.OrbitRadius = 2.2f; p.Size = 0.45f; p.OrbitSpeedDeg = 240f; p.Cooldown = 1.0f; p.RehitInterval = 0.4f; p.Radius = 0f; p.FxKey = "blade_ring"; }, 0.7f);
            d.L4B = Next(l1, d.L3B, 4, p => { p.OrbitCount = 4; }, 0.7f);
            d.L5B = Next(l1, d.L4B, 5, p => { p.OrbitCount = 6; p.OrbitWobble = 0.9f; }, 0.7f);
            return d;
        }

        public static SkillDef Issen()
        {
            var d = Def("issen", "일섬", "skill:issen", "SKILL_SwiftStrike", "swordsman", false, true, new[] { "movement", "steel" }, new[]
            {
                "분신 1개가 앞으로 6칸 베고 지나가 사라짐", "거리 9칸, 벤 선이 0.5초 남음",
                "A 난무: 분신 3개가 서로 다른 방향", "B 귀환: 분신이 갔다가 되돌아오며 2번 벰",
                "A: 분신 5개", "B: 벤 선 위 적이 0.5초 뒤 한 번 더 터짐",
                "A: 분신들이 별 모양으로 교차", "B: 분신이 끝점에서 회전 베기 1회",
            });
            var l1 = L1(p => { p.Emit = Emit.CloneDash; p.Count = 1; p.Range = 6f; p.Size = 0.6f; p.Duration = 0.25f; p.Damage = 25f; p.Cooldown = 4f; p.Knockback = 0.3f; p.FxKey = "issen"; });
            d.L1 = l1;
            d.L2 = Next(l1, l1, 2, p => { p.Range = 9f; p.LingerSeconds = 0.5f; p.LingerDps = 6f; });
            d.L3A = Next(l1, d.L2, 3, p => { p.Count = 3; });
            d.L4A = Next(l1, d.L3A, 4, p => { p.Count = 5; });
            d.L5A = Next(l1, d.L4A, 5, p => { p.StarPattern = true; });
            d.L3B = Next(l1, d.L2, 3, p => { p.Returns = true; });
            d.L4B = Next(l1, d.L3B, 4, p => { p.DelayedBurst = 0.5f; });
            d.L5B = Next(l1, d.L4B, 5, p => { p.EndSpin = true; });
            return d;
        }
    }
}
