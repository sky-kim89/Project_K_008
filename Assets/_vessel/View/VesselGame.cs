namespace Vessel.View
{
    using System.Diagnostics;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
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
        FxBridge fx;

        public RunState State { get { return sim != null ? sim.State : null; } }

        void Start()
        {
            if (GameCamera == null) GameCamera = Camera.main;
            if (GameCamera != null) follow = new VesselCamera(GameCamera);
            icons = new IconBridge(Catalog);
            GuiKit.Init(Catalog != null ? Catalog.UiFont : null);
            NewRun();
        }

        void NewRun()
        {
            ClearViews();
            sim = new RunSim(new RunConfig { Seed = (ulong)Mathf.Max(1, Seed), JobId = JobId, AutoUltimate = AutoUltimate });
            accumulator = 0f;
            slowLeft = 0f;
            ground = new GroundView(transform, Catalog, sim.State);
            fields = new FieldViews(transform);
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
            if (s.Phase == RunPhase.ChoosingCard)
            {
                if (cards.HandleInput(sim) && s.Phase == RunPhase.Playing) slowLeft = PickSlowSeconds;
                Render(1f);
                fx.Render(Time.unscaledDeltaTime);
                return; // 카드 고르는 동안 게임 정지 (기획서 3.3)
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
                if (s.Phase == RunPhase.ChoosingCard) { cards.Open(s); accumulator = 0f; break; }
            }

            Render(s.Phase == RunPhase.Playing ? accumulator / Balance.Dt : 1f);
            fx.Render(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (follow != null && player != null) follow.Follow(player.Transform.position, Time.deltaTime);
        }

        void Render(float alpha)
        {
            RunState s = sim.State;
            fields.Render(s);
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
                if (ev.Type == SimEventType.RunEnded)
                    UnityEngine.Debug.Log("[Vessel] run ended: " + (RunEndReason)ev.Arg + " at " + ev.Value.ToString("0.0") + "s, kills " + sim.State.Kills + ", level " + sim.State.Level);
            }
        }

        void OnGUI()
        {
            RunState s = State;
            if (s == null) return;
            hud.Draw(s, icons, GameCamera, sim.DodgeEquipCandidate());
            if (s.Phase == RunPhase.ChoosingCard && cards.Draw(sim, icons) && s.Phase == RunPhase.Playing) slowLeft = PickSlowSeconds;
            overlay.Draw(s, Seed);
        }

        void OnDestroy()
        {
            ClearViews();
        }
    }
}
