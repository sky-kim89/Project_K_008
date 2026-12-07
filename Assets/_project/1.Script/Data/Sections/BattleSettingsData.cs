using System;
using UnityEngine;

// ============================================================
//  BattleSettingsData.cs
//  조작·사운드 설정 저장 섹션.
//
//  AutoSkill  : 액티브 스킬 자동 사용 여부 (상단바 AUTO 토글).
//               꺼져 있으면 장수 카드를 눌러야만 스킬이 나간다.
//  SpeedIndex : 배속 토글 단계 인덱스 (SoulExpeditionRunner.GameSpeeds 의 인덱스).
//  MoveParty  : 던전 이동 명령 — 파티 전체(true) / 고른 용병만(false).
//  AutoExplore: 던전 자동 탐험 ON/OFF.
//  TripsFolded: 마을의 '원정 중' 패널 접힘.
//  Show...Areas: 공격 장판 표시 — 몬스터 · 보스 · 아군 따로.
//  ShowDamageNumbers / ShowHealNumbers: 피해 · 회복 숫자 표시.
//  ShowLootNames: 떨어진 장비 · 영혼 이름 표시.
//  ScreenShake: 화면 흔들림.
//  BossTempo  : 보스 템포 (난이도) — 보스의 공격·패턴 속도 배율. 0.9 = 모두 0.9배 (느긋), 1.1 = 1.1배 (빠름).
//  SfxVolume  : 효과음 볼륨 (0~1).
//  BgmVolume  : 배경음 볼륨 (0~1).
//
//  ■ 기본값은 맨 아래 RawData 의 필드 초기값이다
//    조작 기본값을 바꾸려면 거기만 고치면 된다. 씬이나 다른 클래스에 두지 않는다.
//    (단, 이미 저장된 값이 있으면 저장값이 이긴다 — 플레이어가 고른 것이므로.)
//
//  ■ 사운드도 여기 둔다
//    저장 섹션을 하나 더 만들 만큼의 내용이 아니고, "환생해도 남는 취향" 이라는
//    성격이 배속·자동 스킬과 똑같다. 섹션 키(SaveKey.BattleSettings)는 그대로다.
//
//  ⚠ 환생으로 초기화하지 않는다
//    런 데이터가 아니라 조작 취향이다. UserDataManager.Reincarnate() 목록에
//    넣으면 환생할 때마다 배속과 자동 설정이 풀린다.
// ============================================================

public class BattleSettingsData : ISaveSection
{
    public SaveKey SaveKey => SaveKey.BattleSettings;

    RawData _raw = new();

    /// <summary>
    /// 자동 스킬 사용 여부의 정적 사본.
    ///
    /// ActiveSkillAISystem(ECS) 이 매 프레임 읽는 값이다.
    /// 그때마다 UserDataManager 의 섹션 딕셔너리를 훑지 않도록 여기에 복사해 둔다.
    /// 쓰기는 이 클래스 안에서만 한다 — 저장값과 어긋나지 않게 하려는 것이다.
    /// </summary>
    public static bool AutoSkillEnabled { get; private set; }

    /// <summary>
    /// 사운드 on/off 의 정적 사본.
    ///
    /// AudioManager 가 효과음 하나하나마다(그리고 배경음은 매 프레임) 읽는 값이다.
    /// AutoSkillEnabled 와 같은 이유로 여기 복사해 둔다 —
    /// 덕분에 어디서 토글하든 AudioManager 에 따로 알려 줄 필요가 없다.
    ///
    /// ⚠ 기본값은 켜짐이다
    ///   저장 파일이 없거나(첫 실행) 이 필드가 없던 옛 저장을 읽어도
    ///   소리가 꺼진 채로 시작하면 안 된다.
    /// </summary>
    public static bool SfxEnabled { get; private set; } = true;
    public static bool BgmEnabled { get; private set; } = true;
    public static float SfxVolume { get; private set; } = 1f;
    public static float BgmVolume { get; private set; } = 1f;

