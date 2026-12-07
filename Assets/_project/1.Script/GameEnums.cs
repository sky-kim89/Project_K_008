// ============================================================
//  GameEnums.cs
//  여러 시스템이 함께 쓰는 열거형.
// ============================================================

// ── 팝업 타입 ─────────────────────────────────────────────────
// ⚠ 값은 팝업 프리팹에 숫자로 저장된다 — 바꾸거나 재사용하지 말 것.
public enum PopupType
{
    None            = 0,
    Confirm         = 2,   // 확인/취소 (ConfirmPopup)
    Settings        = 3,   // 설정 (효과음·배경음·언어·해상도·알림 — SettingsPopup)
    SoulMercenary   = 18,  // 영혼 용병단: 용병 상세 (능력치·영혼·성장)
    SoulMap         = 19,  // 영혼 용병단: 전체 지도
    SoulGuild       = 20,  // 마을: 길드 (용병단·고용·의뢰)
    SoulShop        = 21,  // 마을: 상점
    SoulChurch      = 22,  // 마을: 성당 (부상 치료·축복)
    SoulTraining    = 23,  // 마을: 훈련소
    SoulStorage     = 25,  // 마을: 창고 (소모품·벨트·주머니)
    SoulLibrary     = 26,  // 마을: 서고 (스킬북·스킬 습득)
    SoulMemorial    = 27,  // 마을: 추모비 (용병 도감)
    SoulAltar       = 28,  // 마을: 영혼 제단
    SoulMerchant    = 29,  // 마을: 떠돌이 상인
    SoulBoard       = 30,  // 마을: 게시판 (의뢰)
    SoulHero        = 31,  // 용병: 간단히 보기 (주요 스탯·장비·스킬)
    SoulHeroDetail  = 32,  // 용병: 자세히 보기 (모든 스탯·장비 교체)
    // 33: 용병 장비 장착 팝업 — 창고의 장비 탭(SoulStoragePopup)으로 합침
    SoulHeroStyle   = 34,  // 용병: 전투 스타일 (성향·방어·공격·포지션·숙련)
    SoulLevelUp     = 35,  // 용병: 레벨업 선택 (카드 3장)
    SoulParty       = 36,  // 파티: 파티 설정 (목표·포션·야영)
    SoulHall        = 37,  // 마을: 업적 (업적·기록·명예의 전당)
    SoulCodex       = 38,  // 마을: 도감 (용병·스킬·몬스터)
    SoulAlchemy     = 39,  // 마을: 연금술 공방 (영약 제조)
    SoulFlagStand   = 40,  // 마을: 깃발대 (길드 깃발) — 프리팹 없이 코드로 만든다 (PopupManager.EnsureBuilt)
}
