using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Always-on HUD (runtime uGUI). Details live in PopupManager popups (SoulMercenaryPopup, SoulMapPopup).
    //
    //  ┌── one thin row: floor · time │ gold · stones · souls │ speed · auto · aim · move · souls · ⚙ · village ──┐
    //  │                                                              ┌ minimap ┐     │
    //  │                         map (camera)                         └─────────┘     │
    //  ├──── supply bar (pouch · belt)                                                 ┤
    //  ├──────────── party cards (portrait · name · status │ bars below) ────────────────┤
    public sealed partial class SoulHudView : MonoBehaviour
    {
        const float TopHeight = 96, BottomHeight = 176, MinimapWidth = 400, MinimapHeight = 270, MinimapCellPixels = 5;
        const float Face = 78, FaceFeet = -49; // card portrait frame, the body sitting low in it

        sealed class PartyCard
        {
            public Image Background, Portrait;
            public TextMeshProUGUI Name, Action, HpText;
            public RectTransform Hp, Stamina, Mana, Statuses;
            public Image Crown;
            public string StatusKey;
            public RectTransform Face;   // where a find flies to (SoulUiFlight)
            public float FlashAt = -9;   // when one landed: the card glows its colour a moment
            public Color FlashColor;
        }

        public SoulGameplayController Controller;
        public SoulWorldView World;

        RectTransform mapArea, minimapPanel, minimapBody;
        TextMeshProUGUI where, when, gold, preserve, vault, toastText, partyLabel;
        Button soulButton, toast, partyButton, foldButton, autoButton, aimButton, nextFloorButton;
        Button villageButton, againButton, homeButton, speedButton, bagButton;
        RectTransform supplyBar, topBar;
        TextMeshProUGUI[] topLabels;
        readonly HashSet<TextMeshProUGUI> reportedLabels = new HashSet<TextMeshProUGUI>();
        float labelCheckAt;
        string supplyKey;
        readonly List<PartyCard> cards = new List<PartyCard>();
        GameObject result;
        TextMeshProUGUI resultTitle, resultBody;
        float toastTime;
        bool minimapFolded, resultShown;
        SoulWaveStage waveStage;
        SoulTripEndStage tripEnd;
        float waveEndedAt;
        float cardWidth = 326;
        int knownStash;
        const float FlashTime = .7f;
        float bagFlashAt = -9;
        Color bagFlashColor;
        System.Action toastAction;

        SoulDungeonSession Session => Controller.Session;
        // Watching the company's tournament match: the arena, not a floor (no aim, no souls, no loot; the verdict at the end).
        bool InTournament => Controller.Expedition != null && Controller.Expedition.Tournament;
        SoulTournamentMatch Match
        {
            get
            {
                var tournament = SoulCampaign.Current?.Tournament;
                if (tournament == null) return null;
                foreach (var round in tournament.Bracket) foreach (var match in round) if (match.Session == Session) return match;
                return null;
            }
        }
        Transform hudRoot;

        // Screen-pixel rect the world camera draws into (between the bars).
        public Rect MapScreenRect
        {
            get
            {
                if (mapArea == null) return new Rect(0, 0, Screen.width, Screen.height);
                var corners = new Vector3[4];
                mapArea.GetWorldCorners(corners);
                return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            }
        }

        public void Toast(string message, System.Action onClick = null)
        {
            if (toast == null) return;
            toastText.text = message;
            toastAction = onClick;
            toastTime = onClick != null ? 4f : 2f;
        }

        // A find (gear, a soul) flies from where it was in the world to this mercenary's card; the card lights up in its colour.
        public void FlyToHero(SoulMercenary hero, Vector3 world, Sprite icon, Color color, float power, float delay)
        {
            int index = Session.Mercenaries.IndexOf(hero);
            if (index < 0 || index >= cards.Count || World == null || hudRoot == null) return;
            var card = cards[index];
            SoulUiFlight.Launch(hudRoot, World.Camera.WorldToScreenPoint(world), card.Face, icon, color, power, delay, () =>
            {
                card.FlashAt = Time.unscaledTime;
                card.FlashColor = color;
            });
        }

        // … or to the bag (nobody needed it).
        public void FlyToBag(Vector3 world, Sprite icon, Color color, float power, float delay)
        {
            if (bagButton == null || World == null || hudRoot == null || !bagButton.gameObject.activeInHierarchy) return;
            SoulUiFlight.Launch(hudRoot, World.Camera.WorldToScreenPoint(world), (RectTransform)bagButton.transform, icon, color, power, delay, () =>
            {
                bagFlashAt = Time.unscaledTime;
                bagFlashColor = color;
            });
        }

        // 0 … 1: how much of a landed find's glow is left
        static float Flash(float at) => Mathf.Clamp01(1 - (Time.unscaledTime - at) / FlashTime);

        // Start, not Awake: the controller creates the session in its Awake.
        void Start()
        {
            var canvas = SoulUi.OverlayCanvas("HUD Canvas", 10, transform);
            var root = SoulUi.SafeRoot(canvas);
            hudRoot = root;
            mapArea = SoulUi.Rect("MapArea", root);
            SoulUi.Place(mapArea, Vector2.zero, Vector2.one, new Vector2(0, BottomHeight), new Vector2(0, -TopHeight));
            BuildTopBar(root);
            BuildSupplyBar(root);
            BuildMinimap(root);
            BuildBossHud(root);
            BuildBottomBar(root);
            BuildToast(root);
            BuildResult(root);
            BuildTripTabs(root);
            knownStash = Session.Stash.Count;
            if (InTournament)
            {
                // the arena: watched, not played — no orders, no supplies, no way out to the village or another party
                foreach (var button in new Component[] { autoButton, aimButton, soulButton, bagButton, partyButton, homeButton, gold.transform.parent, preserve.transform.parent, vault.transform.parent, supplyBar, tripTabs })
                    button.gameObject.SetActive(false);
                SoulTournamentStage.Attach(gameObject, Controller, hudRoot);
            }
            else if (Session.Wave && Controller.FromVillage) waveStage = SoulWaveStage.Attach(gameObject, Controller, this, hudRoot); // the boss's entrance; the wave's end
            else if (Controller.FromVillage)
            {
                SoulBossStage.Attach(gameObject, Controller, this, hudRoot); // a boss met on screen: its entrance
                tripEnd = SoulTripEndStage.Attach(gameObject, Controller, hudRoot); // the trip over: straight to its result
            }
            if (Controller.FromVillage) SoulWipeAsk.Attach(gameObject, Controller); // all down with a 부활의 두루마리: ask before the wipe (a wave too)
            Announce(); // (SoulHudTutorial: what the tutorials point at, and the dungeon on screen)
        }

        // ── construction ─────────────────────────────────────────

        void BuildTopBar(Transform root)
        {
            var bar = SoulUi.Panel("TopBar", root, SoulUi.HeaderBg).rectTransform;
            SoulUi.Place(bar, new Vector2(0, 1), Vector2.one, new Vector2(0, -TopHeight), Vector2.zero);
            var line = SoulUi.Panel("Line", bar, SoulUi.PanelBorder).rectTransform;
            SoulUi.Place(line, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));

            // one row: where/when take what the stats and buttons leave
            var right = SoulUi.Row(bar, 80, 10);
            SoulUi.Place(right, Vector2.zero, Vector2.one, new Vector2(20, 8), new Vector2(-16, -8));
            var info = SoulUi.Rect("Info", right);
            SoulUi.Layout(info.gameObject, -1, -1, 1);
            where = SoulUi.Text(info, "", 28, SoulUi.Accent);
            where.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(where, 20);
            where.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(where.rectTransform, new Vector2(0, .5f), Vector2.one, Vector2.zero, Vector2.zero);
            when = SoulUi.Text(info, "", 20, SoulUi.SubText);
            SoulUi.FitLine(when, 11); // a dense line (clock · village time · time left): a translation shrinks before "…"
            when.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(when.rectTransform, Vector2.zero, new Vector2(1, .5f), Vector2.zero, Vector2.zero);
            gold = Stat(right, SoulIconSet.Ui("gold"), "금화");
            preserve = Stat(right, SoulIconSet.Ui("preserve"), "영혼석");
            vault = Stat(right, SoulIconSet.Ui("vault"), "보관한 영혼");
            speedButton = SoulUi.Button(right, "×1", SoulUi.TabInactive, SoulExpeditionRunner.NextGameSpeed, 28, SoulIconSet.Ui("cooldown"));
            SoulUi.Layout(speedButton.gameObject, 110, 80);
            SoulTooltip.Attach(speedButton, SoulIconSet.Ui("cooldown"), "배속", () => new List<SoulLine> { new SoulLine(null, "누를 때마다 " + string.Join(" → ", System.Array.ConvertAll(System.Array.FindAll(SoulExpeditionRunner.GameSpeeds, s => s <= 2f), s => $"×{s:0.#}"))) }); // the editor's ×4/×8 are test-only: the tooltip lists the release speeds
            autoButton = SoulUi.Button(right, "자동 ON", SoulUi.TabActive, () =>
            {
                Session.AutoExplore = !Session.AutoExplore;
                if (!Session.Wave) { bool on = Session.AutoExplore; BattleSettingsData.Change(settings => settings.SetAutoExplore(on)); } // (a wave's switch is for that fight only)
            }, 28, SoulIconSet.Ui("follow"));
            SoulUi.Layout(autoButton.gameObject, 170, 80);
            aimButton = SoulUi.Button(right, "기본", SoulUi.TabInactive, NextAim, 28, SoulIconSet.Ui("map"));
            SoulUi.Layout(aimButton.gameObject, 120, 80);
            partyButton = SoulUi.Button(right, "파티 이동", SoulUi.TabActive, () => Controller.MoveParty = !Controller.MoveParty, 28, SoulIconSet.Ui("party"));
            partyLabel = partyButton.GetComponentInChildren<TextMeshProUGUI>();
            SoulUi.Layout(partyButton.gameObject, 170, 80);
            soulButton = SoulUi.Button(right, "영혼", SoulUi.TabInactive, () => OpenPopup(SoulMercenaryPopup.Tab.Souls), 28, SoulIconSet.Ui("soul"));
            SoulUi.Layout(soulButton.gameObject, 150, 80);
            bagButton = SoulUi.Button(right, "0", SoulUi.TabInactive, ToggleBag, 28, SoulLootArt.Bag);
            SoulUi.Layout(bagButton.gameObject, 120, 80);
            var settings = SoulUi.Button(right, "", SoulUi.TabInactive, () => PopupManager.Instance?.Open(PopupType.Settings), 28, SoulIconSet.Ui("gear"));
            SoulUi.Layout(settings.gameObject, 80, 80);
            SoulTooltip.Attach(settings, SoulIconSet.Ui("gear"), "설정", () => new List<SoulLine>());
            homeButton = SoulUi.Button(right, "마을", new Color(.2f, .5f, .28f), () => Controller.ReturnToVillage(), 28, SoulIconSet.Ui("exit"));
            SoulUi.Layout(homeButton.gameObject, 120, 80);
            homeButton.gameObject.SetActive(Controller.FromVillage);
            topBar = bar;
            topLabels = bar.GetComponentsInChildren<TextMeshProUGUI>(true);
            labelCheckAt = Time.unscaledTime + 2; // once the bar has been laid out and drawn
        }

        // Top bar labels have now and then stopped drawing while keeping their place in the row (not reproduced yet):
        // once a second, a label with text that would not draw is logged with the reason and redrawn.
        void CheckTopLabels()
        {
            foreach (var label in topLabels)
            {
                if (label == null || !label.gameObject.activeInHierarchy || string.IsNullOrEmpty(label.text)) continue;
                var renderer = label.canvasRenderer;
                string why = !label.transform.IsChildOf(topBar) ? "moved out of the bar"
                    : !label.enabled ? "component disabled"
                    : renderer.cull ? "culled"
                    : renderer.GetInheritedAlpha() < .01f ? "CanvasGroup alpha 0"
                    : label.color.a < .01f || renderer.GetAlpha() < .01f ? "alpha 0"
                    : label.textInfo.characterCount == 0 ? "no characters built"
                    : renderer.materialCount == 0 ? "no material"
                    : null;
                if (why == null) continue;
                if (reportedLabels.Add(label))
                    Debug.LogWarning($"[HUD] top bar label '{label.text}' not drawn: {why} — rect {label.rectTransform.rect.size}, scale {label.rectTransform.lossyScale}, "
                        + $"font {label.font?.name}, material {label.materialForRendering?.name}, chars {label.textInfo.characterCount}", label);
                renderer.cull = false;
                label.Cull(SoulUiPool.NoClip, true);
                label.SetAllDirty();
            }
        }

        static void Divider(Transform parent)
        {
            var line = SoulUi.Panel("Divider", parent, new Color(.35f, .4f, .6f, .6f));
            line.raycastTarget = false;
            SoulUi.Layout(line.gameObject, 2, 40);
        }

        // Pouch (tap: read a scroll / camp) and belt (potions drink themselves) under the top bar, left.
        void BuildSupplyBar(Transform root)
        {
            supplyBar = SoulUi.Row(root, 80, 12);
            supplyBar.anchorMin = supplyBar.anchorMax = supplyBar.pivot = Vector2.zero;
            supplyBar.anchoredPosition = new Vector2(14, BottomHeight + 10);
            supplyBar.sizeDelta = new Vector2(1400, 80);
            supplyBar.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
        }

        void RefreshSupplies()
        {
            var key = new StringBuilder();
            foreach (var entry in Session.Pouch) key.Append(entry.Key).Append(entry.Value).Append(Session.SupplyBlock(entry.Key) == null);
            foreach (var entry in Session.Belt) key.Append(entry.Key).Append(entry.Value);
            key.Append(Session.ScrollWait > 0).Append(Session.RecallLeft > 0);
            foreach (var supply in SoulSupplies.All) key.Append(Controller.StoreScrolls(supply.Id));
            if (key.ToString() == supplyKey) return;
            supplyKey = key.ToString();
            SoulUi.Clear(supplyBar);
            // enhancement scrolls from the village store (watching an expedition)
            foreach (var supply in SoulSupplies.All)
            {
                int stock = Controller.StoreScrolls(supply.Id);
                if (stock <= 0) continue;
                var def = supply;
                bool ready = Controller.ScrollBlock(def.Id) == null;
                var button = SoulUi.Button(supplyBar, $"{stock}", ready ? new Color(.35f, .25f, .5f) : SoulUi.TabInactive, () =>
                {
                    string block = Controller.ScrollBlock(def.Id);
                    if (block != null) { Toast($"{def.Name}: {block}"); return; }
                    Controller.ReadScroll(def.Id);
                    Toast($"{def.Name} 사용");
                }, 17, SoulIconSet.Ui(supply.Icon));
                SoulUi.Layout(button.gameObject, 116, 80);
                SoulTooltip.Attach(button, SoulIconSet.Ui(def.Icon), def.Name, () => new List<SoulLine> { new SoulLine(null, def.Description), new SoulLine(null, Controller.ScrollBlock(def.Id) ?? "사용 가능") });
            }
            foreach (var supply in SoulSupplies.All)
            {
                int count = SoulDungeonSession.Count(Session.Pouch, supply.Id);
                if (count <= 0) continue;
                var def = supply;
                bool ready = Session.SupplyBlock(supply.Id) == null;
                var button = SoulUi.Button(supplyBar, $"{count}", ready ? new Color(.22f, .3f, .5f) : SoulUi.TabInactive, () =>
                {
                    string block = Session.SupplyBlock(def.Id);
                    if (block != null) { Toast($"{def.Name}: {block}"); return; }
                    Session.UseSupply(def.Id, Controller.SelectedMercenary);
                    Toast($"{def.Name} 사용");
                }, 17, SoulIconSet.Ui(supply.Icon));
                SoulUi.Layout(button.gameObject, 116, 80);
                SoulTutorialTargets.Mark("hud.scroll." + def.Id, button);
                SoulTooltip.Attach(button, SoulIconSet.Ui(def.Icon), def.Name, () => new List<SoulLine> { new SoulLine(null, def.Description), new SoulLine(null, Session.SupplyBlock(def.Id) ?? "지금 쓸 수 있습니다") });
            }
            foreach (var supply in SoulSupplies.All)
            {
                int count = SoulDungeonSession.Count(Session.Belt, supply.Id);
                if (count <= 0) continue;
                var def = supply;
                var chip = SoulUi.Chip(supplyBar, SoulIconSet.Ui(supply.Icon), $"{count}", Color.white, 44);
                SoulUi.Layout(chip.gameObject, 84, 44);
                SoulTooltip.Attach(chip, SoulIconSet.Ui(def.Icon), $"{def.Name} ×{count} (자동)", () => new List<SoulLine> { new SoulLine(null, def.Description) });
            }
        }

        static TextMeshProUGUI Stat(Transform parent, Sprite icon, string name)
        {
            var chip = SoulUi.Chip(parent, icon, "", Color.white, 56);
            SoulUi.Layout(chip.gameObject, 150, 56);
            SoulUi.FitLine(chip.GetComponentInChildren<TextMeshProUGUI>(), 16);
            chip.GetComponent<Image>().raycastTarget = true;
            SoulTooltip.Attach(chip, icon, name, () => new List<SoulLine>());
            return chip.GetComponentInChildren<TextMeshProUGUI>();
        }

        // Minimap: always on, folds to its header; the expand button opens the full map popup.
        void BuildMinimap(Transform root)
        {
            minimapPanel = SoulUi.Framed("Minimap", root, new Color(.04f, .045f, .08f, .92f), SoulUi.PanelBorder, 2);
            minimapPanel.anchorMin = minimapPanel.anchorMax = minimapPanel.pivot = Vector2.one;
            minimapPanel.anchoredPosition = new Vector2(-14, -TopHeight - 12);
            minimapPanel.sizeDelta = new Vector2(MinimapWidth, MinimapHeight);

            var header = SoulUi.Row(minimapPanel, 80, 8);
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(10, -88), new Vector2(-8, -8));
            SoulUi.Icon(header, SoulIconSet.Ui("map"), 30);
            var title = SoulUi.Text(header, "지도", 22, Color.white);
            SoulUi.Layout(title.gameObject, -1, -1, 1);
            var follow = SoulUi.Button(header, "", SoulUi.TabInactive, () => World.Follow(), 18, SoulIconSet.Ui("follow"));
            SoulUi.Layout(follow.gameObject, 80, 80);
            var expand = SoulUi.Button(header, "", SoulUi.TabInactive, () => SoulMapPopup.Open(Controller, World), 18, SoulIconSet.Ui("expand"));
            SoulUi.Layout(expand.gameObject, 80, 80);
            foldButton = SoulUi.Button(header, "", SoulUi.TabInactive, ToggleMinimap, 18, SoulIconSet.Ui("fold"));
            SoulUi.Layout(foldButton.gameObject, 80, 80);

            minimapBody = SoulUi.Rect("Body", minimapPanel);
            SoulUi.Place(minimapBody, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -94));
            var minimap = SoulMinimap.Create(minimapBody, Controller, World, 1, MinimapCellPixels);
            minimap.OnCellClicked = cell => World.FocusOn(Session.Map.Center(cell));
        }

        void ToggleMinimap()
        {
            minimapFolded = !minimapFolded;
            minimapBody.gameObject.SetActive(!minimapFolded);
            minimapPanel.sizeDelta = new Vector2(MinimapWidth, minimapFolded ? 96 : MinimapHeight);
            foreach (var image in foldButton.GetComponentsInChildren<Image>(true))
                if (image.gameObject != foldButton.gameObject) image.sprite = SoulIconSet.Ui(minimapFolded ? "unfold" : "fold");
        }

        void BuildBottomBar(Transform root)
        {
            var bar = SoulUi.Panel("BottomBar", root, SoulUi.PanelBg).rectTransform;
            SoulUi.Place(bar, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, BottomHeight));
            var line = SoulUi.Panel("Line", bar, SoulUi.PanelBorder).rectTransform;
            SoulUi.Place(line, new Vector2(0, 1), Vector2.one, new Vector2(0, -2), Vector2.zero);

            // The whole bar belongs to the party: cards share the width (wider when fewer go down), from the left.
            int count = Mathf.Max(1, Session.Mercenaries.Count);
            cardWidth = Mathf.Min(380, (1920 - 24 - 10 * (count - 1)) / (float)count);
            float partyWidth = count * cardWidth + (count - 1) * 10;
            var party = SoulUi.Rect("Party", bar);
            party.anchorMin = new Vector2(0, 0); party.anchorMax = new Vector2(0, 1);
            party.offsetMin = new Vector2(12, 10); party.offsetMax = new Vector2(12 + partyWidth, -10);
            var layout = SoulUi.Horizontal(party.gameObject, 10);
            layout.childAlignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < Session.Mercenaries.Count; i++) cards.Add(BuildCard(party, i));
        }

        // Card: live portrait · name/level · HP/stamina/MP · status icons · level-up badge.
        // Click selects and follows; clicking the already selected card opens the detail popup.
        PartyCard BuildCard(Transform parent, int index)
        {
            var card = new PartyCard();
            var button = SoulUi.Button(parent, "", SoulUi.SlotBg, () =>
            {
                if (Controller.SelectedHero == index) OpenPopup(SoulMercenaryPopup.Tab.Stats);
                Controller.SelectedHero = index;
                World.Follow();
            });
            Object.Destroy(button.transform.GetChild(0).gameObject); // unused label row
            card.Background = button.GetComponent<Image>();
            SoulUi.Layout(button.gameObject, cardWidth, -1);
            var rect = (RectTransform)button.transform;

            // portrait top left; name, action and statuses beside it; the bars along the bottom
            var face = SoulUi.Panel("Face", rect, new Color(0, 0, 0, .35f), true).rectTransform;
            SoulUi.Place(face, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -8 - Face), new Vector2(8 + Face, -8));
            card.Face = face;
            face.gameObject.AddComponent<RectMask2D>();
            card.Portrait = SoulUi.Icon(face, null, 10, "Sprite");
            card.Portrait.rectTransform.anchorMin = card.Portrait.rectTransform.anchorMax = new Vector2(.5f, 0);
            card.Portrait.rectTransform.pivot = new Vector2(.5f, 0);
            card.Portrait.rectTransform.sizeDelta = new Vector2(246, 246); // 64px frame, the body sits low
            card.Portrait.rectTransform.anchoredPosition = new Vector2(0, FaceFeet);
            SoulKit.JobBadge(face, index < Session.Mercenaries.Count ? Session.Mercenaries[index] : null, 24, new Vector2(1, 0));

            float text = Face + 16;
            card.Name = SoulUi.Text(rect, "", 22, Color.white);
            card.Name.fontStyle = FontStyles.Bold;
            card.Name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(card.Name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(text, -40), new Vector2(-8, -4));
            card.Action = SoulUi.Text(rect, "", 16, SoulUi.SubText);
            // race, job and what it is doing: a long translation folds onto a second, smaller line before any "…"
            card.Action.textWrappingMode = TextWrappingModes.Normal;
            card.Action.maxVisibleLines = 2;
            card.Action.lineSpacing = -24;
            card.Action.fontSizeMax = card.Action.fontSize;
            card.Action.fontSizeMin = 12;
            card.Action.enableAutoSizing = true;
            card.Action.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(card.Action.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(text, -68), new Vector2(-8, -32)); // tall enough: ellipsis hides a line that overflows downward
            card.Crown = SoulUi.Icon(rect, SoulIconSet.Ui("leader"), 30, "Leader");
            card.Crown.rectTransform.anchorMin = card.Crown.rectTransform.anchorMax = new Vector2(0, 1);
            card.Crown.rectTransform.anchoredPosition = new Vector2(18, -18); // on the portrait's corner
            card.Statuses = SoulUi.Row(rect, 26, 4);
            SoulUi.Place(card.Statuses, new Vector2(0, 1), Vector2.one, new Vector2(text, -92), new Vector2(-8, -66));

            // HP behind its heart, stamina and MP as thin bars under it
            var bars = SoulUi.Rect("Bars", rect);
            SoulUi.Place(bars, Vector2.zero, new Vector2(1, 0), new Vector2(8, 6), new Vector2(-8, 60));
            SoulUi.Vertical(bars.gameObject, 3);
            card.Hp = SoulUi.IconBar(bars, SoulIconSet.Stat(StatType.MaxHp), SoulUi.HpColor, 16, out card.HpText, 24);
            card.Stamina = SoulUi.Bar(bars, SoulUi.StaminaColor, 8);
            card.Mana = SoulUi.Bar(bars, SoulUi.ManaColor, 8);

            return card;
        }

        // fatigue tier / wounds on a card: a small icon and its number
        static void Tag(Transform parent, Sprite icon, string value, Color color)
        {
            SoulUi.Icon(parent, icon, 24);
            SoulUi.Text(parent, value, 18, color);
        }

        void BuildToast(Transform root)
        {
            toast = SoulUi.Button(root, " ", new Color(.05f, .06f, .1f, .92f), () => { toastAction?.Invoke(); toastTime = 0; }, 23);
            var rect = (RectTransform)toast.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -TopHeight - 16);
            rect.sizeDelta = new Vector2(1000, 84);
            toastText = toast.GetComponentInChildren<TextMeshProUGUI>();
            toast.gameObject.SetActive(false);
        }

        void BuildResult(Transform root)
        {
            result = SoulUi.Panel("Result", root, new Color(0, 0, 0, .72f)).gameObject;
            SoulUi.Stretch((RectTransform)result.transform);
            var box = SoulUi.Framed("Box", result.transform, SoulUi.PanelBg, SoulUi.Accent, 3);
            SoulUi.Stretch(box, 24);
            SoulUi.Vertical(box.gameObject, 14, 36);
            SoulUi.Layout(box.GetChild(0).gameObject, -1, -1).ignoreLayout = true;
            resultTitle = SoulUi.Text(box, "", 48, SoulUi.Accent, TextAlignmentOptions.Center);
            resultTitle.fontStyle = FontStyles.Bold;
            SoulUi.Layout(resultTitle.gameObject, -1, 64);
            resultBody = SoulUi.Text(box, "", 23, Color.white, TextAlignmentOptions.Center);
            SoulUi.Layout(resultBody.gameObject, -1, 320);
            nextFloorButton = SoulUi.Button(box, "다음 층으로", SoulUi.TabActive, () => Controller.NextFloor(), 28, SoulIconSet.Ui("follow"));
            SoulUi.Layout(nextFloorButton.gameObject, -1, 70);
            villageButton = SoulUi.Button(box, "마을로 귀환", new Color(.2f, .5f, .28f), () => Controller.ReturnToVillage(escape: Session.HasNextFloor), 26, SoulIconSet.Ui("exit"));
            SoulUi.Layout(villageButton.gameObject, -1, 64);
            againButton = SoulUi.Button(box, "처음부터 다시", SoulUi.TabInactive, () => Controller.Restart(), 24, SoulIconSet.Ui("follow"));
            SoulUi.Layout(againButton.gameObject, -1, 60);
            result.SetActive(false);
        }

        // The parties down there (watching one): a tab each, the watched one lit.
        RectTransform tripTabs;
        string tripKey;

        void BuildTripTabs(Transform root)
        {
            tripTabs = SoulUi.Row(root, 80, 12);
            tripTabs.anchorMin = tripTabs.anchorMax = tripTabs.pivot = new Vector2(0, 1);
            tripTabs.anchoredPosition = new Vector2(14, -TopHeight - 8);
            tripTabs.sizeDelta = new Vector2(600, 80);
            tripTabs.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

            questPanel = SoulUi.Panel("Quests", root, new Color(.04f, .045f, .08f, .78f), true).rectTransform;
            questPanel.anchorMin = questPanel.anchorMax = questPanel.pivot = new Vector2(0, 1);
            questText = SoulUi.Text(questPanel, "", 19, Color.white, TextAlignmentOptions.TopLeft);
            questText.raycastTarget = false;
            SoulUi.Stretch(questText.rectTransform, 10);
            questPanel.gameObject.SetActive(false);
        }

        // The quests taken (top left, under the party tabs): grade, title, where it stands with this trip.
        RectTransform questPanel;
        TextMeshProUGUI questText;
        bool tripsShown;
        const float QuestWidth = 380;

        void RefreshQuests()
        {
            var campaign = SoulCampaign.Current;
            var quests = campaign != null && Controller.FromVillage ? campaign.Active : null;
            questPanel.gameObject.SetActive(quests != null && quests.Count > 0);
            if (quests == null || quests.Count == 0) return;
            var lines = new StringBuilder($"<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}><b>의뢰</b></color></size>");
            foreach (var quest in quests)
            {
                int progress = SoulCampaign.ProgressWith(quest, Session);
                string state = progress >= quest.Goal ? SoulUi.Colored("완료", SoulUi.Good) : $"<color=#{SoulUi.Hex(SoulUi.SubText)}>{progress}/{quest.Goal}</color>";
                string urgent = quest.Urgent ? SoulUi.Colored("긴급 ", new Color(1f, .56f, .24f)) : "";
                lines.Append($"\n{urgent}[{quest.GradeName}] {quest.Title}  {state}");
            }
            string text = lines.ToString();
            if (questText.text != text) questText.text = text;
            float height = questText.GetPreferredValues(text, QuestWidth - 20, 0).y + 20;
            questPanel.sizeDelta = new Vector2(QuestWidth, height);
            questPanel.anchoredPosition = new Vector2(14, -TopHeight - 8 - (tripsShown ? 92 : 0));
        }

        // A small face per party down there (its first living member); the watched one framed in gold.
        void RefreshTripTabs()
        {
            var campaign = SoulCampaign.Current;
            var trips = campaign != null && Controller.FromVillage ? campaign.Away : new List<SoulExpedition>();
            string key = string.Join(",", trips.ConvertAll(t => t.Number + ":" + t.Alive));
            if (key == tripKey) return;
            tripKey = key;
            SoulUi.Clear(tripTabs);
            tripsShown = trips.Count >= 2;
            if (!tripsShown) return;
            foreach (var trip in trips)
            {
                var shown = trip;
                var face = trip.Party.Find(h => h.Alive) ?? trip.Party[0];
                var icon = SoulUi.Portrait(tripTabs, SoulPortraits.For(face), 80, SoulIconSet.Ui("race"));
                icon.GetComponent<Image>().color = trip == Controller.Expedition ? SoulUi.Accent : SoulUi.PanelBorder;
                icon.GetComponent<Image>().raycastTarget = true;
                SoulUi.Clickable(icon.gameObject).onClick.AddListener(() => Controller.Watch(shown));
                var number = SoulUi.Text(icon, $"{trip.Number}", 16, Color.white, TextAlignmentOptions.BottomRight);
                number.fontStyle = FontStyles.Bold;
                SoulUi.Stretch(number.rectTransform, 3);
            }
        }

        static string AimLabel(SoulExploreMode mode)
            => mode == SoulExploreMode.Hunt ? "사냥" : mode == SoulExploreMode.Farm ? "탐험" : mode == SoulExploreMode.Advance ? "돌파" : "기본";

        bool Escaping => Session.Plan == SoulPartyPlan.Retreat || Session.Plan == SoulPartyPlan.Escape;

        // 기본 → (사냥 → 탐험 → 돌파, with a pathfinder) → 탈출 → 기본
        void NextAim()
        {
            if (Session.Wave) { if (Escaping) Session.CancelRetreat(); else Session.OrderEscape(); return; } // a wave: this button is its 탈출
            if (Escaping) { Session.ExploreMode = SoulExploreMode.Explore; Session.CancelRetreat(); return; }
            if (Session.CanChooseRoute && (int)Session.ExploreMode < 3) { Session.ExploreMode = (SoulExploreMode)((int)Session.ExploreMode + 1); return; }
            if (!Session.EscapeAllowed) { Session.ExploreMode = SoulExploreMode.Explore; Toast(Session.NoEscapeReason); return; }
            Session.OrderEscape();
        }

        void OpenPopup(SoulMercenaryPopup.Tab tab) => SoulMercenaryPopup.Open(Controller, World, Controller.SelectedHero, tab);

        // ── per frame ────────────────────────────────────────────

        void Update()
        {
            if (Session == null || cards.Count == 0) return;
            RefreshBossHud();
            // what the party is doing, only when it is something (camping, a scroll being read, stranded …)
            string doing = Session.RecallLeft > 0 ? SoulUi.Colored($"귀환 주문 {Session.RecallLeft:0.0}초", SoulUi.Good)
                : Session.Camping > 0 ? "야영 중" : Session.Plan == SoulPartyPlan.Fallback ? SoulUi.Colored("후퇴 중", SoulUi.Bad)
                : Session.Plan == SoulPartyPlan.Stranded ? SoulUi.Colored("수동 조작", SoulUi.Bad) : Session.Resting ? "휴식 중" : null;
            if (Session.ExperienceBoost > 0) doing = (doing != null ? doing + "  " : "") + $"경험치 ×{SoulDungeonSession.AltarBoost} {Session.ExperienceBoost:0}초";
            where.text = (Session.Wave ? $"{Session.WavePlan.Number}차 웨이브" : $"{Session.Floor}층 {Session.Theme.Name}") + (doing != null ? $"   <size=24><color=#FFFFFF>{doing}</color></size>" : "");
            if (InTournament && Match is SoulTournamentMatch fought)
            {
                where.text = $"토너먼트 {SoulTournament.RoundName(fought.Round)}   <size=24><color=#FFFFFF>{fought.A.Name} vs {fought.B.Name}</color></size>";
            }
            when.text = Session.ClockText + TimeLeft();
            gold.text = Session.Gold.ToString();
            preserve.text = Session.PreservationItems.ToString();
            vault.text = Session.Vault.Count.ToString();
            SoulUi.SetLabel(soulButton, Session.Stash.Count > 0 ? $"영혼 {Session.Stash.Count}" : "영혼");
            soulButton.GetComponent<Image>().color = Session.Stash.Count > 0
                ? Color.Lerp(SoulUi.TabInactive, new Color(.45f, .28f, .7f), .5f + .5f * Mathf.Sin(Time.time * 4)) : SoulUi.TabInactive;
            partyLabel.text = Controller.MoveParty ? "파티 이동" : "개별 이동";
            partyButton.GetComponent<Image>().color = Controller.MoveParty ? SoulUi.TabActive : SoulUi.TabInactive;
            SoulUi.SetLabel(autoButton, Session.AutoExplore ? "자동 ON" : "자동 OFF");
            SoulUi.SetLabel(speedButton, $"×{SoulExpeditionRunner.GameSpeed:0.#}");
            speedButton.GetComponent<Image>().color = SoulExpeditionRunner.GameSpeed > 1 ? new Color(.55f, .38f, .12f) : SoulUi.TabInactive;
            SoulUi.SetLabel(aimButton, Session.Wave ? (Escaping ? "취소" : "탈출") : Escaping ? "탈출" : AimLabel(Session.EffectiveMode));
            aimButton.GetComponent<Image>().color = Session.Wave ? (Escaping ? SoulUi.TabInactive : new Color(.6f, .22f, .2f))
                : Escaping ? new Color(.6f, .22f, .2f) : Session.CanChooseRoute ? new Color(.2f, .42f, .3f) : SoulUi.TabInactive;
            autoButton.GetComponent<Image>().color = Session.AutoExplore ? SoulUi.TabActive : SoulUi.TabInactive;
            if (Time.unscaledTime >= labelCheckAt) { labelCheckAt = Time.unscaledTime + 1; CheckTopLabels(); }

            if (Session.Stash.Count > knownStash)
                Toast($"{Session.Stash[Session.Stash.Count - 1].Soul.OriginMonster}의 영혼 획득 — 눌러서 보관함 열기", () => OpenPopup(SoulMercenaryPopup.Tab.Souls));
            knownStash = Session.Stash.Count;
            // the bag: how much gear this trip found (a find landing in it lights it up a moment)
            SoulUi.SetLabel(bagButton, Session.Tally.Items.Count.ToString());
            float bagGlow = Flash(bagFlashAt);
            bagButton.GetComponent<Image>().color = Color.Lerp(bagOpen ? SoulUi.TabActive : SoulUi.TabInactive, bagFlashColor, .7f * bagGlow);
            bagButton.transform.localScale = Vector3.one * (1 + .18f * bagGlow);
            RefreshBag();

            RefreshCards();
            if (!InTournament)
            {
                RefreshSupplies();
                RefreshTripTabs();
                RefreshQuests();
            }

            toastTime -= Time.unscaledDeltaTime;
            toast.gameObject.SetActive(toastTime > 0);
            toastText.alpha = Mathf.Clamp01(toastTime * 2);

            // (the match's end, result and bracket: SoulTournamentStage)
            if (InTournament) return;
            // An expedition under automatic control goes a floor down by itself: the choice is for manual play.
            bool ended = Session.Finished || Session.Defeated || Session.Recalled;
            if (ended && waveStage != null)
            {
                // a wave: the whole of it over, its end and one result (SoulWaveStage); only this party out of it while the
                // others fight on, its own box — after a moment, so the last of them settling is not taken for that
                if (waveEndedAt <= 0) waveEndedAt = Time.unscaledTime;
                if (waveStage.Ending || Time.unscaledTime - waveEndedAt < 1f) return;
            }
            if (ended && tripEnd != null && tripEnd.Takes)
            {
                if (result.activeSelf) result.SetActive(false); // (a box left open on the last floor)
                return; // out of the dungeon: the village's summary, no box
            }
            if (ended && !resultShown && !(Controller.FromVillage && Session.HasNextFloor && Session.AutoControl)) ShowResult();
        }

        // Village clock and the dungeon time the expedition has left (watching one).
        string TimeLeft()
        {
            var trip = Controller.Expedition;
            var campaign = SoulCampaign.Current;
            if (trip == null || campaign == null) return "";
            if (trip.Tournament)
            {
                var match = Match;
                var tournament = campaign.Tournament;
                string left = match != null && !match.Over ? $"남은 시간 {Mathf.CeilToInt(match.Left) / 60}:{Mathf.CeilToInt(match.Left) % 60:00}" : "경기 종료";
                return $"  ·  마을 {SoulClock.HourMinute(campaign.Clock)}  ·  {left}";
            }
            if (trip.Wave > 0) return $"  ·  마을 {SoulClock.HourMinute(campaign.Clock)}";
            int minutes = Mathf.FloorToInt(SoulClock.DungeonHoursLeft(campaign.Clock, trip.ReturnAt) * 60);
            return $"  ·  마을 {SoulClock.HourMinute(campaign.Clock)}  ·  남은 시간 {minutes / 60}시간 {minutes % 60}분";
        }

        void RefreshCards()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                var hero = Session.Mercenaries[i];
                var card = cards[i];
                float glow = Flash(card.FlashAt);
                card.Background.color = Color.Lerp(i == Controller.SelectedHero ? new Color(.17f, .25f, .45f) : SoulUi.SlotBg, card.FlashColor, .55f * glow);
                card.Face.localScale = Vector3.one * (1 + .15f * glow);
                card.Crown.enabled = hero == Session.Leader && card.Crown.sprite != null;
                card.Portrait.sprite = World != null ? World.Portrait(hero) : null;
                SoulPortraits.Fit(card.Portrait, hero, FaceFeet, Face);
                card.Portrait.enabled = card.Portrait.sprite != null;
                card.Portrait.color = hero.Alive ? Color.white : new Color(.4f, .4f, .4f, .8f);
                int tired = SoulFatigue.Tier(hero.Fatigue);
                var tiredColor = tired >= 3 ? SoulUi.Bad : tired == 2 ? new Color(1f, .6f, .3f) : tired == 1 ? new Color(.95f, .85f, .4f) : SoulUi.SubText;
                card.Name.text = $"{hero.Name} <size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.LevelText}</color></size>";
                string who = $"<color=#{SoulUi.Hex(new Color(.55f, .6f, .75f))}>{hero.Race.Id} {hero.Job}</color>";
                card.Action.text = who + "  " + (hero.Alive ? hero.ShownAction ?? hero.Action : SoulUi.Colored("쓰러짐", SoulUi.Bad));
                SoulUi.SetHp(card.Hp, hero);
                card.HpText.text = $"{hero.Hp:0}";
                SoulUi.SetRatio(card.Stamina, hero.Stamina / Mathf.Max(1, hero.Stats.Total(StatType.MaxStamina)));
                SoulUi.SetRatio(card.Mana, hero.Mp / Mathf.Max(1, hero.Stats.Total(StatType.MaxMp)));

                // status and buff icons, rebuilt only when they change
                var key = new StringBuilder();
                key.Append(tired).Append('|').Append(hero.Wounds).Append('|');
                foreach (var status in hero.Statuses) key.Append(status.Kind);
                foreach (var buff in hero.TimedBuffs) key.Append(buff.Id);
                if (key.ToString() == card.StatusKey) continue;
                card.StatusKey = key.ToString();
                SoulUi.Clear(card.Statuses);
                // fatigue and wounds as small labelled chips, then statuses and real buffs (not the internal layers)
                if (tired > 0) Tag(card.Statuses, SoulIconSet.Ui("camp"), $"{tired}", tiredColor);
                if (hero.Wounds > 0) Tag(card.Statuses, SoulIconSet.Status(SoulStatus.Bleed), $"{hero.Wounds}", SoulUi.Bad);
                foreach (var status in hero.Statuses) SoulUi.Icon(card.Statuses, SoulIconSet.Status(status.Kind), 24);
                foreach (var buff in hero.TimedBuffs)
                    if (buff.Id != SoulCombat.StatusBuffId && buff.Id != SoulFatigue.BuffId) SoulUi.Icon(card.Statuses, SoulDescribe.BuffIcon(buff, hero), 24);
            }
        }

        void ShowResult()
        {
            resultShown = true;
            result.SetActive(true);
            PopupManager.Instance?.CloseAll();
            resultTitle.text = Session.Recalled ? (Session.Wave ? "탈출" : "귀환") : !Session.Finished ? "용병단 전멸" : Session.Wave ? $"{Session.WavePlan.Number}차 웨이브 격퇴"
                : Session.Challenge ? $"보스 훈련소 {Session.Floor}층 격파!" : Session.HasNextFloor ? $"{Session.Floor}층 돌파" : $"최종 {Session.Floor}층 돌파!";
            nextFloorButton.gameObject.SetActive(Session.HasNextFloor);
            villageButton.gameObject.SetActive(Controller.FromVillage);
            againButton.gameObject.SetActive(!Controller.FromVillage);
            var trip = Controller.Expedition;
            if (trip != null)
                SoulUi.SetLabel(villageButton, Session.HasNextFloor ? "탈출 — 지금 마을로 귀환"
                    : trip.Waiting && !trip.Settled ? $"마을로 (원정대는 {SoulClock.HourMinute(trip.ReturnAt)}에 귀환)" : "마을로 돌아가기");
            if (Session.HasNextFloor) SoulUi.SetLabel(nextFloorButton, $"{Session.Floor + 1}층으로 (적 ×{SoulDungeonSession.MonsterPower(Session.Floor + 1):0.#})");
            var body = new StringBuilder();
            if (Session.Recalled)
            {
                body.AppendLine(Session.Events.Count > 0 ? Session.Events[0] : "전리품을 들고 마을로 돌아갑니다.");
                body.AppendLine($"획득 금화 {Session.Gold} · 장비 {Session.Inventory.Count}개 · 가져간 영혼 {Session.Vault.Count}개");
                foreach (var hero in Session.Mercenaries) if (!hero.Alive) body.AppendLine(SoulUi.Colored(SoulCampaign.FallenText(hero.Name, Session.Challenge), SoulUi.Bad));
            }
            else if (Session.Finished)
            {
                body.AppendLine($"획득 금화 {Session.Gold}");
                int kept = Session.Stash.FindAll(drop => drop.Preserved).Count;
                body.AppendLine($"영혼석에 담은 영혼 {Session.Vault.Count + kept}개 · 임시 보관함 {Session.Stash.Count - kept}개");
                foreach (var hero in Session.Mercenaries) if (hero.Alive) body.AppendLine($"{hero.Name}  {hero.LevelText}  영혼 {hero.Souls.Count}");
                foreach (var hero in Session.Mercenaries) if (!hero.Alive) body.AppendLine(SoulUi.Colored(SoulCampaign.FallenText(hero.Name, Session.Challenge), SoulUi.Bad));
                foreach (var line in Session.MentalReport) body.AppendLine(SoulUi.Colored(line, SoulUi.Good));
                if (trip != null && trip.Waiting) body.AppendLine(SoulUi.Colored($"더 내려갈 층이 없습니다 — 원정대는 {SoulClock.HourMinute(trip.ReturnAt)}에 마을로 돌아옵니다", SoulUi.Accent));
            }
            else body.AppendLine("모든 용병이 쓰러졌습니다.\n임시 보관함의 영혼은 사라졌습니다." + (Controller.FromVillage ? (SoulCampaign.DeathIsFinalIn(Session.Challenge) ? "\n쓰러진 용병은 모두 사망했습니다." : $"\n쓰러진 용병은 부상 {SoulCampaign.FallenWounds}로 마을에 실려 갑니다.") : ""));
            resultBody.text = body.ToString();
        }
    }
}
