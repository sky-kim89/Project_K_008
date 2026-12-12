namespace Vessel.View
{
    using System.Diagnostics;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 판 하나(S06 + 겹치는 창 S07·S08·S09·S11·S12, 기획서 12.2): RunSim을 만들고 고정 틱(1/30초)으로 Step,
    /// 사건 배분(이펙트·소리·숫자·흔들림·HUD 반짝), 그리기(직전·현재 틱 보간). M4까지 VesselGame에 있던 판 코드를 옮김.
    /// 판이 끝나면(사망 1.2초·그 밖 0.5초 연출 뒤) ReadyForResult → VesselGame이 Flow.FinishRun → 결과 화면.
    /// 로직은 코어에만 — 여기는 얇게.
    /// </summary>
    public sealed class RunSession
    {
        const float MaxFrameCatchUp = 0.25f; // 한 프레임에 따라잡을 최대 시간
        // 카드를 고른 직후 느려짐 (기획서 4.2). M7a: 1초 동안 0.35배로 뚝 떨어졌다가 갑자기 1배로 돌아오는 게 "버벅임"처럼 보여서
        // 0.6초 동안 0.5배 → 1배로 부드럽게 돌아오게 바꿈(그동안 창 무적 1초가 지켜 줌 — Balance.AfterChoiceIFrames).
        const float PickSlowSeconds = 0.6f, PickSlowScale = 0.5f;
        const float EliteSlowSeconds = 0.2f, EliteSlowScale = 0.3f; // 정예·보스 처치 0.2초 느려짐 (12.6)
        const float BigHit = 60f;            // 이만큼 넘는 합산 숫자는 크게(금색)
        const float FinalWaveAt = 600f;      // 10:00부터 BGM Battle(최종 물결, 기획서 12.7)

        readonly VesselGame g;
        public readonly RunSim Sim;
        public readonly ulong Seed;
        readonly VesselInput input = new VesselInput();
        readonly CardPanel cards = new CardPanel();
        readonly SoulChoicePanel souls = new SoulChoicePanel();
        readonly FusionPanel fusions = new FusionPanel();
        readonly PausePanel pause = new PausePanel();
        readonly HudView hud = new HudView();
        readonly TutorialHints tutorial = new TutorialHints();
        readonly BossIntro bossIntro = new BossIntro();
        readonly HitTally tally = new HitTally(160);
        readonly TallyOut[] tallyOut = new TallyOut[64];
        readonly Stopwatch tickWatch = new Stopwatch();

        readonly GroundView ground;
        readonly PlayerView player;
        readonly EnemyViews enemies;
        readonly ProjectileViews projectiles;
        readonly PickupViews pickups;
        readonly FieldViews fields;
        readonly CloneViews clones;
        readonly TelegraphViews telegraphs;
        readonly MapObjectViews objects;
        readonly FxBridge fx;

        float accumulator, slowLeft, slowTotal = PickSlowSeconds, slowScale = PickSlowScale, unsettledTimer, endTimer = -1f;
        bool slowEase;                       // M7a: 카드 뒤 느려짐은 점점 원래 속도로
        float bossFocus;                     // M6: 보스 등장 때 카메라를 보스 쪽으로 당기는 남은 시간 (기획서 12.5)
        Vector3 bossFocusAt;
        string notice = "";
        float noticeLeft;
        bool wasPaused;
        string atkCue;

        // 머리 위 글자 (S10 보상 알림)
        const int MaxToasts = 6;
        readonly Vector3[] toastPos = new Vector3[MaxToasts];
        readonly string[] toastText = new string[MaxToasts];
        readonly float[] toastAge = new float[MaxToasts];
        int toastCount;

        public bool ReadyForResult { get; private set; }
        public RunState State { get { return Sim.State; } }

        public RunSession(VesselGame host, string job, int zone, ulong seed, bool tutorialRun)
        {
            g = host;
            Seed = seed;
            RunConfig config = Rewards.MakeConfig(g.Meta, job, zone, seed);
            config.AutoUltimate = g.Settings.AutoUltimate;
            Sim = new RunSim(config);
            // M7a 버벅임: 원작 이펙트 그림을 판 도중 처음 칠하지 않게 지금 전부 칠해 둠(타이틀·성소에서 대부분 이미 칠함)
            FxArt.PrewarmAll();
            Transform root = g.transform;
            ground = new GroundView(root, g.Catalog, Sim.State);
            fields = new FieldViews(root);
            objects = new MapObjectViews(root);
            telegraphs = new TelegraphViews(root);
            pickups = new PickupViews(root);
            enemies = new EnemyViews(root, g.Catalog);
            clones = new CloneViews(root);
            player = new PlayerView(root, g.Catalog, job);
            projectiles = new ProjectileViews(root);
            fx = new FxBridge(root);
            hud.KeyHints = g.Settings.KeyHints;
            atkCue = job == "archer" ? "ATK_Archer" : job == "fire_mage" ? "ATK_Mage" : "ATK_Knight";
            Render(1f);
            if (g.Follow != null) g.Follow.Snap(player.Transform.position);
            g.Audio.PlayBgm("InGame");
            UnityEngine.Debug.Log("[Vessel] 판 시작: " + Names.Job(job) + " · " + zone + "구역 · 시드 " + seed + (tutorialRun ? " · 튜토리얼" : ""));
            if (Sim.State.Phase == RunPhase.ChoosingCard) OpenPanel(Sim.State); // 첫 숨(각인): 시작 레벨 카드
        }

        bool Choosing(RunState s) { return s.Phase == RunPhase.ChoosingCard || s.Phase == RunPhase.ChoosingSoul || s.Phase == RunPhase.ChoosingFusion; }

        /// <summary>Esc/Start로 일시정지를 열 수 있는 때(선택 창·끝난 뒤엔 안 열림).</summary>
        public bool CanPause { get { return endTimer < 0f && Sim.State.Phase == RunPhase.Playing; } }

        public void Update()
        {
            RunState s = Sim.State;
            if (endTimer >= 0f)
            {
                endTimer -= Time.unscaledDeltaTime;
                Render(1f);
                fx.Render(Time.unscaledDeltaTime);
                if (endTimer < 0f) ReadyForResult = true;
                return;
            }
            if (g.Flow.Paused)
            {
                if (!wasPaused) { pause.Open(s); g.Nav.Reset(0); wasPaused = true; }
                Render(1f);
                return;
            }
            wasPaused = false;
            tutorial.Update(s, g.Meta);

            if (Input.GetKeyDown(KeyCode.F3)) g.Overlay.Toggle();
            if (Input.GetKeyDown(KeyCode.F8)) s.Config.AutoUltimate = !s.Config.AutoUltimate;

            if (Choosing(s))
            {
                RunPhase before = s.Phase;
                bool acted = before == RunPhase.ChoosingCard ? cards.HandleInput(Sim)
                           : before == RunPhase.ChoosingSoul ? souls.HandleInput(Sim)
                           : fusions.HandleInput(Sim);
                if (acted) AfterChoice(before);
                Render(1f);
                fx.Render(Time.unscaledDeltaTime);
                FlushNumbers();
                return; // 고르는 동안 게임 정지 (기획서 3.3)
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                int cand = Sim.DodgeEquipCandidate();
                if (s.DodgeSkillSlot >= 0) Sim.EquipDodge(-1);
                else if (cand >= 0) Sim.EquipDodge(cand);
            }
            input.Poll();

            float dt = Mathf.Min(Time.deltaTime, MaxFrameCatchUp);
            if (slowLeft > 0f)
            {
                slowLeft -= Time.unscaledDeltaTime;
                float k = slowEase ? Mathf.Lerp(1f, slowScale, Mathf.Clamp01(slowLeft / slowTotal)) : slowScale; // 카드 뒤: 점점 1배로
                dt *= k;
            }
            accumulator += dt;
            while (accumulator >= Balance.Dt)
            {
                accumulator -= Balance.Dt;
                InputFrame frame = input.Consume();
                tickWatch.Restart();
                Sim.Step(frame);
                tickWatch.Stop();
                g.Overlay.RecordTick(tickWatch.Elapsed.TotalMilliseconds, s.Events.Count);
                Dispatch(s.Events);
                if (s.Phase == RunPhase.BossIntro) continue; // M6: 보스 이름 띠 1.5초 — 코어가 틱만 셈(판 정지), 창 없음
                if (s.Phase != RunPhase.Playing && s.Phase != RunPhase.Ended) { OpenPanel(s); accumulator = 0f; break; }
                if (s.Phase == RunPhase.Ended) break;
            }

            Render(s.Phase == RunPhase.Playing ? accumulator / Balance.Dt : 1f);
            if (bossFocus > 0f) bossFocus -= Time.unscaledDeltaTime;
            fx.Render(Time.deltaTime);
            FlushNumbers();
            if (s.Player.Hp > 0f && s.Player.Hp < s.Player.MaxHp * 0.3f) g.Audio.Play("heartbeat"); // 심장 박동(낮게) — 예산 0.9초 간격
            if (s.TimeSeconds >= FinalWaveAt && hud.BossId == 0) g.Audio.PlayBgm("Battle");

            // 30초마다 "지금까지 얻은 혼불"만 기록 — 강제 종료돼도 다음 실행 때 정산 (기획서 12.8)
            if (s.Phase == RunPhase.Playing)
            {
                unsettledTimer += Time.deltaTime;
                if (unsettledTimer >= 30f)
                {
                    unsettledTimer = 0f;
                    g.Meta.UnsettledEmbers = Rewards.Preview(s, g.Meta);
                    g.SaveNow();
                }
            }
        }

        public void LateUpdate()
        {
            if (g.Follow == null || player == null) return;
            Vector3 target = player.Transform.position;
            if (bossFocus > 0.5f) target = Vector3.Lerp(target, bossFocusAt, 0.6f); // 보스 등장: 0.5초 보스 쪽으로 → 복귀 (12.5)
            g.Follow.Follow(target, Time.unscaledDeltaTime);
        }

        /// <summary>선택이 끝난 뒤: 고르며 생긴 사건(강화 반짝·소리)을 배분, 다음 창이 있으면 열고, 판으로 돌아가면 1초 느려짐.</summary>
        void AfterChoice(RunPhase before)
        {
            RunState s = Sim.State;
            g.Audio.Play(before == RunPhase.ChoosingCard ? "card" : "UI_Click");
            Dispatch(s.Events);
            s.Events.Clear(); // 다음 Step이 지우기 전에 또 고르면 같은 사건을 두 번 배분하지 않게
            if (s.Phase == RunPhase.Playing) { Slow(PickSlowSeconds, PickSlowScale, true); return; }
            if (s.Phase != before) OpenPanel(s);
        }

        void Slow(float seconds, float scale, bool ease)
        {
            slowLeft = slowTotal = seconds;
            slowScale = scale;
            slowEase = ease;
        }

        void OpenPanel(RunState s)
        {
            g.Audio.Play("UI_Popup_Open");
            if (s.Phase == RunPhase.ChoosingCard) cards.Open(s);
            else if (s.Phase == RunPhase.ChoosingSoul) souls.Open();
            else if (s.Phase == RunPhase.ChoosingFusion) fusions.Open();
        }

        void Render(float alpha)
        {
            RunState s = Sim.State;
            objects.Render(s);
            fields.Render(s);
            telegraphs.Render(s);
            pickups.Render(s, alpha);
            enemies.Render(s, alpha);
            clones.Render(s, alpha);
            player.Render(s, alpha);
            projectiles.Render(s, alpha);
        }

        /// <summary>틱마다 생긴 사건 → 이펙트·소리·숫자·흔들림·HUD (기획서 12.6·12.7).</summary>
        void Dispatch(SimEvents events)
        {
            fx.OnTick(events);
            RunState s = Sim.State;
            float now = Time.unscaledTime;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent ev = events[i];
                switch (ev.Type)
                {
                    case SimEventType.EnemyHit:
                        tally.Add(ev.Id, ev.Pos, ev.Value, false, now);
                        g.Audio.Play(atkCue);
                        break;
                    case SimEventType.EnemyDied:
                        g.Audio.Play("kill");
                        if (ev.Arg == Enemies.Boss)
                        {
                            Slow(1f, EliteSlowScale, false); // 보스 처치: 크게 느려짐 + 큰 터짐 (12.6)
                            fx.Flash(ViewKit.ToWorld(ev.Pos), 9f, new Color(0.7f, 0.9f, 1f), 1.2f);
                            g.Follow?.Shake(0.6f);
                            g.Audio.Play("elite_kill");
                            g.Audio.Play("victory");
                        }
                        else if (ev.Arg == Enemies.Elite)
                        {
                            Slow(EliteSlowSeconds, EliteSlowScale, false);
                            fx.Flash(ViewKit.ToWorld(ev.Pos), 5f, Color.white, 0.5f);
                            g.Audio.Play("elite_kill");
                        }
                        else fx.Flash(ViewKit.ToWorld(ev.Pos), 0.9f, new Color(1f, 1f, 1f, 0.6f), 0.15f);
                        break;
                    case SimEventType.PlayerHit:
                        g.Follow?.Shake(0.15f);
                        g.Audio.Play("hurt");
                        if (g.Settings.DamageNumbers) g.Numbers.Show(ViewKit.ToWorld(ev.Pos), ev.Value, false, true);
                        break;
                    case SimEventType.SkillFired:
                        if (ev.Arg >= 0 && ev.Arg < SkillCatalog.All.Length) g.Audio.Play(SkillCatalog.All[ev.Arg].SfxKey);
                        break;
                    case SimEventType.Explosion:
                        if (ev.Id >= 2 && ev.Value >= 2.5f) g.Follow?.Shake(0.15f); // 완성(색 단계 2) 큰 폭발만
                        break;
                    case SimEventType.UltimateFired:
                        g.Follow?.Shake(0.5f);
                        break;
                    case SimEventType.LevelUp:
                        fx.Flash(player.Transform.position, 6f, new Color(1f, 0.85f, 0.35f), 0.5f); // 금빛 고리 (12.6)
                        hud.FlashXp();
                        g.Audio.Play("levelup");
                        break;
                    case SimEventType.SkillStageUp: hud.PulseSlot(ev.Id); break;
                    case SimEventType.TalentRaised:
                        if (ev.Arg >= 0 && ev.Arg < Talents.All.Length) hud.PulseTalent(s, Talents.All[ev.Arg]);
                        break;
                    case SimEventType.PassiveRaised:
                        if (ev.Arg >= 0 && ev.Arg < Passives.All.Length) hud.PulsePassive(s, Passives.All[ev.Arg]);
                        break;
                    case SimEventType.SoulAbsorbed:
                        hud.PulseSouls();
                        g.Audio.Play("soul");
                        fx.Flash(player.Transform.position, 3f, new Color(0.8f, 0.65f, 1f), 0.6f);
                        break;
                    case SimEventType.FusionDone:
                        if (ev.Arg >= 0)
                        {
                            Notice("합성: " + SkillCatalog.All[ev.Arg].Name);
                            g.Audio.Play("fusion");
                            g.Follow?.Shake(0.4f);
                            hud.PulseSlot(ev.Id);
                        }
                        break;
                    case SimEventType.PickupTaken:
                        g.Audio.Play(ev.Arg == 0 ? "orb" : "UI_Popup_Open");
                        break;
                    case SimEventType.EliteSpawned: Notice("정예 출현"); g.Audio.Play("telegraph"); break;
                    case SimEventType.WaveStarted: Notice("포위 물결"); break;
                    case SimEventType.BossSpawned:
                        hud.BossId = ev.Id;
                        bossIntro.Start(Names.Boss(s.Config.ZoneIndex));
                        g.Audio.PlayBgm("Boss");
                        g.Audio.Play("SKILL_BossSlam");
                        bossFocus = 1f;
                        bossFocusAt = ViewKit.ToWorld(ev.Pos);
                        g.Follow?.Shake(0.3f);
                        break;
                    case SimEventType.BossPattern:
                        // M6: 패턴마다 원작 보스 소리(망치·융기 BossSlam, 창·일제사 BossCharge, 육방 파쇄 BossEnrage)
                        if (ev.Arg >= 0 && ev.Arg < CrystalGolem.Patterns.Length) g.Audio.Play(CrystalGolem.Patterns[ev.Arg].SfxKey);
                        break;
                    case SimEventType.BossEnraged:
                        Notice(ev.Arg >= 2 ? "결정 골렘 광폭 · 제한 시간 넘김" : "결정 골렘 광폭 · 예고가 빨라짐");
                        g.Audio.Play("boss_enrage");
                        g.Follow?.Shake(0.35f);
                        break;
                    case SimEventType.ObjectUsed:
                    {
                        bool fountain = ev.Arg == (int)MapObjectKind.Fountain;
                        Notice(fountain ? "회복의 샘: 체력 회복" : "경험의 제단: 60초 경험치 ×1.5");
                        Toast(ViewKit.ToWorld(ev.Pos), fountain ? "체력 회복" : "경험치 ×1.5");
                        g.Audio.Play("soul");
                        break;
                    }
                    case SimEventType.Revived: Notice("질긴 혼: 다시 일어남"); break;
                    case SimEventType.ChoiceShield:
                        // M7a: 창이 닫힌 뒤 무적 1초 — 혼빛 고리 한 번 + 그동안 몸 깜빡임(PlayerView, IFrames)
                        fx.Flash(player.Transform.position, 2.6f, SkillFxView.Soul, 0.45f);
                        break;
                    case SimEventType.RunEnded:
                    {
                        var reason = (RunEndReason)ev.Arg;
                        endTimer = reason == RunEndReason.Died ? 1.2f : reason == RunEndReason.Won ? 1.5f : 0.5f; // 죽음: 1초 느려짐 → 결과 (12.6), 승리: 보스 터짐을 보고
                        if (reason == RunEndReason.Died)
                        {
                            g.Audio.Play("death");
                            fx.Flash(player.Transform.position, 8f, new Color(0.55f, 0.85f, 1f), 1.1f); // 혼불이 흩어짐
                        }
                        g.Audio.PlayBgm(null); // BGM 끊김
                        UnityEngine.Debug.Log("[Vessel] 판 끝: " + reason + " " + ev.Value.ToString("0.0") + "초, 처치 " + s.Kills + ", 레벨 " + s.Level);
                        break;
                    }
                }
            }
        }

        void FlushNumbers()
        {
            int n = tally.Flush(Time.unscaledTime, tallyOut);
            if (!g.Settings.DamageNumbers) return;
            for (int i = 0; i < n; i++) g.Numbers.Show(ViewKit.ToWorld(tallyOut[i].Pos), tallyOut[i].Amount, tallyOut[i].Amount >= BigHit, false);
        }

        void Notice(string text)
        {
            notice = text;
            noticeLeft = 2f;
        }

        void Toast(Vector3 world, string text)
        {
            if (toastCount >= MaxToasts) return;
            toastPos[toastCount] = world;
            toastText[toastCount] = text;
            toastAge[toastCount] = 0f;
            toastCount++;
        }

        public void OnGui()
        {
            RunState s = Sim.State;
            Camera cam = g.GameCamera;
            hud.Draw(s, g.Meta, g.Icons, cam, Sim.DodgeEquipCandidate());
            DrawToasts(cam);
            g.Numbers.DrawFallback(cam, GuiKit.Label);
            if (noticeLeft > 0f)
            {
                // 가운데 위 알림 한 줄 2초 (기획서 12.3 S06) + 화면 위 토스트 (S10)
                if (Event.current.type == EventType.Repaint) noticeLeft -= Time.unscaledDeltaTime;
                GuiKit.Shadowed(new Rect(0, 100 * GuiKit.Scale, Screen.width, 40 * GuiKit.Scale), notice, GuiKit.Big);
            }
            bossIntro.Draw();

            if (endTimer >= 0f)
            {
                bool died = s.EndReason == RunEndReason.Died;
                GuiKit.Dim(0.3f * (1f - Mathf.Clamp01(endTimer)));
                string endText = died ? "그릇이 깨졌다" : s.EndReason == RunEndReason.GaveUp ? "환생" : s.EndReason == RunEndReason.Won ? "구역 돌파" : "시간 초과";
                GuiKit.Shadowed(new Rect(0, Screen.height * 0.4f, Screen.width, 60 * GuiKit.Scale), endText, GuiKit.Big);
                return;
            }
            if (g.Flow.Paused) { pause.Draw(g, s); return; }

            RunPhase before = s.Phase;
            bool acted = false;
            if (before == RunPhase.ChoosingCard) acted = cards.Draw(Sim, g.Icons);
            else if (before == RunPhase.ChoosingSoul) acted = souls.Draw(Sim, g.Icons);
            else if (before == RunPhase.ChoosingFusion) acted = fusions.Draw(Sim, g.Icons);
            if (acted) AfterChoice(before);
            tutorial.Draw(); // 카드 창의 어두운 막 위에 보이게 마지막에
            g.Overlay.Draw(s, (int)(Seed % int.MaxValue));
        }

        void DrawToasts(Camera cam)
        {
            if (cam == null) return;
            float sc = GuiKit.Scale;
            for (int i = toastCount - 1; i >= 0; i--)
            {
                if (Event.current.type == EventType.Repaint) toastAge[i] += Time.unscaledDeltaTime;
                if (toastAge[i] > 1.6f)
                {
                    int last = --toastCount;
                    toastPos[i] = toastPos[last]; toastText[i] = toastText[last]; toastAge[i] = toastAge[last];
                    continue;
                }
                Vector3 sp = cam.WorldToScreenPoint(toastPos[i] + new Vector3(0f, 1.2f + toastAge[i] * 0.6f, 0f));
                GuiKit.Shadowed(new Rect(sp.x - 150 * sc, Screen.height - sp.y - 16 * sc, 300 * sc, 32 * sc), "<color=#ffe08a>" + toastText[i] + "</color>", GuiKit.Center);
            }
        }

        /// <summary>포기(일시정지 → 확인). 판이 끝나고 결과로.</summary>
        public void GiveUp()
        {
            Sim.GiveUp();
            Dispatch(Sim.State.Events);
            Sim.State.Events.Clear();
        }

        public void Destroy()
        {
            ground.Destroy(); fields.Destroy(); objects.Destroy(); telegraphs.Destroy(); pickups.Destroy();
            enemies.Destroy(); clones.Destroy(); player.Destroy(); projectiles.Destroy(); fx.Destroy();
        }
    }
}
