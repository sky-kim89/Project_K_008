// ============================================================
//  TutorialId.cs
//  튜토리얼 시나리오 식별자.
//
//  ■ 강제 진행 튜토리얼 (첫 플레이 1회)
//    영혼 용병단 — 마을의 첫 출정 (포탈 → 파티 출정 → 보내기).
//    여기까지가 끝이고 그 뒤로는 플레이어를 붙잡지 않는다.
//
//  ■ 화면 하나 = 시나리오 하나
//    시나리오는 항상 플레이어가 보고 있는 화면 단위로 끊는다.
//
//  ■ 도움말 튜토리얼 (팝업의 i 버튼)
//    강제로 뜨지 않는다. 플레이어가 눌렀을 때만 같은 시나리오를 다시 돌린다.
//    TutorialManager.Replay() 가 완료 기록을 무시하고 재생한다.
//
//  ⚠ 번호를 재사용하지 말 것
//    TutorialData 가 이 값을 그대로 저장한다. 번호를 돌려 쓰면 옛 세이브의
//    "봤음" 기록이 엉뚱한 튜토리얼에 붙어 그 튜토리얼이 영영 안 뜬다.
//    폐기할 때는 번호를 비워 두고 주석만 남긴다.
// ============================================================

public enum TutorialId
{
    None            = 0,

    // ── 강제 진행 (순서대로 한 번씩) ─────────────────────────
    //  1~6 · 100~109 는 Project_K_001 의 튜토리얼(전투·로비·유물·도움말)이 쓰던 번호다.
    //  그 콘텐츠는 걷혔지만 번호는 비워 둔다.
    SoulFirstTrip   = 10,  // 마을 — 첫 출정 (포탈 · 파티 출정 · 보내기)
    SoulDungeonTour = 11,  // 던전 — 직접 이동 · 첫 전투 · 자동 · 화면 아이콘 · 두루마리 · 탈출
    SoulQuestTour   = 12,  // 마을 — 첫 귀환: 던전 탐사 보상 · 1층 의뢰 수락
    SoulGuildTour   = 13,  // 길드 회관 — 길드 관리 · 파티 정원 · 용병 고용
    SoulDifficulty  = 15,  // 타이틀 — 난이도 선택 (새 게임에서 '예' 를 고른 뒤, 창단보다 먼저)
    SoulFounding    = 14,  // 창단 — 용병 세 명 · 교체 · 결정 · 길드 이름 · 창단 (새 게임에서 '예' 를 고른 용병단)
    SoulReturnTour  = 16,  // 마을 — 첫 귀환 결과 (도달 · 금화 · 처치 · 획득 · 용병 · 전투 통계 · 확인)
    SoulVillageTour = 17,  // 마을 — 길드 안내 뒤, 지어진 건물 한 줄씩 · 보스 훈련소 · 마무리 인사
    SoulWaveTour    = 18,  // 마을 — 처음 층을 돌파하고 돌아왔을 때: 웨이브 포탈 · 웨이브 창 (보스 · 출전 · 도전)
    SoulFlagTour    = 19,  // 마을 — 1차 웨이브를 처음 막아 깃발대가 섰을 때: 깃발대 · 깃발 · 들어가기

    // ── 건물 안내 (처음 열 때 한 번 저절로, 그 뒤로는 i 버튼) ──
    //  번호 = 20 + SoulBuildingKind. 대장간(24)은 건물이 없어졌지만 짝을 맞추려 비워 둔다.
    SoulHelpGuild     = 20,
    SoulHelpShop      = 21,
    SoulHelpChurch    = 22,
    SoulHelpTraining  = 23,
    SoulHelpStorage   = 25,
    SoulHelpLibrary   = 26,
    SoulHelpMemorial  = 27,
    SoulHelpAltar     = 28,
    SoulHelpMerchant  = 29,
    SoulHelpBoard     = 30,
    SoulHelpAlchemy   = 31,
    SoulHelpFlagStand = 32,
}

public static class TutorialIdExtensions
{
    /// <summary>
    /// 조건이 맞으면 저절로 떠야 하는 튜토리얼인가.
    /// false = i 버튼으로만 열리는 도움말.
    /// </summary>
    public static bool IsForced(this TutorialId id) => id != TutorialId.None && (int)id < 100;
}
