using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // One scene for every floor boss, the dungeon's and the boss portal's: each one with a Boss Visual and boss actions shows up on its own.
    [DefaultExecutionOrder(-200)]
    public sealed class SoulBossPractice : MonoBehaviour
    {
        public SoulDungeonData Dungeon;
        [Tooltip("The floor whose boss the scene opens on (the nearest practicable one if it has none).")]
        public int Floor = 8;
        [Tooltip("Open on the boss portal's boss of that floor rather than the dungeon's.")]
        public bool Challenge;
        public SoulMonsterData Boss { get; private set; }
        public int[] Floors { get; private set; }
        public SoulStatRules Rules;
        public SoulMercenaryData[] Candidates;
        public GameObject CharacterPrefab;
        public Sprite Ground, Arrow, MagicBolt;
        public Camera Camera;
        public SoulGameplayController Controller;
        public int Seed = 807;
        public bool BattleMode, Invulnerable, Loop = true;
        public bool RandomPatterns = true;
        public bool Paused { get; private set; }
        public float Speed { get; private set; } = 1;
        public SoulTelegraphData[] Patterns { get; private set; }
        public SoulDungeonSession Session => Controller.Session;
        public SoulWorldView World { get; private set; }
        public Canvas Controls { get; private set; }
        public int PatternIndex { get; private set; }

        SoulMonsterData clone;
        SoulDungeonData arena;
        SoulMercenaryData[] party;
        TMP_Text status, roster, phase, pauseLabel, loopLabel, invulnerableLabel, modeLabel, patternModeLabel;
        float priorSpeed, priorTimeScale, repeatWait;
        bool forceEnrage, focusPending;
        int positionIndex;
        float simulated;
        string practiceError;

        void Awake()
        {
            priorSpeed = SoulExpeditionRunner.GameSpeed; priorTimeScale = Time.timeScale;
            Time.timeScale = 1;
            Seed = Guid.NewGuid().GetHashCode() & int.MaxValue;
            Floors = PracticeFloors(Dungeon);
            if (Floors.Length == 0) throw new InvalidOperationException("No floor boss has a Boss Visual and boss actions yet.");
            party = PickParty(Candidates, Seed++);
            int floor = Floors.OrderBy(f => Mathf.Abs(f - Floor)).First();
            SelectFloor(floor, Challenge && Practicable(BossOf(Dungeon, floor, true)) || !Practicable(BossOf(Dungeon, floor, false)));
        }

        // A boss joins the practice once it is made for the boss action engine: a Boss Visual and at least one action pattern.
        public static bool Practicable(SoulMonsterData boss)
            => boss != null && boss.BossVisual != null && ActionPatterns(boss).Length > 0;
        public static SoulTelegraphData[] ActionPatterns(SoulMonsterData boss)
            => boss.Telegraphs.Concat(boss.EnrageTelegraphs).Where(p => p != null && p.Action != null).Distinct().ToArray();
        public static SoulMonsterData BossOf(SoulDungeonData dungeon, int floor, bool challenge)
            => !challenge ? dungeon.Roster(floor).Boss : floor >= 1 && floor <= dungeon.ChallengeBosses.Length ? dungeon.ChallengeBosses[floor - 1] : null;
        // Floors with a practicable boss, in the dungeon or the boss portal.
        public static int[] PracticeFloors(SoulDungeonData dungeon)
            => Enumerable.Range(1, dungeon.Floors.Length)
                .Where(f => Practicable(BossOf(dungeon, f, false)) || Practicable(BossOf(dungeon, f, true))).ToArray();

        // A floor button keeps the dungeon/portal choice when that floor has it, otherwise takes the one it has.
        void PickFloor(int floor) => SelectFloor(floor, Challenge ? Practicable(BossOf(Dungeon, floor, true)) : !Practicable(BossOf(Dungeon, floor, false)));

        public void SelectFloor(int floor, bool challenge = false)
        {
            var boss = BossOf(Dungeon, floor, challenge);
            if (!Practicable(boss)) throw new ArgumentException((challenge ? "Portal " : "Floor ") + floor + " has no practicable boss.");
            Floor = floor; Challenge = challenge;
            Boss = boss;
            Patterns = ActionPatterns(Boss);
            PatternIndex = 0; forceEnrage = false; positionIndex = 0;
            if (Controls != null) Destroy(Controls.gameObject);
            BuildControls();
            ResetRun();
        }

        public static SoulMercenaryData[] PickParty(SoulMercenaryData[] candidates, int seed)
        {
            var choices = candidates.Distinct().ToArray();
            if (choices.Length < 5) throw new InvalidOperationException("Practice requires five different mercenary templates.");
            var random = new System.Random(seed);
            for (int i = 0; i < 5; i++) { int pick = random.Next(i, choices.Length); (choices[i], choices[pick]) = (choices[pick], choices[i]); }
            return choices.Take(5).ToArray();
        }

        public void RerollParty() { party = PickParty(Candidates, Seed++); ResetRun(); }

        public void SelectPattern(int index)
        {
            PatternIndex = Mathf.Clamp(index, 0, Patterns.Length - 1);
            BattleMode = false;
            ResetRun();
        }

        public void SetBattleMode(bool value) { BattleMode = value; ResetRun(); }
        public void ToggleInvulnerable() { Invulnerable = !Invulnerable; ResetRun(); }
        public void TogglePatternMode() { RandomPatterns = !RandomPatterns; ResetRun(); }
        public void ToggleEnrage() { forceEnrage = !Session.Monsters[0].Enraged; ResetRun(); }
        public void MoveObservers() { BattleMode = false; positionIndex = (positionIndex + 1) % 4; ResetRun(); }
        public void TogglePause() { SetPaused(!Paused); }
        public void SetPaused(bool value)
        {
            Paused = value;
            Time.timeScale = value ? 0 : 1;
            SoulExpeditionRunner.GameSpeed = value ? 0 : Speed;
        }
        public void CycleSpeed()
        {
            float[] speeds = { .25f, .5f, 1, 2, 4 };
            int index = Array.FindIndex(speeds, v => Mathf.Approximately(v, Speed));
            Speed = speeds[(index + 1) % speeds.Length];
            if (!Paused) SoulExpeditionRunner.GameSpeed = Speed;
        }

        public void ResetRun()
        {
            practiceError = null;
            if (World != null) { World.gameObject.SetActive(false); Destroy(World.gameObject); }
            if (clone != null) Destroy(clone);
            if (arena != null) Destroy(arena);
            clone = Instantiate(Boss);
            arena = ScriptableObject.CreateInstance<SoulDungeonData>();
            arena.MapRows = string.Join("\n", Enumerable.Range(0, 30).Select(y => y == 0 || y == 29 ? new string('#', 46) : "#" + new string('.', 44) + "#"));
            arena.PartyStart = new Vector2Int(15, 15); arena.Exit = new Vector2Int(44, 1);
            arena.Monsters = new[] { new SoulMonsterSpawn { Monster = clone, Cell = new Vector2Int(23, 15) } };
            var session = new SoulDungeonSession(arena, Rules, party, Seed++);
            session.AutoExplore = false; session.Unattended = true;
            session.PracticeRandomBossPatterns = BattleMode && RandomPatterns;
            Controller.SetPracticeSession(session);
            var boss = session.Monsters[0];
            boss.PreventDeath = true;
            boss.Grant(Dungeon.GuardianPassive(Floor)); // its own floor's control resistance, at practice strength
            if (BattleMode && Invulnerable)
            {
                boss.Stats.Combat.Add(StatType.MaxHp, 100000, "practice");
                boss.Hp = boss.Stats.Total(StatType.MaxHp);
            }
            Vector2[] offsets = { new Vector2(5, 0), new Vector2(-5, 0), new Vector2(0, 5), new Vector2(2, 0) };
            if (!BattleMode)
            {
                var pattern = Patterns[PatternIndex];
                float reach = SoulSkillUsePolicy.Range(boss, pattern.Action.Skill);
                if (pattern.Anchor == SoulAreaAnchor.Forward && (pattern.Shape == SoulAreaShape.Box || pattern.Shape == SoulAreaShape.Cone))
                    reach = Mathf.Min(reach, pattern.Size + pattern.Action.OriginForward);
                for (int i = 0; i < offsets.Length; i++) offsets[i] = Vector2.ClampMagnitude(offsets[i], reach * .7f);
            }
            for (int i = 0; i < session.Mercenaries.Count; i++)
            {
                var hero = session.Mercenaries[i];
                hero.PreventDeath = true;
                Vector2 offset = BattleMode ? new Vector2(-5, 0) : offsets[positionIndex];
                Vector2 formation = new Vector2(i % 2 * .8f, (i - 2) * .9f);
                if (!BattleMode)
                {
                    Vector2 direction = offset.normalized, side = new Vector2(-direction.y, direction.x);
                    formation = direction * formation.x + side * formation.y;
                }
                hero.Position = boss.Position + offset + formation;
                if (!BattleMode || Invulnerable) { hero.Stats.Combat.Add(StatType.MaxHp, 100000, "practice"); hero.Hp = hero.Stats.Total(StatType.MaxHp); }
            }
            for (int i = 0; i < session.Seen.Length; i++)
            {
                if (!session.Seen[i]) session.SeenLog.Add(i);
                if (!session.Explored[i]) session.ExploreLog.Add(i);
                session.Seen[i] = session.Explored[i] = true;
            }
            if (forceEnrage) session.SetPracticeEnrage(true);
            if (!BattleMode)
            {
                if (Patterns[PatternIndex].Action is SoulBossResonanceActionData)
                {
                    var deployment = Patterns.FirstOrDefault(p => p.Action is SoulBossDropActionData);
                    if (deployment != null)
                    {
                        session.PlayPracticePattern(deployment, session.Mercenaries[0]);
                        for (float t = 0; t < deployment.WindUp + deployment.Action.ActiveTime; t += .05f)
                            session.TickPracticePattern(.05f);
                        session.CombatEvents.Clear();
                    }
                }
                if (!session.PlayPracticePattern(Patterns[PatternIndex], session.Mercenaries[0]))
                {
                    practiceError = "시전 실패 · 사거리·자원·상태를 확인하세요";
                    Debug.LogWarning(Patterns[PatternIndex].SkillName + ": " + practiceError);
                }
            }
            var world = new GameObject("Practice World").AddComponent<SoulWorldView>();
            world.Controller = Controller; world.Camera = Camera; world.CharacterPrefab = CharacterPrefab;
            world.AppearanceFloor = Floor;
            world.Ground = Ground; world.Arrow = Arrow; world.MagicBolt = MagicBolt;
            World = world; focusPending = true; repeatWait = 0; simulated = 0;
            SetPaused(false);
        }

        public void AdvanceSimulation(float seconds)
        {
            for (float left = seconds; left > .00001f;)
            {
                float step = Mathf.Min(.05f, left); left -= step;
                if (BattleMode && (!Session.Monsters[0].Alive || Session.Defeated || Session.Finished || Session.Recalled)) break;
                if (!BattleMode) Session.TickPracticePattern(step);
                else
                {
                    Session.Tick(step);
                    if (Invulnerable)
                    {
                        var boss = Session.Monsters[0];
                        boss.Hp = boss.Stats.Total(StatType.MaxHp);
                        foreach (var hero in Session.Mercenaries) if (hero.Alive) hero.Hp = hero.Stats.Total(StatType.MaxHp);
                    }
                }
                simulated += step;
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.P)) TogglePause();
            if (Input.GetKeyDown(KeyCode.R)) ResetRun();
            if (!Paused) AdvanceSimulation(Mathf.Min(Time.unscaledDeltaTime, .1f) * Speed);
            var boss = Session.Monsters[0];
            if (!BattleMode && practiceError == null && boss.BossCast == null && Session.FieldCount == 0 && Session.BossAftermath.Count == 0 && Loop && !Paused)
            {
                repeatWait += Time.unscaledDeltaTime * Speed;
                if (repeatWait >= 1.2f) ResetRun();
            }
            DrawControls();
        }

        void LateUpdate()
        {
            if (World == null || Controls == null) return;
            float panelWidth = 430 * Controls.scaleFactor;
            World.ScreenArea = new Rect(panelWidth, 0, Mathf.Max(1, Screen.width - panelWidth), Screen.height);
            World.ReturnToLeader = false;
            if (!focusPending) return;
            focusPending = false;
            World.FocusOn(Session.Monsters[0].Position + new Vector2(0, -1.4f));
            World.SetZoom(13.5f);
            Camera.transform.position = SoulWorldView.ToWorld(Session.Monsters[0].Position + new Vector2(0, -1.4f)) + Vector3.back * 10;
        }

        void OnDestroy()
        {
            Time.timeScale = priorTimeScale;
            SoulExpeditionRunner.GameSpeed = priorSpeed;
            if (World != null) Destroy(World.gameObject);
            if (Controls != null) Destroy(Controls.gameObject);
            if (clone != null) Destroy(clone);
            if (arena != null) Destroy(arena);
        }

        void BuildControls()
        {
            Controls = SoulUi.OverlayCanvas("Boss Practice Controls", 100);
            var panel = SoulUi.Panel("Practice Panel", Controls.transform, new Color(.045f, .055f, .08f, .98f)).rectTransform;
            SoulUi.Place(panel, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(430, 0));
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 18, 16); layout.spacing = 4; layout.childControlHeight = true;
            layout.childForceExpandHeight = false; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            Label(panel, (Challenge ? "도전 " : "") + Floor + "층 " + Boss.Name + " 패턴 테스트", 28, 36);
            var floors = Row(panel);
            var chosen = new Color(.62f, .42f, .16f);
            int floorIndex = 0;
            foreach (int floor in Floors)
            {
                if (Floors.Length > 8 && floorIndex++ == 5) floors = Row(panel);
                int pick = floor;
                Button(floors, floor + "층", () => PickFloor(pick), floor == Floor ? chosen : (Color?)null);
            }
            // The boss portal's boss of the same floor, when both exist.
            var portal = Button(floors, "도전", () => SelectFloor(Floor, !Challenge), Challenge ? chosen : (Color?)null);
            portal.GetComponentInParent<Button>().interactable = Practicable(BossOf(Dungeon, Floor, !Challenge));
            var modes = Row(panel);
            Button(modes, "패턴 관찰", () => SetBattleMode(false)); Button(modes, "5인 모의전투", () => SetBattleMode(true));
            modeLabel = Label(panel, "", 19, 28);
            // Every pattern on screen at once (a scroll hid everything past the 10th, with no bar to show it was there):
            // a long move set goes three to a row, its names shrinking to fit.
            int columns = Patterns.Length > 12 ? 3 : 2;
            for (int i = 0; i < Patterns.Length; i += columns)
            {
                var row = Row(panel);
                for (int j = i; j < Mathf.Min(i + columns, Patterns.Length); j++)
                {
                    int pick = j;
                    var label = Button(row, (pick + 1) + ". " + Patterns[j].SkillName, () => SelectPattern(pick));
                    if (columns > 2) { label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = 17; }
                }
                // keep the last row's buttons the same width as the rows above
                for (int k = Patterns.Length - i; k < columns; k++)
                {
                    var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement)).GetComponent<LayoutElement>();
                    spacer.transform.SetParent(row, false); spacer.flexibleWidth = 1;
                }
            }
            phase = Label(panel, "", 20, 56);
            var playback = Row(panel);
            pauseLabel = Button(playback, "일시정지", TogglePause);
            Button(playback, "한 프레임", () => { SetPaused(true); AdvanceSimulation(1f / 30); });
            var reset = Row(panel);
            Button(reset, "처음부터", ResetRun); Button(reset, "배속 변경", CycleSpeed);
            var options = Row(panel);
            loopLabel = Button(options, "반복 ON", () => Loop = !Loop);
            invulnerableLabel = Button(options, "HP 유지 OFF", ToggleInvulnerable);
            var target = Row(panel);
            Button(target, "광폭화 전환", ToggleEnrage); Button(target, "대상 위치 변경", MoveObservers);
            var random = Row(panel);
            Button(random, "용병 5인 다시 뽑기", RerollParty).fontSize = 18;
            patternModeLabel = Button(random, "패턴: 무작위", TogglePatternMode);
            status = Label(panel, "", 20, 52);
            roster = Label(panel, "", 17, 220);
            Label(panel, "모의전투: 좌클릭 이동 / 휠 확대\n우드래그 시점 / P 정지 / R 초기화", 16, 40);
        }

        internal static void Height(RectTransform rect, float value)
        {
            var element = rect.GetComponent<LayoutElement>();
            if (element == null) element = rect.gameObject.AddComponent<LayoutElement>();
            element.layoutPriority = 10; element.minHeight = element.preferredHeight = value; element.flexibleHeight = 0;
        }
        internal static TMP_Text Label(Transform parent, string text, float size, float height)
        {
            var label = SoulUi.Text(parent, text, size, Color.white);
            label.fontSize = size; label.overflowMode = TextOverflowModes.Ellipsis;
            Height(label.rectTransform, height); return label;
        }
        internal static RectTransform Row(Transform parent)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            row.SetParent(parent, false); Height(row, 36);
            var layout = row.GetComponent<HorizontalLayoutGroup>(); layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true;
            return row;
        }
        internal static TMP_Text Button(Transform parent, string title, UnityEngine.Events.UnityAction action, Color? color = null)
        {
            var button = SoulUi.Button(parent, title, color ?? new Color(.13f, .18f, .26f), action, 20);
            Height((RectTransform)parent, 36); // the shared touch button factory also raises its parent row to 80
            Height(button.GetComponent<RectTransform>(), 36);
            button.GetComponent<LayoutElement>().flexibleWidth = 1;
            var text = button.GetComponentInChildren<TMP_Text>(); text.fontSize = 20;
            return text;
        }
        void DrawControls()
        {
            var boss = Session.Monsters[0]; var cast = boss.BossCast;
            string stage = cast == null ? "대기" : cast.Elapsed < cast.WindUp ? "준비" : cast.Elapsed < cast.WindUp + cast.Action.ActiveTime ? "공격" : "회복 · 반격 기회";
            if (cast == null && Session.FieldCount > 0) stage = "독립 장판 유지 · 보스 이동";
            if (practiceError != null) stage = "시전 실패";
            if (cast != null && cast.Action.Airborne)
                stage = cast.Elapsed < cast.WindUp ? "정면 이륙 → 화면 위로 퇴장" : cast.Elapsed < cast.WindUp + cast.Action.ActiveTime
                    ? "측면 비행 · 공중 무적" : cast.InFlight ? "착지 예고 · 상공에서 강하" : "착지 완료 · 반격 기회";
            phase.text = (cast != null ? cast.Area.Name : BattleMode ? boss.Action : Patterns[PatternIndex].SkillName) + "\n" + stage + (cast != null ? $"  {cast.Elapsed:0.00}s" : "");
            modeLabel.text = BattleMode ? "모의전투 · 보스·용병 사망 방지" : "개별 관찰 · 선택한 기술만 재생";
            patternModeLabel.text = BattleMode ? RandomPatterns ? "패턴: 무작위" : "패턴: 실전 AI" : "선택 패턴 반복";
            patternModeLabel.GetComponentInParent<Button>().interactable = BattleMode;
            pauseLabel.text = Paused ? "재생" : "일시정지";
            loopLabel.text = "반복 " + (Loop ? "ON" : "OFF");
            invulnerableLabel.text = BattleMode ? "HP 유지 " + (Invulnerable ? "ON" : "OFF") : "관찰: 사망 방지";
            invulnerableLabel.GetComponentInParent<Button>().interactable = BattleMode;
            string outcome = !boss.Alive ? "용병단 승리" : Session.Defeated ? Boss.Name + " 승리" : Session.Recalled ? "전투 종료" : "진행 중";
            status.text = $"{Speed:0.##}배속 · {simulated:0.0}초 · {(boss.Enraged ? "광폭화" : "일반")}\n" + (BattleMode ? outcome : Loop ? "패턴 종료 후 1.2초 뒤 반복" : "반복 꺼짐 · 처음부터 버튼으로 재생");
            if (!BattleMode && Session.FieldCount > 0)
                status.text = $"{Speed:0.##}배속 · {simulated:0.0}초\n장판 {Session.FieldCount}개 · 잔여 {Session.Fields.Max(f => f.Remaining):0.0}초";
            if (practiceError != null) status.text = practiceError;
            roster.text = "테스트 파티\n" + string.Join("\n", Session.Mercenaries.Select(h => $"{h.Name} · {h.Job}\n  {(h.Alive ? $"HP {h.Hp:0}/{h.Stats.Total(StatType.MaxHp):0}" : "쓰러짐")}"));
        }
    }
}