    /// <summary>조작 취향의 정적 사본 (던전·마을 화면이 매 프레임 읽는다).</summary>
    public static bool MoveParty { get; private set; } = new RawData().MoveParty;
    public static bool AutoExplore { get; private set; } = new RawData().AutoExplore;
    public static bool TripsFolded { get; private set; } = new RawData().TripsFolded;
    public static bool ShowMonsterAreas { get; private set; } = new RawData().ShowMonsterAreas;
    public static bool ShowBossAreas { get; private set; } = new RawData().ShowBossAreas;
    public static bool ShowAllyAreas { get; private set; } = new RawData().ShowAllyAreas;
    public static bool ShowDamageNumbers { get; private set; } = new RawData().ShowDamageNumbers;
    public static bool ShowHealNumbers { get; private set; } = new RawData().ShowHealNumbers;
    public static bool ShowLootNames { get; private set; } = new RawData().ShowLootNames;
    public static bool ScreenShake { get; private set; } = new RawData().ScreenShake;
    public static bool SkipForgeFx { get; private set; } = new RawData().SkipForgeFx; // 무기고 강화: 망치질 생략 (결과 연출은 그대로)

    /// <summary>
    /// 보스 템포 (난이도). 보스의 기본 공격·스킬 속도와 패턴(예고·공격·회복·패턴 사이 휴식)이 모두 이 배율로 진행된다.
    /// 이동 속도와 상태이상 시간은 그대로다. 0.5~1.5.
    /// </summary>
    public static float BossTempo { get; private set; } = new RawData().BossTempo;
    public const float MinBossTempo = .5f, MaxBossTempo = 1.5f;

    /// <summary>
    /// 설정 하나를 바꾸고 저장을 예약한다.
    /// ⚠ 플레이 중에만 저장한다 — 코어 체크(에디터 배치)가 저장 파일을 건드리면 안 된다.
    /// </summary>
    public static void Change(Action<BattleSettingsData> apply)
    {
        var settings = UserDataManager.Instance.Get<BattleSettingsData>();
        if (settings == null) return;
        apply(settings);
        if (Application.isPlaying) UserDataManager.Instance.RequestSave();
    }

    // ── 읽기 ────────────────────────────────────────────────────

    public bool AutoSkill  => _raw.AutoSkill;
    public int  SpeedIndex => _raw.SpeedIndex;
    public float SavedSfxVolume => _raw.SfxVolume;
    public float SavedBgmVolume => _raw.BgmVolume;

    // ── 쓰기 ────────────────────────────────────────────────────

    public void SetAutoSkill(bool on)
    {
        _raw.AutoSkill   = on;
        AutoSkillEnabled = on;
    }

    public void SetSpeedIndex(int index) => _raw.SpeedIndex = index;

    public void SetMoveParty(bool on)   { _raw.MoveParty = on;   MoveParty = on; }
    public void SetAutoExplore(bool on) { _raw.AutoExplore = on; AutoExplore = on; }
    public void SetTripsFolded(bool on) { _raw.TripsFolded = on; TripsFolded = on; }
    public void SetShowMonsterAreas(bool on) { _raw.ShowMonsterAreas = on; ShowMonsterAreas = on; }
    public void SetShowBossAreas(bool on)    { _raw.ShowBossAreas = on;    ShowBossAreas = on; }
    public void SetShowAllyAreas(bool on)    { _raw.ShowAllyAreas = on;    ShowAllyAreas = on; }
    public void SetShowDamageNumbers(bool on) { _raw.ShowDamageNumbers = on; ShowDamageNumbers = on; }
    public void SetShowHealNumbers(bool on)   { _raw.ShowHealNumbers = on;   ShowHealNumbers = on; }
    public void SetShowLootNames(bool on)     { _raw.ShowLootNames = on;     ShowLootNames = on; }
    public void SetScreenShake(bool on)       { _raw.ScreenShake = on;       ScreenShake = on; }
    public void SetSkipForgeFx(bool on)       { _raw.SkipForgeFx = on;       SkipForgeFx = on; }
    public void SetBossTempo(float tempo)    { _raw.BossTempo = Mathf.Clamp(tempo, MinBossTempo, MaxBossTempo); BossTempo = _raw.BossTempo; }

    // "다시 묻지 않기" — 확인 창(ConfirmPopup)을 건너뛸 행동 종류 (해고·고용·구매·판매)
    public bool SkipsConfirm(string kind) => _raw.SkipConfirm.Contains(kind);
    public bool SkipsAnyConfirm => _raw.SkipConfirm.Count > 0;
    public void ResetSkipConfirm() => _raw.SkipConfirm.Clear();
    public void SetSkipConfirm(string kind, bool skip)
    {
        _raw.SkipConfirm.Remove(kind);
        if (skip) _raw.SkipConfirm.Add(kind);
    }

    public void SetSfxVolume(float volume)
    {
        _raw.SfxVolume = Mathf.Clamp01(volume);
        _raw.SfxOn = _raw.SfxVolume > 0f;
        SfxVolume = _raw.SfxVolume;
        SfxEnabled = _raw.SfxOn;
    }

