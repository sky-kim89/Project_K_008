using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Mercenary details as a PopupManager popup (PopupType.SoulMercenary). The prefab only carries the
    // PopupBase root; the content is built here and refreshed while the battle keeps running behind it.
    // Every command goes through the session (Absorb, Preserve, OpenLevel, ConfirmLevel).
    //
    // Layout: the character sheet (portrait, level/EXP, HP/stamina/MP, equipment, soul slots) stays on the
    // left for every tab; the right side shows the tab. Each tab fits the screen — only lists that can grow
    // (skills, stash, bestiary) scroll inside their own column.
    public sealed class SoulMercenaryPopup : PopupBase
    {
        public enum Tab { Stats, Souls, Codex }

        const float SideWidth = 500, Gap = 16, SoulSlot = 84;

        SoulGameplayController controller;
        SoulWorldView world;
        int heroIndex;
        Tab tab;
        string sheetSignature, bodySignature, view;
        int selectedDrop;
        bool details;

        bool built;
        RectTransform body, equipmentRow, soulSlots, buffRow;
        readonly List<(TextMeshProUGUI text, SoulMercenary hero, string id)> buffTimers = new List<(TextMeshProUGUI, SoulMercenary, string)>();
        readonly List<int> buffSeconds = new List<int>(); // what each timer shows now
        ScrollRect scroll;
        Image portrait, jobBadge;
        TextMeshProUGUI nameText, infoText, bodyText, actionText, levelText, expText, hpText, staminaText, manaText, equipmentHint;
        RectTransform expBar, hpBar, staminaBar, manaBar;
        readonly Dictionary<Tab, Button> tabs = new Dictionary<Tab, Button>();
        readonly List<Image> switcherPortraits = new List<Image>();
        Button leaderButton;

        SoulDungeonSession Session => controller.Session;
        SoulStatRules Rules => controller.StatRules;
        SoulMercenary Hero => Session.Mercenaries[Mathf.Clamp(heroIndex, 0, Session.Mercenaries.Count - 1)];

        public static void Open(SoulGameplayController controller, SoulWorldView world, int hero, Tab tab)
        {
            var manager = PopupManager.Instance;
            if (manager == null) { Debug.LogWarning("[SoulMercenaryPopup] PopupManager 가 씬에 없습니다."); return; }
            var popup = manager.IsOpen(PopupType.SoulMercenary)
                ? manager.Get<SoulMercenaryPopup>(PopupType.SoulMercenary)
                : manager.Open<SoulMercenaryPopup>(PopupType.SoulMercenary);
            popup?.Bind(controller, world, hero, tab);
        }

        public void Bind(SoulGameplayController controller, SoulWorldView world, int hero, Tab tab)
        {
            this.controller = controller;
            this.world = world;
            heroIndex = hero;
            this.tab = tab;
            Rebuild();
            details = false;
            if (!built) Build();
        }

        protected override void OnAfterClose() => SoulTooltip.Hide();

        // ── construction ─────────────────────────────────────────

        void Build()
        {
            built = true;
            var root = (RectTransform)transform;
            SoulUi.Fullscreen(root);
            var frame = SoulUi.Framed("Frame", transform, SoulUi.PanelBg, SoulUi.PanelBorder, 3);
            SoulUi.Stretch(frame);

            BuildSheet(frame);

            float right = 14 + SideWidth + Gap;
            var tabRow = SoulUi.Rect("Tabs", frame);
            SoulUi.Place(tabRow, new Vector2(0, 1), Vector2.one, new Vector2(right, -100), new Vector2(-120, -14));
            var tabLayout = SoulUi.Horizontal(tabRow.gameObject, 8);
            tabLayout.childAlignment = TextAnchor.MiddleLeft;
            AddTab(tabRow, Tab.Stats, "능력치", SoulIconSet.Stat(StatType.Strength));
            AddTab(tabRow, Tab.Souls, "영혼", SoulIconSet.Ui("soul"));
            AddTab(tabRow, Tab.Codex, "도감", SoulIconSet.Ui("map"));

            var close = SoulUi.Button(frame, "", SoulUi.Bad, () => Close(), 26, SoulIconSet.Ui("close"));
            SoulUi.Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-100, -98), new Vector2(-18, -16));
            if (SoulIconSet.Ui("close") == null) SoulUi.SetLabel(close, "X");

            body = SoulUi.Rect("Body", frame);
            SoulUi.Place(body, Vector2.zero, Vector2.one, new Vector2(right, 14), new Vector2(-14, -116));
        }

        // Left column: who this is and what state it is in. Visible on every tab so equipment and souls
        // are always judged against the character they go on.
        void BuildSheet(Transform frame)
        {
            var sheet = SoulUi.Panel("Character", frame, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(sheet, Vector2.zero, new Vector2(0, 1), new Vector2(14, 14), new Vector2(14 + SideWidth, -14));
            sheet = SoulKit.Scroll(sheet, 14);
            sheet.GetComponent<VerticalLayoutGroup>().spacing = 14;

            var switcher = SoulUi.Row(sheet, 80, 8);
            for (int i = 0; i < Session.Mercenaries.Count; i++)
            {
                int index = i;
                var button = SoulUi.Button(switcher, "", SoulUi.SlotBg, () => { heroIndex = index; Rebuild(); });
                SoulUi.Layout(button.gameObject, 80, 80);
                var mask = SoulUi.Rect("Mask", button.transform);
                SoulUi.Stretch(mask, 3);
                mask.gameObject.AddComponent<RectMask2D>();
                var face = SoulUi.Icon(mask, null, 10, "Face");
                face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(.5f, 0);
                face.rectTransform.pivot = new Vector2(.5f, 0);
                face.rectTransform.sizeDelta = new Vector2(170, 170);
                face.rectTransform.anchoredPosition = new Vector2(0, -34);
                switcherPortraits.Add(face);
            }

            var identity = SoulUi.Row(sheet, 300, 14);
            var portraitBox = SoulUi.Panel("Portrait", identity, new Color(0, 0, 0, .35f), true).rectTransform;
            SoulUi.Layout(portraitBox.gameObject, 150, 300);
            portraitBox.gameObject.AddComponent<RectMask2D>();
            portrait = SoulUi.Icon(portraitBox, null, 10, "Sprite");
            jobBadge = SoulUi.Icon(portraitBox, null, 34, "Job"); // the job's badge (set per mercenary in Update)
            jobBadge.rectTransform.anchorMin = jobBadge.rectTransform.anchorMax = jobBadge.rectTransform.pivot = new Vector2(1, 0);
            jobBadge.rectTransform.anchoredPosition = new Vector2(-4, 4);
            jobBadge.GetComponent<LayoutElement>().ignoreLayout = true;
            portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = new Vector2(.5f, 0);
            portrait.rectTransform.pivot = new Vector2(.5f, 0);
            portrait.rectTransform.sizeDelta = new Vector2(470, 470); // 64px frame: the body sits low in the frame
            portrait.rectTransform.anchoredPosition = new Vector2(0, -92);
            var info = SoulUi.Rect("Info", identity);
            SoulUi.Layout(info.gameObject, -1, -1, 1);
            SoulUi.Vertical(info.gameObject, 4);
            // every line gets the room its (readable, ≥28px) text needs: one line each that shrinks instead of
            // wrapping into the next, the action two lines at most
            nameText = SoulUi.Text(info, "", 30, Color.white);
            nameText.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(nameText, 22);
            SoulUi.Layout(nameText.gameObject, -1, 42);
            infoText = SoulUi.Text(info, "", 19, SoulUi.SubText);
            SoulUi.FitLine(infoText, 18);
            SoulUi.Layout(infoText.gameObject, -1, 34);
            bodyText = SoulUi.Text(info, "", 18, SoulUi.SubText);
            SoulUi.FitLine(bodyText, 18);
            SoulUi.Layout(bodyText.gameObject, -1, 34);
            actionText = SoulUi.Text(info, "", 18, SoulUi.Accent, TextAlignmentOptions.TopLeft);
            actionText.fontSize = 24;
            actionText.enableAutoSizing = true;
            actionText.fontSizeMax = 24;
            actionText.fontSizeMin = 18;
            actionText.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Layout(actionText.gameObject, -1, 64);
            leaderButton = SoulUi.Button(info, "리더 지정", SoulUi.TabInactive, () => { Session.SetLeader(Hero); Rebuild(); }, 19, SoulIconSet.Ui("leader"));
            SoulUi.Layout(leaderButton.gameObject, -1, 52);

            // level + EXP sit with the resource bars: everything that fills up over time in one block
            var levelRow = SoulUi.Row(sheet, 34, 8);
            levelRow.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
            levelText = SoulUi.Text(levelRow, "", 22, SoulUi.Accent);
            levelText.fontStyle = FontStyles.Bold;
            levelText.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.FitLine(levelText, 20);
            SoulUi.Layout(levelText.gameObject, 120, 34);
            expBar = SoulUi.Bar(levelRow, SoulUi.Accent, 14);
            SoulUi.Layout(expBar.parent.gameObject, -1, 14, 1);
            expText = SoulUi.Text(levelRow, "", 17, SoulUi.SubText, TextAlignmentOptions.MidlineRight);
            SoulUi.FitLine(expText, 16);
            SoulUi.Layout(expText.gameObject, 150, 34);
            SoulTooltip.Attach(levelRow, SoulIconSet.Ui("level"), "레벨과 경험치", () => LevelLines(Hero));

            var resources = SoulUi.Rect("Resources", sheet);
            SoulUi.Vertical(resources.gameObject, 6);
            hpBar = SoulUi.IconBar(resources, SoulIconSet.Stat(StatType.MaxHp), SoulUi.HpColor, 20, out hpText);
            staminaBar = SoulUi.IconBar(resources, SoulIconSet.Stat(StatType.MaxStamina), SoulUi.StaminaColor, 16, out staminaText);
            manaBar = SoulUi.IconBar(resources, SoulIconSet.Stat(StatType.MaxMp), SoulUi.ManaColor, 16, out manaText);
            AttachStat(hpBar.parent.parent, StatType.MaxHp);
            AttachStat(staminaBar.parent.parent, StatType.MaxStamina);
            AttachStat(manaBar.parent.parent, StatType.MaxMp);

            buffRow = SoulKit.Grid(sheet, new Vector2(80, 80), 10);

            equipmentHint = SheetTitle(sheet, "장비");
            equipmentRow = SoulUi.Row(sheet, 84, 8);
            SheetTitle(sheet, "영혼 슬롯");
            soulSlots = SoulUi.Row(sheet, SoulSlot, 8);
        }

        // Title with a right-aligned hint; returns the hint so callers can fill it in.
        static TextMeshProUGUI SheetTitle(Transform parent, string title)
        {
            var row = SoulUi.Row(parent, 36, 8);
            var label = SoulUi.Text(row, title, 21, SoulUi.SectionLbl, TextAlignmentOptions.BottomLeft);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(label.gameObject, label.GetPreferredValues(title).x + 4, -1);
            var hint = SoulUi.Text(row, "", 16, new Color(.55f, .58f, .7f), TextAlignmentOptions.BottomRight);
            hint.fontSize = 24;
            SoulUi.FitLine(hint, 16); // a long load line shrinks instead of running over the title
            SoulUi.Layout(hint.gameObject, -1, -1, 1);
            return hint;
        }

        void AttachStat(Component target, StatType stat) => SoulSheetKit.AttachStat(target, () => Hero, stat, Rules);

        // Rebuild everything on the next frame (the player did something).
        void Rebuild() { sheetSignature = bodySignature = null; }

        void AddTab(Transform parent, Tab value, string label, Sprite icon)
        {
            tabs[value] = SoulUi.Button(parent, label, SoulUi.TabInactive, () =>
            {
                tab = value;
                details = false;
                Rebuild();
                SoulTooltip.Hide();
            }, 24, icon);
            SoulUi.Layout(tabs[value].gameObject, 210, -1);
        }

        // ── per frame ────────────────────────────────────────────

        void Update()
        {
            if (!built || controller == null || Session == null) return;
            var hero = Hero;

            portrait.sprite = world != null ? world.Portrait(hero) : null;
            jobBadge.sprite = SoulIconSet.Job(hero.Job);
            jobBadge.enabled = jobBadge.sprite != null;
            portrait.enabled = portrait.sprite != null;
            SoulPortraits.Fit(portrait, hero, -92, 196);
            for (int i = 0; i < switcherPortraits.Count && i < Session.Mercenaries.Count; i++)
            {
                switcherPortraits[i].sprite = world != null ? world.Portrait(Session.Mercenaries[i]) : null;
                SoulPortraits.Fit(switcherPortraits[i], Session.Mercenaries[i], -34, 46);
                switcherPortraits[i].enabled = switcherPortraits[i].sprite != null;
                switcherPortraits[i].transform.parent.parent.GetComponent<Image>().color = i == heroIndex ? SoulUi.TabActive : SoulUi.SlotBg;
            }
            nameText.text = hero.Name + (hero.Alive ? "" : "  " + SoulUi.Colored("쓰러짐", SoulUi.Bad));
            infoText.text = $"{hero.Race.Id} {hero.Job}";
            bodyText.text = $"키 {hero.Stats.Height * 100:0}cm · 몸무게 {hero.Stats.Weight:0}kg";
            actionText.text = hero.Alive ? "행동: " + (hero.ShownAction ?? hero.Action) : "";
            bool isLeader = hero == Session.Leader;
            SoulUi.SetLabel(leaderButton, isLeader ? "현재 리더" : "리더 지정");
            leaderButton.interactable = !isLeader && hero.Alive;
            leaderButton.GetComponent<Image>().color = isLeader ? new Color(.55f, .42f, .12f) : SoulUi.TabInactive;

            bool maxed = hero.ExperienceToNext <= 0;
            levelText.text = hero.LevelText;
            SoulUi.SetRatio(expBar, maxed ? 1 : hero.Experience / (float)Mathf.Max(1, hero.ExperienceToNext));
            expText.text = maxed ? "MAX" : $"{hero.Experience}/{hero.ExperienceToNext}";
            float maxHp = hero.Stats.Total(StatType.MaxHp), maxSt = hero.Stats.Total(StatType.MaxStamina), maxMp = hero.Stats.Total(StatType.MaxMp);
            SoulUi.SetHp(hpBar, hero); hpText.text = $"{hero.Hp:0}/{maxHp:0}";
            SoulUi.SetRatio(staminaBar, hero.Stamina / Mathf.Max(1, maxSt)); staminaText.text = $"{hero.Stamina:0}/{maxSt:0}";
            SoulUi.SetRatio(manaBar, hero.Mp / Mathf.Max(1, maxMp)); manaText.text = $"{hero.Mp:0}/{maxMp:0}";

            foreach (var entry in tabs) entry.Value.GetComponent<Image>().color = entry.Key == tab ? SoulUi.TabActive : SoulUi.TabInactive;
            SoulUi.SetLabel(tabs[Tab.Stats], "능력치");
            SoulUi.SetLabel(tabs[Tab.Souls], Session.Stash.Count > 0 ? $"영혼 ({Session.Stash.Count})" : "영혼");

            // The sheet (buffs, slots, gear) and the tab's body rebuild apart: the fight's buffs and statuses only touch
            // the body on the stats tab (their numbers), so the soul tab's cards stay put and take every click.
            string structure = Structure(hero), live = Live(hero);
            string nextSheet = structure + LiveMark + live;
            string nextBody = structure + LiveMark + (tab == Tab.Stats ? live : "") + (tab == Tab.Souls ? Stash() : "");
            if (nextSheet != sheetSignature && !Waits(nextSheet, sheetSignature))
            {
                sheetSignature = nextSheet;
                BuildSheetContent(hero);
            }
            // a plain loop (no lambda, no garbage) and the text only changes when the whole second does
            for (int t = 0; t < buffTimers.Count; t++)
            {
                var (text, owner, id) = buffTimers[t];
                int left = 0;
                for (int b = 0; b < owner.TimedBuffs.Count; b++)
                    if (owner.TimedBuffs[b].Id == id) { left = Mathf.Max(0, Mathf.CeilToInt(owner.TimedBuffs[b].Remaining)); break; }
                if (left == buffSeconds[t]) continue;
                buffSeconds[t] = left;
                text.text = TimeLeft(left);
            }
            if (nextBody == bodySignature || Waits(nextBody, bodySignature)) return;
            bodySignature = nextBody;

            // a rebuild caused by the battle (buff, kill) keeps the list where the player left it
            string nextView = $"{tab}|{heroIndex}|{details}";
            float keep = scroll != null && nextView == view ? scroll.content.anchoredPosition.y : 0;
            view = nextView;
            scroll = null;
            SoulUi.Clear(body);
            if (tab == Tab.Stats)
            {
                if (details) BuildDetails(hero);
                else BuildStats(hero);
            }
            else if (tab == Tab.Souls) BuildSouls(hero);
            else BuildCodex(hero);
            if (scroll != null) scroll.content.anchoredPosition = new Vector2(0, keep);
        }

        // Everything after this mark in a signature is what the battle changes by itself.
        const string LiveMark = "|~";
        static string Head(string signature) { int cut = signature.IndexOf(LiveMark, System.StringComparison.Ordinal); return cut < 0 ? signature : signature.Substring(0, cut); }

        // What the fight changes on its own waits while a tooltip is being read or a button is held down — a rebuild
        // would pull the tile out from under the mouse (a press released on a rebuilt card is no click). What the
        // player did (tab, mercenary, lock …) rebuilds at once.
        static bool Waits(string next, string shown)
            => shown != null && next != shown && Head(next) == Head(shown)
            && (SoulTooltip.IsOpen || Input.GetMouseButton(0) || Input.touchCount > 0);

        // What the player changes. Experience is left out on purpose: it changes every kill and only moves the EXP bar.
        string Structure(SoulMercenary hero)
        {
            var sb = new StringBuilder();
            sb.Append(tab).Append('|').Append(heroIndex).Append('|').Append(hero.Level);
            foreach (var soul in hero.Souls) sb.Append('|').Append(soul.Id).Append(soul.Grade).Append(hero.SoulLevel(soul));
            sb
              .Append('|').Append(hero.Equipment.Count).Append('|').Append(Session.Inventory.Count)
              .Append('|').Append(hero.PendingLevels).Append('|').Append(hero.Alive).Append('|').Append(Session.PreservationItems).Append('|').Append(hero.Codex.Count)
              .Append('|').Append(selectedDrop).Append('|').Append(details)
              .Append('|').Append(hero.LockVersion);
            return sb.ToString();
        }

        // What the fight changes on the mercenary: enchants, wounds, statuses, buffs.
        static string Live(SoulMercenary hero)
        {
            var sb = new StringBuilder();
            sb.Append(hero.ImbueRemaining > 0).Append('|').Append(hero.Wounds);
            foreach (var status in hero.Statuses) sb.Append('|').Append((int)status.Kind).Append(status.Grade);
            foreach (var buff in hero.TimedBuffs) sb.Append('|').Append(buff.Id);
            return sb.ToString();
        }

        // Souls dropping in the fight (only the soul tab shows them).
        string Stash()
        {
            var sb = new StringBuilder();
            foreach (var drop in Session.Stash) sb.Append('|').Append(drop.Soul.Id).Append(drop.Soul.Grade).Append(drop.Preserved);
            return sb.ToString();
        }

        // ── character sheet (dynamic parts) ──────────────────────

        void BuildSheetContent(SoulMercenary hero)
        {
            SoulUi.Clear(buffRow);
            buffTimers.Clear();
            buffSeconds.Clear();
            if (hero.Wounds > 0)
            {
                var chip = SoulKit.Tile(buffRow, SoulIconSet.Status(SoulStatus.Bleed), 80, SoulUi.Bad, $"{hero.Wounds}");
                SoulTooltip.Attach(chip, SoulIconSet.Status(SoulStatus.Bleed), $"부상 {hero.Wounds}/{SoulMercenary.MaxWounds}", () => new List<SoulLine>
                {
                    new SoulLine(SoulIconSet.Stat(StatType.MaxStamina), $"스태미나·MP 소모 +{SoulCombat.WoundCostStep * 100 * hero.Wounds:0}%"),
                    new SoulLine(SoulIconSet.Ui("lock"), $"행동 실패 확률 {SoulCombat.WoundFailChance(hero) * 100:0}% (부상 {SoulCombat.WoundFailFrom}부터)"),
                    new SoulLine(null, $"받은 피해가 최대 HP의 {SoulMercenary.WoundThreshold * 100:0}%만큼 쌓일 때마다 부상이 1 늘어납니다. 치유 마법·회복 포션·야영·성당에서만 낫습니다."),
                    new SoulLine(null, $"부상 {SoulMercenary.NoRegenWounds}부터 HP가 저절로 회복되지 않고, 부상 {SoulMercenary.BleedingWounds}는 HP가 계속 줄어듭니다."),
                });
            }
            foreach (var status in hero.Statuses)
            {
                var state = status;
                string name = SoulCombat.StatusName(state.Kind);
                var chip = SoulKit.Tile(buffRow, SoulIconSet.Status(state.Kind), 80, SoulUi.Bad, $"{state.Grade}");
                SoulTooltip.Attach(chip, () => SoulIconSet.Status(state.Kind), () => $"{name} Lv.{state.Grade} · {state.Remaining:0.0}초 남음", () => SoulDescribe.StatusLines(state));
            }
            if (hero.ImbueRemaining > 0 && hero.Imbue != null)
            {
                var chip = SoulKit.Tile(buffRow, SoulIconSet.Status(hero.Imbue.Kind), 80, SoulUi.Good);
                SoulTooltip.Attach(chip, () => SoulIconSet.Status(hero.Imbue.Kind), () => $"{hero.ImbueName} · {hero.ImbueRemaining:0.0}초 남음",
                    () => new[] { new SoulLine(null, "공격에 상태이상이 묻어 있습니다."), SoulDescribe.StatusLine(hero.Imbue, hero.Stats.Combat) });
            }
            foreach (var buff in hero.TimedBuffs)
            {
                if (buff.Id == SoulCombat.StatusBuffId) continue;
                // a refreshed buff is a new object under the same id (the sheet doesn't rebuild for it): look it up live
                var first = buff;
                string id = buff.Id;
                SoulTimedBuff Current() => hero.TimedBuffs.Find(b => b.Id == id) ?? first;
                bool debuff = SoulDescribe.IsDebuff(buff);
                bool fatigue = buff.Id == SoulFatigue.BuffId;
                var chip = SoulKit.Tile(buffRow, SoulDescribe.BuffIcon(buff, hero), 80, debuff ? SoulUi.Bad : SoulUi.Good,
                    fatigue ? SoulFatigue.Name(hero.Fatigue) : null);
                if (!fatigue && !SoulDescribe.Lasting(buff))
                {
                    // time left: a strip across the bottom, clock icon + number (no word to translate), ticking every frame
                    var strip = SoulUi.Panel("Time", chip, new Color(0, 0, 0, .72f), true);
                    strip.raycastTarget = false;
                    SoulUi.Place(strip.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(2, 2), new Vector2(-2, 26));
                    var clock = SoulUi.Icon(strip.transform, SoulIconSet.Ui("cooldown"), 18);
                    clock.raycastTarget = false;
                    SoulUi.Place(clock.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(5, -9), new Vector2(23, 9));
                    var time = SoulUi.Text(strip.transform, TimeLeft(buff.Remaining), 18, Color.white, TextAlignmentOptions.Center);
                    time.fontSize = 18;
                    time.fontStyle = FontStyles.Bold;
                    time.textWrappingMode = TextWrappingModes.NoWrap;
                    time.raycastTarget = false;
                    SoulUi.Place(time.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-2, 0));
                    buffTimers.Add((time, hero, id));
                    buffSeconds.Add(-1);
                }
                SoulTooltip.Attach(chip, () => SoulDescribe.BuffIcon(Current(), hero),
                    () => fatigue ? $"피로 {hero.Fatigue:0} · {SoulFatigue.Name(hero.Fatigue)}"
                        : SoulDescribe.Lasting(Current()) ? SoulDescribe.BuffName(Current(), hero) : $"{SoulDescribe.BuffName(Current(), hero)} · {Current().Remaining:0}초 남음",
                    () => BuffLines(Current()));
            }

            // equipment: fixed slots so the sheet keeps its shape; what the party carries unequipped is listed
            // six fixed slots (main, off hand, body, head, two accessories), framed in the item's grade colour
            SoulUi.Clear(equipmentRow);
            var slots = new List<(SoulEquipSlot slot, SoulItem item)>();
            foreach (SoulEquipSlot kind in System.Enum.GetValues(typeof(SoulEquipSlot)))
            {
                var worn = hero.Equipment.FindAll(e => e.Slot == kind);
                int count = kind == SoulEquipSlot.Accessory ? SoulCampaign.AccessorySlots : 1;
                for (int i = 0; i < count; i++) slots.Add((kind, i < worn.Count ? worn[i] : null));
            }
            foreach (var (kind, item) in slots)
            {
                bool filled = item != null;
                var slot = SoulUi.Framed("Equip", equipmentRow, filled ? SoulUi.TabInactive : new Color(.07f, .07f, .11f), filled ? item.GradeColor : new Color(.2f, .2f, .26f), 2);
                SoulUi.Layout(slot.gameObject, 72, 84);
                var icon = SoulUi.Icon(slot, filled ? SoulDescribe.ItemIcon(item) : SoulIconSet.Ui("equipment"), 52);
                icon.color = new Color(1, 1, 1, filled ? 1 : .25f);
                SoulUi.Place(icon.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-26, -58), new Vector2(26, -6));
                var label = SoulUi.Text(slot, SoulItemRules.SlotName(kind), 13, filled ? Color.white : new Color(.45f, .47f, .58f), TextAlignmentOptions.Center);
                label.fontSize = 18;
                SoulUi.FitLine(label, 14);
                SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(2, 2), new Vector2(-2, 26));
                if (!filled) continue;
                var shown = item;
                SoulTooltip.Attach(slot, SoulDescribe.ItemIcon(shown), shown.Name, () => SoulDescribe.EquipmentLines(shown, Rules, hero));
            }
            float load = hero.Stats.Total(StatType.LoadRatio);
            equipmentHint.text = $"{hero.GearWeight:0}/{SoulItemRules.CarryLimit(hero.Stats.Total(StatType.Strength)):0}kg {SoulItemRules.LoadName(load)}"
                + (Session.Inventory.Count > 0 ? $" · 전리품 {Session.Inventory.Count}개" : "");

            BuildSlots(hero);
        }

        static string TimeLeft(float seconds) => TimeLeft(Mathf.Max(0, Mathf.CeilToInt(seconds)));

        static string TimeLeft(int left)
        {
            return left >= 60 ? $"{left / 60}:{left % 60:00}" : left.ToString(); // numbers only: nothing for the translator to touch
        }

        List<SoulLine> BuffLines(SoulTimedBuff buff)
        {
            var lines = new List<SoulLine>();
            foreach (var bonus in buff.Bonuses)
                lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{SoulStatRules.CombatName(bonus.Stat)} {SoulUi.Colored(SoulDescribe.Signed(bonus.Stat, bonus.Value), (SoulDescribe.IsPenalty(bonus.Stat) ? bonus.Value > 0 : bonus.Value < 0) ? SoulUi.Bad : SoulUi.Good)}"));
            return lines;
        }

        List<SoulLine> LevelLines(SoulMercenary hero)
        {
            var lines = new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Ui("level"), hero.ExperienceToNext <= 0 ? "최대 레벨" : $"다음 레벨까지 {hero.ExperienceToNext - hero.Experience}"),
            };
            int next = (hero.Level / SoulMercenary.MilestoneLevels + 1) * SoulMercenary.MilestoneLevels;
            if (next <= SoulMercenary.MaxLevel) lines.Add(new SoulLine(SoulIconSet.Ui("soul"), $"Lv.{next}: 영혼 슬롯 +1"));
            if (hero.PendingLevels > 0) lines.Add(new SoulLine(SoulIconSet.Ui("level"), SoulUi.Colored($"레벨업 선택 {hero.PendingLevels}", SoulUi.Accent)));
            if (hero.LevelStats.Count > 0)
            {
                lines.Add(SoulLine.Title("레벨업 선택 스탯"));
                var parts = new List<string>();
                foreach (var entry in hero.LevelStats) parts.Add($"{SoulDescribe.Colored(Rules, entry.Key)} +{entry.Value:0}");
                lines.Add(new SoulLine(null, string.Join("  ", parts)));
            }
            return lines;
        }

        // Soul slots: absorbed souls show their monster (its Lv. in the corner), open slots glow, locked slots stay dark
        // with the level that opens them in front of the lock.
        void BuildSlots(SoulMercenary hero)
        {
            SoulUi.Clear(soulSlots);
            for (int i = 0; i < 1 + SoulMercenary.MaxLevel / SoulMercenary.MilestoneLevels; i++)
            {
                bool absorbed = i < hero.Souls.Count, open = i < hero.SoulSlots;
                if (absorbed)
                {
                    var soul = hero.Souls[i];
                    var tile = SoulSheetKit.MonsterTile(soulSlots, soul.Source, SoulSlot, $"Lv.{hero.SoulLevel(soul)}", new Color(.25f, .16f, .38f));
                    SoulUi.Layout(tile.gameObject, SoulSlot, SoulSlot);
                    SoulTooltip.Attach(tile, SoulIconSet.Ui("soul"), $"{soul.OriginMonster}의 영혼  <size=24>Lv.{hero.SoulLevel(soul)} · {soul.Grade}등급</size>", () => SoulLines(soul, hero, false));
                    continue;
                }
                var slot = SoulUi.Panel("Slot", soulSlots, open ? new Color(.16f, .14f, .26f) : new Color(.06f, .06f, .09f), true);
                slot.raycastTarget = true;
                SoulUi.Layout(slot.gameObject, SoulSlot, SoulSlot);
                int level = i * SoulMercenary.MilestoneLevels;
                if (open)
                {
                    var icon = SoulUi.Icon(slot.transform, SoulIconSet.Ui("soul"), 36);
                    icon.color = new Color(1, 1, 1, .35f);
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, .5f);
                }
                else
                {
                    // lock on top, the level that opens it underneath (side by side ran out of the slot)
                    var lockIcon = SoulUi.Icon(slot.transform, SoulIconSet.Ui("lock"), 24);
                    lockIcon.color = new Color(1, 1, 1, .5f);
                    SoulUi.Place(lockIcon.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-12, 2), new Vector2(12, 26));
                    var label = SoulUi.Text(slot.transform, $"Lv.{level}", 18, new Color(.62f, .64f, .76f), TextAlignmentOptions.Center);
                    label.fontStyle = FontStyles.Bold;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    SoulUi.FitLine(label, 14);
                    SoulUi.Place(label.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(2, -24), new Vector2(-2, 0));
                }
                SoulTooltip.Attach(slot, SoulIconSet.Ui(open ? "soul" : "lock"), open ? "빈 영혼 슬롯" : "잠긴 영혼 슬롯",
                    () => new[] { new SoulLine(null, open ? "영혼 탭에서 영혼을 흡수할 수 있습니다." : $"Lv.{level}에 열립니다.") });
            }
        }

        // ── tab: stats ───────────────────────────────────────────

        RectTransform Column(float left, float width)
        {
            var column = SoulUi.Rect("Column", body);
            SoulUi.Place(column, Vector2.zero, width > 0 ? new Vector2(0, 1) : Vector2.one, new Vector2(left, 0), new Vector2(width > 0 ? left + width : 0, 0));
            return column;
        }

        // A header strip at the top of a column and a scroll list filling the rest of it.
        RectTransform ScrollBelow(RectTransform column, float header)
        {
            var list = SoulUi.Scroll(column, out scroll);
            SoulUi.Place((RectTransform)scroll.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -header));
            return list;
        }

        RectTransform Header(RectTransform column, float height)
        {
            var header = SoulUi.Row(column, height, 10);
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(0, -height), Vector2.zero);
            return header;
        }

        void BuildStats(SoulMercenary hero)
        {
            // left: the six main stats, then the detail stats that matter most in a fight
            var left = Column(0, 640);
            SoulUi.Vertical(left.gameObject, 10);
            var head = SoulUi.Row(left, 44, 10);
            HeaderText(head, "기본 스탯", null);
            var more = SoulUi.Button(head, "상세 스탯", SoulUi.TabInactive, () => { details = true; Rebuild(); }, 20, SoulIconSet.Ui("expand"));
            SoulUi.Layout(more.gameObject, 150, 44);
            var grid = SoulUi.Flow(left, SoulSheetKit.StatTileSize, 12);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(grid, hero, stat, Rules);

            SoulSheetKit.Section(left, "주요 스탯", null);
            var keys = SoulUi.Flow(left, SoulSheetKit.StatRowSize, 8);
            foreach (var stat in SoulSheetKit.KeyStats) SoulSheetKit.StatRow(keys, hero, stat, Rules);

            // right: everything the mercenary can do; hovering explains each one in full
            var right = Column(660, 0);
            var top = Header(right, 48);
            HeaderText(top, "스킬", null);
            SoulSheetKit.Abilities(ScrollBelow(right, 56), hero, Rules, Rebuild);
        }

        static void HeaderText(Transform row, string title, string hint)
        {
            var label = SoulUi.Text(row, title, 26, SoulUi.SectionLbl, TextAlignmentOptions.MidlineLeft);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var note = SoulUi.Text(row, hint ?? "", 17, new Color(.55f, .58f, .7f), TextAlignmentOptions.MidlineLeft);
            note.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(note.gameObject, -1, -1, 1);
        }

        // ── stats: details ───────────────────────────────────────

        // Every stat on one screen, grouped by what it is for, four columns (shared with the village's 세부 스탯).
        void BuildDetails(SoulMercenary hero)
        {
            var whole = Column(0, 0);
            var top = Header(whole, 48);
            var back = SoulUi.Button(top, "돌아가기", SoulUi.TabInactive, () => { details = false; Rebuild(); }, 20, SoulIconSet.Ui("fold"));
            SoulUi.Layout(back.gameObject, 160, 44);
            HeaderText(top, "상세 스탯", null);
            SoulSheetKit.Details(ScrollBelow(whole, 60), hero, Rules);
        }

        // ── stats: skills ────────────────────────────────────────

        List<SoulLine> PatternLines(SoulMercenary hero, SoulPatternData pattern) => PatternTooltip(hero, pattern, Rules);

        // A pattern's tooltip for a mercenary (the numbers come from its stats). Shared with the village.
        // shape: the area as a short line (a skill's tooltip puts it in its description instead). level: the action skill's
        // level share of the boost, shown inside the formula (base and stat factors) rather than after it.
        public static List<SoulLine> PatternTooltip(SoulMercenary hero, SoulPatternData pattern, SoulStatRules rules, bool shape = true, float level = 1)
        {
            var stats = hero.Stats.Combat;
            SoulCombat.PatternCost(hero, pattern, out float stamina, out float mana);
            var boost = hero.Boost(pattern);
            var lines = new List<SoulLine>
            {
                SoulDescribe.UseLine(stamina, mana, 0, pattern.ActionTime / (SoulCombat.ActionSpeed(hero) * boost.SpeedScale), pattern.Cooldown * boost.CooldownScale),
                SoulLine.Title("효과"),
            };
            if (pattern.Category == SoulPatternCategory.Attack && !pattern.CastsSkills)
            {
                // what it really hits for: the formula times what its talents and level add
                float dealt = pattern.Damage.Evaluate(stats) * boost.DamageScale, rest = boost.DamageScale / level;
                string why = Mathf.Abs(rest - 1) >= .005f ? $" × {rest * 100:0}% {(level > 1 ? "재능" : "재능·레벨")}" : "";
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.Attack), $"{SoulDescribe.School(pattern.DamageSchool)}·{SoulDescribe.Kind(pattern.DamageKind)} 피해 {SoulDescribe.Big($"{dealt:0.#}")}"
                    + SoulDescribe.Small($"  ({SoulDescribe.FormulaParts(pattern.Damage, rules, level)}){why}")));
                if (pattern.Pierce.Terms.Length > 0 || pattern.Pierce.Flat > 0)
                    lines.Add(new SoulLine(SoulIconSet.Ui("pierce"), $"방어 관통 {SoulDescribe.Formula(pattern.Pierce, rules, stats)}"));
            }
            if (pattern.Category == SoulPatternCategory.Attack && shape)
                lines.Add(new SoulLine(SoulIconSet.Ui("range"), SoulDescribe.PatternShape(pattern) + $" · 사거리 {pattern.Range:0.#}칸"));
            if (pattern.CastsSkills) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxMp), "쓸 수 있는 공격 마법 중 가장 강한 것을 MP로 시전합니다. MP가 부족하면 거리를 두고 회복을 기다립니다."));
            if (pattern.Category == SoulPatternCategory.Defense)
            {
                string mode = pattern.DefenseMode == SoulDefenseMode.Guard ? $"피해를 {pattern.GuardMultiplier * 100:0}%로 줄입니다."
                    : pattern.DefenseMode == SoulDefenseMode.Dodge ? $"공격을 읽어내면 {pattern.RollDistance:0.#}칸 옆으로 비켜섭니다. 확률이 아니라, 범위 밖으로 나가면 완전히 피합니다. {ReactionText(hero)}"
                    : pattern.DefenseMode == SoulDefenseMode.Roll ? $"공격을 읽어내면 {pattern.RollDistance:0.#}칸 굴러 빠져나갑니다 (회피보다 먼저 시도). 확률이 아니라, 범위 밖으로 나가면 완전히 피합니다. {ReactionText(hero)}"
                    : pattern.DefenseMode == SoulDefenseMode.Followup ? $"회피·구르기·거리 벌리기로 공격을 피하면 {pattern.FollowupWindow:0.#}초 안의 다음 공격이 곧바로 나갑니다. 그 공격은 스태미나를 쓰지 않고 피해 ×{pattern.FollowupMultiplier:0.##}."
                    : pattern.DefenseMode == SoulDefenseMode.Counter ? $"근접 공격을 {pattern.GuardMultiplier * 100:0}%로 받고 {pattern.Damage.Evaluate(stats):0} 피해로 받아칩니다."
                    : "뒤쪽 아군을 노린 원거리 공격을 더 자주 대신 맞습니다 (가림 확률 ×1.6).";
                lines.Add(new SoulLine(SoulIconSet.Category(SoulPatternCategory.Defense), mode));
            }
            if (pattern.Category == SoulPatternCategory.Movement)
                lines.Add(new SoulLine(SoulIconSet.Category(SoulPatternCategory.Movement), MoveStyleText(pattern.MoveStyle)));
            if (pattern.FreeRetreat) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxStamina), "공격 직후 물러나는 걸음은 스태미나를 쓰지 않습니다."));
            if (pattern.Category == SoulPatternCategory.Chain) lines.Add(new SoulLine(SoulDescribe.PatternIcon(pattern), ChainText(pattern, stats, rules)));
            if (pattern.Category == SoulPatternCategory.Encounter)
                lines.Add(new SoulLine(SoulIconSet.Category(SoulPatternCategory.Encounter), "적을 처음 발견했을 때 발동합니다."));
            if (pattern.Ambush)
                lines.Add(new SoulLine(SoulIconSet.Ui("leap"), $"{pattern.Range:0.#}칸 안의 대상 등 뒤로 순간이동해 공격 · 배후 피해 ×{pattern.BackstabMultiplier:0.##}"));
            if (pattern.Category == SoulPatternCategory.Support) SupportLines(lines, hero, pattern, level);
            else if (pattern.Status != null && pattern.Status.Kind != SoulStatus.None) lines.Add(SoulDescribe.StatusLine(pattern.Status, stats));
            if (pattern.Knockback > 0) lines.Add(new SoulLine(SoulIconSet.Ui("knockback"), $"넉백 {pattern.Knockback:0.#}칸"));
            if (pattern.AreaRadius > 0) lines.Add(new SoulLine(SoulIconSet.Ui("range"), $"주변 {pattern.AreaRadius:0.#}칸 안의 다른 적도 75% 피해"));


            return lines;
        }

        static void SupportLines(List<SoulLine> lines, SoulMercenary hero, SoulPatternData pattern, float level = 1)
        {
            var stats = hero.Stats.Combat;
            string who = pattern.SupportTarget == SoulSupportTarget.Self ? "자신"
                : pattern.SupportTarget == SoulSupportTarget.Allies ? (pattern.Heals ? $"{pattern.SupportRadius:0.#}칸 안에서 가장 다친 아군" : $"{pattern.SupportRadius:0.#}칸 안의 아군")
                : pattern.Range > 0 ? "대상" : $"{pattern.SupportRadius:0.#}칸 안의 적";
            // 치유·강화 효과 of its talent and level (신성 마법 → 기도)
            float support = hero.Boost(pattern).SupportScale;
            string why = Mathf.Abs(support - 1) >= .005f ? SoulDescribe.Small($"  × {support * 100:0}% 재능·레벨") : "";
            string when = pattern.UseWhen == SoulUseWhen.InCombat ? "전투 중" : pattern.UseWhen == SoulUseWhen.OutOfCombat ? "전투가 없을 때" : "언제든";
            lines.Add(new SoulLine(SoulIconSet.Ui("trigger"), $"{when} 사용 · 대상: {who}"));
            if (pattern.HealRatio > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxHp), $"최대 HP의 {pattern.HealRatio * support * 100:0.#}% 회복" + why + (pattern.UseBelow < .95f ? $" · HP {pattern.UseBelow * 100:0}% 아래일 때" : "")));
            if (pattern.Heal != null && pattern.Heals && pattern.HealRatio <= 0)
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxHp), $"HP 회복 {SoulDescribe.Big($"{Mathf.Max(0, pattern.Heal.Evaluate(stats)) * support:0.#}")}" + SoulDescribe.Small($"  ({SoulDescribe.FormulaParts(pattern.Heal, SoulCampaign.Current?.Rules, level)})")
                    + (level > 1 ? (Mathf.Abs(support / level - 1) >= .005f ? SoulDescribe.Small($"  × {support / level * 100:0}% 재능") : "") : why) + (pattern.UseBelow < .95f ? $" · HP {pattern.UseBelow * 100:0}% 아래일 때" : "")));
            if (pattern.SpellFocus)
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.SpellPower), $"공격 주문을 쓸 수 없을 때(MP 부족·재사용 대기) 집중 1 — 최대 {SoulDungeonSession.MaxFocus} · 다음 공격 주문이 모두 써서 집중 1당 위력 +{SoulDungeonSession.FocusPerStack * 100:0}%"));
            if (pattern.MaxStacks > 1)
                lines.Add(new SoulLine(SoulIconSet.Ui("buff"), $"쓸 때마다 한 번 더 겹칩니다 (최대 {pattern.MaxStacks}중첩) · 시간 갱신"));
            if (pattern.StaminaRatio > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxStamina), $"최대 스태미나의 {pattern.StaminaRatio * 100:0.#}% 회복" + (pattern.UseBelow < .95f ? $" · 스태미나 {pattern.UseBelow * 100:0}% 아래일 때" : "")));
            if (pattern.ManaRatio > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxMp), $"최대 MP의 {pattern.ManaRatio * 100:0.#}% 회복" + (pattern.UseBelow < .95f ? $" · MP {pattern.UseBelow * 100:0}% 아래일 때" : "")));
            foreach (var buff in pattern.Buffs)
                lines.Add(new SoulLine(SoulIconSet.Stat(buff.Stat), $"{SoulStatRules.CombatName(buff.Stat)} {SoulUi.Colored(SoulDescribe.Signed(buff.Stat, buff.Amount.Evaluate(stats) * support), SoulUi.Good)}" + why
                    + $" · {pattern.BuffDuration.Evaluate(stats):0.#}초"));
            if (pattern.Imbue != null && pattern.Imbue.Kind != SoulStatus.None)
            {
                lines.Add(new SoulLine(SoulIconSet.Ui("buff"), $"{pattern.ImbueDuration.Evaluate(stats):0.#}초 동안 공격에 묻어 나감"));
                lines.Add(SoulDescribe.StatusLine(pattern.Imbue, stats));
            }
            if (pattern.SupportTarget == SoulSupportTarget.Enemies && pattern.Status != null && pattern.Status.Kind != SoulStatus.None)
                lines.Add(SoulDescribe.StatusLine(pattern.Status, stats));
        }

        static string ChainText(SoulPatternData chain, UnitStat stats, SoulStatRules rules)
        {
            string follow = $"{chain.FollowupWindow:0.#}초 안의 다음 공격이 " + (chain.FollowupInstant ? "곧바로 나가고 " : "")
                + "스태미나를 쓰지 않음" + (chain.FollowupMultiplier > 1 ? $" · 피해 ×{chain.FollowupMultiplier:0.##}" : "")
                + (chain.FollowupArmorIgnore > 0 ? $" · 방어력 {chain.FollowupArmorIgnore * 100:0}% 무시" : "");
            switch (chain.ChainTrigger)
            {
                case SoulChainTrigger.Evade: return "회피·구르기·거리 벌리기로 피하면 " + follow;
                case SoulChainTrigger.Guard: return "방패 막기로 막으면 " + follow;
                case SoulChainTrigger.Combo: return $"같은 대상을 {chain.ComboHits}번 맞히면 " + follow;
                default: return $"구르기가 끝날 때 주변 {chain.StrikeRadius:0.#}칸 안의 적을 벱니다 · 피해 {SoulDescribe.Formula(chain.Damage, rules, stats)}";
            }
        }


        // Agility is the gate on evasion: an attack can only be evaded if it is read inside its wind-up.
        static string ReactionText(SoulMercenary hero)
            => $"민첩 {hero.Stats.Total(StatType.Agility):0} → 반응 {SoulDungeonSession.ReactionTime(hero):0.0#}초: 예고가 이보다 긴 공격만 피할 수 있습니다.";

        static string MoveStyleText(SoulMoveStyle style)
        {
            switch (style)
            {
                case SoulMoveStyle.KeepDistance: return "공격 사거리 안에서 거리를 두고, 너무 가까우면 물러납니다. 읽어낸 공격 범위에서 한 걸음 빠져나가는 회피로도 씁니다.";
                case SoulMoveStyle.Flank: return "적을 계속 응시한 채 좌우로 곡선을 그리며 돕니다. 적의 측면에 서면 피해 +25%.";
                case SoulMoveStyle.Kite: return "치고 빠지기: 공격 직후 적이 가까우면 한 걸음 물러납니다. 읽어낸 공격 범위에서 빠져나가는 회피로도 씁니다.";
                case SoulMoveStyle.Rush: return "돌입: 2칸 넘게 떨어진 적에게 45% 빠르게 달려듭니다.";
                case SoulMoveStyle.Escort: return "호위: 공격받는 후열 아군과 적 사이를 막아섭니다.";
                default: return "가장 짧은 길로 접근합니다.";
            }
        }

        // ── tab: souls ───────────────────────────────────────────

        void BuildSouls(SoulMercenary hero)
        {
            var left = Column(0, 540);
            var top = Header(left, 48);
            HeaderText(top, "영혼 임시 보관함", $"영혼석 {Session.PreservationItems}개");
            // two lines at this width: its own room above the list (the list used to cover the second line)
            var note = SoulUi.Text(left, "흡수하지 않은 영혼은 던전을 나가면 사라집니다.\n영혼석을 쓰면 남습니다.", 18, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Place(note.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -132), new Vector2(0, -54));
            var list = ScrollBelow(left, 140);

            var right = Column(560, 0);
            SoulUi.Vertical(right.gameObject, 10);

            if (Session.Stash.Count == 0)
            {
                var empty = SoulUi.Row(list, 120, 16);
                SoulUi.Icon(empty, SoulIconSet.Ui("soul"), 96).color = new Color(1, 1, 1, .4f);
                SoulUi.Text(empty, "아직 얻은 영혼이 없습니다.\n몬스터를 처치하면 낮은 확률로 영혼이 떨어집니다.", 22, SoulUi.SubText);
                return;
            }
            selectedDrop = Mathf.Clamp(selectedDrop, 0, Session.Stash.Count - 1);
            // square icons: the monster, its grade in the corner, a preserved one with the soul stone's mark; the name
            // and what it gives are on the right
            var grid = SoulUi.Flow(list, new Vector2(124, 124), 10);
            for (int i = 0; i < Session.Stash.Count; i++)
            {
                int index = i;
                var drop = Session.Stash[i];
                var card = SoulSheetKit.MonsterTile(grid, drop.Soul.Source, 124, $"{drop.Soul.Grade}등급", i == selectedDrop ? SoulUi.TabActive : SoulUi.SlotBg);
                if (drop.Preserved)
                {
                    var mark = SoulUi.Icon(card, SoulIconSet.Ui("preserve"), 30);
                    mark.raycastTarget = false;
                    SoulUi.Place(mark.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(5, -35), new Vector2(35, -5));
                }
                SoulUi.Clickable(card.gameObject).onClick.AddListener(() => { selectedDrop = index; Rebuild(); });
            }

            var chosen = Session.Stash[selectedDrop];
            var head = SoulUi.Row(right, 96, 14);
            var face = SoulUi.Panel("Face", head, SoulUi.SlotBg, true);
            SoulUi.Layout(face.gameObject, 96, 96);
            SoulKit.MonsterPicture(face.rectTransform, chosen.Soul.Source, 96);
            var title = SoulUi.Text(head, $"<b>{chosen.Soul.OriginMonster}의 영혼</b>\n<size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>{chosen.Soul.Grade}등급" + (chosen.Preserved ? " · 보존됨" : "") + "</color></size>", 30, Color.white);
            SoulUi.Layout(title.gameObject, -1, -1, 1);

            SoulSheetKit.Section(right, $"{hero.Name}에게 흡수하면", null);
            foreach (var line in SoulLines(chosen.Soul, hero, true)) SoulSheetKit.Line(right, line.Icon, line.Text, Color.white);

            string blocked = Session.AbsorbBlockReason(hero, chosen);
            if (blocked != null) SoulSheetKit.Line(right, SoulIconSet.Ui("lock"), blocked, SoulUi.Bad);
            var actions = SoulUi.Row(right, 70, 12);
            var absorb = SoulUi.Button(actions, $"{hero.Name}에게 흡수", SoulUi.TabActive, () => Session.Absorb(hero, chosen), 24, SoulIconSet.Ui("soul"));
            absorb.interactable = blocked == null;
            SoulUi.Layout(absorb.gameObject, -1, -1, 1);
            var preserve = SoulUi.Button(actions, $"영혼석 사용 ({Session.PreservationItems})", SoulUi.TabInactive, () => Session.Preserve(chosen), 24, SoulIconSet.Ui("preserve"));
            preserve.interactable = !chosen.Preserved && Session.PreservationItems > 0;
            SoulUi.Layout(preserve.gameObject, -1, -1, 1);
            SoulSheetKit.Line(right, SoulIconSet.Ui("lock"), "흡수한 영혼은 되돌릴 수 없습니다.", SoulUi.SubText);
        }

        // What a soul gives, as icon lines, judged against a specific mercenary. absorbing: the stash's preview - a soul
        // it already holds shows what the next level raises its stats to.
        List<SoulLine> SoulLines(SoulData soul, SoulMercenary hero, bool absorbing)
        {
            var lines = new List<SoulLine>();
            int held = hero.SoulLevel(soul);
            bool raise = absorbing && held > 0 && hero.SoulLevelBlock(soul, Session?.SoulCap ?? int.MaxValue) == null;
            if (raise) lines.Add(new SoulLine(SoulIconSet.Ui("soul"), $"영혼 Lv.{held} → {SoulUi.Colored($"Lv.{held + 1}", SoulUi.Good)}"));
            foreach (var bonus in soul.CharacteristicStats)
            {
                float now = bonus.Value * HeroStatPipeline.SoulScaleFor(hero, soul, Mathf.Max(1, held));
                string value = raise ? $"+{now:0} → {SoulUi.Colored($"+{bonus.Value * HeroStatPipeline.SoulScaleFor(hero, soul, held + 1):0}", SoulUi.Good)}" : SoulUi.Colored($"+{now:0}", SoulUi.Good);
                lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{SoulDescribe.Colored(Rules, bonus.Stat)} {value}"));
            }
            foreach (var grant in soul.Talents)
                if (grant.Talent != null) lines.Add(new SoulLine(SoulDescribe.TalentIcon(grant.Talent), $"재능 {grant.Talent.Name} Lv.{grant.Tier}"));
            foreach (var skill in soul.ActiveSkills)
            {
                if (skill == null) continue;
                string core = soul.CoreSkill == skill ? " [핵심]" : "";
                string block = hero.SkillBlock(skill);
                string state = hero.AllActiveSkills().Contains(skill) ? SoulUi.Colored("이미 보유", SoulUi.SubText) : block != null ? SoulUi.Colored(block, SoulUi.Bad) : SoulDescribe.Small(SoulDescribe.SkillSummary(hero, skill));
                lines.Add(new SoulLine(skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), $"액티브 {skill.SkillName}{core}  {state}"));
            }
            foreach (var passive in soul.Passives)
                if (passive != null) lines.Add(new SoulLine(passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), $"패시브 {passive.SkillName}  " + SoulDescribe.Small(SoulDescribe.PassiveSummary(hero, passive, Rules))));
            if (!Mathf.Approximately(soul.HeightMultiplier, 1)) lines.Add(new SoulLine(SoulIconSet.Ui("height"), $"키 {soul.HeightMultiplier * 100:0}%"));
            if (!Mathf.Approximately(soul.WeightMultiplier, 1)) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.BodyWeight), $"몸무게 {soul.WeightMultiplier * 100:0}% → {hero.Stats.Weight * soul.WeightMultiplier:0}kg"));
            if (!string.IsNullOrEmpty(soul.Appearance.Body) || !string.IsNullOrEmpty(soul.Appearance.Head)) lines.Add(new SoulLine(SoulIconSet.Ui("look"), "외형 변화"));
            return lines;
        }

        // ── tab: bestiary ────────────────────────────────────────

        // Every species this mercenary has helped defeat: its first defeat paid ten times the experience.
        void BuildCodex(SoulMercenary hero)
        {
            var whole = Column(0, 0);
            var top = Header(whole, 48);
            HeaderText(top, $"몬스터 도감 {hero.Codex.Count}종", "처음 쓰러뜨린 종류는 경험치 ×10, 그 뒤로는 ×1");
            var list = ScrollBelow(whole, 56);
            if (hero.Codex.Count == 0) { SoulSheetKit.Line(list, SoulIconSet.Ui("map"), "아직 쓰러뜨린 몬스터가 없습니다.", SoulUi.SubText); return; }
            var entries = new List<SoulCodexEntry>(hero.Codex.Values);
            entries.Sort((a, b) => b.Defeated.CompareTo(a.Defeated));
            var grid = SoulUi.Flow(list, new Vector2(535, 150), 10);
            foreach (var entry in entries)
            {
                var monster = entry.Monster;
                var card = SoulUi.Panel("Monster", grid, SoulUi.SlotBg, true);
                var picture = SoulUi.Rect("Picture", card.transform);
                SoulUi.Place(picture, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -44), new Vector2(98, 44)); // centred in the taller card
                SoulKit.MonsterPicture(picture, monster, 88);
                string kind = monster.Guardian ? SoulUi.Colored("  보스", SoulUi.Bad) : monster.Elite ? SoulUi.Colored("  엘리트", SoulUi.Accent) : "";
                var patterns = new List<string>();
                foreach (var pattern in monster.Patterns) if (pattern != null) patterns.Add(pattern.Id);
                // each named pattern once; what only the enraged rotation has, in red
                var named = new HashSet<string>();
                foreach (var telegraph in monster.Telegraphs) if (telegraph != null && named.Add(telegraph.SkillName)) patterns.Add(telegraph.SkillName);
                if (monster.CanEnrage)
                    foreach (var telegraph in monster.EnrageTelegraphs)
                        if (telegraph != null && named.Add(telegraph.SkillName)) patterns.Add(SoulUi.Colored(telegraph.SkillName, SoulUi.Bad));
                string soul = monster.DroppedSoul != null ? $"영혼 {SoulDungeonSession.BaseSoulChance(monster) * 100:0.##}%" : "영혼 없음";
                var text = SoulUi.Text(card.transform,
                    $"<b>{monster.Name}</b>{kind}\n<size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>함께 처치 {entry.Defeated} · 직접 {entry.Kills} · {entry.FirstFloor}층에서 처음\n{soul}\n{string.Join(", ", patterns)}</color></size>",
                    23, Color.white, TextAlignmentOptions.TopLeft);
                text.overflowMode = TextOverflowModes.Ellipsis;
                SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(108, 8), new Vector2(-10, -8));
            }
        }
    }
}
