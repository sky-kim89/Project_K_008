namespace Vessel.View
{
    using System.Diagnostics;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Sim;

    /// <summary>
    /// 진입점(장면에 하나). RunSim을 만들고, 프레임 시간을 모아 고정 틱(1/30초)으로 Step,
    /// 사건 배분, 그리기(직전 틱과 현재 틱 사이 보간). R = 다시 시작(시드 +1), F3 = 개발 표시.
    /// 로직은 코어에만 둔다 — 여기는 얇게.
    /// </summary>
    public sealed class VesselGame : MonoBehaviour
    {
        [Tooltip("메뉴가 채움: Assets/_vessel/Data/VesselAssets.asset")]
        public VesselAssets Catalog;
        public Camera GameCamera;
        public int Seed = 1;

        const float MaxFrameCatchUp = 0.25f; // 한 프레임에 따라잡을 최대 시간(멈췄다 돌아올 때 몰아서 돌지 않게)

        RunSim sim;
        float accumulator;
        readonly VesselInput input = new VesselInput();
        readonly DebugOverlay overlay = new DebugOverlay();
        readonly Stopwatch tickWatch = new Stopwatch();
        VesselCamera follow;
        GroundView ground;
        PlayerView player;
        EnemyViews enemies;
        ProjectileViews projectiles;
        PickupViews pickups;

        public RunState State { get { return sim != null ? sim.State : null; } }

        void Start()
        {
            if (GameCamera == null) GameCamera = Camera.main;
            if (GameCamera != null) follow = new VesselCamera(GameCamera);
            NewRun();
        }

        void NewRun()
        {
            ClearViews();
            sim = new RunSim(new RunConfig { Seed = (ulong)Mathf.Max(1, Seed) });
            accumulator = 0f;
            ground = new GroundView(transform, Catalog, sim.State);
            pickups = new PickupViews(transform);
            enemies = new EnemyViews(transform);
            player = new PlayerView(transform);
            projectiles = new ProjectileViews(transform);
            Render(1f);
            if (follow != null) follow.Snap(player.Transform.position);
        }

        void ClearViews()
        {
            if (ground != null) ground.Destroy();
            if (pickups != null) pickups.Destroy();
            if (enemies != null) enemies.Destroy();
            if (player != null) player.Destroy();
            if (projectiles != null) projectiles.Destroy();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.R)) { Seed++; NewRun(); }
            if (Input.GetKeyDown(KeyCode.F3)) overlay.Toggle();
            input.Poll();

            accumulator += Mathf.Min(Time.deltaTime, MaxFrameCatchUp);
            while (accumulator >= Balance.Dt)
            {
                accumulator -= Balance.Dt;
                InputFrame frame = input.Consume();
                tickWatch.Restart();
                sim.Step(frame);
                tickWatch.Stop();
                overlay.RecordTick(tickWatch.Elapsed.TotalMilliseconds, sim.State.Events.Count);
                Dispatch(sim.State.Events);
            }

            Render(accumulator / Balance.Dt);
        }

        void LateUpdate()
        {
            if (follow != null && player != null) follow.Follow(player.Transform.position, Time.deltaTime);
        }

        void Render(float alpha)
        {
            RunState s = sim.State;
            pickups.Render(s, alpha);
            enemies.Render(s, alpha);
            player.Render(s, alpha);
            projectiles.Render(s, alpha);
        }

        /// <summary>
        /// 틱마다 생긴 사건을 화면 쪽에 나눠 줌. M1은 번쩍임을 상태(HitFlash)로 그려서 따로 할 일이 없음.
        /// M2부터 이펙트·소리·숫자가 여기서 갈라짐(FxBridge·AudioBridge).
        /// </summary>
        void Dispatch(SimEvents events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent ev = events[i];
                switch (ev.Type)
                {
                    case SimEventType.RunEnded:
                        UnityEngine.Debug.Log("[Vessel] run ended: " + (RunEndReason)ev.Arg + " at " + ev.Value.ToString("0.0") + "s, kills " + sim.State.Kills);
                        break;
                }
            }
        }

        void OnGUI()
        {
            overlay.Draw(State, Seed);
        }

        void OnDestroy()
        {
            ClearViews();
        }
    }
}
