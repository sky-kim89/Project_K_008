namespace Vessel.View
{
    using System;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Meta;

    /// <summary>
    /// 진입점(장면에 하나). 화면 전환은 코어 Flow(순수 C# 상태 기계, 테스트됨)가 정하고, 여기는
    /// 지금 화면을 그리고(M7b: 원작 방식 uGUI — 원작 SoulUi·SoulUiPool로 코드 조립, UiRoot 캔버스 하나), 버튼·키를 Flow 메서드로 넘기고,
    /// Flow가 요청한 저장·새 판을 실행만 함 (계획 M5 "VesselFlow"). 메뉴 화면은 들어올 때 짓고(MenuScreen), 누름은 UiNav.Run 한 곳에서.
    /// 화면은 전부 한 장면 안의 패널(기획서 12.2): 부팅 → 타이틀 → (첫 실행: 판) / 성소 → 그릇 → 구역 → 판 → 결과 → 성소 …
    /// 공통 키: Esc·패드 B 뒤로(판 안에서는 일시정지), 패드 Start 일시정지. 개발 키: F3 틱 표시, F5/F6/F7 그 직업으로 새 판, F9 같은 판 다시,
    /// F10 보스 직전(11:55)으로 건너뛰기(M6).
    /// 어떤 화면 코드가 예외를 내도 게임이 멈추지 않게 잡아 처음 한 번만 남김.
    /// </summary>
    public sealed class VesselGame : MonoBehaviour
    {
        [Tooltip("메뉴가 채움: Assets/_vessel/Data/VesselAssets.asset")]
        public VesselAssets Catalog;
        public Camera GameCamera;
        [Tooltip("개발용: 켜면 타이틀을 건너뛰고 아래 직업으로 바로 판 (M1~M4 방식)")]
        public bool SkipToRun;
        public string JobId = "fire_mage";
        [Tooltip("M4까지 쓰던 필드(장면 호환용). 지금 판 시드는 판마다 새로 뽑고 콘솔에 남김")]
        public int Seed = 1;
        public bool AutoUltimate;

        const float BootSeconds = 0.8f;

        // ---- 화면들이 쓰는 것 ----
        public MetaState Meta { get; private set; }
        public readonly Flow Flow = new Flow();
        public GameSettings Settings { get; private set; }
        public readonly UiNav Nav = new UiNav();
        public UiRoot Ui { get; private set; }
        public IconBridge Icons { get; private set; }
        public AudioBridge Audio { get; private set; }
        public NumbersBridge Numbers { get; private set; }
        public VesselCamera Follow { get; private set; }
        public readonly DebugOverlay Overlay = new DebugOverlay();

        readonly TitleScreen boot = new TitleScreen { Boot = true };
        readonly TitleScreen title = new TitleScreen();
        readonly SanctumScreen sanctum = new SanctumScreen();
        readonly VesselSelectScreen vesselSelect = new VesselSelectScreen();
        readonly ZoneSelectScreen zoneSelect = new ZoneSelectScreen();
        readonly ResultScreen result = new ResultScreen();
        readonly ImprintScreen imprints = new ImprintScreen();
        readonly CodexScreen codex = new CodexScreen();
        readonly SettingsScreen settings = new SettingsScreen();

        RunSession run;
        SaveLoadOutcome loadOutcome;
        float bootLeft = BootSeconds;
        VesselScreen shown = (VesselScreen)(-1);
        MenuScreen current;
        bool loggedUpdateError;

        void Start()
        {
            if (GameCamera == null) GameCamera = Camera.main;
            if (GameCamera != null) Follow = new VesselCamera(GameCamera);
            Icons = new IconBridge(Catalog);
            Audio = new AudioBridge(transform, Catalog);
            Numbers = new NumbersBridge(transform);
            // M7b: UI = 원작 방식 uGUI. 글꼴은 카탈로그의 원작 TMP 글꼴(LiberationSans SDF + 한글 폴백 TDS_RPG_2 SDF), 없으면 TMP 기본
            VUi.Font = Catalog != null ? Catalog.UiFontAsset : null;
            Ui = new UiRoot(transform);
            Numbers.Attach(Ui.Top);
            Overlay.Attach(Ui.Top);
            FxArt.Init(Catalog);          // M7a: 원작 이펙트 그림(타이틀·성소에 있는 동안 한 프레임에 하나씩 미리 칠함)
            ViewKit.PrewarmShapes();      // M7a: 코드 도형 텍스처도 지금

            SaveFile.LoadStatus status;
            Meta = SaveFile.Load(out status);
            loadOutcome = status == SaveFile.LoadStatus.New ? SaveLoadOutcome.New
                        : status == SaveFile.LoadStatus.Loaded ? SaveLoadOutcome.Loaded
                        : status == SaveFile.LoadStatus.FromBackup ? SaveLoadOutcome.MainBrokenBackupOk
                        : SaveLoadOutcome.AllBroken;
            int settled = Meta.SettleInterrupted(); // 지난번에 판 도중 꺼졌으면 그때까지 혼불 정산 (기획서 12.8)
            if (settled > 0) { SaveNow(); sanctum.SettledNotice = settled; }
            Settings = GameSettings.Read(Meta);
            ApplySettings(false);
            Debug.Log("[Vessel] 저장 " + status + " · 혼불 " + Meta.Embers + " · 환생 " + Meta.Reincarnations + (settled > 0 ? " · 정산 +" + settled : ""));

            if (SkipToRun)
            {
                Flow.Booted(SaveLoadOutcome.Loaded);
                Flow.ProblemOpen = false;
                StartDevRun(JobId);
            }
        }

        // ---------------------------------------------------------------- 공용 동작

        /// <summary>Flow가 저장을 원하면(SaveNeeded) 저장.</summary>
        public void SaveNow()
        {
            Flow.SaveNeeded = false;
            SaveFile.Save(Meta);
        }

        public void Click(bool back = false) { Audio.Play(back ? "UI_Click_Back" : "UI_Click"); }

        public void OpenSettings()
        {
            if (Flow.OpenSettings()) Audio.Play("UI_Popup_Open"); // 화면은 다음 프레임 EnterScreen이 지음
        }

        /// <summary>설정 값을 화면·소리·판에 반영. changed면 저장 시점(기획서 12.8 "설정 변경").</summary>
        public void ApplySettings(bool changed = true)
        {
            Settings.Write(Meta);
            Audio.Master = Settings.Master / 100f;
            Audio.Music = Settings.Music / 100f;
            Audio.Effects = Settings.Sfx / 100f;
            if (Follow != null) Follow.ShakeScale = Settings.ShakeScale;
            SkillFxView.Brightness = Settings.FxBrightness / 100f;
            TelegraphViews.ColorAssist = Settings.ColorAssist;
            if (!Application.isEditor && Screen.fullScreen != Settings.Fullscreen) Screen.fullScreen = Settings.Fullscreen;
            if (run != null) run.State.Config.AutoUltimate = Settings.AutoUltimate;
            if (changed) Flow.SettingsChanged();
        }

        /// <summary>저장 지우기·"새로 시작": 새 저장으로 바꿈(설정은 유지).</summary>
        public void ReplaceMetaWithNew()
        {
            var keep = Settings;
            Meta = MetaState.NewGame();
            Settings = keep;
            Settings.Write(Meta);
            SaveNow();
        }

        public void GiveUpRun()
        {
            if (run != null && Flow.ConfirmGiveUpNow()) run.GiveUp();
        }

        public void Quit()
        {
            Flow.Quit();
            if (!Flow.QuitRequested) return;
            SaveNow();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void StartDevRun(string job)
        {
            // 개발 키 전용: 잠금·화면 흐름을 무시하고 바로 판
            Flow.Job = job;
            Flow.Zone = 1;
            Flow.Current = VesselScreen.Run;
            Flow.Paused = false;
            Flow.RunSerial++;
            Flow.RunStartPending = true;
        }

        // ---------------------------------------------------------------- 매 프레임

        void Update()
        {
            try { Tick(); }
            catch (Exception e)
            {
                if (!loggedUpdateError) { loggedUpdateError = true; Debug.LogException(e); }
            }
        }

        void Tick()
        {
            Nav.Poll();
            Audio.Update();
            if (Flow.Current != VesselScreen.Run)
            {
                FxArt.PrewarmStep(); // M7a 버벅임: 판 밖에서 원작 이펙트를 한 프레임에 한 장씩 미리
                Ui.WarmStep();       // M7b: 원작 UI 풀을 판 밖에서 미리 채움(첫 카드 창이 멈칫하지 않게)
            }

            if (Flow.Current == VesselScreen.Boot)
            {
                bootLeft -= Time.unscaledDeltaTime;
                if (bootLeft <= 0f || Input.anyKeyDown) Flow.Booted(loadOutcome);
            }

            // 개발 키: 그 직업으로 새 판 (잠금 무시)
            if (Input.GetKeyDown(KeyCode.F5)) StartDevRun("swordsman");
            if (Input.GetKeyDown(KeyCode.F6)) StartDevRun("archer");
            if (Input.GetKeyDown(KeyCode.F7)) StartDevRun("fire_mage");
            if (Input.GetKeyDown(KeyCode.F9) && Flow.Current == VesselScreen.Run) StartDevRun(Flow.Job);
            if (Input.GetKeyDown(KeyCode.F10) && Flow.Current == VesselScreen.Run && run != null && run.Sim.DebugSkipTo(Vessel.Core.Content.Balance.BossSpawnSeconds - 5f))
                Debug.Log("[Vessel] 개발: 11:55로 건너뜀(정예·포위 물결은 건너뜀)");

            // 새 판 요청
            if (Flow.ConsumeRunStart())
            {
                if (run != null) run.Destroy();
                ulong seed = (ulong)UnityEngine.Random.Range(1, int.MaxValue);
                run = new RunSession(this, Flow.Job, Flow.Zone, seed, Flow.Tutorial);
            }

            // 뒤로 (Esc · 패드 B) / 일시정지 (패드 Start)
            bool start = Input.GetKeyDown(KeyCode.JoystickButton7);
            if (Flow.Current == VesselScreen.Run)
            {
                if (run != null && (Nav.BackPressed || start) && (run.CanPause || Flow.Paused))
                {
                    Click(Flow.Paused);
                    Flow.Back(Meta);
                    if (Flow.Paused) Nav.Reset(0);
                }
            }
            else if (Nav.BackPressed && !Flow.ProblemOpen && Flow.Current != VesselScreen.Title && Flow.Current != VesselScreen.Boot)
            {
                if (Flow.Current == VesselScreen.Result) result.Leave(this);
                else
                {
                    Click(true);
                    Flow.Back(Meta);
                }
            }

            // 지금 화면 진입 처리(포커스·음악)
            if (Flow.Current != shown) EnterScreen(Flow.Current);

            if (Flow.Current == VesselScreen.Run && run != null)
            {
                run.Update();
                if (run.ReadyForResult) FinishRun();
            }
            if (current != null) current.Tick();
            Nav.Run(); // 이번 프레임 누름(키·패드·마우스)을 한 곳에서 — 화면 전환은 다음 프레임 EnterScreen

            if (Flow.ConsumeSave()) SaveFile.Save(Meta);
        }

        void LateUpdate()
        {
            if (Flow.Current == VesselScreen.Run && run != null) run.LateUpdate();
        }

        void FinishRun()
        {
            RunResult r = RunResult.From(run.State);
            RewardSummary sum = Flow.FinishRun(Meta, r);
            if (sum != null)
            {
                SaveNow(); // 결과가 뜨는 순간 저장 (기획서 12.8)
                Debug.Log("[Vessel] 결과: 혼불 +" + sum.Embers + " (보유 " + Meta.Embers + ") · 윤회 " + sum.StageAfter + " · 새로 열림 " + sum.NewUnlocks.Count);
            }
        }

        void EnterScreen(VesselScreen screen)
        {
            VesselScreen before = shown;
            shown = screen;
            Nav.Reset(0);
            Nav.Clear();
            if (current != null) current.Hide();
            current = null;
            if (screen != VesselScreen.Run && screen != VesselScreen.Settings && run != null)
            {
                // 판을 떠나면 판 그림을 치움(결과 화면 뒤는 어두운 배경)
                run.Destroy();
                run = null;
            }
            switch (screen)
            {
                case VesselScreen.Boot: current = boot; break;
                case VesselScreen.Title: Audio.PlayBgm("Title"); current = title; break;
                case VesselScreen.Sanctum: Audio.PlayBgm("Lobby"); current = sanctum; break;
                case VesselScreen.VesselSelect: current = vesselSelect; break;
                case VesselScreen.ZoneSelect: current = zoneSelect; break;
                case VesselScreen.Result: Audio.PlayBgm("Lobby"); current = result; break;
                case VesselScreen.Imprints: current = imprints; break;
                case VesselScreen.Codex: current = codex; break;
                case VesselScreen.Settings: current = settings; break;
                case VesselScreen.Run:
                    if (before == VesselScreen.Settings && run != null) run.ScreenEntered(); // 설정에서 판으로: 일시정지 창 다시
                    break;
            }
            if (current != null)
            {
                bool overRun = screen == VesselScreen.Settings && Flow.SettingsReturn == VesselScreen.Run && run != null;
                current.Show(this, overRun ? Ui.Over : Ui.Screens); // 판 위 설정은 판(HUD·일시정지) 위 층에
            }
        }

        void OnApplicationFocus(bool focus)
        {
            // 창이 포커스를 잃으면 자동 일시정지 (기획서 12.3 S11) — 선택 창 중이면 이미 멈춰 있음
            if (!focus && run != null && run.CanPause) Flow.FocusLost();
        }

        void OnDestroy()
        {
            if (run != null) run.Destroy();
        }
    }
}
