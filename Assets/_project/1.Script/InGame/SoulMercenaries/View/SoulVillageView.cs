using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The village scene: a tiled grid with buildings on fixed plots, fitted under a one-row top bar (the day, the news,
    // parties ready, gold, storehouse, 설정 — 새로 시작 lives in 설정; the dungeon gate sends parties down). Clicking a building swings the doors shut and open onto its popup
    // (SoulDoorTransition); the gates on the square send parties down; the parties away are listed bottom left, each
    // one can be watched.
    public sealed class SoulVillageView : MonoBehaviour
    {
        public SoulVillageData Data;
        const float Cell = 64, TopBar = 96, TipStrip = 40; // TipStrip: the tips sliding by under the top bar (SoulTipTicker)

        RectTransform map;
        TextMeshProUGUI goldText, storageText, partyText, eventText, clockText, portalLabel, bossLabel, guildText;
        RectTransform guildFill;
        RectTransform portal, bossPortal, wavePortal, tournamentPortal, tripPanel, tripRows;
        Button foldButton;
        static bool TripsFolded => BattleSettingsData.TripsFolded; // the panel of parties away, folded down to its title bar
        GateView portalGate, bossGate, waveGate, tournamentGate;
        TextMeshProUGUI waveLabel;
        string shownTrips;
        RectTransform uiRoot;
        readonly Dictionary<SoulBuildingKind, (Image picture, TextMeshProUGUI label)> buildings = new Dictionary<SoulBuildingKind, (Image, TextMeshProUGUI)>();
        readonly Dictionary<SoulBuildingKind, (GameObject root, TextMeshProUGUI text)> badges = new Dictionary<SoulBuildingKind, (GameObject, TextMeshProUGUI)>();
        int shownRevision = -1, shownPortraits = -1;
        Image blessingIcon; // the church's blessing of the day, on the left of its name plate

        SoulCampaign Campaign => SoulCampaign.Current;

        void Awake()
        {
            if (SoulCampaign.Current == null || SoulCampaign.Current.Data != Data)
                SoulCampaign.Current = SoulSave.Load(Data) ?? new SoulCampaign(Data, System.Environment.TickCount & int.MaxValue, SoulSave.Wallet);
            Campaign.Watching = null; // back in the village: nobody is watched, time runs at the village's pace
            SoulExpeditionRunner.Ensure();
            Build();
            foreach (var hero in Campaign.Roster) SoulPortraits.For(hero); // start drawing before any popup opens
        }

        // The village on screen, for the tutorials (TutorialManager: the first trip down, SoulFirstTripTutorial).
        public static SoulVillageView Current { get; private set; }
        public static event System.Action OnShown, OnHidden;
        public RectTransform Portal => portal;
        public SoulDispatchPanel Dispatch => dispatch;
        // A building's picture on the map (the tutorials point at it; null: not built).
        public RectTransform BuildingRect(SoulBuildingKind kind) => buildings.TryGetValue(kind, out var shown) ? shown.picture.rectTransform : null;
        // …and the name plate under it (the tutorials light both, so the player sees what is being pointed at).
        public RectTransform BuildingPlate(SoulBuildingKind kind) => buildings.TryGetValue(kind, out var shown) ? shown.label.transform.parent as RectTransform : null;
        // The trip summary over the village (its first showing gets a tutorial).
        public SoulReturnPanel ReturnPanel => returned;
        public RectTransform BossPortal => bossPortal;
        public RectTransform BossPortalPlate => bossLabel != null ? bossLabel.transform.parent as RectTransform : null;
        public RectTransform WavePortal => wavePortal;
        public RectTransform WavePortalPlate => waveLabel != null ? waveLabel.transform.parent as RectTransform : null;
        public SoulWavePanel WavePanel => wavePanel;
        public RectTransform PortalPlate => portalLabel != null ? portalLabel.transform.parent as RectTransform : null;

        // Nothing over the village (the tutorials start only then): no panel, popup, cover, ending or level-up waiting —
        // a trip just back shows its summary and its level-ups first.
        public bool Quiet => started && founding == null && ending == null && !entering && Campaign != null
            && !dispatch.Visible && !reports.Visible && !returned.Visible && !waveResult.Visible && !wavePanel.Visible && !tournament.Visible
            && levelQueue.Count == 0 && Campaign.ReturnResultPending == 0 && Campaign.WaveResultPending == 0 && Campaign.DayResultPending == null
            && !SoulDoorTransition.Busy && !SoulLoading.Busy && !SoulTournamentVerdict.Showing
            && (PopupManager.Instance == null || !PopupManager.Instance.HasAnyOpen);

        void Start()
        {
            AudioManager.Instance?.PlayBgm(BgmKey.Lobby);
            // a new company: its 창단 table first; the village counts as shown (tutorials) only after it
            if (Campaign.Founding) founding = SoulFoundingPanel.Show(uiRoot, Campaign, () => { founding = null; Shown(); });
            else Shown();
            started = true;
        }

        // Watching a party, the village is parked (hidden, still loaded — SoulLoading) and shows again on the way back:
        // as if just come back — nobody watched, its music, the lists that sent the party down closed.
        bool started;

        void OnEnable()
        {
            if (!started) return;
            Campaign.Watching = null;
            entering = false;
            dispatch.Hide();
            wavePanel.Hide();
            reports.Hide();
            tournament.Hide();
            AudioManager.Instance?.PlayBgm(BgmKey.Lobby);
            if (founding == null) Shown();
        }

        void OnDisable()
        {
            if (Current != this) return;
            Current = null;
            OnHidden?.Invoke();
        }

        SoulFoundingPanel founding;

        void Shown()
        {
            Current = this;
            OnShown?.Invoke();
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            OnHidden?.Invoke();
        }

        void Build()
        {
            var canvas = SoulUi.OverlayCanvas("Village", 10, transform);
            var root = SoulUi.SafeRoot(canvas);
            uiRoot = root;
            var backdrop = SoulUi.Panel("Backdrop", root, new Color(.16f, .22f, .13f));
            SoulUi.Stretch(backdrop.rectTransform);

            // ── map: fitted into what the top bar leaves (FitMap), the grass running on past its edges ──
            var rows = (Data.GroundRows ?? "").Replace("\r", "").Split('\n');
            int height = rows.Length, width = 0;
            foreach (var row in rows) width = Mathf.Max(width, row.Length);
            mapArea = SoulUi.Rect("MapArea", root);
            SoulUi.Place(mapArea, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -TopBar - TipStrip));
            map = SoulUi.Rect("Map", mapArea);
            map.anchorMin = map.anchorMax = map.pivot = new Vector2(.5f, .5f);
            map.sizeDelta = new Vector2(width * Cell, height * Cell);
            map.anchoredPosition = Vector2.zero;
            lights = new SoulVillageLights(map);
            lights.Tint(backdrop);
            BuildField(canvas);
            var ground = SoulUi.Rect("Ground", map);
            SoulUi.Stretch(ground);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    char key = x < rows[y].Length ? rows[y][x] : '.';
                    var tile = SoulUi.Icon(ground, Data.Tile(key) ?? Data.Tile('.'), Cell, "Tile");
                    tile.preserveAspect = false;
                    lights.Tint(tile);
                    Place(tile.rectTransform, x, y, 1, 1);
                }
            lights.MistLayer();
            walkerRoot = SoulUi.Rect("Walkers", map);
            SoulUi.Stretch(walkerRoot);
            walkSpots = WalkSpots(rows, width, height);
            foreach (var def in Data.Buildings) if (Campaign.HasBuilding(def.Kind)) BuildBuilding(def);
            // the gates round the square: dungeon and boss on it, the tournament above, the waves below
            portal = Gate("Portal", DungeonCell, Data.DungeonGate, DungeonTint, PortalClicked, out portalGate, out portalLabel);
            portalLabel.text = "던전 포탈";
            bossPortal = Gate("BossPortal", BossPortalCell, Data.BossGate, BossTint, BossPortalClicked, out bossGate, out bossLabel);
            bossLabel.text = "보스 훈련소";
            wavePortal = Gate("WavePortal", WavePortalCell, Data.WaveGate, WaveTint, WaveClicked, out waveGate, out waveLabel);
            tournamentPortal = Gate("TournamentGate", TournamentCell, Data.TournamentGate, TournamentTint, TournamentClicked, out tournamentGate, out tournamentLabel);
            lights.AirLayer();
            if (buildings.TryGetValue(SoulBuildingKind.Alchemy, out var alchemy))
                lights.AddChimney((RectTransform)alchemy.picture.transform.parent, alchemy.picture, AlchemyChimney);
            // the league's badge on the gate (top right), its name nowhere in text
            tournamentTier = SoulUi.Icon(tournamentPortal, SoulTournamentPanel.TierSprite(0), 56, "Tier");
            SoulUi.Place(tournamentTier.rectTransform, Vector2.one, Vector2.one, new Vector2(-44, -44), new Vector2(12, 12));
            BuildTopBar(root);
            SoulTipTicker.Attach(root, TopBar, TipStrip, () => Campaign);
            BuildTrips(root);
            dispatch = new SoulDispatchPanel(root, Sent, OpenReports, OpenResult, Watch);
            wavePanel = new SoulWavePanel(root, BeginWave);
            waveResult = new SoulWaveResultPanel(root, OpenReports);
            returned = new SoulReturnPanel(root);
            reports = new SoulReportPanel(root);
            tournament = new SoulTournamentPanel(root, Watch);
        }

        // The light of the hour over the map (SoulVillageLights).
        SoulVillageLights lights;
        static readonly Vector2 AlchemyChimney = new Vector2(.71f, .19f); // the chimney's top in the workshop's picture (from its top-left)

        // Grass all round the map: one tiled image reaching whole cells past its edges, so the tiles line up with the ground's.
        void BuildField(Canvas canvas)
        {
            var grass = Data.Tile('.');
            if (grass == null) return;
            var field = SoulUi.Panel("Field", map, Color.white);
            field.sprite = grass;
            field.type = Image.Type.Tiled;
            field.pixelsPerUnitMultiplier = grass.rect.width * canvas.referencePixelsPerUnit / (Cell * grass.pixelsPerUnit);
            field.raycastTarget = false;
            lights.Tint(field);
            SoulUi.Place(field.rectTransform, Vector2.zero, Vector2.one, new Vector2(-24 * Cell, -12 * Cell), new Vector2(24 * Cell, 12 * Cell));
        }

        // The map as large as the space under the top bar allows (the safe area and the screen's shape vary).
        RectTransform mapArea;
        Vector2 fittedArea;
        const float MapMargin = 24; // room for the plates hanging below the bottom row

        void FitMap()
        {
            var area = mapArea.rect.size;
            if (area == fittedArea || area.x <= 0 || area.y <= 0) return;
            fittedArea = area;
            map.localScale = Vector3.one * Mathf.Min(area.x / map.sizeDelta.x, (area.y - 2 * MapMargin) / map.sizeDelta.y, 1.25f);
        }

        // ── top bar: one row, as the dungeon's (SoulHudView) — the day and the news, then what the company has ──

        string partyNote = "";

        void BuildTopBar(Transform root)
        {
            var bar = SoulUi.Panel("TopBar", root, SoulUi.HeaderBg).rectTransform;
            SoulUi.Place(bar, new Vector2(0, 1), Vector2.one, new Vector2(0, -TopBar), Vector2.zero);
            var line = SoulUi.Panel("Line", bar, SoulUi.PanelBorder).rectTransform;
            SoulUi.Place(line, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));
            var row = SoulUi.Row(bar, 80, 10);
            SoulUi.Place(row, Vector2.zero, Vector2.one, new Vector2(20, 8), new Vector2(-16, -8));
            var info = SoulUi.Rect("Info", row);
            SoulUi.Layout(info.gameObject, -1, -1, 1);
            clockText = SoulUi.Text(info, "", 28, SoulUi.Accent);
            clockText.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(clockText, 20);
            SoulUi.Place(clockText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            eventText = SoulUi.Text(info, "", 20, SoulUi.SubText);
            SoulUi.FitLine(eventText, 14);
            eventText.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(eventText.rectTransform, Vector2.zero, new Vector2(1, .5f), Vector2.zero, Vector2.zero);
            GuildChip(row);
            partyText = Stat(row, "party", "출정 준비", 210, () => partyNote);
            goldText = Stat(row, "gold", "금화", 210, () => $"보유 금화 {Campaign.Gold:N0}");
            storageText = Stat(row, "vault", "무기고", 170, () => $"장비 {Campaign.Inventory.Count}/{Campaign.StorageCapacity}");
            SoulUi.Clickable(storageText.transform.parent.gameObject).onClick.AddListener(() => SoulStoragePopup.OpenGear()); // straight to the armoury
            var settings = SoulUi.Button(row, "", SoulUi.TabInactive, () => PopupManager.Instance?.Open(PopupType.Settings), 28, SoulIconSet.Ui("gear"));
            SoulUi.Layout(settings.gameObject, 80, 80);
            SoulTooltip.Attach(settings, SoulIconSet.Ui("gear"), "설정", () => new List<SoulLine>());
        }

        // 길드 레벨: its level and a thin bar to the next one (the mercenaries' levels added up: SoulCampaign.GuildLevelSum).
        void GuildChip(Transform parent)
        {
            var icon = SoulIconSet.Get("guild:renown");
            var chip = SoulUi.Chip(parent, icon, "", SoulUi.Accent, 56);
            SoulUi.Layout(chip.gameObject, 150, 56);
            guildText = chip.GetComponentInChildren<TextMeshProUGUI>();
            guildText.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(guildText, 16);
            var bar = SoulUi.Bar(chip, SoulUi.Accent, 5);
            bar.parent.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            SoulUi.Place((RectTransform)bar.parent, Vector2.zero, new Vector2(1, 0), new Vector2(8, 5), new Vector2(-8, 10));
            guildFill = bar;
            chip.GetComponent<Image>().raycastTarget = true;
            SoulTooltip.Attach(chip, icon, "길드 레벨", () =>
            {
                int sum = Campaign.GuildLevelSum, next = Campaign.GuildLevelNext;
                var lines = new List<SoulLine> { new SoulLine(null, $"길드 Lv.{Campaign.GuildLevel}" + (next < 0 ? " (최대)" : "")) };
                lines.Add(new SoulLine(null, next < 0 ? $"용병 레벨 합 {sum}" : $"용병 레벨 합 {sum} / {next}"));
                return lines;
            });
        }

        void RefreshGuildChip()
        {
            int level = Campaign.GuildLevel, next = Campaign.GuildLevelNext;
            guildText.text = $"Lv.{level}";
            if (next < 0) { SoulUi.SetRatio(guildFill, 1); return; }
            int from = SoulCampaign.GuildLevelSums[level - 1];
            SoulUi.SetRatio(guildFill, (Campaign.GuildLevelSum - from) / (float)Mathf.Max(1, next - from));
        }

        static TextMeshProUGUI Stat(Transform parent, string key, string title, float width, System.Func<string> describe)
        {
            var chip = SoulUi.Chip(parent, SoulIconSet.Ui(key), "", Color.white, 56);
            SoulUi.Layout(chip.gameObject, width, 56);
            var text = chip.GetComponentInChildren<TextMeshProUGUI>();
            SoulUi.FitLine(text, 16);
            chip.GetComponent<Image>().raycastTarget = true;
            SoulTooltip.Attach(chip, SoulIconSet.Ui(key), title, () => new[] { new SoulLine(null, describe()) });
            return text;
        }

        // ── name plates ──

        static readonly Color PlateBg = new Color(SoulUi.HeaderBg.r, SoulUi.HeaderBg.g, SoulUi.HeaderBg.b, .92f), PlateBorder = SoulUi.PanelBorder;

        // A plate just under a building or gate (on the road in front of its door, the picture left whole), its border in
        // the place's colour.
        static TextMeshProUGUI Plate(RectTransform holder, float width, Color border, float max = SoulPlateFit.MaxWidth)
        {
            var plate = SoulUi.Framed("Plate", holder, PlateBg, border);
            plate.GetComponent<Image>().raycastTarget = false;
            SoulUi.Place(plate, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-width / 2, -42), new Vector2(width / 2, 2));
            var label = SoulUi.Text(plate, "", 18, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(label, 16);
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
            var fit = plate.gameObject.AddComponent<SoulPlateFit>();
            fit.Label = label;
            fit.Width = width;
            fit.Max = max;
            return label;
        }

        // A plate taken for what it names: tapping it does what tapping the building or gate does.
        static void Tappable(TextMeshProUGUI label, UnityEngine.Events.UnityAction onClick)
        {
            var plate = label.transform.parent.gameObject;
            plate.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(plate).onClick.AddListener(onClick);
        }

        // ── the gates (2 × 2 cells), all four round the square: dungeon and boss side by side on it, the tournament
        // just above where the north road comes in, the waves just below at the south road (a cleared floor opens the
        // next; a click calls it out, WaveClicked) ──

        static readonly Vector2Int DungeonCell = new Vector2Int(12, 7), BossPortalCell = new Vector2Int(16, 7),
            TournamentCell = new Vector2Int(14, 4), WavePortalCell = new Vector2Int(14, 11);
        static readonly Vector2Int[] GateCells = { DungeonCell, BossPortalCell, TournamentCell, WavePortalCell };
        static readonly Color DungeonTint = new Color(.7f, .78f, 1f), BossTint = new Color(1f, .45f, .42f), WaveTint = new Color(1f, .68f, .28f);
        static readonly Color TournamentTint = SoulTournamentPanel.Gold;
        TextMeshProUGUI tournamentLabel;
        Image tournamentTier;

        // A gate's pictures: the stone frame, and the swirl behind it that turns while the gate is open. With no art in the
        // data, the old drawn gate (SoulSprites) tinted in the gate's colour.
        sealed class GateView
        {
            public Image Frame, Swirl;
            public bool Tinted;
        }

        // the dungeon and boss gates stand 4 cells apart: their plates stay inside that, a longer name going to two lines
        const float GatePlateMax = 4 * Cell - 16;
        static readonly Color GateShut = new Color(.5f, .5f, .55f);
        const float SwirlSpeed = 70; // degrees a second

        RectTransform Gate(string name, Vector2Int cell, SoulGateArt art, Color tint, UnityEngine.Events.UnityAction onClick, out GateView gate, out TextMeshProUGUI label)
        {
            var holder = SoulUi.Rect(name, map);
            Place(holder, cell.x, cell.y, 2, 2);
            gate = new GateView { Tinted = art.Frame == null };
            if (art.Frame != null && art.Swirl != null)
            {
                float scale = 2 * Cell / art.Frame.rect.width; // the frame's pixels → the map's units
                gate.Swirl = SoulUi.Icon(holder, art.Swirl, art.SwirlSize * scale, "Swirl");
                var swirl = gate.Swirl.rectTransform;
                swirl.anchorMin = swirl.anchorMax = new Vector2(0, 1);
                swirl.pivot = new Vector2(.5f, .5f);
                swirl.anchoredPosition = new Vector2(art.SwirlCenter.x, -art.SwirlCenter.y) * scale;
                swirl.localRotation = Quaternion.identity;
            }
            gate.Frame = SoulUi.Icon(holder, art.Frame != null ? art.Frame : SoulSprites.Object(SoulObjectKind.Escape), 10, "Gate");
            gate.Frame.preserveAspect = false;
            SoulUi.Stretch(gate.Frame.rectTransform);
            gate.Frame.raycastTarget = true;
            SoulUi.Clickable(gate.Frame.gameObject).onClick.AddListener(onClick);
            lights.AddGate(holder, gate.Frame, tint);
            label = Plate(holder, 200, tint, GatePlateMax);
            label.color = tint;
            Tappable(label, onClick);
            return holder;
        }

        // Open: in its own colours, the swirl turning; shut: greyed and still.
        static void ShowGate(GateView gate, bool open, Color tint, Color shutTint)
        {
            var colour = gate.Tinted ? (open ? tint : shutTint) : open ? Color.white : GateShut;
            gate.Frame.color = colour;
            if (gate.Swirl == null) return;
            gate.Swirl.color = colour;
            if (open) gate.Swirl.rectTransform.localEulerAngles = new Vector3(0, 0, -(Time.unscaledTime * SwirlSpeed % 360));
        }

        // A party back and its report unread: a tag over the portal it went through (dungeon, boss, wave).
        readonly Dictionary<RectTransform, TextMeshProUGUI> returnBadges = new Dictionary<RectTransform, TextMeshProUGUI>();

        TextMeshProUGUI ReturnBadge(RectTransform gate)
        {
            if (returnBadges.TryGetValue(gate, out var text)) return text;
            var badge = SoulUi.Panel("Returned", gate, new Color(SoulUi.Confirm.r, SoulUi.Confirm.g, SoulUi.Confirm.b, .97f), true);
            badge.raycastTarget = false;
            SoulUi.Place(badge.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-110, -6), new Vector2(110, 38));
            text = SoulUi.Text(badge.transform, "", 22, Color.white, TextAlignmentOptions.Center);
            text.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(text, 16);
            SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            return returnBadges[gate] = text;
        }

        void ReturnBadges()
        {
            ShowReturned(portal, r => r.Wave == 0 && !r.Challenge);
            ShowReturned(bossPortal, r => r.Wave == 0 && r.Challenge);
            ShowReturned(wavePortal, r => r.Wave > 0);
        }

        void ShowReturned(RectTransform gate, System.Predicate<SoulTripReport> through)
        {
            var back = Campaign.Reports.FindAll(r => !r.Seen && through(r));
            back.Sort((a, b) => a.Party.CompareTo(b.Party));
            var text = ReturnBadge(gate);
            text.transform.parent.gameObject.SetActive(back.Count > 0);
            if (back.Count > 0) text.text = $"{string.Join("·", back.ConvertAll(r => r.Party.ToString()))}파티 귀환";
        }

        void TournamentClicked()
        {
            if (Campaign == null || SoulDoorTransition.Busy) return;
            if (Campaign.TournamentLock is string shut) { SoulFeedback.Banner(shut); return; }
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            dispatch.Hide();
            tournament.Show();
        }

        // Parties in the dungeon, bottom left, a row each (SoulTripCard).
        float TripWidth => 640 + 86 * Campaign.PartySize;
        readonly List<SoulTripCard> tripLines = new List<SoulTripCard>();

        void BuildTrips(Transform root)
        {
            tripPanel = SoulUi.Framed("Expeditions", root, SoulUi.PanelBg, SoulUi.PanelBorder);
            tripPanel.anchorMin = tripPanel.anchorMax = tripPanel.pivot = Vector2.zero;
            tripPanel.anchoredPosition = new Vector2(20, 20);
            var title = SoulUi.Text(tripPanel, "원정 중", 20, SoulUi.Accent, TextAlignmentOptions.TopLeft);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(16, -64), new Vector2(-120, -12));
            foldButton = SoulUi.Button(tripPanel, null, SoulUi.TabInactive, () => { BattleSettingsData.Change(settings => settings.SetTripsFolded(!TripsFolded)); shownTrips = null; }, 16, SoulIconSet.Ui(TripsFolded ? "expand" : "fold"));
            SoulUi.Place((RectTransform)foldButton.transform, Vector2.one, Vector2.one, new Vector2(-96, -88), new Vector2(-16, -8));
            tripRows = SoulUi.Rect("Rows", tripPanel);
            SoulUi.Place(tripRows, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -96));
            SoulUi.Vertical(tripRows.gameObject, 6);
            tripPanel.gameObject.SetActive(false);
        }

        void RefreshTrips()
        {
            string key = string.Join(",", Campaign.Away.ConvertAll(trip => trip.Number + ":" + trip.Party.Count));
            if (key != shownTrips)
            {
                shownTrips = key;
                SoulUi.Clear(tripRows);
                tripLines.Clear();
                if (!TripsFolded) foreach (var trip in Campaign.Away) tripLines.Add(new SoulTripCard(tripRows, trip, Watch, SoulUi.PanelBorder));
                tripRows.gameObject.SetActive(!TripsFolded);
                var fold = foldButton.GetComponentsInChildren<Image>();
                if (fold.Length > 1) fold[1].sprite = SoulIconSet.Ui(TripsFolded ? "expand" : "fold");
                tripPanel.sizeDelta = new Vector2(TripWidth, TripsFolded ? 96 : 108 + (SoulTripCard.Height + 6) * Campaign.Away.Count);
                tripPanel.gameObject.SetActive(Campaign.Away.Count > 0);
            }
            foreach (var line in tripLines) line.Refresh(Campaign);
        }

        // Clock and gates.
        void RefreshClock()
        {
            clockText.text = string.IsNullOrEmpty(Campaign.GuildName) ? SoulClock.Text(Campaign.Clock) : $"<color=#FFFFFF>{Campaign.GuildName}</color>  {SoulClock.Text(Campaign.Clock)}";
            bool ready = Campaign.CanDepart;
            ShowGate(portalGate, ready, Color.white, new Color(.55f, .55f, .65f, .7f));
            bool challenge = Campaign.Parties.Exists(party => Campaign.ChallengeBlock(party) == null);
            ShowGate(bossGate, challenge, BossTint, new Color(.45f, .35f, .38f, .7f));
            // the wave gate appears once floor 1 is cleared, the tournament's once it opens
            wavePortal.gameObject.SetActive(!Campaign.Victory && (Campaign.FloorsCleared >= 1 || Campaign.WaveActive || Campaign.WavesCleared > 0));
            tournamentPortal.gameObject.SetActive(Campaign.TournamentLock == null || Campaign.TournamentRunning);
            bool wave = Campaign.WaveActive || Campaign.WaveBlock() == null;
            waveLabel.text = $"{Campaign.NextWave}차 웨이브";
            ShowGate(waveGate, wave, WaveTint, new Color(.45f, .4f, .35f, .7f));
            bool open = Campaign.TournamentLock == null;
            ShowGate(tournamentGate, open, TournamentTint, new Color(.45f, .42f, .35f, .7f));
            tournamentLabel.text = "토너먼트";
            tournamentTier.enabled = open;
            tournamentTier.sprite = SoulTournamentPanel.TierSprite(Campaign.TournamentRunning ? Campaign.Tournament.Tier : Campaign.TournamentTier);
            ReturnBadges();
        }

        // ── the end: every wave held (승리) ──

        SoulEndingPanel ending;
        bool wipeAsked; // the 전멸 question, once a visit to the village

        // The ending (SoulEndingPanel): once the last wave's result is closed and nothing else is up.
        void ShowEnding()
        {
            if (ending != null) return;
            ClearForEnding();
            ending = SoulEndingPanel.Show(uiRoot, Campaign,
                () => { ending = null; Campaign.EndingSeen = true; Campaign.Touch(); },
                () => { ending = null; Campaign.EndingSeen = true; ToTitle(); });
        }

        // Cheat (SoulCheatWindow): the ending of a difficulty as a preview. The panel reads the company when it is
        // built, so the difficulty is swapped only for that moment; nothing is saved and both buttons just close it.
        public void PreviewEnding(SoulDifficulty difficulty)
        {
            if (ending != null || Campaign == null) return;
            ClearForEnding();
            var real = Campaign.Difficulty;
            Campaign.Difficulty = difficulty;
            try { ending = SoulEndingPanel.Show(uiRoot, Campaign, () => ending = null, () => ending = null); }
            finally { Campaign.Difficulty = real; }
        }

        void ClearForEnding()
        {
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            dispatch.Hide();
            reports.Hide();
        }

        // Back to the title (SoulTitleView).
        void ToTitle()
        {
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            if (Campaign != null) SoulSave.Save(Campaign, true);
            SoulCampaign.Current = null;
            SceneManager.LoadScene(Data.TitleScene);
        }

        // ── those at home walk around ──

        RectTransform walkerRoot;
        List<Vector2> walkSpots;
        readonly List<SoulVillageWalker> walkers = new List<SoulVillageWalker>();

        // Cell centres not under a building or a gate.
        List<Vector2> WalkSpots(string[] rows, int width, int height)
        {
            var spots = new List<Vector2>();
            for (int y = 1; y < height - 1; y++)
                for (int x = 1; x < width - 1; x++)
                {
                    bool blocked = false;
                    foreach (var gate in GateCells) blocked |= x >= gate.x && x < gate.x + 2 && y >= gate.y && y < gate.y + 2;
                    foreach (var def in Data.Buildings)
                        blocked |= Campaign.HasBuilding(def.Kind) && x >= def.Cell.x && x < def.Cell.x + def.Size.x && y >= def.Cell.y && y < def.Cell.y + def.Size.y;
                    if (!blocked) spots.Add(new Vector2((x + .5f) * Cell, -(y + .7f) * Cell));
                }
            return spots;
        }

        void RefreshWalkers()
        {
            if (walkSpots == null || walkSpots.Count == 0) return;
            for (int i = walkers.Count - 1; i >= 0; i--)
                if (walkers[i] == null || !Campaign.Roster.Contains(walkers[i].Hero)) { if (walkers[i] != null) Destroy(walkers[i].gameObject); walkers.RemoveAt(i); }
            foreach (var hero in Campaign.Roster)
                if (!walkers.Exists(w => w.Hero == hero))
                {
                    var walker = SoulVillageWalker.Create(walkerRoot, hero, walkSpots, Cell);
                    lights.AddWalker(walker);
                    walkers.Add(walker);
                }
            foreach (var walker in walkers) walker.Post = TrainingPost(walker.Hero);
            // nearer the bottom is in front
            walkers.Sort((a, b) => ((RectTransform)b.transform).anchoredPosition.y.CompareTo(((RectTransform)a.transform).anchoredPosition.y));
            for (int i = 0; i < walkers.Count; i++) walkers[i].transform.SetSiblingIndex(i);
        }

        // Where a mercenary trains: the free spot nearest the front of the training ground (side by side).
        Vector2? TrainingPost(SoulMercenary hero)
        {
            int at = System.Array.FindIndex(Data.Buildings, def => def.Kind == SoulBuildingKind.Training);
            if (at < 0) return null;
            var def = Data.Buildings[at];
            int slot = (hero.Id.GetHashCode() & int.MaxValue) % 5 - 2;
            var wanted = new Vector2((def.Cell.x + def.Size.x / 2f + slot * .7f) * Cell, -(def.Cell.y + def.Size.y + .7f) * Cell);
            var best = walkSpots[0];
            foreach (var spot in walkSpots) if ((spot - wanted).sqrMagnitude < (best - wanted).sqrMagnitude) best = spot;
            return best;
        }

        // Grid cell (x, y) counted from the top-left, spanning w × h cells.
        void Place(RectTransform rect, int x, int y, int w, int h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w * Cell, h * Cell);
            rect.anchoredPosition = new Vector2(x * Cell, -y * Cell);
        }

        void BuildBuilding(SoulBuildingDef def)
        {
            var holder = SoulUi.Rect(def.Name, map);
            Place(holder, def.Cell.x, def.Cell.y, def.Size.x, def.Size.y);
            var picture = SoulUi.Icon(holder, null, 10, "Building");
            picture.preserveAspect = false;
            SoulUi.Stretch(picture.rectTransform);
            picture.raycastTarget = true;
            lights.AddBuilding(def.Kind, holder, picture);
            var button = SoulUi.Clickable(picture.gameObject);
            var colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.05f);
            colors.pressedColor = new Color(.85f, .85f, .85f);
            button.colors = colors;
            var kind = def.Kind;
            button.onClick.AddListener(() => Enter(kind, holder));

            var label = Plate(holder, Mathf.Clamp(def.Size.x * Cell, 180, 260), PlateBorder);
            Tappable(label, () => Enter(kind, holder));
            buildings[kind] = (picture, label);
            // something waiting inside (books to register, wounds to heal, a reward to claim …): a red tag on the plate
            var badge = SoulUi.Panel("Badge", holder, new Color(.80f, .25f, .23f, .97f), true);
            badge.raycastTarget = false;
            SoulUi.Place(badge.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-115, 30), new Vector2(115, 68));
            var badgeText = SoulUi.Text(badge.transform, "", 16, Color.white, TextAlignmentOptions.Center);
            badgeText.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(badgeText, 14);
            SoulUi.Place(badgeText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            badges[kind] = (badge.gameObject, badgeText);
            if (kind == SoulBuildingKind.Church) BuildBlessingIcon(label.transform.parent as RectTransform);
        }

        // A round chip hanging on the church plate's left end while a blessing is in force today: its stat's icon, as on the
        // church's blessing card.
        void BuildBlessingIcon(RectTransform plate)
        {
            var chip = SoulUi.Framed("Blessing", plate, SoulKit.CardBg, SoulUi.Good, 2);
            chip.GetComponent<Image>().raycastTarget = false;
            chip.anchorMin = chip.anchorMax = new Vector2(0, .5f);
            chip.sizeDelta = new Vector2(44, 44);
            chip.anchoredPosition = new Vector2(-26, 0);
            blessingIcon = SoulUi.Icon(chip, null, 34);
            blessingIcon.raycastTarget = false;
            chip.gameObject.SetActive(false);
        }

        void ShowBlessingIcon()
        {
            if (blessingIcon == null) return;
            var blessing = Campaign.Level(SoulBuildingKind.Church) > 0 ? Campaign.Blessing : null;
            var chip = blessingIcon.transform.parent.gameObject;
            chip.SetActive(blessing != null);
            if (blessing == null) return;
            blessingIcon.sprite = SoulIconSet.Stat(blessing.Bonuses[0].Stat);
            blessingIcon.enabled = blessingIcon.sprite != null;
        }

        // The flags raised on the 깃발대, each on its pole (SoulFlagArt.Poles), swaying. Redrawn only when they change.
        string shownPoles;

        void ShowPoles(RectTransform picture, SoulBuildingDef def)
        {
            string key = string.Join(",", Campaign.FlagsRaised) + "/" + Campaign.FlagSlotsOpen;
            var poles = picture.Find("Poles") as RectTransform;
            if (key == shownPoles && poles != null) return;
            shownPoles = key;
            if (poles == null)
            {
                poles = SoulUi.Rect("Poles", picture);
                SoulUi.Stretch(poles);
            }
            else SoulUi.Clear(poles);
            float scale = def.Size.x * Cell / SoulFlagArt.StandWidth; // UI units an art pixel
            foreach (int slot in SoulFlagArt.PoleOrder)
            {
                if (slot >= Campaign.FlagSlotsOpen) continue;
                var flag = SoulFlags.Get(Campaign.FlagsRaised[slot]);
                if (flag == null) continue;
                var banner = SoulFlagArt.Banner(poles, flag, scale, true);
                banner.anchorMin = banner.anchorMax = new Vector2(0, 1);
                banner.anchoredPosition = new Vector2(SoulFlagArt.Poles[slot].x, -(SoulFlagArt.Poles[slot].y - SoulFlagArt.Hang)) * scale;
            }
        }

        // How far up its picture a sprite is drawn (0 bottom … 1 top), from its tight outline mesh.
        static float ArtTop(Sprite sprite)
        {
            if (sprite == null) return 1;
            var points = sprite.vertices;
            if (points == null || points.Length == 0) return 1;
            float top = float.MinValue;
            foreach (var point in points) top = Mathf.Max(top, point.y);
            return Mathf.Clamp01((top * sprite.pixelsPerUnit + sprite.pivot.y) / sprite.rect.height);
        }

        void Enter(SoulBuildingKind kind, RectTransform holder)
        {
            if (entering || SoulDoorTransition.Busy || (PopupManager.Instance != null && PopupManager.Instance.IsOpen(SoulBuildingPopup.PopupFor(kind)))) return;
            StartCoroutine(EnterRoutine(kind, holder));
        }

        bool entering;

        // A small push toward the building, then the doors.
        IEnumerator EnterRoutine(SoulBuildingKind kind, RectTransform holder)
        {
            holder.SetAsLastSibling();
            if (kind == SoulBuildingKind.Board || kind == SoulBuildingKind.FlagStand)
            {
                // a notice board, the flag terrace: out in the open — lean in (no doors)
                entering = true;
                holder.pivot = new Vector2(.5f, .5f);
                holder.anchoredPosition += new Vector2(holder.sizeDelta.x * .5f, -holder.sizeDelta.y * .5f);
                for (float t = 0; t < .22f; t += Time.unscaledDeltaTime)
                {
                    float k = Mathf.SmoothStep(0, 1, t / .22f);
                    holder.localScale = Vector3.one * (1 + .35f * k);
                    yield return null;
                }
                SoulBuildingPopup.Open(kind);
                yield return null;
                holder.localScale = Vector3.one;
                holder.anchoredPosition -= new Vector2(holder.sizeDelta.x * .5f, -holder.sizeDelta.y * .5f);
                holder.pivot = new Vector2(0, 1);
                entering = false;
                yield break;
            }
            for (float t = 0; t < .16f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Sin(Mathf.Clamp01(t / .16f) * Mathf.PI);
                holder.localScale = Vector3.one * (1 + .06f * k);
                yield return null;
            }
            holder.localScale = Vector3.one;
            SoulDoorTransition.Play(Data.DoorLeft, Data.DoorRight, () => SoulBuildingPopup.Open(kind));
        }


        // What a building has waiting (null: nothing).
        string Badge(SoulBuildingKind kind)
        {
            switch (kind)
            {
                case SoulBuildingKind.Guild:
                    return Campaign.Roster.Exists(h => h.PendingLevels > 0) ? "레벨업" : null;
                case SoulBuildingKind.Board:
                    int done = Campaign.Active.FindAll(q => q.Done).Count;
                    return done > 0 ? $"의뢰 보상 {done}" : null;
                case SoulBuildingKind.Church:
                    int hurt = Campaign.Roster.FindAll(h => h.Wounds > 0).Count;
                    return hurt > 0 ? $"부상당한 용병 {hurt}" : null;
                case SoulBuildingKind.Library:
                    return Campaign.Books.Count > 0 ? $"새 스킬북 {Campaign.Books.Count}" : null;
                case SoulBuildingKind.SoulAltar:
                    return Campaign.Vault.Count > 0 ? $"보관 영혼 {Campaign.Vault.Count}" : null;
                case SoulBuildingKind.Storage:
                    if (Campaign.StorageFull) return "무기고 가득";
                    int better = Campaign.Roster.FindAll(h => Campaign.NextUpgrade(h, out _) != null).Count;
                    return better > 0 ? $"더 좋은 장비 {better}명" : null;
                case SoulBuildingKind.Shop:
                    return Campaign.Event == SoulVillageEvent.Festival ? "축제 할인" : null;
                case SoulBuildingKind.Alchemy:
                    if (Campaign.Brewing != null) return "영약 제조 중";
                    return Campaign.Parties.Exists(p => !Campaign.IsAway(p) && p.Members.Count > 0 && Campaign.ElixirShort(p)) ? "영약 부족" : null;
                case SoulBuildingKind.FlagStand:
                    int idle = Campaign.FlagsToRaise;
                    return idle > 0 ? $"세울 깃발 {idle}" : null;
                default: return null;
            }
        }

        // ── the portal: the dispatch (SoulDispatchPanel) — or, nobody able to go down, the next morning ──

        SoulDispatchPanel dispatch;
        SoulReportPanel reports;
        SoulTournamentPanel tournament;

        void PortalClicked()
        {
            if (Campaign == null || SoulDoorTransition.Busy) return;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            dispatch.Show();
        }

        void BossPortalClicked()
        {
            if (Campaign == null || SoulDoorTransition.Busy) return;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            dispatch.Show(challenge: true);
        }

        // The wave on its field; the next one called out; or what still bars it.
        void WaveClicked()
        {
            if (Campaign == null || SoulDoorTransition.Busy) return;
            if (Campaign.WaveActive) { Watch(Campaign.Away.Find(trip => trip.Wave > 0)); return; }
            var held = Campaign.Reports.Find(r => !r.Seen && r.Wave > 0);
            if (held != null) { OpenResult(held); return; }
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            dispatch.Hide();
            wavePanel.Show(); // what it brings; 도전 there (blocked: the button says why)
        }

        // 도전: the wave is called behind the loading cover (the field and its horde are heavy), then its field on
        // screen, the horde held for the boss's entrance (SoulWaveStage).
        SoulWavePanel wavePanel;
        SoulWaveResultPanel waveResult;

        void BeginWave()
        {
            if (Campaign == null || Campaign.WaveBlock() != null || SoulLoading.Busy || SoulDoorTransition.Busy) return;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            SoulLoading.Go(Data.DungeonScene, keep: true, prepare: () =>
            {
                if (!Campaign.StartWave(hold: true)) return;
                Campaign.WaveAlarm = false; // (no second scene change from Update)
                Campaign.Watching = Campaign.Away.Find(trip => trip.Wave > 0);
            });
        }

        // A wave over: one result for every party that stood in it; 확인 brings their level-ups.
        void ShowWaveResult(int wave)
        {
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            waveResult.Show(wave, done =>
            {
                levelQueue.Clear();
                foreach (var report in done) foreach (var hero in report.Heroes) levelQueue.Add(hero.Id);
            });
        }

        // Parties went down and nobody is left to send; the village goes with them (the first one on screen).
        void Sent(List<SoulExpedition> sent)
        {
            if (sent.Count > 0) Watch(sent[0]);
        }

        // 전투 통계, over whatever is open (the dispatch, a return summary): closing it goes back there.
        void OpenReports(SoulTripReport focus) => reports.Show(focus);

        // A party back: its summary over the dispatch; 확인 brings its level-ups one mercenary at a time (levelQueue),
        // then the dispatch again with the party free to go.
        SoulReturnPanel returned;
        readonly List<string> levelQueue = new List<string>();

        void OpenResult(SoulTripReport report)
        {
            if (report == null) return;
            if (report.Wave > 0) { ShowWaveResult(report.Wave); return; } // a wave: the whole defence at once
            if (report.Challenge && report.ChallengeDay >= 0 && Campaign.ChallengeReports(report.ChallengeDay).Exists(r => r.ChallengeCompleted))
            {
                PopupManager.Instance?.CloseAll();
                SoulTooltip.Hide();
                waveResult.ShowChallenge(report.ChallengeDay, done =>
                {
                    levelQueue.Clear();
                    foreach (var result in done) foreach (var hero in result.Heroes) levelQueue.Add(hero.Id);
                });
                return;
            }
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            returned.Show(report, OpenReports, done =>
            {
                levelQueue.Clear();
                foreach (var hero in done.Heroes) levelQueue.Add(hero.Id);
            });
        }

        // The next level-up of a summary just closed, once nothing else is in front.
        void NextLevelUp()
        {
            while (levelQueue.Count > 0)
            {
                var hero = Campaign.FindHero(levelQueue[0]);
                levelQueue.RemoveAt(0);
                if (hero == null || Campaign.IsAway(hero) || Campaign.LevelOffer(hero) == null) continue;
                SoulLevelUpPopup.Open(hero);
                return;
            }
        }

        void Watch(SoulExpedition trip)
        {
            if (trip == null || trip.Settled || SoulDoorTransition.Busy || SoulLoading.Busy) return;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            SoulLoading.Go(Data.DungeonScene, () => Campaign.Watching = trip, keep: true); // (back by then: its end and summary from there)
        }

        void Update()
        {
            FitMap();
            if (Campaign == null) return;
            lights.Tick(SoulClock.TimeOfDay(Campaign.Clock));
            Campaign.WonNow = false;
            if (Campaign.Victory && !Campaign.EndingSeen && ending == null && Campaign.WaveResultPending == 0 && !waveResult.Visible && !returned.Visible
                && !SoulDoorTransition.Busy && !SoulLoading.Busy && (PopupManager.Instance == null || !PopupManager.Instance.HasAnyOpen))
                ShowEnding();
            // every mercenary dead (최상): asked once a visit whether to go back to the title
            if (Campaign.Wiped && !Campaign.Founding && !wipeAsked && ending == null && Campaign.WaveResultPending == 0 && !waveResult.Visible && !returned.Visible
                && !SoulDoorTransition.Busy && !SoulLoading.Busy && (PopupManager.Instance == null || !PopupManager.Instance.HasAnyOpen))
            {
                wipeAsked = true;
                ConfirmPopup.AskAlways("<b>용병단 전멸</b>\n\n모든 용병이 전사했습니다.\n메인으로 돌아가시겠습니까?", ToTitle);
            }
            ending?.Tick();
            // a wave was called: its fight on screen
            if (Campaign.WaveAlarm && ending == null && !SoulDoorTransition.Busy && !SoulLoading.Busy)
            {
                Campaign.WaveAlarm = false;
                Watch(Campaign.Away.Find(trip => trip.Wave > 0));
            }
            // a wave just ended on screen: its result at once
            if (Campaign.WaveResultPending > 0 && ending == null && !SoulDoorTransition.Busy && !SoulLoading.Busy)
            {
                int wave = Campaign.WaveResultPending;
                Campaign.WaveResultPending = 0;
                ShowWaveResult(wave);
            }
            // the watched party's trip just ended on screen: its return summary at once, its level-ups after it
            if (Campaign.ReturnResultPending > 0 && ending == null && !SoulDoorTransition.Busy && !SoulLoading.Busy)
            {
                var report = Campaign.LastReport(Campaign.ReturnResultPending);
                Campaign.ReturnResultPending = 0;
                if (report != null && !report.Seen) OpenResult(report);
            }
            RefreshClock();
            RefreshTrips();
            if (dispatch.Visible) dispatch.Tick();
            wavePanel.Tick();
            waveResult.Tick();
            returned.Tick();
            tournament.Tick();
            RefreshWalkers();
            // the company's tournament match settled on points while in the village: its verdict (a knockout: the banner)
            var played = Campaign.Tournament?.PlayerMatch;
            if (played != null && played.Over && !played.Seen && ending == null && !SoulDoorTransition.Busy && !SoulLoading.Busy && !SoulTournamentVerdict.Showing
                && (PopupManager.Instance == null || !PopupManager.Instance.HasAnyOpen))
            {
                if (played.OnPoints) SoulTournamentVerdict.Show(uiRoot, played, Campaign.Tournament.PlayerTeam);
                else played.Seen = true;
            }
            // a party back waits at its portal (ReturnBadges) until its 결과 확인; the level-ups of a summary just closed
            // follow it. No other level-up opens by itself (the guild's 레벨업 badge shows them).
            if (levelQueue.Count > 0 && ending == null && !reports.Visible && !returned.Visible && !waveResult.Visible && !SoulTournamentVerdict.Showing && !SoulDoorTransition.Busy
                && (PopupManager.Instance == null || !PopupManager.Instance.HasAnyOpen))
                NextLevelUp();
            // a portrait finished drawing: the open panels show it
            if (shownPortraits != SoulPortraits.Version)
            {
                shownPortraits = SoulPortraits.Version;
                if (dispatch.Visible) dispatch.Refresh();
                if (reports.Visible) reports.Refresh();
                returned.Refresh();
                waveResult.Refresh();
                wavePanel.Refresh();
                founding?.Refresh();
            }
            if (shownRevision == Campaign.Revision) return;
            shownRevision = Campaign.Revision;
            SoulSave.Save(Campaign); // every change in the village is kept (parties away count as home: SoulSave)
            if (dispatch.Visible) dispatch.Refresh();
            if (reports.Visible) reports.Refresh();
            if (tournament.Visible) tournament.Refresh();
            wavePanel.Refresh();
            goldText.text = $"{Campaign.Gold:N0}";
            RefreshGuildChip();
            storageText.text = $"{Campaign.Inventory.Count}/{Campaign.StorageCapacity}";
            var news = new List<string>();
            if (Campaign.EventText != null) news.Add(Campaign.EventText);
            if (Campaign.MerchantHere) news.Add("떠돌이 상인이 광장에 와 있습니다");
            if (Campaign.Books.Count > 0) news.Add($"서고의 스킬북 {Campaign.Books.Count}권");
            // the day alone fills the info, or sits above the news
            eventText.text = string.Join("  ·  ", news);
            eventText.gameObject.SetActive(news.Count > 0);
            SoulUi.Place(clockText.rectTransform, new Vector2(0, news.Count > 0 ? .5f : 0), Vector2.one, Vector2.zero, Vector2.zero);
            int ready = Campaign.Parties.FindAll(party => party.Members.Count > 0 && !Campaign.IsAway(party)).Count;
            int wounded = Campaign.Roster.FindAll(hero => hero.Wounds > 0 && Campaign.PartyOf(hero) != null).Count;
            partyText.text = $"{ready}파티" + (wounded > 0 ? "  " + SoulUi.Colored($"부상 {wounded}", SoulUi.Bad) : "");
            partyNote = $"출정 준비 {ready}파티" + (wounded > 0 ? $" · 부상 {wounded}명" : "");
            foreach (var def in Data.Buildings)
            {
                if (!buildings.TryGetValue(def.Kind, out var view)) continue;
                // the merchant's wagon is only there while the merchant is
                if (def.Kind == SoulBuildingKind.Merchant) view.picture.transform.parent.gameObject.SetActive(Campaign.MerchantHere);
                // the alchemy workshop: not even open ground until it opens (a built one stays)
                if (def.Kind == SoulBuildingKind.Alchemy) view.picture.transform.parent.gameObject.SetActive(Campaign.AlchemyShown);
                // the 깃발대: nothing there until the first wave is held
                if (def.Kind == SoulBuildingKind.FlagStand) view.picture.transform.parent.gameObject.SetActive(Campaign.FlagStandShown);
                int level = Campaign.Level(def.Kind);
                view.picture.sprite = def.Sprites != null && level < def.Sprites.Length ? def.Sprites[level] : null;
                view.picture.enabled = true; // created without a sprite (SoulUi.Icon disables it then)
                view.picture.color = view.picture.sprite != null ? Color.white : Color.clear; // an empty plot: open ground (still clickable)
                // its tag just over the roof (each level stands a different height), the building left in view
                if (badges.TryGetValue(def.Kind, out var tag))
                {
                    float roof = def.Size.y * Cell * ArtTop(view.picture.sprite);
                    // on the map's top row (the 깃발대) there is no room over the roof: the tag sits low on the picture instead
                    if (roof > (def.Cell.y + def.Size.y) * Cell - 36) roof = 14;
                    // kept on the map: a building at the edge pulls its tag inward
                    float centre = (def.Cell.x + def.Size.x / 2f) * Cell, shift = Mathf.Clamp(centre, 115, map.sizeDelta.x - 115) - centre;
                    SoulUi.Place((RectTransform)tag.root.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(shift - 115, roof - 6), new Vector2(shift + 115, roof + 32));
                }
                if (def.Kind == SoulBuildingKind.FlagStand) ShowPoles(view.picture.rectTransform, def);
                bool fixedLevel = def.UpgradeCosts == null || def.UpgradeCosts.Length <= 1;
                view.label.transform.parent.gameObject.SetActive(level > 0); // an empty plot: no name plate
                view.label.text = fixedLevel ? def.Name : $"{def.Name} <size=80%>{SoulUi.Colored($"Lv.{level}", SoulUi.Accent)}</size>";
            }
            foreach (var entry in badges)
            {
                string note = Campaign.Level(entry.Key) > 0 ? Badge(entry.Key) : null;
                entry.Value.root.SetActive(note != null);
                if (note != null) entry.Value.text.text = note;
            }
            ShowBlessingIcon();
        }
    }

    // A name plate wide enough for its name as shown at its smallest size (a translation can be twice the Korean): at
    //   least the width it was made with, at most Max (a name still too long goes to two lines); kept inside the map.
    public sealed class SoulPlateFit : MonoBehaviour
    {
        public const float MaxWidth = 330;
        public TextMeshProUGUI Label;
        public float Width, Max = MaxWidth;
        string measured;
        float half, shift;
        static readonly Vector3[] Corners = new Vector3[4];

        void LateUpdate()
        {
            if (Label == null) return;
            var rect = (RectTransform)transform;
            if (Label.text != measured)
            {
                measured = Label.text;
                // the name shrinks first (its FitLine floor); only what still does not fit at the smallest size widens the plate,
                //   so neighbouring plates keep apart
                float smallest = Label.enableAutoSizing ? Label.fontSizeMin : Label.fontSize;
                float need = Mathf.Ceil(Label.GetPreferredValues(SoulUi.Shown(measured)).x * smallest / Mathf.Max(1, Label.fontSize)) + 24;
                float width = Mathf.Clamp(need, Width, Mathf.Max(Width, Max));
                bool two = need > width + 1;
                Label.textWrappingMode = two ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                Label.maxVisibleLines = two ? 2 : 1;
                Label.lineSpacing = two ? -22 : 0;
                half = width / 2;
                shift = 0;
            }
            // inside the map: a plate at the edge moves in rather than running off it
            var map = rect.parent != null ? rect.parent.parent as RectTransform : null;
            if (map == null) return;
            ((RectTransform)rect.parent).GetWorldCorners(Corners);
            float centre = map.InverseTransformPoint((Corners[0] + Corners[2]) / 2).x;
            var room = map.rect;
            float want = 0;
            if (centre + half > room.xMax) want = room.xMax - (centre + half);
            else if (centre - half < room.xMin) want = room.xMin - (centre - half);
            if (Mathf.Abs(want - shift) < .5f && Mathf.Abs(rect.offsetMax.x - (half + shift)) < .5f) return;
            shift = want;
            rect.offsetMin = new Vector2(-half + shift, rect.offsetMin.y);
            rect.offsetMax = new Vector2(half + shift, rect.offsetMax.y);
        }
    }
}
