using Vessel.Core.Growth;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 그릇 재능 22개 (기획서 4.7 표). 첫 플레이어블 풀 = 1~6 + 갈라지는 혼 + 여진 (기획서 10.1).
    /// 나머지 14개는 정의만(InFirstPlayable = false). 단계 값은 누적값.
    /// "+1 / +1 / +2"(갈라지는 혼·겹치는 그림자)는 단계마다 더하는 값으로 읽음 → 누적 1 / 2 / 4 (2단계도 보이게 — 하늘 확인 목록).
    /// 해금 id는 Content.Unlocks의 대상 id와 같다.
    /// </summary>
    public static class VesselTalents
    {
        static Modifier[] M(params Modifier[] m) { return m; }
        static Modifier P(ModStat s, float v) { return Modifier.Tag(s, v, "projectile"); }
        static Modifier A(ModStat s, float v) { return new Modifier(s, v); }

        static TalentDef T(string id, string name, TalentRarity r, string unlock, bool first, string[] affinity, string[] text, params Modifier[][] stages)
        {
            return new TalentDef
            {
                Id = id, Name = name, IconKey = "talent:" + id, Kind = TalentKind.Vessel, Rarity = r, UnlockId = unlock,
                AffinityJobs = affinity ?? new string[0], InFirstPlayable = first, Stages = stages, StageText = text,
            };
        }

        public static TalentDef[] Build()
        {
            return new[]
            {
                T("piercing_breath", "꿰뚫는 숨", TalentRarity.Common, null, true, new[] { "archer" },
                    new[] { "발사체 관통 +1", "발사체 관통 +2", "발사체 관통 +3" },
                    M(P(ModStat.Pierce, 1)), M(P(ModStat.Pierce, 2)), M(P(ModStat.Pierce, 3))),
                T("thick_soul", "굵은 혼", TalentRarity.Common, null, true, new[] { "swordsman" },
                    new[] { "발사체·검기 크기 +25%", "크기 +50%", "크기 +80%" },
                    M(P(ModStat.Size, 0.25f)), M(P(ModStat.Size, 0.5f)), M(P(ModStat.Size, 0.8f))),
                T("wide_vessel", "넓은 그릇", TalentRarity.Common, null, true, new[] { "fire_mage" },
                    new[] { "원형 범위 +15%", "원형 범위 +30%", "원형 범위 +50%" },
                    M(A(ModStat.Area, 0.15f)), M(A(ModStat.Area, 0.3f)), M(A(ModStat.Area, 0.5f))),
                T("quick_pulse", "빠른 맥", TalentRarity.Common, null, true, null,
                    new[] { "재사용 −8%", "재사용 −16%", "재사용 −25%" },
                    M(A(ModStat.Cooldown, 0.08f)), M(A(ModStat.Cooldown, 0.16f)), M(A(ModStat.Cooldown, 0.25f))),
                T("pulling_hand", "끌어당기는 손", TalentRarity.Common, null, true, null,
                    new[] { "구슬 흡수 반경 +40%", "흡수 반경 +80%", "흡수 반경 +130%" },
                    M(A(ModStat.PickupRadius, 0.4f)), M(A(ModStat.PickupRadius, 0.8f)), M(A(ModStat.PickupRadius, 1.3f))),
                T("second_look", "다시 보는 눈", TalentRarity.Common, null, true, null,
                    new[] { "이번 판 다시 뽑기 +1", "다시 뽑기 +2", "다시 뽑기 +3" },
                    M(A(ModStat.Rerolls, 1)), M(A(ModStat.Rerolls, 2)), M(A(ModStat.Rerolls, 3))),
                T("lasting_ground", "식지 않는 자리", TalentRarity.Common, "talent:lasting_ground", false, null,
                    new[] { "장판·오라 지속 +30%", "지속 +60%", "지속 +100%" },
                    M(A(ModStat.Duration, 0.3f)), M(A(ModStat.Duration, 0.6f)), M(A(ModStat.Duration, 1f))),
                T("mark_hunt", "표식 사냥", TalentRarity.Common, "talent:mark_hunt", false, null,
                    new[] { "정예·보스 표식, 발사체가 휨(약)", "(중)", "(강)" },
                    M(A(ModStat.MarkHunt, 1)), M(A(ModStat.MarkHunt, 2)), M(A(ModStat.MarkHunt, 3))),
                T("splitting_soul", "갈라지는 혼", TalentRarity.Rare, "talent:splitting_soul", true, new[] { "archer" },
                    new[] { "모든 발사체 +1 (부채꼴로)", "모든 발사체 +2", "모든 발사체 +4" },
                    M(P(ModStat.Count, 1)), M(P(ModStat.Count, 2)), M(P(ModStat.Count, 4))),
                T("rebounding_soul", "되튀는 혼", TalentRarity.Rare, "talent:rebounding_soul", false, null,
                    new[] { "발사체가 적 사이를 1번 튐", "2번 튐", "3번 튐" },
                    M(P(ModStat.Bounce, 1)), M(P(ModStat.Bounce, 2)), M(P(ModStat.Bounce, 3))),
                T("echo", "메아리", TalentRarity.Rare, "talent:echo", false, new[] { "swordsman" },
                    new[] { "20% 확률로 0.4초 뒤 한 번 더", "35%", "50%" },
                    M(A(ModStat.Echo, 0.2f)), M(A(ModStat.Echo, 0.35f)), M(A(ModStat.Echo, 0.5f))),
                T("aftershock", "여진", TalentRarity.Rare, "talent:aftershock", true, new[] { "fire_mage" },
                    new[] { "범위 착탄점 옆 작은 2차 폭발 1개", "2개", "3개" },
                    M(Modifier.Tag(ModStat.Aftershock, 1, "area")), M(Modifier.Tag(ModStat.Aftershock, 2, "area")), M(Modifier.Tag(ModStat.Aftershock, 3, "area"))),
                T("soul_storm", "혼 폭풍", TalentRarity.Rare, "talent:soul_storm", false, null,
                    new[] { "45초마다 구슬 전부가 빨려 옴", "30초마다", "20초마다" },
                    M(A(ModStat.OrbStorm, 45)), M(A(ModStat.OrbStorm, 30)), M(A(ModStat.OrbStorm, 20))),
                T("hungry_vessel", "굶주린 그릇", TalentRarity.Rare, "talent:hungry_vessel", false, null,
                    new[] { "구슬을 주울 때 5% 확률로 혼불 파동", "8%", "12%" },
                    M(A(ModStat.HungryVessel, 0.05f)), M(A(ModStat.HungryVessel, 0.08f)), M(A(ModStat.HungryVessel, 0.12f))),
                T("seal", "봉인의 인장", TalentRarity.Rare, "talent:seal", false, null,
                    new[] { "카드 봉인 2회", "봉인 4회", "봉인 6회" },
                    M(A(ModStat.SealCharges, 2)), M(A(ModStat.SealCharges, 4)), M(A(ModStat.SealCharges, 6))),
                T("hold", "붙드는 손", TalentRarity.Rare, "talent:hold", false, null,
                    new[] { "카드 1장 보류 1회", "보류 2회", "보류 3회" },
                    M(A(ModStat.HoldCharges, 1)), M(A(ModStat.HoldCharges, 2)), M(A(ModStat.HoldCharges, 3))),
                T("soul_orbit", "영혼의 궤도", TalentRarity.Rare, "talent:soul_orbit", false, null,
                    new[] { "담은 영혼마다 혼불 구슬이 몸 주위를 돎(小)", "(中)", "(大)" },
                    M(A(ModStat.SoulOrbit, 1)), M(A(ModStat.SoulOrbit, 2)), M(A(ModStat.SoulOrbit, 3))),
                T("overlapping_shadow", "겹치는 그림자", TalentRarity.Rare, "talent:overlapping_shadow", false, null,
                    new[] { "이동형 분신 +1", "분신 +2", "분신 +4" },
                    M(Modifier.Tag(ModStat.CloneCount, 1, "movement")), M(Modifier.Tag(ModStat.CloneCount, 2, "movement")), M(Modifier.Tag(ModStat.CloneCount, 4, "movement"))),
                T("last_flame", "끝의 불꽃", TalentRarity.Rare, "talent:last_flame", false, null,
                    new[] { "HP 30% 아래에서 범위 +20%", "+35%", "+50%" },
                    M(A(ModStat.LastFlame, 0.2f)), M(A(ModStat.LastFlame, 0.35f)), M(A(ModStat.LastFlame, 0.5f))),
                T("fourth_card", "네 번째 장", TalentRarity.Legendary, "talent:fourth_card", false, null,
                    new[] { "카드 4장 중 택1", "+ 다시 뽑기 1", "+ 10% 확률로 2장 고름(미구현)" },
                    M(A(ModStat.ExtraCard, 1)), M(A(ModStat.ExtraCard, 1), A(ModStat.Rerolls, 1)), M(A(ModStat.ExtraCard, 1), A(ModStat.Rerolls, 1))),
                T("overflowing_soul", "넘치는 혼", TalentRarity.Legendary, "talent:overflowing_soul", false, null,
                    new[] { "스킬 8번마다 다음 스킬이 2배 크기", "6번마다", "4번마다" },
                    M(A(ModStat.Overflow, 8)), M(A(ModStat.Overflow, 6)), M(A(ModStat.Overflow, 4))),
                T("big_vessel", "큰 그릇", TalentRarity.Legendary, "talent:big_vessel", false, null,
                    new[] { "영혼 칸 +1", "+ 몸 변화 1.5배(미구현)", "+ 몸 변화 2배(미구현)" },
                    M(A(ModStat.SoulSlots, 1)), M(A(ModStat.SoulSlots, 1)), M(A(ModStat.SoulSlots, 1))),
            };
        }
    }
}
