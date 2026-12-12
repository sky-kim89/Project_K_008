using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Shared frame of the village building popups (PopupManager popups, built at runtime like SoulMercenaryPopup):
    // full screen, as if walking in — the building's interior behind, a header banner with the building at its
    // level, build / upgrade, tabs, and a body rebuilt whenever the campaign changes. Windowed: a plain window with
    // 닫기 instead (the mercenary popups, SoulHeroWindow), the body rebuilt the same way.
    public abstract partial class SoulBuildingPopup : PopupBase
    {
        protected abstract SoulBuildingKind Kind { get; }
        protected virtual string[] Tabs => null;
        protected virtual bool CompactHeader => false;
        // A short word after the name and level in the header (the 깃발대: who its flags work on).
        protected virtual string TitleNote => null;

        const float Margin = 24, HeaderTop = 12, HeaderHeight = 132, TabsHeight = 72, Gap = 12;
        protected SoulCampaign Campaign => SoulCampaign.Current;
        // The stat rules: the company's, or the title's data where none is played (도감).
        protected SoulStatRules StatRules => Campaign != null ? Campaign.Rules : SoulCodexPopup.Source != null ? SoulCodexPopup.Source.StatRules : null;
        protected string Message;

        bool built, dirty = true;
        int shownRevision = -1, shownPortraits = -1, tab;
        RectTransform body, tabRow, pane, wallet;
        Image picture, interior;
        RectTransform foot; // the refusal line
        TextMeshProUGUI title, notes, message, goldText;
        Button upgrade;
        readonly List<Button> tabButtons = new List<Button>();
        readonly List<Image> tabDots = new List<Image>();

        // A tab with something to do in it now: a red dot on its corner.
        protected virtual bool TabDot(int index) => false;

        public static void Open(SoulBuildingKind kind)
        {
            var manager = PopupManager.Instance;
            if (manager == null || SoulCampaign.Current == null) return;
            if (kind == SoulBuildingKind.FlagStand) manager.EnsureBuilt<SoulFlagStandPopup>(PopupType.SoulFlagStand); // (no prefab: built in code)
            manager.Open<SoulBuildingPopup>(PopupFor(kind));
        }

        public static PopupType PopupFor(SoulBuildingKind kind)
        {
            switch (kind)
            {
                case SoulBuildingKind.Guild: return PopupType.SoulGuild;
                case SoulBuildingKind.Shop: return PopupType.SoulShop;
                case SoulBuildingKind.Church: return PopupType.SoulChurch;
                case SoulBuildingKind.Training: return PopupType.SoulTraining;
                case SoulBuildingKind.Storage: return PopupType.SoulStorage;
                case SoulBuildingKind.Library: return PopupType.SoulLibrary;
                case SoulBuildingKind.Memorial: return PopupType.SoulMemorial;
                case SoulBuildingKind.SoulAltar: return PopupType.SoulAltar;
                case SoulBuildingKind.Board: return PopupType.SoulBoard;
                case SoulBuildingKind.Alchemy: return PopupType.SoulAlchemy;
                case SoulBuildingKind.FlagStand: return PopupType.SoulFlagStand;
                default: return PopupType.SoulMerchant;
            }
        }

        protected override void OnAfterClose() => SoulTooltip.Hide();

        // A building's window just opened (its first time: its tour, TutorialManager → SoulBuildingTour).
        public static event System.Action<SoulBuildingKind> Opened;

        protected override void OnAfterOpen()
        {
            base.OnAfterOpen();
            if (HasHelp && Campaign != null) Opened?.Invoke(Kind);
        }

        // The i in the header: this building's tour again (SoulBuildingTour). Windows over a building have none.
        bool HasHelp => !Windowed && SoulBuildingTour.Has(Kind);
        const float HelpSize = 96, HelpRoom = HelpSize + 12;

        Button HelpButton(Transform header)
        {
            var icon = SoulIconSet.Ui("info");
            var help = SoulUi.Button(header, icon == null ? "?" : "", SoulUi.TabInactive, () => TutorialManager.Ensure().Replay(SoulBuildingTour.IdOf(Kind)), 36, icon);
            return SoulTutorialTargets.Mark($"{Kind}.help", help);
        }

        protected void Refresh() => dirty = true;

        // A full-screen mercenary sheet over the building.
        protected virtual bool Windowed => false;

        // Shown anew: scroll positions start from the top.
        protected void Restart() { keptTab = -1; dirty = true; }

        // Opens on this tab (an opener that wants a particular view).
        protected void ShowTab(int index) { tab = index; Message = null; TabChosen(index); Restart(); }

        // A tab was picked (before the rebuild).
        protected virtual void TabChosen(int index) { }

        // ── parties (the guild forms them, the storehouse equips them) ──

        // The party being edited: shared, so the storehouse opens on the guild's choice.
        protected static int partyIndex;
        protected SoulParty EditedParty => Campaign.Parties[Mathf.Clamp(partyIndex, 0, Campaign.Parties.Count - 1)];

        // A window that needs no company (업적·도감 from the title) still draws with none being played.
        protected virtual bool NeedsCampaign => true;

        // Portraits arriving one by one redraw the window once, when the last is in (a window full of faces, the 도감).
        protected virtual bool BatchPortraits => false;

        void Update()
        {
            if (Campaign == null && NeedsCampaign) return;
            if (!built) Build();
            int revision = Campaign != null ? Campaign.Revision : 0;
            if (!dirty && shownRevision == revision && shownPortraits == SoulPortraits.Version) return;
            if (!dirty && shownRevision == revision && BatchPortraits && SoulPortraits.Pending > 0) return;
            dirty = false;
            shownRevision = revision;
            shownPortraits = SoulPortraits.Version;
            Show();
        }

        void Build()
        {
            built = true;
            if (Windowed) { BuildWindow(); return; }
            var root = (RectTransform)transform;
            SoulUi.Fullscreen(root);
            var frame = SoulUi.Panel("Frame", transform, Color.black).rectTransform; // blocks the village behind
            SoulUi.Stretch(frame);
            interior = SoulUi.Icon(frame, null, 10, "Interior");
            interior.preserveAspect = false;
            interior.raycastTarget = false;
            SoulUi.Stretch(interior.rectTransform);
            // a dim grey veil: darker and duller, so the room stays behind the work (blending toward grey drains colour)
            var shade = SoulUi.Panel("Shade", frame, new Color(.09f, .1f, .12f, .42f));
            shade.raycastTarget = false;
            SoulUi.Stretch(shade.rectTransform);

            if (CompactHeader) { BuildCompact(frame); return; }

            // the header, the same in every building: picture · name and level · what the next level brings | gold · 강화 · 나가기
            var header = SoulUi.Framed("Header", frame, new Color(SoulUi.HeaderBg.r, SoulUi.HeaderBg.g, SoulUi.HeaderBg.b, .96f), SoulUi.PanelBorder, 2);
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(Margin, -HeaderTop - HeaderHeight), new Vector2(-Margin, -HeaderTop));
            var box = SoulUi.Framed("Picture", header, SoulUi.Inset, SoulUi.PanelBorder, 2);
            SoulUi.Place(box, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -54), new Vector2(156, 54));
            picture = SoulUi.Icon(box, null, 10);
            SoulUi.Stretch(picture.rectTransform, 6);
            float help = HasHelp ? HelpRoom : 0;
            float right = 168 + 12 + help + 340 + 12 + 250 + 16; // 나가기 · i · 강화 · gold
            title = SoulUi.Text(header, "", 40, Color.white, TextAlignmentOptions.BottomLeft);
            title.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(title, 28);
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(176, 4), new Vector2(-right, -8));
            notes = SoulUi.Text(header, "", 22, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            // what the next level brings: up to two lines (a long translation), smaller if it must, "…" as the last resort
            notes.fontSizeMax = notes.fontSize;
            notes.fontSizeMin = 16;
            notes.enableAutoSizing = true;
            notes.maxVisibleLines = 2;
            notes.lineSpacing = -14;
            notes.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(notes.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(176, 4), new Vector2(-right, -2));

            var close = SoulUi.Button(header, "나가기", SoulUi.TabInactive, () => Close(), 24, SoulIconSet.Ui("close"));
            SoulUi.Place((RectTransform)close.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-16 - 168, -48), new Vector2(-16, 48));
            SoulTutorialTargets.Mark($"{Kind}.close", close);
            SoulTutorialTargets.Mark($"{Kind}.header", header);
            if (help > 0) SoulUi.Place((RectTransform)HelpButton(header).transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-16 - 168 - 12 - HelpSize, -48), new Vector2(-16 - 168 - 12, 48));
            upgrade = SoulUi.Button(header, "강화", SoulUi.TabActive, () =>
            {
                Message = Campaign.UpgradeBlock(Kind) ?? (Campaign.Upgrade(Kind) ? null : "금화가 부족합니다");
                Refresh();
            }, 22, SoulIconSet.Ui("level"));
            SoulUi.Place((RectTransform)upgrade.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-16 - 168 - 12 - help - 340, -48), new Vector2(-16 - 168 - 12 - help, 48));
            SoulTutorialTargets.Mark($"{Kind}.upgrade", upgrade);
            wallet = SoulUi.Framed("Gold", header, SoulUi.Inset, new Color(SoulUi.Accent.r * .5f, SoulUi.Accent.g * .5f, SoulUi.Accent.b * .5f), 2);
            SoulUi.Place(wallet, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-right + 16, -32), new Vector2(-right + 16 + 250, 32));
            var coin = SoulUi.Icon(wallet, SoulIconSet.Ui("gold"), 40);
            SoulUi.Place(coin.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -20), new Vector2(52, 20));
            goldText = SoulUi.Text(wallet, "", 26, SoulUi.Accent, TextAlignmentOptions.MidlineRight);
            goldText.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(goldText, 20);
            SoulUi.Place(goldText.rectTransform, Vector2.zero, Vector2.one, new Vector2(56, 0), new Vector2(-14, 0));

            float below = HeaderTop + HeaderHeight + Gap;
            tabRow = SoulUi.Rect("Tabs", frame);
            SoulUi.Place(tabRow, new Vector2(0, 1), Vector2.one, new Vector2(Margin, -below - TabsHeight), new Vector2(-Margin, -below));
            var tabLayout = SoulUi.Horizontal(tabRow.gameObject, 8);
            tabLayout.childAlignment = TextAnchor.MiddleLeft;
            tabLayout.childForceExpandWidth = false;
            var names = Tabs ?? new string[0];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var button = SoulUi.Button(tabRow, names[i], SoulUi.TabInactive, () => { tab = index; Message = null; TabChosen(index); Refresh(); }, 24);
                SoulUi.Layout(button.gameObject, 240, TabsHeight);
                SoulTutorialTargets.Mark($"{Kind}.tab.{i}", button);
                tabButtons.Add(button);
                tabDots.Add(SoulKit.NoticeDot((RectTransform)button.transform, 20, 8));
            }

            // the work area: a dark glass pane over the interior, so the room shows around it
            pane = SoulUi.Panel("Pane", frame, SoulKit.PaneDark, true).rectTransform;
            bool tabbed = Tabs != null && Tabs.Length > 1;   // one view only: no tab row, the pane takes its place
            SoulUi.Place(pane, Vector2.zero, Vector2.one, new Vector2(Margin, 16), new Vector2(-Margin, -below - (tabbed ? TabsHeight + Gap : 0)));
            body = SoulUi.Rect("Body", pane);
            SoulUi.Place(body, Vector2.zero, Vector2.one, new Vector2(16, 12), new Vector2(-16, -12));
            SoulTutorialTargets.Mark($"{Kind}.body", pane);
            foot = SoulUi.Panel("Message", frame, new Color(.24f, .08f, .09f, .95f), true).rectTransform;
            SoulUi.Place(foot, Vector2.zero, new Vector2(1, 0), new Vector2(Margin, 16), new Vector2(-Margin, 64));
            message = SoulUi.Text(foot, "", 22, SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(message.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-16, 0));
        }

        void BuildCompact(RectTransform frame)
        {
            var header = SoulUi.Panel("Header", frame, SoulUi.HeaderBg).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(0, -96), Vector2.zero);
            title = SoulUi.Text(header, "", 30, Color.white);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(20, 8), new Vector2(260, -8));
            tabRow = SoulUi.Rect("Tabs", header);
            float help = HasHelp ? HelpRoom : 0;
            SoulUi.Place(tabRow, Vector2.zero, Vector2.one, new Vector2(280, 8), new Vector2(-180 - help, -8));
            SoulUi.Horizontal(tabRow.gameObject, 10).childForceExpandWidth = true;
            var names = Tabs ?? new string[0];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var button = SoulUi.Button(tabRow, names[i], SoulUi.TabInactive,
                    () => { tab = index; Message = null; TabChosen(index); Restart(); }, 26);
                SoulUi.Layout(button.gameObject, -1, 80, 1);
                SoulTutorialTargets.Mark($"{Kind}.tab.{i}", button);
                tabButtons.Add(button);
                tabDots.Add(SoulKit.NoticeDot((RectTransform)button.transform, 20, 8));
            }
            var close = SoulUi.Button(header, "나가기", SoulUi.TabInactive, () => Close(), 26, SoulIconSet.Ui("close"));
            SoulUi.Place((RectTransform)close.transform, new Vector2(1, 0), Vector2.one, new Vector2(-168, 8), new Vector2(-12, -8));
            SoulTutorialTargets.Mark($"{Kind}.close", close);
            SoulTutorialTargets.Mark($"{Kind}.header", header);
            if (help > 0) SoulUi.Place((RectTransform)HelpButton(header).transform, new Vector2(1, 0), Vector2.one, new Vector2(-168 - 12 - HelpSize, 8), new Vector2(-168 - 12, -8));
            var pane = SoulUi.Panel("Pane", frame, SoulKit.PaneDark, true).rectTransform;
            SoulUi.Place(pane, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -104));
            SoulTutorialTargets.Mark($"{Kind}.body", pane);
            body = SoulUi.Rect("Body", pane);
            SoulUi.Stretch(body, 8);
            foot = SoulUi.Panel("Message", frame, SoulUi.PanelBg, true).rectTransform;
            SoulUi.Place(foot, Vector2.zero, new Vector2(1, 0), new Vector2(16, 12), new Vector2(-16, 60));
            message = SoulUi.Text(foot, "", 26, SoulUi.Bad);
            SoulUi.Stretch(message.rectTransform, 8);
        }

        void BuildWindow()
        {
            SoulUi.Fullscreen((RectTransform)transform);
            // framed like the dungeon's mercenary popup (SoulMercenaryPopup): the panel border, a square ✕ top right
            var window = SoulUi.Framed("Window", transform, new Color(SoulUi.PanelBg.r, SoulUi.PanelBg.g, SoulUi.PanelBg.b, 1), SoulUi.PanelBorder, 3); // opaque: a frame colour would tint a see-through fill
            window.GetComponent<Image>().raycastTarget = true;
            SoulUi.Stretch(window);
            body = SoulUi.Rect("Body", window);
            SoulUi.Stretch(body, 18);
            var close = SoulUi.Button(window, "", SoulUi.TabInactive, () => Close(), 26, SoulIconSet.Ui("close"));
            SoulUi.Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-100, -98), new Vector2(-18, -16));
            if (SoulIconSet.Ui("close") == null) SoulUi.SetLabel(close, "X");
            foot = SoulUi.Panel("Message", window, new Color(0, 0, 0, .75f), true).rectTransform;
            SoulUi.Place(foot, Vector2.zero, new Vector2(1, 0), new Vector2(16, 16), new Vector2(-16, 58));
            message = SoulUi.Text(foot, "", 20, SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(message.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-16, 0));
        }

        void Show()
        {
            if (Windowed)
            {
                message.text = Message ?? "";
                foot.gameObject.SetActive(!string.IsNullOrEmpty(Message));
                bool same = keptTab == 0;
                keptTab = 0;
                Rebuild(body, same, () => BuildBody(body, 0));
                return;
            }
            var def = Campaign.Building(Kind);
            int level = Campaign.Level(Kind);
            if (!CompactHeader)
            {
                picture.sprite = def.Sprites != null && level < def.Sprites.Length ? def.Sprites[level] : null;
                picture.enabled = picture.sprite != null;
                picture.transform.parent.gameObject.SetActive(picture.sprite != null); // an empty plot: no picture, no empty box
                bool fixedLevel = def.UpgradeCosts == null || def.UpgradeCosts.Length <= 1; // the memorial, the merchant
                title.text = level == 0 ? $"{def.Name}  <size=70%><color=#{SoulUi.Hex(SoulUi.SubText)}>건설 전</color></size>"
                    : fixedLevel ? def.Name : $"{def.Name}  <size=70%><color=#{SoulUi.Hex(SoulUi.Accent)}>Lv.{level}</color></size>";
                if (level > 0 && TitleNote != null) title.text += $"  <size=55%><color=#{SoulUi.Hex(SoulUi.Good)}>{TitleNote}</color></size>";
                // only what the next level brings (the room speaks for itself)
                bool more = def.LevelNotes != null && level < def.LevelNotes.Length && level < Campaign.MaxLevelOf(Kind);
                notes.text = more && level > 0 ? $"{SoulUi.Colored($"다음 Lv.{level + 1}", SoulUi.Accent)}  {def.LevelNotes[level]}"
                    : level > 0 && !fixedLevel ? SoulUi.Colored("최고 레벨", SoulUi.Good) : "";
                goldText.text = $"{Campaign.Gold:N0}";
                int cost = Campaign.UpgradeCost(Kind);
                upgrade.gameObject.SetActive(cost >= 0 && level > 0); // (an empty plot: its own 건설 in the middle)
                float help = HasHelp ? HelpRoom : 0;
                float goldRight = upgrade.gameObject.activeSelf ? -16 - 168 - help - 12 - 340 - 16 : -16 - 168 - help - 16; // no 강화: the gold beside i · 나가기
                wallet.offsetMin = new Vector2(goldRight - 250, -32);
                wallet.offsetMax = new Vector2(goldRight, 32);
                notes.rectTransform.offsetMax = new Vector2(goldRight - 250 - 16, notes.rectTransform.offsetMax.y); // stops short of the gold
                string block = Campaign.UpgradeBlock(Kind);
                if (cost >= 0) UpgradeLabel(upgrade, $"Lv.{level + 1} 강화", block, cost);
                upgrade.interactable = cost >= 0 && Campaign.Gold >= cost && block == null;
                upgrade.GetComponent<Image>().color = upgrade.interactable ? SoulUi.TabActive : SoulUi.TabInactive;
                bool tabbed = Tabs != null && Tabs.Length > 1 && level > 0;
                pane.offsetMax = new Vector2(-Margin, -(HeaderTop + HeaderHeight + Gap) - (tabbed ? TabsHeight + Gap : 0));
                pane.offsetMin = new Vector2(Margin, string.IsNullOrEmpty(Message) ? 16 : 76);
            }
            else title.text = $"{def.Name}  <size=24>Lv.{level}</size>";
            interior.sprite = def.Interior;
            interior.enabled = def.Interior != null;
            interior.color = level == 0 ? new Color(.35f, .35f, .4f) : new Color(.82f, .82f, .85f);
            tabRow.gameObject.SetActive((CompactHeader || level > 0) && Tabs != null && Tabs.Length > 1);
            for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].GetComponent<Image>().color = i == tab ? SoulUi.TabActive : SoulUi.TabInactive;
            for (int i = 0; i < tabDots.Count; i++) tabDots[i].gameObject.SetActive(TabDot(i));
            message.text = Message ?? "";
            message.color = SoulUi.Bad;
            foot.gameObject.SetActive(!string.IsNullOrEmpty(Message));
            if (CompactHeader) body.offsetMin = new Vector2(8, string.IsNullOrEmpty(Message) ? 8 : 64);
            // a rebuild (buying a guild ability, a tap anywhere) keeps the screen's scroll positions
            bool sameView = keptTab == tab;
            keptTab = tab;
            Rebuild(body, sameView, () =>
            {
                if (level == 0 && !CompactHeader) EmptyPlot(body, def);
                else BuildBody(body, tab);
            });
        }

        // The upgrade button's two lines: what it does, and its price — or, in red, what bars it.
        static void UpgradeLabel(Button button, string what, string block, int cost)
        {
            string under = block != null ? SoulUi.Colored(block, SoulUi.Bad) : SoulUi.Colored($"{cost:N0} 금화", SoulUi.Accent);
            SoulUi.SetLabel(button, $"<b>{what}</b>\n<size=78%>{under}</size>");
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) { label.lineSpacing = -8; SoulUi.FitLine(label, 18); }
        }

        // An empty plot: the building as it will stand, what it is for, and 건설 with its price.
        void EmptyPlot(RectTransform body, SoulBuildingDef def)
        {
            var card = SoulUi.Framed("Plot", body, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, .5f);
            card.sizeDelta = new Vector2(760, 560);
            var look = SoulUi.Icon(card, def.Sprites != null && def.Sprites.Length > 1 ? def.Sprites[1] : null, 260);
            look.rectTransform.anchorMin = look.rectTransform.anchorMax = new Vector2(.5f, 1);
            look.rectTransform.anchoredPosition = new Vector2(0, -160);
            var name = SoulUi.Text(card, def.Name, 40, Color.white, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(20, -350), new Vector2(-20, -296));
            var about = SoulUi.Text(card, def.LevelNotes != null && def.LevelNotes.Length > 0 ? def.LevelNotes[0] : def.Description, 24, SoulUi.SubText, TextAlignmentOptions.Top);
            SoulUi.Place(about.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(40, -420), new Vector2(-40, -358));
            int cost = Campaign.UpgradeCost(Kind);
            string block = Campaign.UpgradeBlock(Kind);
            var build = SoulUi.Button(card, "건설", SoulUi.Confirm, () =>
            {
                Message = Campaign.UpgradeBlock(Kind) ?? (Campaign.Upgrade(Kind) ? null : "금화가 부족합니다");
                Refresh();
            }, 24, SoulIconSet.Ui("level"));
            UpgradeLabel(build, "건설", block, cost);
            build.interactable = cost >= 0 && Campaign.Gold >= cost && block == null;
            if (!build.interactable) build.GetComponent<Image>().color = SoulUi.TabInactive;
            SoulUi.Place((RectTransform)build.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-180, 28), new Vector2(180, 124));
        }

        // Clears and builds a part of the screen again; keep: its scroll positions stay where they were.
        static void Rebuild(RectTransform root, bool keep, System.Action build)
        {
            var kept = new List<Vector2>();
            if (keep) foreach (var scroll in root.GetComponentsInChildren<ScrollRect>()) kept.Add(scroll.content != null ? scroll.content.anchoredPosition : Vector2.zero);
            SoulUi.Clear(root);
            build();
            if (kept.Count == 0) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            var fresh = root.GetComponentsInChildren<ScrollRect>();
            for (int i = 0; i < fresh.Length && i < kept.Count; i++)
            {
                var content = fresh[i].content;
                if (content == null || fresh[i].viewport == null) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                var room = content.rect.size - fresh[i].viewport.rect.size;
                content.anchoredPosition = new Vector2(Mathf.Clamp(kept[i].x, -Mathf.Max(0, room.x), 0), Mathf.Clamp(kept[i].y, 0, Mathf.Max(0, room.y)));
            }
        }

        int keptTab = -1;

        protected abstract void BuildBody(RectTransform body, int tab);

        // ── helpers for the bodies ───────────────────────────────

        protected static RectTransform Column(RectTransform body, float left, float width)
        {
            var column = SoulUi.Rect("Column", body);
            SoulUi.Place(column, Vector2.zero, width > 0 ? new Vector2(0, 1) : Vector2.one, new Vector2(left, 0), new Vector2(width > 0 ? left + width : 0, 0));
            return column;
        }

        protected static RectTransform List(RectTransform column)
        {
            var list = SoulUi.Scroll(column, out var scroll);
            SoulUi.Stretch((RectTransform)scroll.transform);
            return list;
        }

        protected static void Heading(Transform parent, string text, string note = null)
        {
            var row = SoulUi.Row(parent, 40, 10);
            var label = SoulUi.Text(row, text, 24, SoulUi.SectionLbl, TextAlignmentOptions.BottomLeft);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            if (note != null)
            {
                var hint = SoulUi.Text(row, note, 17, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
                SoulUi.Layout(hint.gameObject, -1, -1, 1);
            }
        }

        // A smaller heading inside a list (the shop's slot groups).
        protected static void SubHeading(Transform parent, string text)
        {
            var label = SoulUi.Text(parent, text, 19, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
            label.fontStyle = FontStyles.Bold;
            SoulUi.Layout(label.gameObject, -1, 30);
        }

        // One line: icon · text (flexible) · optional button on the right. A frame colour puts the icon in a tile
        // (items: their grade), a mercenary puts its portrait there.
        protected Image Entry(Transform parent, Sprite icon, string text, string action, bool enabled, UnityAction onClick, float height = 64, Color? background = null,
            Color? frame = null, SoulMercenary portrait = null)
        {
            height = Mathf.Max(104, height);
            var row = SoulUi.Panel("Entry", parent, background ?? SoulUi.SlotBg, true);
            SoulUi.Layout(row.gameObject, -1, height);
            var layout = SoulUi.Horizontal(row.gameObject, 12);
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            if (portrait != null) SoulUi.Portrait(row.transform, SoulPortraits.For(portrait), height - 12, icon);
            else if (frame.HasValue) SoulUi.Tile(row.transform, icon, height - 12, frame.Value);
            else if (icon != null) SoulUi.Icon(row.transform, icon, height - 16);
            var label = SoulUi.Text(row.transform, text, 20, Color.white);
            SoulUi.Layout(label.gameObject, -1, -1, 1);
            if (action != null)
            {
                var button = SoulUi.Button(row.transform, action, enabled ? SoulUi.TabActive : SoulUi.TabInactive, () => { onClick?.Invoke(); Refresh(); }, 19);
                button.interactable = enabled;
                SoulUi.Layout(button.gameObject, 190, height - 16);
            }
            return row;
        }

        protected static string ItemText(SoulItem item, SoulStatRules rules)
            => $"{SoulDescribe.ItemName(item)}\n<size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>{SoulDescribe.ItemSummary(item, rules)}</color></size>";

        // Load line for a mercenary: worn weight against the carry limit (10 + strength × 4).
        protected static string LoadText(SoulMercenary hero)
        {
            float load = hero.Stats.Total(StatType.LoadRatio);
            var color = load > 1 ? SoulUi.Bad : load > SoulItemRules.LightLoad ? SoulUi.SubText : SoulUi.Good;
            return SoulUi.Colored($"무게 {hero.GearWeight:0}/{SoulItemRules.CarryLimit(hero.Stats.Total(StatType.Strength)):0}kg · {SoulItemRules.LoadName(load)}", color);
        }

        public static Sprite ItemIcon(SoulItem item) => SoulDescribe.ItemIcon(item);

        // An item line: its icon framed in the grade colour, name and summary, the tooltip on hover.
        protected Image ItemEntry(Transform parent, SoulItem item, string action, bool enabled, UnityAction onClick, SoulMercenary wearer = null,
            string prefix = null, Color? background = null)
        {
            var row = Entry(parent, ItemIcon(item), (prefix ?? "") + ItemText(item, Campaign.Rules), action, enabled, onClick, 72, background, item.GradeColor);
            AttachItem(row, item, wearer);
            return row;
        }

        // A mercenary line with its portrait.
        protected Image HeroEntry(Transform parent, SoulMercenary hero, string text, string action, bool enabled, UnityAction onClick, float height = 72, Color? background = null)
            => Entry(parent, SoulIconSet.Ui("race"), text, action, enabled, onClick, height, background, null, hero);

        // ── picture-first pieces (SoulKit) ───────────────────────

        protected const float GoodsWidth = 240, GoodsHeight = 112;

        // A thing for sale: its picture, name and price; a click picks it.
        protected static RectTransform GoodsCard(Transform parent, Sprite icon, string name, int price, Color frame, bool selected, UnityAction pick)
        {
            var card = SoulUi.Framed("Goods", parent, selected ? SoulUi.SelectedBg : SoulKit.CardBg, selected ? SoulUi.TabActive : frame, selected ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(pick);
            var image = SoulUi.Icon(card, icon, 88);
            SoulUi.Place(image.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -44), new Vector2(98, 44));
            var label = SoulUi.Text(card, name, 16, Color.white, TextAlignmentOptions.TopLeft);
            label.fontSize = 24;
            label.fontSizeMax = 24;
            label.fontSizeMin = 17;
            label.enableAutoSizing = true;
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(106, 38), new Vector2(-6, -8));
            var cost = SoulUi.Text(card, $"{price}", 16, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
            cost.fontSize = 26;
            cost.fontStyle = FontStyles.Bold;
            SoulUi.Place(cost.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(106, 6), new Vector2(-6, 40));
            return card;
        }

        // An item as a tile: its picture framed in the grade colour; its random options along the bottom, a purple mark
        // for special options, the wearer's face when worn, a green + on top when it is better for the one looking.
        // Hover: everything about it (or `tooltip`, e.g. the swap comparison); hint false: none (shown elsewhere).
        protected RectTransform ItemTile(Transform parent, SoulItem item, float size, bool selected, UnityAction onClick, SoulMercenary wearer = null,
            string badge = null, Color? badgeColor = null, System.Func<IEnumerable<SoulLine>> tooltip = null, bool better = false, bool dim = false, bool hint = true)
        {
            var tile = SoulKit.Tile(parent, ItemIcon(item), size, item.GradeColor, badge, badgeColor, selected, dim, onClick);
            OptionMarks(tile, item, size, wearer != null ? 34 : 0);
            if (better) BetterMark(tile, size);
            SpecialMarks(tile, item, size);
            if (dim)
            {
                // the icon's own fade does not read on the gear art: a dark shade over the whole tile
                var shade = SoulUi.Panel("Shade", tile, new Color(0, 0, 0, .62f), true);
                shade.raycastTarget = false;
                SoulUi.Stretch(shade.rectTransform, 2);
            }
            if (wearer != null)
            {
                var face = SoulUi.Portrait(tile, SoulPortraits.For(wearer), 30, SoulIconSet.Ui("race"));
                face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, 1);
                face.anchoredPosition = new Vector2(3, -3);
                face.sizeDelta = new Vector2(30, 30);
            }
            if (hint && tooltip != null) SoulTooltip.Attach(tile, ItemIcon(item), item.Name, tooltip);
            else if (hint) AttachItem(tile, item, wearer);
            return tile;
        }

        // A green + on the top edge of a tile: better than what is worn (a mercenary card: something better waits for it).
        protected static RectTransform BetterMark(RectTransform tile, float size)
        {
            float mark = Mathf.Clamp(size * .32f, 24, 36);
            var pill = SoulUi.Framed("Better", tile, new Color(.08f, .3f, .14f, .95f), SoulUi.Good, 2);
            pill.GetComponent<Image>().raycastTarget = false;
            pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(.5f, 1);
            pill.sizeDelta = new Vector2(mark, mark);
            pill.anchoredPosition = new Vector2(0, -3);
            var plus = SoulUi.Text(pill, "+", 16, Color.white, TextAlignmentOptions.Center);
            plus.fontSize = mark * .9f;
            plus.fontStyle = FontStyles.Bold;
            plus.textWrappingMode = TextWrappingModes.NoWrap;
            plus.raycastTarget = false;
            SoulUi.Stretch(plus.rectTransform);
            return pill;
        }

        // What random options a piece came with, at a glance: each option's stat icon along the bottom edge, framed in its tier colour.
        public static void OptionMarks(RectTransform tile, SoulItem item, float size, float plusIndent = 0)
        {
            if (item.Plus > 0) PlusMark(tile, item, size, plusIndent);
            if (item.Rolled.Count == 0) return;
            float mark = Mathf.Clamp(size * .27f, 15, 30);
            for (int i = 0; i < item.Rolled.Count; i++)
            {
                var enchant = item.Rolled[i];
                var box = SoulUi.Framed("Option", tile, new Color(SoulUi.Inset.r, SoulUi.Inset.g, SoulUi.Inset.b, .92f), TierColor(enchant.Tier), 1);
                box.GetComponent<Image>().raycastTarget = false;
                box.anchorMin = box.anchorMax = box.pivot = Vector2.zero;
                box.sizeDelta = new Vector2(mark, mark);
                box.anchoredPosition = new Vector2(3 + i * (mark + 1), 3);
                var icon = SoulUi.Icon(box, SoulDescribe.EnchantIcon(enchant), mark - 2);
                SoulUi.Stretch(icon.rectTransform, 1);
            }
        }

        // 강화: +N in the top-left corner, bold and yellow.
        static void PlusMark(RectTransform tile, SoulItem item, float size, float indent)
        {
            var label = SoulUi.Text(tile, $"+{item.Plus}", Mathf.Clamp(size * .24f, 16, 30), SoulUi.Accent, TextAlignmentOptions.TopLeft);
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineWidth = .25f;
            label.outlineColor = Color.black;
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(5 + indent, 0), new Vector2(0, -3));
        }

        // Special options (던전 드롭 skill stats), unmistakable: a faint purple wash over the tile and, in the top-right
        // corner, each one's skill-stat icon in a purple box (stacked downwards).
        public static void SpecialMarks(RectTransform tile, SoulItem item, float size)
        {
            if (item.Specials.Count == 0) return;
            var tint = SoulItemRules.SpecialColor;
            var wash = SoulUi.Panel("SpecialWash", tile, new Color(tint.r, tint.g, tint.b, .12f), true);
            wash.raycastTarget = false;
            SoulUi.Stretch(wash.rectTransform, 2);
            wash.transform.SetSiblingIndex(1); // over the tile's fill, under the picture
            float mark = Mathf.Clamp(size * .3f, 18, 32);
            int shown = 0;
            foreach (string id in item.Specials)
            {
                var special = SoulItemRules.Special(id);
                if (special == null) continue;
                var box = SoulUi.Framed("Special", tile, new Color(.2f, .07f, .3f, .95f), tint, 2);
                box.GetComponent<Image>().raycastTarget = false;
                box.anchorMin = box.anchorMax = box.pivot = Vector2.one;
                box.sizeDelta = new Vector2(mark, mark);
                box.anchoredPosition = new Vector2(-3, -3 - shown++ * (mark + 2));
                var icon = SoulUi.Icon(box, SoulDescribe.SkillStatIcon(SoulItemRules.SpecialModifier(item, special).Stat), mark - 4);
                icon.raycastTarget = false;
                SoulUi.Stretch(icon.rectTransform, 2);
            }
        }

        // An option's value tier: grey, blue, purple, gold.
        protected static Color TierColor(int tier) => tier >= 3 ? new Color(1f, .7f, .25f) : tier == 2 ? new Color(.78f, .5f, 1f) : tier == 1 ? new Color(.4f, .66f, 1f) : new Color(.6f, .62f, .7f);

        // ── the paper doll: the mercenary in the middle, six slots around it (the storehouse's 장비) ──

        protected static readonly (SoulEquipSlot slot, int index, Vector2 at)[] DollSlots =
        {
            (SoulEquipSlot.Head, 0, new Vector2(.5f, .87f)),
            (SoulEquipSlot.MainHand, 0, new Vector2(.15f, .55f)),
            (SoulEquipSlot.OffHand, 0, new Vector2(.85f, .55f)),
            (SoulEquipSlot.Body, 0, new Vector2(.5f, .13f)),
            (SoulEquipSlot.Accessory, 0, new Vector2(.15f, .17f)),
            (SoulEquipSlot.Accessory, 1, new Vector2(.85f, .17f)),
        };

        protected static SoulItem SlotItem(SoulMercenary hero, SoulEquipSlot slot, int index)
        {
            var worn = hero.Equipment.FindAll(e => e.Slot == slot);
            return index < worn.Count ? worn[index] : null;
        }

        protected static Sprite SlotIcon(SoulEquipSlot slot)
            => slot == SoulEquipSlot.MainHand ? SoulIconSet.Stat(StatType.Attack) : slot == SoulEquipSlot.OffHand || slot == SoulEquipSlot.Body ? SoulIconSet.Stat(StatType.Armor)
             : slot == SoulEquipSlot.Head ? SoulIconSet.Ui("look") : SoulIconSet.Ui("gold");

        // The doll; chosen tells which slot is picked, pick gets the slot, its index and what shows in it (a two-hander
        // shows in the off hand too). The figure is drawn the way a hero card draws its face — job icon and level on it,
        // the name and the title under it; note: a short coloured tag after the title (a warning).
        protected RectTransform Paperdoll(Transform side, SoulMercenary hero, System.Func<SoulEquipSlot, int, bool> chosen, System.Action<SoulEquipSlot, int, SoulItem> pick,
            float height = 420, float slotSize = 80, string note = null)
        {
            var doll = SoulUi.Panel("Doll", side, SoulUi.Inset, true).rectTransform;
            SoulUi.Layout(doll.gameObject, -1, height);
            float body = height * .38f;
            var figure = SoulUi.Portrait(doll, SoulPortraits.For(hero), body, SoulIconSet.Ui("race"), 2.6f, .24f);
            figure.anchorMin = figure.anchorMax = new Vector2(.5f, .58f);
            figure.sizeDelta = new Vector2(body, body);
            figure.anchoredPosition = Vector2.zero;
            SoulKit.JobBadge(figure, hero, 40);
            LevelPill(figure, hero);
            float under = height * .58f - body / 2; // the figure's bottom edge, from the doll's bottom
            var name = SoulUi.Name(doll, $"<b>{hero.Name}</b>", Color.white);
            SoulUi.Place(name.rectTransform, new Vector2(.25f, 0), new Vector2(.75f, 0), new Vector2(0, under - SoulUi.NameHeight), new Vector2(0, under));
            // title (if any) · job
            string title = hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Title) ? hero.Recruit.Title + " · " : "";
            var sub = SoulUi.Text(doll, title + hero.Job + (note != null ? "  " + note : ""), 18, new Color(.78f, .72f, .55f), TextAlignmentOptions.Top);
            sub.fontSize = 18;
            SoulUi.FitLine(sub, 18);
            sub.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(sub.rectTransform, new Vector2(.25f, 0), new Vector2(.75f, 0), new Vector2(0, under - SoulUi.NameHeight - 26), new Vector2(0, under - SoulUi.NameHeight));
            foreach (var (slot, index, at) in DollSlots) SlotTile(doll, hero, slot, index, at, chosen(slot, index), pick, slotSize);
            return doll;
        }

        void SlotTile(RectTransform doll, SoulMercenary hero, SoulEquipSlot slot, int index, Vector2 at, bool chosen, System.Action<SoulEquipSlot, int, SoulItem> pick, float size)
        {
            var item = SlotItem(hero, slot, index);
            var main = hero.Equipped(SoulEquipSlot.MainHand);
            bool twoHands = slot == SoulEquipSlot.OffHand && item == null && main != null && main.TwoHanded && main.WeaponTag != "bow"; // (a bow leaves room for a quiver)
            var shown = twoHands ? main : item;
            UnityAction click = () => pick(slot, index, shown);
            RectTransform tile;
            if (twoHands)
            {
                // the two-hander fills the off hand too (faded)
                tile = ItemTile(doll, main, size, chosen, click, null, "양손");
                var icon = tile.Find("Icon");
                if (icon != null) icon.GetComponent<Image>().color = new Color(1, 1, 1, .45f);
            }
            else tile = item != null ? ItemTile(doll, item, size, chosen, click, null)
                : SoulKit.Tile(doll, SlotIcon(slot), size, chosen ? SoulUi.TabActive : SoulKit.Empty, null, null, chosen, true, click);
            tile.anchorMin = tile.anchorMax = at;
            tile.sizeDelta = new Vector2(size, size);
            tile.anchoredPosition = Vector2.zero;
            if (slot == SoulEquipSlot.Head)
            {
                // the eye: the helmet's look shown or hidden (hidden by default)
                var eye = SoulUi.Framed("Eye", tile, new Color(SoulUi.Inset.r, SoulUi.Inset.g, SoulUi.Inset.b, .92f), hero.ShowHelmet ? SoulUi.Accent : SoulUi.PanelBorder, 2);
                eye.anchorMin = eye.anchorMax = eye.pivot = new Vector2(0, .5f);
                eye.sizeDelta = new Vector2(size * .8f, size * .8f);
                eye.anchoredPosition = new Vector2(size + 8, 0);
                var mark = SoulUi.Icon(eye, SoulIconSet.Ui("look"), 22);
                SoulUi.Stretch(mark.rectTransform, 3);
                mark.color = new Color(1, 1, 1, hero.ShowHelmet ? 1f : .35f);
                eye.GetComponent<Image>().raycastTarget = true;
                SoulUi.Clickable(eye.gameObject).onClick.AddListener(() => { Campaign.ToggleHelmet(hero); Refresh(); });
                SoulTooltip.Attach(eye, SoulIconSet.Ui("look"), hero.ShowHelmet ? "투구 외형: 보임" : "투구 외형: 숨김",
                    () => new List<SoulLine> { new SoulLine(null, "누르면 투구 외형을 보이거나 숨깁니다. 능력치는 그대로입니다.") });
            }
        }

        // A mercenary as a card: portrait, name, level and title; wounds as red dots; a tag in the corner. Every grade
        // looks the same (what it is shows in its stats and skills). Veiled: grey over it all.
        // The level on a dark pill at the portrait's bottom-right; training levels as a small green +N.
        protected static void LevelPill(RectTransform face, SoulMercenary hero)
            => SoulSheetKit.LevelPill(face, hero.ShownLevel, hero.Trained, 32);

        // A hero card's cell (the grids that hold them): tight around a big portrait.
        protected const float HeroCardWidth = 172, HeroCardHeight = 226;

        protected RectTransform HeroCard(Transform parent, SoulMercenary hero, bool selected, UnityAction onClick, string tag = null, Color? tagColor = null, bool veiled = false)
        {
            var card = SoulUi.Framed("Card", parent, selected ? SoulUi.SelectedBg : SoulKit.CardBg,
                selected ? SoulUi.TabActive : SoulUi.PanelBorder, selected ? 3 : 2);
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), 136, SoulIconSet.Ui("race"), 2.75f, .48f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
            face.anchoredPosition = new Vector2(0, -6);
            face.sizeDelta = new Vector2(136, 136);
            SoulKit.JobBadge(face, hero, 32);
            LevelPill(face, hero);
            var name = SoulUi.Name(card, $"<b>{hero.Name}</b>", Color.white);
            SoulUi.Place(name.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(4, 48), new Vector2(-4, 84));
            var sub = SoulUi.Text(card, hero.Job, 20, new Color(.78f, .72f, .55f), TextAlignmentOptions.Top);
            sub.fontSize = 20;
            SoulUi.FitLine(sub, 18);
            sub.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(sub.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(4, 16), new Vector2(-4, 48));
            if (hero.Wounds > 0)
            {
                var pips = SoulUi.Rect("Wounds", card);
                SoulUi.Place(pips, new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 2), new Vector2(-8, 14));
                var row = SoulUi.Horizontal(pips.gameObject, 3);
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childForceExpandWidth = false;
                for (int i = 0; i < hero.Wounds; i++) { var dot = SoulUi.Panel("Wound", pips, SoulUi.Bad, true); dot.raycastTarget = false; SoulUi.Layout(dot.gameObject, 10, 10); }
            }
            if (tag != null)
            {
                var pill = SoulUi.Panel("Tag", card, tagColor ?? SoulUi.Good, true);
                pill.raycastTarget = false;
                var text = SoulUi.Text(pill.transform, tag, 14, Color.black, TextAlignmentOptions.Center);
                text.fontSize = 20; // a corner tag, smaller than the name under it
                text.fontStyle = FontStyles.Bold;
                // measured as shown, never wider than the card (a longer translation shrinks): neighbours' tags stay apart
                float pillWidth = SoulUi.PillWidth(text, tag, 16, 16 + tag.Length * 19 > HeroCardWidth - 8 ? 0 : 16 + tag.Length * 19, HeroCardWidth - 8);
                SoulUi.Place(pill.rectTransform, Vector2.one, Vector2.one, new Vector2(-4 - pillWidth, -40), new Vector2(-4, -4));
                text.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Stretch(text.rectTransform);
            }
            if (veiled)
            {
                var veil = SoulUi.Panel("Veil", card, new Color(.16f, .17f, .2f, .55f), true);
                veil.raycastTarget = false;
                SoulUi.Stretch(veil.rectTransform);
            }
            if (onClick != null)
            {
                card.GetComponent<Image>().raycastTarget = true;
                SoulUi.Clickable(card.gameObject).onClick.AddListener(onClick);
            }
            return card;
        }

        // An empty seat (party slot, socket): a faint frame with an icon.
        protected static RectTransform EmptySeat(Transform parent, Sprite icon)
        {
            var seat = SoulUi.Framed("Seat", parent, new Color(SoulUi.Inset.r, SoulUi.Inset.g, SoulUi.Inset.b, .9f), SoulKit.Empty, 2);
            var image = SoulUi.Icon(seat, icon, 40);
            image.color = new Color(1, 1, 1, .2f);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
            return seat;
        }

        static readonly StatType[] MainStats = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };
        protected const float SummaryWidth = 480;
        const float SummaryFace = 128;

        // A mercenary in a side panel, all of it on screen: who it is, this screen's button beside the way to its sheet,
        // the six main stats, what it has by name. No actions: the way to its sheet alone. Returns the heading.
        protected RectTransform HeroSummary(Transform side, SoulMercenary hero, System.Action<Transform> actions, UnityAction detail)
        {
            var head = SoulUi.Row(side, SummaryFace, 14);
            var face = SoulUi.Portrait(head, SoulPortraits.For(hero), SummaryFace, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Layout(face.gameObject, SummaryFace, SummaryFace);
            SoulKit.JobBadge(face, hero, 36);
            HeroVitals(face, hero);
            var texts = SoulUi.Rect("Texts", head);
            SoulUi.Vertical(texts.gameObject, 2);
            SoulUi.Layout(texts.gameObject, -1, -1, 1);
            var name = SoulUi.Name(texts, hero.Name, Color.white, TextAlignmentOptions.MidlineLeft, 30);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Layout(name.gameObject, -1, 40);
            string health = ConditionText(hero) + (hero.Wounds > 0 ? "  " + SoulUi.Colored($"부상 {hero.Wounds}", SoulUi.Bad) : "");
            foreach (string line in new[] { $"{hero.Race.Id} {hero.Job} · {hero.LevelText}", health })
            {
                var sub = SoulUi.Text(texts, line, 18, SoulUi.SubText);
                SoulUi.FitLine(sub, 20);
                SoulUi.Layout(sub.gameObject, -1, 36);
            }

            var row = SoulUi.Row(side, SoulUi.TouchSize, 8);
            actions?.Invoke(row);
            foreach (Transform button in row)
            {
                SoulUi.Layout(button.gameObject, -1, -1, 1);
                foreach (var label in button.GetComponentsInChildren<TMP_Text>()) SoulUi.FitLine(label, 20);
            }
            bool alone = row.childCount == 0;
            var more = SoulUi.Button(row, alone ? "자세히 보기" : "", SoulUi.TabInactive, detail, 20, SoulIconSet.Ui("expand"));
            SoulUi.Layout(more.gameObject, alone ? -1 : SoulUi.TouchSize, SoulUi.TouchSize, alone ? 1 : 0);

            HeroStats(side, hero);
            HeroKit(side, hero);
            return head;
        }

        // The six main stats, three to a line, the name in the tooltip.
        protected void HeroStats(Transform parent, SoulMercenary hero)
        {
            var rules = StatRules;
            var grid = SoulKit.FitGrid(parent, 100, 64, 8, 3);
            foreach (var stat in MainStats)
            {
                var id = stat;
                var box = StatBox(grid, SoulIconSet.Stat(id), $"{hero.Stats.Total(id):0.#}", SoulDescribe.StatColor(rules, id), 44);
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }
        }

        protected static string BuyQuestion(string what, int price) => $"정말 구매하시겠습니까?\n<size=24>{what} · {price} 금화</size>";

        // A button whose price is the gold coin and a number (no word 금화): "훈련 · 1분  (coin) 250". The label, coin and amount
        // come back so a countdown can follow them (SoulLiveText).
        protected static Button PriceButton(Transform parent, string word, int cost, bool affordable, Color color, UnityAction onClick, float size,
            out TMP_Text label, out Image coin, out TMP_Text amount)
        {
            var button = SoulUi.Button(parent, word, color, onClick, size);
            var content = button.transform.Find("Content");
            label = content.GetComponentInChildren<TMP_Text>();
            if (label != null) label.textWrappingMode = TextWrappingModes.NoWrap;
            coin = SoulUi.Icon(content, SoulIconSet.Ui("gold"), SoulUi.ReadableSize(size));
            amount = SoulUi.Text(content, $"<b>{cost:N0}</b>", size / 1.15f, affordable ? SoulUi.Accent : SoulUi.Bad, TextAlignmentOptions.MidlineLeft, "Price");
            if (label != null) amount.fontSize = label.fontSize;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            return button;
        }

        // One question before anything costly or final (ConfirmPopup; "다시 묻지 않기" is a setting per kind).
        protected void Confirm(string kind, string question, UnityAction yes) => ConfirmPopup.Ask(kind, question, () => { yes(); Refresh(); });

        // Talent, skill and passive art is detailed: bigger tiles, a thin margin.
        protected const float AbilityTile = 80, AbilityPad = 3;

        // Its talents, skills, passives, souls and gear, each under its own title, as named tiles (an item's grade: its name's colour).
        protected void HeroKit(Transform parent, SoulMercenary hero)
        {
            const int columns = 4;
            HeroTalents(parent, hero, true, columns);
            HeroSkills(parent, hero, columns);
            HeroPassives(parent, hero, columns);
            HeroSouls(parent, hero, true, columns);
            if (hero.Equipment.Count == 0) return;
            SoulKit.Section(parent, "장비", $"{hero.Equipment.Count}");
            var grid = KitGrid(parent, columns);
            foreach (var item in hero.Equipment) AttachItem(KitTile(grid, ItemIcon(item), SoulUi.Colored(item.Data.Name, item.GradeColor), false), item, hero);
        }

        protected List<SoulLine> SoulLinesFor(SoulData soul, int level = 1) => SoulLines(soul, level);

        // level: the soul's level it is shown at (the stats grow with it).
        public static List<SoulLine> SoulLines(SoulData soul, int level = 1)
        {
            var rules = SoulCampaign.Current.Rules;
            var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Ui("soul"), level > 1 ? $"{soul.Grade}등급 · Lv.{level}" : $"{soul.Grade}등급") };
            foreach (var bonus in soul.CharacteristicStats)
                lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{SoulDescribe.StatName(rules, bonus.Stat)} {SoulUi.Colored($"+{bonus.Value * HeroStatPipeline.SoulScale(soul, level):0}", SoulUi.Good)}"));
            foreach (var grant in soul.Talents) if (grant.Talent != null) lines.Add(new SoulLine(SoulDescribe.TalentIcon(grant.Talent), $"재능 {grant.Talent.Name} Lv.{grant.Tier}"));
            foreach (var skill in soul.ActiveSkills) if (skill != null) lines.Add(new SoulLine(SoulIconSet.Ui("skill"), $"스킬 {skill.SkillName}"));
            foreach (var passive in soul.Passives)
                if (passive != null) lines.Add(new SoulLine(passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"),
                    $"패시브 {passive.SkillName}" + (string.IsNullOrEmpty(passive.Description) ? "" : "  " + SoulDescribe.Small(passive.Description))));
            return lines;
        }

        // The selected item in the side panel.
        protected void ItemDetail(Transform side, SoulItem item, SoulMercenary wearer = null)
        {
            var tile = SoulKit.Tile(side, ItemIcon(item), 88, item.GradeColor);
            SoulKit.Header(side, tile, SoulDescribe.ItemName(item), SoulDescribe.ItemSummary(item, Campaign.Rules));
            SoulKit.Lines(side, SoulDescribe.EquipmentLines(item, Campaign.Rules, wearer));
        }

        // One line for who it is (the card on the left already shows the face), so what follows stays in view (서고, 영혼 제단).
        protected static RectTransform HeroTitleLine(Transform side, SoulMercenary hero)
        {
            const float line = 80;
            var title = SoulUi.Row(side, line, 14);
            // a small face fitted to the line; beside it two lines: the name with its 칭호 (accent), then race job Lv.N
            var face = SoulUi.Portrait(title, SoulPortraits.For(hero), line, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Layout(face.gameObject, line, line);
            var texts = SoulUi.Rect("Texts", title);
            var column = SoulUi.Vertical(texts.gameObject, 2);
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childForceExpandHeight = false;
            SoulUi.Layout(texts.gameObject, -1, line, 1);
            var top = SoulUi.Row(texts, 44, 12);
            var name = SoulUi.Name(top, $"<b>{hero.Name}</b>", Color.white, TextAlignmentOptions.MidlineLeft, 36);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(name.gameObject, -1, -1);
            var recruit = hero.Recruit;
            if (recruit != null && !string.IsNullOrEmpty(recruit.Title))
            {
                var mark = SoulUi.Text(top, $"<b>{recruit.Title}</b>", 26, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
                mark.fontSize = 26;
                mark.textWrappingMode = TextWrappingModes.NoWrap;
                mark.overflowMode = TextOverflowModes.Ellipsis;
                SoulUi.Layout(mark.gameObject, -1, -1, 1);
            }
            var about = SoulUi.Text(texts, $"{hero.Race.Id} {hero.Job} {hero.LevelText}", 24, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            about.fontSize = 24;
            about.textWrappingMode = TextWrappingModes.NoWrap;
            about.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Layout(about.gameObject, -1, 32);
            return title;
        }

        // A mercenary's face and name at the top of the side panel.
        protected RectTransform HeroHeader(Transform side, SoulMercenary hero, bool story = true)
        {
            var face = SoulUi.Portrait(side, SoulPortraits.For(hero), 96, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulKit.JobBadge(face, hero, 28);
            var recruit = hero.Recruit;
            string kind = recruit != null && !string.IsNullOrEmpty(recruit.Title) ? recruit.Title + " · " : "";
            var header = SoulKit.Header(side, face, hero.Name, $"{kind}{hero.Race.Id} {hero.Job} · {hero.LevelText}");
            int at = header.GetSiblingIndex();
            if (story && recruit != null && !string.IsNullOrEmpty(recruit.Concept))
            {
                var concept = SoulUi.Text(side, recruit.Concept, 17, SoulUi.SubText);
                concept.textWrappingMode = TextWrappingModes.Normal; // a translation may take two lines: the column makes room
                concept.transform.SetSiblingIndex(++at);
            }
            if (story && recruit != null && !string.IsNullOrEmpty(recruit.Synopsis))
            {
                var text = SoulUi.Text(side, recruit.Synopsis, 17, new Color(.78f, .8f, .9f));
                text.textWrappingMode = TextWrappingModes.Normal;
                text.transform.SetSiblingIndex(++at);
            }
            return header;
        }

        // Everything about a mercenary at a glance: the six main stats and the combat numbers (hover for where
        // each comes from), then patterns, skills, passives and souls as icon tiles with their tooltips.
        protected void HeroDetails(Transform parent, SoulMercenary hero)
        {
            var rules = StatRules;
            SubHeading(parent, "능력치");
            var main = SoulUi.Flow(parent, new Vector2(196, 40), 6);
            foreach (var stat in new[] { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck })
            {
                var id = stat;
                var chip = SoulUi.Chip(main, SoulIconSet.Stat(stat), $"{SoulDescribe.StatName(rules, stat)} {hero.Stats.Total(stat):0.#}", SoulDescribe.StatColor(rules, stat), 40);
                SoulTooltip.Attach(chip, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }
            var combat = SoulUi.Flow(parent, new Vector2(196, 40), 6);
            var shown = new[] { StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.Attack, StatType.Armor, StatType.Evasion,
                                StatType.Accuracy, StatType.ActionSpeed, StatType.MoveSpeed, StatType.SpellPower };
            foreach (var stat in shown)
            {
                var id = stat;
                var chip = SoulUi.Chip(combat, SoulIconSet.Stat(stat), $"{SoulStatRules.CombatName(stat)} {SoulDescribe.Value(stat, SoulDescribe.CombatValue(hero, stat))}", Color.white, 40);
                SoulTooltip.Attach(chip, SoulIconSet.Stat(id), SoulStatRules.CombatName(id), () => SoulDescribe.CombatTooltip(hero, id, rules));
            }

            var talents = hero.EffectiveTalents();
            SubHeading(parent, $"재능 {talents.Count}");
            var talentRow = SoulUi.Flow(parent, new Vector2(72, 72), 6);
            foreach (var entry in talents)
            {
                var talent = entry.Key;
                var tile = SoulUi.Tile(talentRow, SoulDescribe.TalentIcon(talent), 72, SoulDescribe.TalentColor(talent.Kind), AbilityPad);
                SoulTooltip.Attach(tile, SoulDescribe.TalentIcon(talent), SoulDescribe.TalentTitle(hero, talent), () => SoulDescribe.TalentLines(hero, talent, rules));
            }

            var skills = hero.AllActiveSkills();
            SubHeading(parent, $"스킬 {skills.Count}");
            if (skills.Count == 0) { var none = SoulUi.Text(parent, "배운 스킬이 없습니다 — 서고에서 배웁니다", 17, SoulUi.SubText); SoulUi.Layout(none.gameObject, -1, 28); }
            var skillRow = SoulUi.Flow(parent, new Vector2(72, 72), 6);
            foreach (var skill in skills)
            {
                var known = skill;
                var tile = SoulUi.Tile(skillRow, skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), 72, SoulUi.Accent, AbilityPad);
                SoulTooltip.Attach(tile, known.Icon != null ? known.Icon : SoulIconSet.Ui("skill"), SoulDescribe.SkillTitle(hero, known),
                    () => SoulDescribe.SkillLines(hero, known, rules));
            }

            var passives = hero.OwnedPassives();
            SubHeading(parent, $"패시브 {passives.Count}");
            var passiveRow = SoulUi.Flow(parent, new Vector2(72, 72), 6);
            foreach (var passive in passives)
            {
                var held = passive;
                var tile = SoulUi.Tile(passiveRow, passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), 72, SoulUi.Good, AbilityPad);
                SoulTooltip.Attach(tile, held.Icon != null ? held.Icon : SoulIconSet.Ui("passive"), SoulDescribe.PassiveTitle(hero, held), () => SoulDescribe.PassiveLines(hero, held, rules));
            }

            if (hero.Souls.Count > 0 || hero.SoulSlots > 0)
            {
                SubHeading(parent, $"영혼 {hero.Souls.Count}/{hero.SoulSlots}");
                foreach (var soul in hero.Souls)
                    Entry(parent, SoulKit.SoulIcon(soul), $"{soul.OriginMonster}의 영혼  <size=24>Lv.{hero.SoulLevel(soul)} · {soul.Grade}등급</size>", null, false, null, 48);
            }
        }

        protected static Color CategoryColor(SoulPatternCategory category)
        {
            switch (category)
            {
                case SoulPatternCategory.Attack: return new Color(.9f, .45f, .35f);
                case SoulPatternCategory.Defense: return new Color(.4f, .6f, .95f);
                case SoulPatternCategory.Movement: return new Color(.45f, .85f, .6f);
                case SoulPatternCategory.Support: return new Color(.95f, .8f, .4f);
                case SoulPatternCategory.Chain: return new Color(.8f, .55f, 1f);
                default: return SoulUi.SubText;
            }
        }

        // Items in a stable order: by slot, then grade (best first), then name.
        protected static List<SoulItem> Sorted(IEnumerable<SoulItem> items)
        {
            var list = new List<SoulItem>(items);
            list.Sort((a, b) => a.Slot != b.Slot ? a.Slot.CompareTo(b.Slot) : a.Grade != b.Grade ? b.Grade.CompareTo(a.Grade) : string.CompareOrdinal(a.Data.Name, b.Data.Name));
            return list;
        }

        protected void AttachItem(Component row, SoulItem item, SoulMercenary wearer = null)
            => SoulTooltip.Attach(row, ItemIcon(item), item.Name, () => SoulDescribe.EquipmentLines(item, Campaign.Rules, wearer));

        public static List<SoulLine> WoundLines(SoulMercenary hero)
            => new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Status(SoulStatus.Bleed), $"부상 {hero.Wounds}/{SoulMercenary.MaxWounds}"),
                new SoulLine(SoulIconSet.Stat(StatType.MaxStamina), $"스태미나·MP 소모 +{SoulCombat.WoundCostStep * 100 * hero.Wounds:0}%"),
                new SoulLine(SoulIconSet.Ui("lock"), $"행동 실패 확률 {SoulCombat.WoundFailChance(hero) * 100:0}% (부상 {SoulCombat.WoundFailFrom}부터)"),
                new SoulLine(SoulIconSet.Ui("camp"), $"출정 시 피로 +{SoulFatigue.PerWound * hero.Wounds:0}"),
                new SoulLine(null, "휴식으로는 낫지 않습니다. 치유 마법·회복 포션·성당에서만 회복됩니다."),
            };
    }
}
