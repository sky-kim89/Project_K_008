// ============================================================
//  BgmKey.cs
//  배경음 키. 값 이름이 그대로 파일명이다
//  (Assets/_project/5.Audio/BGM/<이름>.mp3).
//
//  ⚠ 이름을 바꾸면 파일도 같이 바꿔야 한다
//    AudioManager 가 enum 이름으로 클립을 찾는다 (SfxKey 와 같은 규칙).
//
//  ⚠ 곡을 화면마다 쪼개지 않는다
//    마을의 모든 팝업은 한 곡으로 이어진다 — 곡이 바뀌는 지점은
//    타이틀 → 마을, 마을 ↔ 던전, 던전 ↔ 보스전, 웨이브·토너먼트 진입뿐이다
//    (SoulTitleView · SoulVillageView · SoulWorldView.Music).
//
//  곡 출처: Title 외에는 魔王魂 (https://maou.audio) 루프판 — 상업 게임 사용 무료, 크레딧 선택.
//  ⚠ 금지: AI 로 편곡·학습, 음원 단독 재배포·판매.
// ============================================================

public enum BgmKey
{
    None = 0,

    Lobby,    // 마을                           — Peaceful Place (bgm_fantasy05)
    InGame,   // 던전 탐험                      — 深層で見た太陽 (bgm_fantasy07)
    Boss,     // 보스를 마주친 뒤 쓰러질 때까지 — 戦慄の旋律 (bgm_fantasy04)
    Battle,   // 웨이브 방어 · 토너먼트         — 戦術的構想 (bgm_fantasy12)
    Title,    // 새로 시작하기·이어하기 화면    — K_001 시절의 로비 곡 그대로
}
