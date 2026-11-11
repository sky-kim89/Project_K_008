using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 무기고: 장비 ─────────────────────────────────────────────
    // Every piece of gear in one place. Left, the mercenaries at home (a + on those the storehouse has something
    // better for); in the middle the picked one's paper doll, 자동 장착, its six main stats and its combat numbers; on
    // the right the storehouse as icons, by slot. A tap on a piece only picks it: the doll gives way to the piece and
    // how it compares with what it would replace, the numbers below show the change, and 장착 puts it on (what comes
    // off comes back here) — a stray tap never swaps gear. No tooltip over the storehouse (it hid half the screen);
    // hovering a piece with the mouse previews the numbers. A doll slot narrows the
    // storehouse to it. 일괄 판매 is a mode of its own: the middle turns into the picking tools and a tap marks pieces
    // instead. Supplies and kept souls are in the shop (상점 → 보관품). The mercenary sheet's gear slots open this on
    // that mercenary and slot.

    public sealed class SoulStoragePopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Storage;

        const float RailWidth = 150, DollWidth = 640, Gap = 16, GearTile = 96, DollHeight = 450, DollSlot = 92, StatHeight = 52;
        static readonly StatType[] KeyStats = { StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.Attack, StatType.Armor, StatType.SpellPower,
                                                StatType.Accuracy, StatType.Evasion, StatType.ActionSpeed };

        SoulMercenary hero;                                           // whose gear is shown
        SoulEquipSlot? filter;                                        // the storehouse narrowed to a slot (a doll slot or a tab)
        int accessory;                                                // which accessory slot, when narrowed to accessories
        SoulItem chosen;                                              // the storehouse piece picked to look at (장착 puts it on)
        bool bulk;                                                   // 일괄 판매 mode
        readonly HashSet<SoulItem> marked = new HashSet<SoulItem>(); // picked for 일괄 판매
        readonly List<(StatType stat, TextMeshProUGUI text)> numbers = new List<(StatType, TextMeshProUGUI)>();

        bool Shop => Campaign.Level(SoulBuildingKind.Shop) > 0;

        // The armoury on this mercenary (and slot): the mercenary sheet's gear slots, the village's 무기고 counter.
        public static void OpenGear(SoulMercenary hero = null, SoulEquipSlot? slot = null, int index = 0)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            var popup = PopupManager.Instance.Open<SoulStoragePopup>(PopupType.SoulStorage);
            if (popup == null) return;
            if (hero != null) popup.hero = hero;
            popup.filter = slot;
            popup.accessory = index;
            popup.bulk = false;
            popup.chosen = null;
            popup.marked.Clear();
            popup.ShowTab(0);
        }

        protected override void TabChosen(int index) { bulk = false; chosen = null; marked.Clear(); }

        protected override void BuildBody(RectTransform body, int tab)
        {
            numbers.Clear();
            marked.RemoveWhere(item => !Campaign.Inventory.Contains(item));
            if (hero == null || !Campaign.Roster.Contains(hero)) hero = Campaign.Roster.Count > 0 ? Campaign.Roster[0] : null;
            if (Campaign.Inventory.Count == 0) bulk = false;
            if (chosen != null && (bulk || !Campaign.Inventory.Contains(chosen) || (filter != null && chosen.Slot != filter))) chosen = null;

            Rail(SoulKit.Scroll(Column(body, 0, RailWidth)));
            var middle = Column(body, RailWidth + Gap, DollWidth);
            if (bulk) BulkPanel(SoulKit.Side(middle));
            else if (hero != null) HeroPanel(SoulKit.Scroll(middle));
            Store(SoulKit.Scroll(Column(body, RailWidth + Gap + DollWidth + Gap, 0)));
        }

        // ── the mercenaries ──────────────────────────────────────

        void Rail(Transform rail)
        {
            var cards = SoulKit.FitGrid(rail, RailWidth - 20, 150, 8, 1);
            foreach (var who in Campaign.Roster)
            {
                var one = who;
                var card = SoulUi.Framed("Hero", cards, who == hero ? new Color(.12f, .14f, .23f, 1f) : SoulKit.CardBg, who == hero ? SoulUi.Accent : SoulUi.PanelBorder, who == hero ? 4 : 2);
                var face = SoulUi.Portrait(card, SoulPortraits.For(who), 100, SoulIconSet.Ui("race"), 2.4f, .34f);
                face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
                face.anchoredPosition = new Vector2(0, -8);
                face.sizeDelta = new Vector2(100, 100);
                var name = SoulUi.Name(card, who.Name, Color.white);
                SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(4, 4), new Vector2(-4, 4 + SoulUi.NameHeight));
                if (Campaign.NextUpgrade(who, out _) != null)
                {
                    var mark = BetterMark(card, 100);
                    mark.anchorMin = mark.anchorMax = mark.pivot = Vector2.one;
                    mark.anchoredPosition = new Vector2(-4, -4);
                }
                card.GetComponent<Image>().raycastTarget = true;
                SoulUi.Clickable(card.gameObject).onClick.AddListener(() => { hero = one; Refresh(); });
            }
        }

        // The picked one: name, the doll (a slot narrows the storehouse; again: everything), 자동 장착, the six main
        // stats (in their colours) and the combat numbers, three to a line; the load beside the title.
        void HeroPanel(Transform column)
        {
            var who = SoulUi.Text(column, Brief(hero), 26, Color.white);
            SoulUi.FitLine(who, 18);
            SoulUi.Layout(who.gameObject, -1, 44);
            if (chosen != null) PieceCard(column, chosen);
            else
            {
                var doll = Paperdoll(column, hero, (slot, index) => filter == slot && (slot != SoulEquipSlot.Accessory || index == accessory),
                    (slot, index, shown) =>
                    {
                        bool same = filter == slot && (slot != SoulEquipSlot.Accessory || index == accessory);
                        filter = same ? (SoulEquipSlot?)null : slot;
                        accessory = index;
                        Refresh();
                    }, DollHeight, DollSlot);
                var auto = (RectTransform)AutoEquipButton(doll, hero).transform;
                auto.anchorMin = auto.anchorMax = new Vector2(.2f, .87f);
                auto.sizeDelta = new Vector2(170, 76);
                auto.anchoredPosition = Vector2.zero;
            }

            var rules = Campaign.Rules;
            SoulKit.Section(column, "능력치", LoadText(hero));
            var main = SoulKit.FitGrid(column, 180, StatHeight, 8, 3);
            foreach (var stat in SoulSheetKit.MainStats)
            {
                var id = stat;
                var box = StatBox(main, SoulIconSet.Stat(stat), "", SoulDescribe.StatColor(rules, stat), StatHeight);
                numbers.Add((stat, box.GetComponentInChildren<TextMeshProUGUI>()));
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }
            var combat = SoulKit.FitGrid(column, 180, StatHeight, 8, 3);
            foreach (var stat in KeyStats)
            {
                var id = stat;
                var box = StatBox(combat, SoulIconSet.Stat(stat), "", Color.white, StatHeight);
                numbers.Add((stat, box.GetComponentInChildren<TextMeshProUGUI>()));
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulStatRules.CombatName(id), () => SoulDescribe.CombatTooltip(hero, id, rules));
            }
            Preview(chosen);
            HeroWounds(column, hero, true);
        }

        // The picked piece in the doll's place: its picture and name, 장착 (닫기: back to the doll), then how it
        // compares with what it would replace — the old tooltip, laid in the column instead of over the screen.
        void PieceCard(Transform column, SoulItem piece)
        {
            string block = SoulCampaign.EquipBlock(hero, piece);
            var lines = SoulDescribe.GearCompareLines(piece, SoulCampaign.Replaced(hero, piece, ReplaceFor(piece)), Campaign.Rules, block);
            var card = SoulUi.Panel("Piece", column, new Color(.04f, .045f, .08f, 1f), true).rectTransform;
            SoulUi.Vertical(card.gameObject, 8, 14);

            var top = SoulUi.Row(card, GearTile, 14);
            var tile = SoulKit.Tile(top, ItemIcon(piece), GearTile, piece.GradeColor);
            OptionMarks(tile, piece, GearTile);
            SpecialMarks(tile, piece, GearTile);
            var texts = SoulUi.Rect("Texts", top);
            SoulUi.Vertical(texts.gameObject, 2);
            SoulUi.Layout(texts.gameObject, -1, -1, 1);
            var name = SoulUi.Text(texts, $"<b>{SoulDescribe.ItemName(piece)}</b>", 24, Color.white, TextAlignmentOptions.BottomLeft);
            SoulUi.FitLine(name, 18);
            SoulUi.Layout(name.gameObject, -1, 44);
            var sub = SoulUi.Text(texts, lines[0].Text, 18, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Layout(sub.gameObject, -1, 44);

            var actions = SoulUi.Row(card, 56, 8);
            var equip = SoulKit.Action(actions, "장착", SoulUi.Accent, block == null,
                () => { Message = Campaign.Equip(hero, piece, ReplaceFor(piece)) ? null : "장착할 수 없습니다"; chosen = null; Refresh(); }, 56);
            SoulUi.Layout(equip.gameObject, -1, 56, 1);
            var close = SoulKit.Action(actions, "닫기", SoulUi.TabInactive, true, () => { chosen = null; Refresh(); }, 56);
            SoulUi.Layout(close.gameObject, 130, 56);

            lines.RemoveAt(0);
            SoulKit.Lines(card, lines);
        }

        // The numbers as they are, or — a piece hovered — with what putting it on would change beside them.
        void Preview(SoulItem item)
        {
            if (hero == null || numbers.Count == 0) return;
            SoulMercenary before = null, after = null;
            if (item != null && SoulCampaign.EquipBlock(hero, item) == null) (before, after) = Campaign.SwapCopies(hero, item, ReplaceFor(item));
            foreach (var (stat, text) in numbers)
            {
                if (text == null) continue;
                string shown = $"<b>{SoulDescribe.Value(stat, SoulDescribe.CombatValue(hero, stat))}</b>";
                if (before != null)
                {
                    float change = SoulDescribe.CombatValue(after, stat) - SoulDescribe.CombatValue(before, stat);
                    if (Mathf.Abs(change) >= .005f)
                        shown += " " + SoulUi.Colored(SoulDescribe.Signed(stat, change), SoulDescribe.IsPenalty(stat) == change > 0 ? SoulUi.Bad : SoulUi.Good);
                }
                text.text = shown;
            }
        }

        // ── the storehouse ───────────────────────────────────────

        // An accessory replaces the picked accessory slot's piece, or else the one it is worth most over.
        SoulItem ReplaceFor(SoulItem item)
        {
            if (item.Slot != SoulEquipSlot.Accessory || hero == null) return null;
            if (filter == SoulEquipSlot.Accessory)
            {
                var chosen = SlotItem(hero, SoulEquipSlot.Accessory, accessory);
                if (chosen != null) return chosen;
            }
            SoulCampaign.UpgradeGain(hero, item, out var replace);
            return replace;
        }

        static readonly SoulEquipSlot[] SlotTabs = { SoulEquipSlot.MainHand, SoulEquipSlot.OffHand, SoulEquipSlot.Body, SoulEquipSlot.Head, SoulEquipSlot.Accessory };

        void Store(Transform column)
        {
            var head = SoulKit.Section(column, "보관 장비", $"{Campaign.Inventory.Count}/{Campaign.StorageCapacity}");
            var mode = SoulUi.Button(head, bulk ? "일괄 판매 닫기" : "일괄 판매", bulk ? SoulUi.TabActive : new Color(.55f, .38f, .1f),
                () => { bulk = !bulk; marked.Clear(); Refresh(); }, 18, SoulIconSet.Ui("gold"));
            mode.interactable = bulk || (Shop && Campaign.Inventory.Count > 0);
            SoulUi.Layout(mode.gameObject, 200, 44);

            // by slot: 전체 and the five kinds, each with how many the storehouse holds
            var tabs = SoulUi.Row(column, 48, 8);
            SlotTab(tabs, null, "전체", Campaign.Inventory.Count);
            foreach (var slot in SlotTabs)
                SlotTab(tabs, slot, SoulItemRules.SlotName(slot), Campaign.Inventory.FindAll(item => item.Slot == slot).Count);

            var items = Sorted(Campaign.Inventory).FindAll(item => filter == null || item.Slot == filter);
            var gains = new Dictionary<SoulItem, int>();
            foreach (var item in items) gains[item] = hero != null ? SoulCampaign.UpgradeGain(hero, item, out _) : 0;
            if (!bulk) // the best for the picked one first (stable: the same pieces keep their order)
                for (int i = 1; i < items.Count; i++)
                {
                    var item = items[i];
                    int at = i;
                    while (at > 0 && gains[items[at - 1]] < gains[item]) { items[at] = items[at - 1]; at--; }
                    items[at] = item;
                }
            var grid = SoulKit.TileGrid(column, GearTile, 10);
            foreach (var item in items)
            {
                var piece = item;
                if (bulk)
                {
                    bool picked = marked.Contains(item);
                    ItemTile(grid, item, GearTile, picked, () => { if (!marked.Remove(piece)) marked.Add(piece); Refresh(); },
                        null, picked ? $"{SoulCampaign.SellPrice(item)}" : null, SoulUi.Accent);
                    continue;
                }
                if (hero == null) { ItemTile(grid, item, GearTile, false, null); continue; }
                string block = SoulCampaign.EquipBlock(hero, item);
                var tile = ItemTile(grid, item, GearTile, chosen == item,
                    () => { chosen = chosen == piece ? null : piece; Message = null; Refresh(); }, null, null, null, null,
                    block == null && gains[item] > 0, block != null, false);
                var hover = tile.gameObject.AddComponent<SoulHoverHook>();
                hover.Enter = () => Preview(piece);
                hover.Exit = () => Preview(chosen);
            }
        }

        void SlotTab(Transform row, SoulEquipSlot? slot, string name, int count)
        {
            bool on = filter == slot;
            var button = SoulUi.Button(row, $"{name} {SoulDescribe.Small(count.ToString())}", on ? SoulUi.TabActive : SoulUi.TabInactive,
                () => { filter = slot; accessory = 0; Refresh(); }, 20);
            SoulUi.Layout(button.gameObject, -1, 48, 1);
            foreach (var label in button.GetComponentsInChildren<TMP_Text>()) SoulUi.FitLine(label, 16);
        }

        // ── 일괄 판매 ────────────────────────────────────────────

        // A grade button in the grade's colour: outlined when there is something to pick, filled when all of it is picked,
        // faded when the storehouse has none of that grade.
        void GradeChip(Transform row, int grade, bool any, bool all, List<SoulItem> plain)
        {
            var shade = SoulItemRules.GradeColor(grade);
            var fill = all ? shade * .85f : any ? new Color(shade.r * .22f, shade.g * .22f, shade.b * .22f, 1) : new Color(.06f, .065f, .1f, 1);
            fill.a = 1;
            var frame = any ? shade : new Color(shade.r, shade.g, shade.b, .3f);
            var chip = SoulUi.Framed("Grade", row, fill, frame, all ? 3 : 2);
            SoulUi.Layout(chip.gameObject, -1, 40, 1);
            var label = SoulUi.Text(chip, SoulItemRules.GradeName(grade), 18,
                all ? new Color(.06f, .06f, .08f) : any ? shade : new Color(shade.r, shade.g, shade.b, .35f), TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            if (!any) return;
            chip.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(chip.gameObject).onClick.AddListener(() =>
            {
                if (all) foreach (var item in plain) marked.Remove(item); else foreach (var item in plain) marked.Add(item);
                Refresh();
            });
        }

        // Pick by hand (a tap on a piece), or at once — whatever nobody would wear, or a whole grade — then sell the lot.
        // Unique pieces and those with special options are never picked at once (a tap still does).
        void BulkPanel(Transform side)
        {
            SoulKit.Section(side, "일괄 판매", marked.Count > 0 ? $"{marked.Count}개" : null);
            var quick = SoulUi.Row(side, 44, 8);
            var surplus = SoulKit.Action(quick, "안 쓰는 장비", SoulUi.TabInactive, Campaign.Inventory.Exists(Campaign.Surplus),
                () => { foreach (var item in Campaign.Inventory) if (Campaign.Surplus(item)) marked.Add(item); Refresh(); }, 44);
            SoulUi.Layout(surplus.gameObject, -1, 44, 1);
            SoulTooltip.Attach(surplus, SoulIconSet.Ui("gold"), "안 쓰는 장비", () => new List<SoulLine> { new SoulLine(null, "용병단 누구에게도 더 나은 장비가 아닌 것 (전용·특수 옵션 장비 제외)") });
            var clear = SoulKit.Action(quick, "선택 해제", SoulUi.TabInactive, marked.Count > 0, () => { marked.Clear(); Refresh(); }, 44);
            SoulUi.Layout(clear.gameObject, 130, 44);
            var row = SoulKit.FitGrid(side, 120, 40, 6, 3); // six grades: three to a line (one line squeezed the names)
            for (int grade = 1; grade <= SoulItemRules.MaxGrade; grade++)
            {
                int g = grade;
                var plain = Campaign.Inventory.FindAll(item => item.Grade == g && !item.Data.Unique && item.Specials.Count == 0);
                GradeChip(row, g, plain.Count > 0, plain.Count > 0 && plain.TrueForAll(marked.Contains), plain);
            }
            int gold = 0; foreach (var item in marked) gold += SoulCampaign.SellPrice(item);
            if (marked.Count > 0)
            {
                var picked = SoulKit.Grid(side, new Vector2(56, 56), 6);
                foreach (var item in Sorted(new List<SoulItem>(marked))) { var one = item; ItemTile(picked, item, 56, false, () => { marked.Remove(one); Refresh(); }); }
            }
            var total = SoulUi.Text(side, SoulUi.Colored($"{gold} 금화", SoulUi.Accent) + SoulDescribe.Small($"  {marked.Count}개"), 26, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Layout(total.gameObject, -1, 40);
            SoulKit.Action(side, !Shop ? "상점이 있어야 팔 수 있습니다" : marked.Count > 0 ? $"판매 — {gold} 금화" : "판매", new Color(.55f, .38f, .1f), Shop && marked.Count > 0,
                () => Confirm("bulksell", $"장비 {marked.Count}개를 판매할까요?\n<size=24>{gold} 금화</size>", () => { Campaign.SellMany(marked); marked.Clear(); }), 52, SoulIconSet.Ui("gold"));
        }
    }

    // Mouse hover in and out (touch has none): the storehouse's preview of a piece on the picked mercenary.
    sealed class SoulHoverHook : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public System.Action Enter, Exit;
        public void OnPointerEnter(PointerEventData eventData) { if (eventData.pointerId < 0) Enter?.Invoke(); }
        public void OnPointerExit(PointerEventData eventData) { if (eventData.pointerId < 0) Exit?.Invoke(); }
    }
}
