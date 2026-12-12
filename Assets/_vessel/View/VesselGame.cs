namespace Vessel.View
{
    using System.Diagnostics;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;
    using Vessel.Core.Sim;

    /// <summary>
    /// 진입점(장면에 하나). RunSim을 만들고, 프레임 시간을 모아 고정 틱(1/30초)으로 Step,
    /// 사건 배분(이펙트), 그리기(직전 틱과 현재 틱 사이 보간), 레벨업 카드·HUD.
    /// 키: R 다시 시작(시드 +1) · F5 검사 / F6 궁수 / F7 화염마법사로 새 판(숫자 1~3은 카드용) ·
    /// F3 개발 표시 · Q 필살기 · E 회피 버튼 장착 토글 · F8 필살기 자동 토글.
    /// 로직은 코어에만 둔다 — 여기는 얇게.
    /// </summary>
    public sealed class VesselGame : MonoBehaviour
    {
        [Tooltip("메뉴가 채움: Assets/_vessel/Data/VesselAssets.asset")]
        public VesselAssets Catalog;
        public Camera GameCamera;
        public int Seed = 1;
        public string JobId = "fire_mage";
        public bool AutoUltimate;

        const float MaxFrameCatchUp = 0.25f; // 한 프레임에 따라잡을 최대 시간(멈췄다 돌아올 때 몰아서 돌지 않게)
        const float PickSlowSeconds = 1f;    // 카드를 고른 직후 1초 느려짐 (기획서 4.2)
        const float PickSlowScale = 0.35f;

        RunSim sim;
        float accumulator, slowLeft;
        readonly VesselInput input = new VesselInput();
        readonly DebugOverlay overlay = new DebugOverlay();
        readonly CardPanel cards = new CardPanel();
        readonly SoulChoicePanel souls = new SoulChoicePanel();
        readonly FusionPanel fusions = new FusionPanel();
        string notice = "";
        float noticeLeft;
        MetaState meta;                  // 판 밖 저장(M4). 화면(성소·각인)은 M5 — 지금은 판이 끝나면 보상 반영 + 저장만
        float unsettledTimer;
        readonly HudMini hud = new HudMini();
        readonly Stopwatch tickWatch = new Stopwatch();
        IconBridge icons;
        VesselCamera follow;
        GroundView ground;
        PlayerView player;
        EnemyViews enemies;
        ProjectileViews projectiles;
        PickupViews pickups;
        FieldViews fields;
        CloneViews clones;
        TelegraphViews telegraphs;
        MapObjectViews objects;
        FxBridge fx;

        public RunState State { get { return sim != null ? sim.State : null; } }

        void Start()
        {
            if (GameCamera == null) GameCamera = Camera.main;
            if (GameCamera != null) follow = new VesselCamera(GameCamera);
            icons = new IconBridge(Catalog);
            GuiKit.Init(Catalog != null ? Catalog.UiFont : null);
            SaveFile.LoadStatus status;
            meta = SaveFile.Load(out status);
            int settled = meta.SettleInterrupted(); // 지난번에 판 도중 꺼졌으면 그때까지 혼불 정산 (기획서 12.8)
            if (settled > 0 || status == SaveFile.LoadStatus.New) SaveFile.Save(meta);
            UnityEngine.Debug.Log("[Vessel] 저장 " + status + " · 혼불 " + meta.Embers + " · 환생 " + meta.Reincarnations + (settled > 0 ? " · 정산 +" + settled : ""));
            NewRun();
        }

        void NewRun()
        {
            ClearViews();
            // 각인·윤회·해금 재능이 판 시작에 들어감. 직업 잠금은 개발 키(F5~F7)라 무시
            RunConfig config = Rewards.MakeConfig(meta, JobId, 1, (ulong)Mathf.Max(1, Seed));
            config.AutoUltimate = AutoUltimate;
            sim = new RunSim(config);
            unsettledTimer = 0f;
            accumulator = 0f;
            slowLeft = 0f;
            ground = new GroundView(transform, Catalog, sim.State);
            fields = new FieldViews(transform);
            objects = new MapObjectViews(transform);
            telegraphs = new TelegraphViews(transform);
            pickups = new PickupViews(transform);
            enemies = new EnemyViews(transform);
            clones = new CloneViews(transform);
            player = new PlayerView(transform);
            projectiles = new ProjectileViews(transform);
            fx = new FxBridge(transform);
            Render(1f);
            if (follow != null) follow.Snap(player.Transform.position);
        }

        void ClearViews()
        {
            if (ground != null) ground.Destroy();
            if (fields != null) fields.Destroy();
            if (objects != null) objects.Destroy();
            if (telegraphs != null) telegraphs.Destroy();
            if (pickups != null) pickups.Destroy();
            if (enemies != null) enemies.Destroy();
            if (clones != null) clones.Destroy();
            if (player != null) player.Destroy();
            if (projectiles != null) projectiles.Destroy();
            if (fx != null) fx.Destroy();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F5)) { JobId = "swordsman"; Seed++; NewRun(); }
            if (Input.GetKeyDown(KeyCode.F6)) { JobId = "archer"; Seed++; NewRun(); }
            if (Input.GetKeyDown(KeyCode.F7)) { JobId = "fire_mage"; Seed++; NewRun(); }
            if (Input.GetKeyDown(KeyCode.F3)) overlay.Toggle();
            if (Input.GetKeyDown(KeyCode.F8)) { AutoUltimate = !AutoUltimate; sim.State.Config.AutoUltimate = AutoUltimate; }

            RunState s = sim.State;
            if (s.Phase == RunPhase.ChoosingCard || s.Phase == RunPhase.ChoosingSoul || s.Phase == RunPhase.ChoosingFusion)
            {
                RunPhase before = s.Phase;
                bool acted = before == RunPhase.ChoosingCard ? cards.HandleInput(sim)
                           : before == RunPhase.ChoosingSoul ? souls.HandleInput(sim)
                           : fusions.HandleInput(sim);
                if (acted) AfterChoice(before);
                Render(1f);
                fx.Render(Time.unscaledDeltaTime);
                return; // 카드·영혼·합성 고르는 동안 게임 정지 (기획서 3.3)
            }

            if (Input.GetKeyDown(KeyCode.R)) { Seed++; NewRun(); return; }
            if (Input.GetKeyDown(KeyCode.E))
            {
                int cand = sim.DodgeEquipCandidate();
                if (s.DodgeSkillSlot >= 0) sim.EquipDodge(-1);
                else if (cand >= 0) sim.EquipDodge(cand);
            }
            input.Poll();

            float dt = Mathf.Min(Time.deltaTime, MaxFrameCatchUp);
            if (slowLeft > 0f) { slowLeft -= Time.unscaledDeltaTime; dt *= PickSlowScale; }
            accumulator += dt;
            while (accumulator >= Balance.Dt)
            {
                accumulator -= Balance.Dt;
                InputFrame frame = input.Consume();
                tickWatch.Restart();
                sim.Step(frame);
                tickWatch.Stop();
                overlay.RecordTick(tickWatch.Elapsed.TotalMilliseconds, s.Events.Count);
                Dispatch(s.Events);
                if (s.Phase != RunPhase.Playing && s.Phase != RunPhase.Ended) { OpenPanel(s); accumulator = 0f; break; }
            }

            Render(s.Phase == RunPhase.Playing ? accumulator / Balance.Dt : 1f);
            fx.Render(Time.deltaTime);

            // 30초마다 "지금까지 얻은 혼불"만 기록 — 강제 종료돼도 다음 실행 때 정산 (기획서 12.8)
            if (s.Phase == RunPhase.Playing)
            {
                unsettledTimer += Time.deltaTime;
                if (unsettledTimer >= 30f)
                {
                    unsettledTimer = 0f;
                    meta.UnsettledEmbers = Rewards.Preview(s, meta);
                    SaveFile.Save(meta);
                }
            }
        }

        void LateUpdate()
        {
            if (follow != null && player != null) follow.Follow(player.Transform.position, Time.deltaTime);
        }

        /// <summary>선택이 끝난 뒤: 다음 창이 있으면 열고, 판으로 돌아가면 1초 느려짐(고른 것이 바로 보이게).</summary>
        void AfterChoice(RunPhase before)
        {
            RunState s = sim.State;
            if (s.Phase == RunPhase.Playing) { slowLeft = PickSlowSeconds; return; }
            if (s.Phase != before) OpenPanel(s);
        }

        void OpenPanel(RunState s)
        {
            if (s.Phase == RunPhase.ChoosingCard) cards.Open(s);
            else if (s.Phase == RunPhase.ChoosingSoul) souls.Open();
            else if (s.Phase == RunPhase.ChoosingFusion) fusions.Open();
        }

        void Render(float alpha)
        {
            RunState s = sim.State;
            objects.Render(s);
            fields.Render(s);
            telegraphs.Render(s);
            pickups.Render(s, alpha);
            enemies.Render(s, alpha);
            clones.Render(s, alpha);
            player.Render(s, alpha);
            projectiles.Render(s, alpha);
        }

        /// <summary>틱마다 생긴 사건을 화면 쪽에 나눠 줌: 순간 이펙트(FxBridge). 소리는 M5(AudioBridge).</summary>
        void Dispatch(SimEvents events)
        {
            fx.OnTick(events);
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent ev = events[i];
                if (ev.Type == SimEventType.EliteSpawned) Notice("정예 출현");
                else if (ev.Type == SimEventType.WaveStarted) Notice("포위 물결");
                else if (ev.Type == SimEventType.ObjectUsed) Notice(ev.Arg == (int)MapObjectKind.Fountain ? "회복의 샘: 체력 회복" : "경험의 제단: 60초 경험치 ×1.5");
                else if (ev.Type == SimEventType.FusionDone && ev.Arg >= 0) Notice("합성: " + SkillCatalog.All[ev.Arg].Name);
                if (ev.Type == SimEventType.RunEnded) FinishRun();
                if (ev.Type == SimEventType.RunEnded)
                    UnityEngine.Debug.Log("[Vessel] run ended: " + (RunEndReason)ev.Arg + " at " + ev.Value.ToString("0.0") + "s, kills " + sim.State.Kills + ", level " + sim.State.Level);
            }
        }

        void OnGUI()
        {
            RunState s = State;
            if (s == null) return;
            hud.Draw(s, icons, GameCamera, sim.DodgeEquipCandidate());
            GUI.Label(new Rect(Screen.width - 260 * GuiKit.Scale, 76 * GuiKit.Scale, 250 * GuiKit.Scale, 30 * GuiKit.Scale), "혼불 +" + Rewards.Preview(s, meta), GuiKit.Small);
            if (noticeLeft > 0f)
            {
                // 가운데 위 알림 한 줄 2초 (기획서 12.3 S06)
                noticeLeft -= Time.unscaledDeltaTime;
                GUI.Label(new Rect(0, 70 * GuiKit.Scale, Screen.width, 40 * GuiKit.Scale), notice, GuiKit.Big);
            }
            RunPhase before = s.Phase;
            bool acted = false;
            if (before == RunPhase.ChoosingCard) acted = cards.Draw(sim, icons);
            else if (before == RunPhase.ChoosingSoul) acted = souls.Draw(sim, icons);
            else if (before == RunPhase.ChoosingFusion) acted = fusions.Draw(sim, icons);
            if (acted) AfterChoice(before);
            overlay.Draw(s, Seed);
        }

        /// <summary>판 끝: 보상 반영 → 저장(기획서 12.8 "판 종료 때"). 결과 화면 S13은 M5.</summary>
        void FinishRun()
        {
            meta.UnsettledEmbers = 0;
            RunResult r = RunResult.From(sim.State);
            RewardSummary sum = Rewards.Apply(meta, r);
            SaveFile.Save(meta);
            Notice((r.Victory ? "구역 돌파" : "그릇이 깨졌다") + " · 혼불 +" + sum.Embers + " (보유 " + meta.Embers + ") · 윤회 " + sum.StageAfter + (sum.NewUnlocks.Count > 0 ? " · 새로 열림 " + sum.NewUnlocks.Count : ""));
            noticeLeft = 6f;
        }

        void Notice(string text)
        {
            notice = text;
            noticeLeft = 2f;
        }

        void OnDestroy()
        {
            ClearViews();
        }
    }
}