    public void SetBgmVolume(float volume)
    {
        _raw.BgmVolume = Mathf.Clamp01(volume);
        _raw.BgmOn = _raw.BgmVolume > 0f;
        BgmVolume = _raw.BgmVolume;
        BgmEnabled = _raw.BgmOn;
    }

    // ── ISaveSection ────────────────────────────────────────────

    public string Serialize() => JsonUtility.ToJson(_raw);

    public void Deserialize(string json)
    {
        _raw = JsonUtility.FromJson<RawData>(json) ?? new RawData();
        MigrateAudio(_raw);
        Mirror();
    }

    public void SetDefaults()
    {
        _raw = new RawData();
        Mirror();
    }

    /// <summary>정적 사본을 저장값에 맞춘다. 읽는 경로가 둘(Deserialize·SetDefaults)이라 묶어 둔다.</summary>
    void Mirror()
    {
        AutoSkillEnabled = _raw.AutoSkill;
        MoveParty        = _raw.MoveParty;
        AutoExplore      = _raw.AutoExplore;
        TripsFolded      = _raw.TripsFolded;
        ShowMonsterAreas = _raw.ShowMonsterAreas;
        ShowBossAreas    = _raw.ShowBossAreas;
        ShowAllyAreas    = _raw.ShowAllyAreas;
        ShowDamageNumbers = _raw.ShowDamageNumbers;
        ShowHealNumbers  = _raw.ShowHealNumbers;
        ShowLootNames    = _raw.ShowLootNames;
        ScreenShake      = _raw.ScreenShake;
        SkipForgeFx      = _raw.SkipForgeFx;
        BossTempo        = Mathf.Clamp(_raw.BossTempo, MinBossTempo, MaxBossTempo);
        SfxVolume        = Mathf.Clamp01(_raw.SfxVolume);
        BgmVolume        = Mathf.Clamp01(_raw.BgmVolume);
        SfxEnabled       = _raw.SfxOn && SfxVolume > 0f;
        BgmEnabled       = _raw.BgmOn && BgmVolume > 0f;
    }

    static void MigrateAudio(RawData raw)
    {
        if (raw.AudioSettingsVersion != 0) return;
        raw.SfxVolume = raw.SfxOn ? 1f : 0f;
        raw.BgmVolume = raw.BgmOn ? 1f : 0f;
        raw.AudioSettingsVersion = 1;
    }

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void CheckLegacyAudioMigration()
    {
        var legacy = new RawData
        {
            SfxOn = true,
            BgmOn = false,
            AudioSettingsVersion = 0,
        };
        MigrateAudio(legacy);
        Debug.Assert(legacy.SfxVolume == 1f && legacy.BgmVolume == 0f);
    }
#endif

    [Serializable]
    class RawData
    {
        public bool AutoSkill  = false;   // 기본은 수동 — 장수 카드를 눌러 쓴다
        public int  SpeedIndex = 0;       // 1×
        public bool MoveParty   = true;   // 파티 이동 (false: 개별 이동)
        public bool AutoExplore = true;   // 자동 ON
        public bool TripsFolded = false;  // '원정 중' 패널 펼침
        public bool ShowMonsterAreas = false; // 공격 장판 표시 — 기본은 보스만
        public bool ShowBossAreas    = true;
        public bool ShowAllyAreas    = false;
        public float BossTempo       = 1f;    // 보스 템포 — 기본 1배 (옛 저장에 없으면 1배)
        public bool ShowDamageNumbers = true; // 피해 숫자
        public bool ShowHealNumbers   = true; // 회복 숫자
        public bool ShowLootNames     = true; // 떨어진 장비 · 영혼 이름
        public bool ScreenShake       = true; // 화면 흔들림
        public bool SkipForgeFx       = false; // 강화 연출 생략 (무기고 강화 창의 체크)

        // ⚠ 필드 초기값이 곧 '옛 저장 파일의 기본값' 이다
        //   JsonUtility 는 JSON 에 없는 필드를 건드리지 않으므로, 이 두 줄이
        //   사운드 설정이 없던 시절의 저장을 읽었을 때의 값이 된다.
        public bool SfxOn = true;
        public bool BgmOn = true;
        public float SfxVolume = 1f;
        public float BgmVolume = 1f;
        public int AudioSettingsVersion = 1;
        public System.Collections.Generic.List<string> SkipConfirm = new();
    }
}
