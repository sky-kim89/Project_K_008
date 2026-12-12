namespace Vessel.View
{
    using System;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Meta;

    /// <summary>
    /// 진입점(장면에 하나). 화면 전환은 코어 Flow(순수 C# 상태 기계, 테스트됨)가 정하고, 여기는
    /// 지금 화면을 그리고(IMGUI), 버튼·키를 Flow 메서드로 넘기고, Flow가 요청한 저장·새 판을 실행만 함 (계획 M5 "VesselFlow").
    /// 화면은 전부 한 장면 안의 패널(기획서 12.2): 부팅 → 타이틀 → (첫 실행: 판) / 성소 → 그릇 → 구역 → 판 → 결과 → 성소 …
    /// 공통 키: Esc·패드 B 뒤로(판 안에서는 일시정지), 패드 Start 일시정지. 개발 키: F3 틱 표시, F5/F6/F7 그 직업으로 새 판, F9 같은 판 다시,
    /// F10 보스 직전(11:55)으로 건너뛰기(M6).
    /// 어떤 화면 코드가 예외를 내도 게임이 멈추지 않게 화면 단위로 잡아 경고 한 줄만 남김.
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
        public readonly MenuNav Nav = new MenuNav();
        public IconBridge Icons { get; private set; }
        public AudioBridge Audio { get; private set; }
        public NumbersBridge Numbers { get; private set; }
        public VesselCamera Follow { get; private set; }
        public readonly DebugOverlay Overlay = new DebugOverlay();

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
        VesselScreen shown = VesselScreen.Boot;
        bool loggedGuiError, loggedUpdateError;

        void Start()
        {
            if (GameCamera == null) GameCamera = Camera.main;
            if (GameCamera != null) Follow = new VesselCamera(GameCamera);
            Icons = new IconBridge(Catalog);
            Audio = new AudioBridge(transform, Catalog);
            Numbers = new NumbersBridge(transform);
            GuiKit.Init(Catalog != null ? Catalog.UiFont : null);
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
            if (Flow.OpenSettings()) { Audio.Play("UI_Popup_Open"); settings.Enter(this); Nav.Reset(0); }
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
            if (Flow.Current != VesselScreen.Run) FxArt.PrewarmStep(); // M7a 버벅임: 판 밖에서 원작 이펙트를 한 프레임에 한 장씩 미리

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

            switch (Flow.Current)
            {
                case VesselScreen.Run:
                    if (run != null)
                    {
                        run.Update();
                        if (run.ReadyForResult) FinishRun();
                    }
                    break;
                case VesselScreen.Imprints: imprints.Update(this); break;
                case VesselScreen.Result: result.Update(this); break;
            }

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
            shown = screen;
            Nav.Reset(0);
            if (screen != VesselScreen.Run && screen != VesselScreen.Settings && run != null)
            {
                // 판을 떠나면 판 그림을 치움(결과 화면 뒤는 어두운 배경)
                run.Destroy();
                run = null;
            }
            switch (screen)
            {
                case VesselScreen.Title: Audio.PlayBgm("Title"); title.Enter(this); break;
                case VesselScreen.Sanctum: Audio.PlayBgm("Lobby"); sanctum.Enter(this); break;
                case VesselScreen.VesselSelect: vesselSelect.Enter(this); break;
                case VesselScreen.ZoneSelect: zoneSelect.Enter(this); break;
                case VesselScreen.Result: Audio.PlayBgm("Lobby"); result.Enter(this); break;
                case VesselScreen.Imprints: imprints.Enter(this); break;
                case VesselScreen.Codex: codex.Enter(this); break;
                case VesselScreen.Settings: settings.Enter(this); break;
            }
        }

        void OnApplicationFocus(bool focus)
        {
            // 창이 포커스를 잃으면 자동 일시정지 (기획서 12.3 S11) — 선택 창 중이면 이미 멈춰 있음
            if (!focus && run != null && run.CanPause) Flow.FocusLost();
        }

        void OnGUI()
        {
            try { DrawGui(); }
            catch (ExitGUIException) { throw; }
            catch (Exception e)
            {
                if (!loggedGuiError) { loggedGuiError = true; Debug.LogException(e); }
            }
        }

        void DrawGui()
        {
            GuiKit.CheckResize();
            Nav.Begin();
            if (Meta == null) return;
            if (Flow.Current != VesselScreen.Run && Flow.Current != VesselScreen.Settings) GuiKit.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.035f, 0.04f, 0.07f, 1f));
            switch (Flow.Current)
            {
                case VesselScreen.Boot: title.DrawBoot(this); break;
                case VesselScreen.Title: title.Draw(this); break;
                case VesselScreen.Sanctum: sanctum.Draw(this); break;
                case VesselScreen.VesselSelect: vesselSelect.Draw(this); break;
                case VesselScreen.ZoneSelect: zoneSelect.Draw(this); break;
                case VesselScreen.Run: if (run != null) run.OnGui(); break;
                case VesselScreen.Result: result.Draw(this); break;
                case VesselScreen.Imprints: imprints.Draw(this); break;
                case VesselScreen.Codex: codex.Draw(this); break;
                case VesselScreen.Settings:
                    if (Flow.SettingsReturn == VesselScreen.Run && run != null) GuiKit.Dim(0.8f); // 판 위에 겹쳐 뜸(판은 멈춤)
                    else GuiKit.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.035f, 0.04f, 0.07f, 1f));
                    settings.Draw(this);
                    break;
            }
        }

        void OnDestroy()
        {
            if (run != null) run.Destroy();
        }
    }
}
