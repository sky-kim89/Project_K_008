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
    // the right the storehouse as icons, by slot (weapons first: 전체 is one tab among them), the best for the picked
    // one first; what it cannot wear well (a weapon without its talent) faded at the back. A tap on a piece only
    // picks it: the doll gives way (in the same space, so the numbers below never move) to the two pieces side by
    // side — what comes off, what goes on — and 장착 (a weapon without its talent asks first); the numbers show the
    // change in place, tinted, and both pieces' options sit under their sides (what a tap shows on a phone). With
    // the mouse (PC) hovering a piece previews the numbers and shows its tooltip. A doll slot narrows the storehouse
    // to it. 일괄 판매 is a mode of its own: the middle turns into the picking tools and a tap marks pieces instead. Supplies and kept souls are in the shop (상점 → 보관품). The mercenary sheet's
    // gear slots open this on that mercenary and slot.

    public sealed class SoulStoragePopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Storage;

        const float RailWidth = 150, DollWidth = 820, Gap = 16, GearTile = 104, DollHeight = 450, DollSlot = 100, SideTile = 80, SideHeight = 158;
        const SoulEquipSlot FirstSlot = SoulEquipSlot.MainHand;       // the storehouse opens on weapons

        SoulMercenary hero;                                           // whose gear is shown
        SoulEquipSlot? filter = FirstSlot;                            // the storehouse narrowed to a slot (a doll slot or a tab; null: 전체)
        int accessory;                                                // which accessory slot, when narrowed to accessories
        SoulItem chosen;                                              // the storehouse piece picked to look at (장착 puts it on)
        bool bulk;                                                   // 일괄 판매 mode
        bool forge;                                                  // 강화 mode: the middle is the forge, a tap picks what to raise
        SoulItem forging;                                            // the piece on the forge (kept, or worn at home)
        bool? forged;                                                // the last try's outcome (shown until another pick)
        readonly HashSet<SoulItem> marked = new HashSet<SoulItem>(); // picked for 일괄 판매
        readonly List<(StatType stat, TextMeshProUGUI text, Image box)> numbers = new List<(StatType, TextMeshProUGUI, Image)>();

        bool Shop => Campaign.Level(SoulBuildingKind.Shop) > 0;

        // The armoury on this mercenary (and slot): the mercenary sheet's gear slots, the village's 무기고 counter.
        public static void OpenGear(SoulMercenary hero = null, SoulEquipSlot? slot = null, int index = 0)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            var popup = PopupManager.Instance.Open<SoulStoragePopup>(PopupType.SoulStorage);
            if (popup == null) return;
            if (hero != null) popup.hero = hero;
            popup.filter = slot ?? FirstSlot;
            popup.accessory = index;
            popup.ClearPick();
            popup.ShowTab(0);
        }

        void ClearPick() { bulk = false; forge = false; forging = null; forged = null; holding = false; reveal = false; chosen = null; marked.Clear(); }

        protected override void OnAfterClose()
        {
            base.OnAfterClose();
            filter = FirstSlot;
            accessory = 0;
            ClearPick();
        }

        protected override void TabChosen(int index) => ClearPick();

        protected override void BuildBody(RectTransform body, int tab)
        {
            numbers.Clear();
            marked.RemoveWhere(item => !Campaign.Inventory.Contains(item));
            if (hero == null || !Campaign.Roster.Contains(hero)) hero = Campaign.Roster.Count > 0 ? Campaign.Roster[0] : null;
            if (Campaign.Inventory.Count == 0) bulk = false;
            if (chosen != null && (bulk || forge || !Campaign.Inventory.Contains(chosen) || (filter != null && chosen.Slot != filter))) chosen = null;
            if (forging != null && !Campaign.Inventory.Contains(forging) && Campaign.Wearer(forging) == null) { forging = null; forged = null; }

            Rail(SoulKit.Scroll(Column(body, 0, RailWidth)));
            var middle = Column(body, RailWidth + Gap, DollWidth);
            if (forge) ForgePanel(middle);
            else if (bulk) BulkPanel(SoulKit.Side(middle));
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
                SoulKit.JobBadge(face, who, 32);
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

        // The picked one: name, the doll (a slot narrows the storehouse to it), 자동 장착, the six main stats (in their
        // colours) and the combat numbers, three to a line; the load beside the title. A picked piece takes the doll's
        // place (PieceCard); its abilities come after the numbers.
        void HeroPanel(Transform column)
        {
            // who it is lives on the doll (name, title, job, level — as the hero cards draw it); the worn weapon's
            // missing talent follows the title
            var lacking = SoulCampaign.MissingWeaponTalent(hero, hero.Equipped(SoulEquipSlot.MainHand));
            if (chosen != null) PieceCard(column, chosen);
            else
            {
                var doll = Paperdoll(column, hero, (slot, index) => filter == slot && (slot != SoulEquipSlot.Accessory || index == accessory),
                    (slot, index, _) =>
                    {
                        filter = slot;
                        accessory = index;
                        Refresh();
                    }, DollHeight, DollSlot, lacking != null ? SoulUi.Colored($"{lacking.Name} 재능 없음", SoulUi.Bad) : null);
                var auto = (RectTransform)AutoEquipButton(doll, hero).transform;
                auto.anchorMin = auto.anchorMax = new Vector2(.2f, .87f);
                auto.sizeDelta = new Vector2(170, 76);
                auto.anchoredPosition = Vector2.zero;
            }

            SoulKit.Section(column, "능력치", LoadText(hero));
            numbers.AddRange(CompareBoxes(column, hero));
            Preview(chosen);
            HeroWounds(column, hero, true);
        }

        // One line with an icon: a warning (red) or a note.
        static void Warning(Transform column, Sprite icon, string text, Color? color = null)
        {
            var row = SoulUi.Row(column, 44, 8);
            SoulUi.Icon(row, icon, 36);
            var label = SoulUi.Text(row, text, 22, color ?? SoulUi.Bad);
            SoulUi.FitLine(label, 18);
            SoulUi.Layout(label.gameObject, -1, 44, 1);
        }

        // What putting this on would take off (nothing when it cannot go on).
        List<SoulItem> Lost(SoulItem piece)
            => SoulCampaign.EquipBlock(hero, piece) == null ? SoulCampaign.Replaced(hero, piece, ReplaceFor(piece)) : new List<SoulItem>();

        // The picked piece in the doll's place: what comes off beside what goes on, the talent or the hand it lacks,
        // 장착 · 닫기 — all in the doll's space.
        void PieceCard(Transform column, SoulItem piece)
        {
            string block = SoulCampaign.EquipBlock(hero, piece);
            var lost = Lost(piece);
            var missing = SoulCampaign.MissingWeaponTalent(hero, piece);
            var card = SoulUi.Panel("Piece", column, new Color(.04f, .045f, .08f, 1f), true).rectTransform;
            var stack = SoulUi.Vertical(card.gameObject, 8, 14);
            stack.childForceExpandHeight = false;
            SoulUi.Layout(card.gameObject, -1, DollHeight).flexibleHeight = 0; // the doll's space exactly: the numbers below stay put

            var pair = SoulUi.Row(card, SideHeight, 6);
            Side(pair, "착용 중", lost, piece.Slot);
            var arrow = SoulUi.Text(pair, "▲", 30, SoulUi.Accent, TextAlignmentOptions.Center);
            SoulUi.Layout(arrow.gameObject, 34, SideHeight);
            arrow.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            Side(pair, "선택", new List<SoulItem> { piece }, piece.Slot);

            if (block != null) Warning(card, SoulIconSet.Ui("lock"), block);
            if (missing != null) Warning(card, SoulDescribe.TalentIcon(missing), $"{missing.Name} 재능 없음 · {SoulItemRules.WeaponName(piece.WeaponTag)} 스킬을 쓸 수 없습니다");

            // the options (what a tap on a phone shows), each under its own side — what comes off left, what goes on
            // right — scrolling together inside the card's leftover space
            var area = SoulUi.Rect("Options", card);
            SoulUi.Layout(area.gameObject, -1, 0, -1).flexibleHeight = 1;
            var both = SoulUi.Rect("Both", SoulKit.Scroll(area, 2));
            var split = SoulUi.Horizontal(both.gameObject, 16);
            split.childForceExpandHeight = false;
            split.childAlignment = TextAnchor.UpperLeft;
            var worn = new List<SoulLine>();
            foreach (var old in lost) worn.AddRange(Options(old));
            OptionColumn(both, worn);
            OptionColumn(both, Options(piece));

            var actions = SoulUi.Row(card, 64, 8);
            var equip = SoulKit.Action(actions, "장착", SoulUi.Accent, block == null, () => Wear(piece), 64);
            SoulUi.Layout(equip.gameObject, -1, 64, 1);
            var close = SoulKit.Action(actions, "닫기", SoulUi.TabInactive, true, () => { chosen = null; Refresh(); }, 64);
            SoulUi.Layout(close.gameObject, 150, 64);
        }

        // A piece's options and nothing else: one line a stat (base, rolled and material added up), then its special
        // options and the talents and skills it carries. No titles, no price or weight, no drawbacks (a minus, the untrained swing).
        List<SoulLine> Options(SoulItem item)
        {
            var rules = Campaign.Rules;
            var lines = new List<SoulLine>();
            var totals = new Dictionary<StatType, float>(); // one line a stat, whatever it comes from
            var order = new List<StatType>();
            void Stat(StatType stat, float value)
            {
                if (!totals.ContainsKey(stat)) { totals[stat] = 0; order.Add(stat); }
                totals[stat] += value;
            }
            foreach (var bonus in item.Data.Bonuses) Stat(bonus.Stat, bonus.Value * item.BaseScale);
            foreach (var enchant in item.Rolled)
            {
                var option = SoulItemRules.Enchant(enchant.Option);
                if (option != null && option.Values.Length > 0) Stat(option.Stat, option.Values[Mathf.Clamp(enchant.Tier, 0, option.Values.Length - 1)]);
            }
            foreach (var bonus in SoulItemRules.Material(item.Material).Traits) Stat(bonus.Stat, bonus.Value);
            foreach (var stat in order)
            {
                float value = totals[stat];
                if (SoulDescribe.Visible(stat, value) && SoulDescribe.IsPenalty(stat) != value > 0)
                    lines.Add(new SoulLine(SoulIconSet.Stat(stat), $"{SoulDescribe.StatName(rules, stat)} {SoulUi.Colored(SoulDescribe.Tidy(stat, value), SoulUi.Good)}"));
            }
            foreach (string id in item.Specials)
            {
                var special = SoulItemRules.Special(id);
                if (special != null) { var (icon, text) = SoulDescribe.SpecialLine(item, special); lines.Add(new SoulLine(icon, text)); }
            }
            foreach (var grant in item.Data.Talents ?? System.Array.Empty<SoulTalentGrant>())
                if (grant.Talent != null) lines.Add(new SoulLine(SoulDescribe.TalentIcon(grant.Talent), $"재능 {grant.Talent.Name} Lv.{grant.Tier}"));
            foreach (var skill in item.ActiveSkills)
                if (skill != null && !skill.Basic) lines.Add(new SoulLine(skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), $"액티브 {skill.SkillName}"));
            foreach (var passive in item.Passives)
                if (passive != null) lines.Add(new SoulLine(passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), $"패시브 {passive.SkillName}"));
            return lines;
        }

        static void OptionColumn(Transform row, List<SoulLine> lines)
        {
            var column = SoulUi.Rect("Column", row);
            SoulUi.Vertical(column.gameObject, 4);
            SoulUi.Layout(column.gameObject, 0, -1, 1);
            SoulKit.Lines(column, lines);
        }

        // One side of the comparison: its label, the piece(s) (an empty slot when none), the name.
        void Side(Transform pair, string label, List<SoulItem> pieces, SoulEquipSlot slot)
        {
            var side = SoulUi.Rect("Side", pair);
            SoulUi.Layout(side.gameObject, -1, SideHeight, 1);
            var title = SoulUi.Text(side, label, 20, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.FitLine(title, 18);
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -34), Vector2.zero);
            float size = pieces.Count > 1 ? SideTile * .75f : SideTile, width = Mathf.Max(1, pieces.Count) * size + (Mathf.Max(1, pieces.Count) - 1) * 6;
            for (int i = 0; i < Mathf.Max(1, pieces.Count); i++)
            {
                var tile = i < pieces.Count ? ItemTile(side, pieces[i], size, false, null, null, null, null, null, false, false, false)
                    : SoulKit.Tile(side, SlotIcon(slot), size, SoulKit.Empty, null, null, false, true);
                tile.anchorMin = tile.anchorMax = new Vector2(.5f, 1);
                tile.pivot = new Vector2(0, 1);
                tile.sizeDelta = new Vector2(size, size);
                tile.anchoredPosition = new Vector2(-width / 2 + i * (size + 6), -36);
            }
            string text = pieces.Count == 0 ? SoulDescribe.Small("비어 있음") : $"<b>{SoulDescribe.ItemName(pieces[0])}</b>" + (pieces.Count > 1 ? SoulDescribe.Small($" 외 {pieces.Count - 1}") : "");
            var name = SoulUi.Text(side, text, 22, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(name, 16);
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 40));
        }

        // 장착 (a weapon whose talent it lacks: asked first).
        void Wear(SoulItem piece)
        {
            var missing = SoulCampaign.MissingWeaponTalent(hero, piece);
            if (missing == null) { PutOn(piece); return; }
            Confirm("weapontalent", $"{missing.Name} 재능 없이 장착할까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · "
                + $"{SoulItemRules.WeaponName(piece.WeaponTag)} 스킬을 쓸 수 없고 기본 공격 위력 {SoulDungeonSession.BasicAttackScale * 100:0}%</size>", () => PutOn(piece));
        }

        void PutOn(SoulItem piece)
        {
            Message = Campaign.Equip(hero, piece, ReplaceFor(piece)) ? null : "장착할 수 없습니다";
            chosen = null;
            Refresh();
        }

        // The numbers as they are — or, a piece picked or hovered, as they would be with it, the change beside them and
        // the box tinted.
        void Preview(SoulItem item)
        {
            if (hero == null || numbers.Count == 0) return;
            SoulMercenary before = null, after = null;
            if (item != null && SoulCampaign.EquipBlock(hero, item) == null) (before, after) = Campaign.SwapCopies(hero, item, ReplaceFor(item));
            ShowStatChange(numbers, hero, before, after);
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

        // What a piece is worth to the picked one over what it would replace (SoulCampaign.Usefulness).
        float Worth(SoulItem item)
        {
            float worth = SoulCampaign.Usefulness(hero, item);
            foreach (var old in Lost(item)) worth -= SoulCampaign.Usefulness(hero, old);
            return worth;
        }

        // The storehouse in the slot shown, best grade first; for the picked one: what it can wear well first (its talents,
        // its hands), then by grade, then upgrades (자동 장착's judgement), then by worth.
        List<SoulItem> StoreItems()
        {
            var items = Campaign.Inventory.FindAll(item => filter == null || item.Slot == filter);
            items.Sort(SoulItemRules.ByGrade);
            if (bulk || hero == null) return items;
            var keys = new Dictionary<SoulItem, (int unfit, int gain, float worth)>();
            foreach (var item in items)
                keys[item] = (SoulCampaign.EquipBlock(hero, item) != null || SoulCampaign.MissingWeaponTalent(hero, item) != null ? 1 : 0,
                              SoulCampaign.UpgradeGain(hero, item, out _), Worth(item));
            int Compare(SoulItem a, SoulItem b)
            {
                var x = keys[a]; var y = keys[b];
                if (x.unfit != y.unfit) return x.unfit.CompareTo(y.unfit);
                if (a.Grade != b.Grade) return b.Grade.CompareTo(a.Grade);
                if (x.gain != y.gain) return y.gain.CompareTo(x.gain);
                return y.worth.CompareTo(x.worth);
            }
            for (int i = 1; i < items.Count; i++) // stable: pieces alike keep their order
            {
                var item = items[i];
                int at = i;
                while (at > 0 && Compare(items[at - 1], item) > 0) { items[at] = items[at - 1]; at--; }
                items[at] = item;
            }
            return items;
        }

        static readonly SoulEquipSlot[] SlotTabs = { SoulEquipSlot.MainHand, SoulEquipSlot.OffHand, SoulEquipSlot.Body, SoulEquipSlot.Head, SoulEquipSlot.Accessory };

        void Store(Transform column)
        {
            string count = $"{Campaign.Inventory.Count}/{Campaign.StorageCapacity}";
            var title = SoulKit.Section(column, "보관 장비", Campaign.Inventory.Count > Campaign.StorageCapacity ? SoulUi.Colored(count, SoulUi.Bad) : count);
            // the three buttons sit beside the title while it all fits (Korean); a longer translated title keeps its line
            //   and the buttons take their own, right-aligned, instead of covering it
            var head = title;
            float width = ((RectTransform)column).rect.width, need = 14 * 4 + 200 + 160 + 200 + 24;
            foreach (var text in title.GetComponentsInChildren<TMP_Text>()) need += text.GetPreferredValues(SoulUi.Shown(text.text)).x;
            if (width > 10 && need > width)
            {
                head = SoulUi.Row(column, 52, 14);
                head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            }
            // 칸 확장: more room for gold (StorageStep at a time)
            bool canExpand = Campaign.CanExpandStorage;
            var expand = SoulUi.Button(head, canExpand ? $"칸 확장 {Campaign.StorageExpansionCost:N0}" : "확장 완료", SoulUi.TabInactive,
                () => { if (Campaign.ExpandStorage()) Refresh(); }, 18, SoulIconSet.Ui("gold"));
            expand.interactable = canExpand && Campaign.Gold >= Campaign.StorageExpansionCost;
            SoulUi.Layout(expand.gameObject, 200, 44);
            SoulTooltip.Attach(expand, SoulIconSet.Ui("equipment"), "무기고 칸 확장", () => new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Ui("gold"), null) { Price = canExpand ? $"{Campaign.StorageExpansionCost:N0}" : "", Times = "" },
                new SoulLine(null, canExpand
                    ? $"보관 칸 +{SoulCampaign.StorageStep} ({Campaign.StorageCapacity} → {Campaign.StorageCapacity + SoulCampaign.StorageStep})"
                    : $"보관 칸 {Campaign.StorageCapacity} (최대)"),
            });
            var forgeMode = SoulUi.Button(head, forge ? "강화 닫기" : "강화", forge ? SoulUi.TabActive : SoulUi.TabInactive,
                () => { forge = !forge; bulk = false; forging = null; forged = null; chosen = null; marked.Clear(); Refresh(); }, 18, SoulIconSet.Ui("equipment"));
            forgeMode.interactable = forge || Campaign.PlusCap > 0;   // 강화 opens at 무기고 Lv.2
            SoulUi.Layout(forgeMode.gameObject, 160, 44);
            var mode =SoulUi.Button(head, bulk ? "일괄 판매 닫기" : "일괄 판매", bulk ? SoulUi.TabActive : SoulUi.TabInactive,
                () => { bulk = !bulk; forge = false; forging = null; forged = null; marked.Clear(); Refresh(); }, 18, SoulIconSet.Ui("gold"));
            mode.interactable = bulk || (Shop && Campaign.Inventory.Count > 0);
            SoulUi.Layout(mode.gameObject, 200, 44);

            // by slot: the five kinds and 전체 last, each with how many the storehouse holds
            var tabs = SoulUi.Row(column, 48, 8);
            foreach (var slot in SlotTabs)
                SlotTab(tabs, slot, SoulItemRules.SlotName(slot), Campaign.Inventory.FindAll(item => item.Slot == slot).Count);
            SlotTab(tabs, null, "전체", Campaign.Inventory.Count);

            var shown = StoreItems();
            if (forge)
            {
                var grid = SoulKit.TileGrid(column, GearTile, 10);
                foreach (var item in shown) { var piece = item; ItemTile(grid, item, GearTile, forging == item, () => PickForForge(piece)); }
                return;
            }
            if (bulk || hero == null)
            {
                var grid = SoulKit.TileGrid(column, GearTile, 10);
                foreach (var item in shown)
                {
                    var piece = item;
                    if (!bulk) { ItemTile(grid, item, GearTile, false, null); continue; }
                    bool picked = marked.Contains(item);
                    ItemTile(grid, item, GearTile, picked, () => { if (!marked.Remove(piece)) marked.Add(piece); Refresh(); },
                        null, picked ? $"{SoulCampaign.SellPrice(item)}" : null, SoulUi.Accent);
                }
                return;
            }

            var tiles = SoulKit.TileGrid(column, GearTile, 10);
            foreach (var item in shown)
            {
                var piece = item;
                // what it cannot wear well (no talent for the weapon, no free hand): faded, at the back
                bool unfit = SoulCampaign.EquipBlock(hero, item) != null || SoulCampaign.MissingWeaponTalent(hero, item) != null;
                var tile = ItemTile(tiles, item, GearTile, chosen == item,
                    () => { chosen = chosen == piece ? null : piece; Message = null; Refresh(); }, null, null, null, null,
                    !unfit && SoulCampaign.UpgradeGain(hero, item, out _) > 0, unfit, false);
                var hover = tile.gameObject.AddComponent<SoulHoverHook>();
                hover.Enter = () => { Preview(piece); SoulTooltip.Show(tile, ItemIcon(piece), piece.Name, PieceTooltip(piece)); };
                hover.Exit = () => { Preview(chosen); SoulTooltip.HideSoon(); };
            }
        }

        // The mouse tooltip: the piece's own description, the talent it lacks first.
        List<SoulLine> PieceTooltip(SoulItem piece)
        {
            var lines = new List<SoulLine>();
            var missing = SoulCampaign.MissingWeaponTalent(hero, piece);
            if (missing != null) lines.Add(SoulDescribe.TalentWarning(missing));
            lines.AddRange(SoulDescribe.EquipmentLines(piece, Campaign.Rules));
            return lines;
        }

        void SlotTab(Transform row, SoulEquipSlot? slot, string name, int count)
        {
            bool on = filter == slot;
            var button = SoulUi.Button(row, $"{name} {SoulDescribe.Small(count.ToString())}", on ? SoulUi.TabActive : SoulUi.TabInactive,
                () => { filter = slot; accessory = 0; Refresh(); }, 20);
            SoulUi.Layout(button.gameObject, -1, 48, 1);
            // a long translated slot name ("Main principale") folds rather than shrinking to nothing
            foreach (var label in button.GetComponentsInChildren<TMP_Text>())
            {
                label.textWrappingMode = TextWrappingModes.Normal;
                label.maxVisibleLines = 3; // name over two lines, its count under it ("Main / principale / 27")
                label.lineSpacing = -24;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = 15;
                label.enableAutoSizing = true;
            }
        }

        // ── 강화 ─────────────────────────────────────────────────

        void PickForForge(SoulItem piece)
        {
            if (holding) return;
            forging = forging == piece ? null : piece;
            forged = null;
            Refresh();
        }

        const float ForgeHold = 1.2f;  // the hammer's three blows before the outcome shows
        bool holding;                  // a try made, its outcome not shown yet
        float holdUntil;               // when it shows (a rebuild meanwhile keeps the beat)
        bool reveal;                   // the next build plays the outcome's burst
        SoulItem shownCopy;            // the piece as it was before the try (shown while holding: no spoilers)
        string milestone;              // what the last success's +3/+6/+9 brought
        bool great;                    // the last success was a 대성공 (two levels)

        void Strike(SoulItem piece)
        {
            if (holding) return;
            shownCopy = piece.Copy();
            int before = piece.Plus;
            Campaign.Enhance(piece, out milestone, out great);
            forged = piece.Plus > before;
            if (BattleSettingsData.SkipForgeFx) { holding = false; reveal = true; Refresh(); return; } // 연출 생략: no hammer — the outcome's burst at once
            holding = true;
            holdUntil = Time.unscaledTime + ForgeHold;
            Refresh();
        }

        // The forge, top to bottom: the picked mercenary's worn pieces (the storehouse's are on the right), the stage —
        // the piece large between its level now and the next — the ten steps (+3 +6 +9 marked with what they bring,
        // past the armoury's cap locked), the base options now → after as tiles, the chance as a bar (실패 보정 green on
        // top), and 강화 pinned at the foot with its price. A try holds a beat (the piece shakes under the hammer), then
        // shows: a success bursts gold (more at the high levels, a pillar for a milestone), a failure slumps in smoke.
        void ForgePanel(RectTransform middle)
        {
            var side = SoulKit.Side(middle, 64, out var foot);
            SoulKit.Section(side, "강화", $"무기고 Lv.{Campaign.StorageLevel} · 최대 +{Campaign.PlusCap}");
            if (hero != null && hero.Equipment.Count > 0)
            {
                var worn = SoulKit.Grid(side, new Vector2(76, 76), 8);
                foreach (var item in hero.Equipment) { var piece = item; ItemTile(worn, item, 76, forging == item, () => PickForForge(piece), hero); }
            }

            var item0 = forging;
            var look = item0 == null ? null : holding && shownCopy != null ? shownCopy : item0; // the old piece until the outcome shows
            bool top = look != null && look.Plus >= SoulCampaign.MaxPlus;

            // ── the stage ──
            var stage = SoulUi.Framed("Forge", side, new Color(.035f, .04f, .065f, 1f), look == null ? SoulUi.PanelBorder : new Color(1f, .72f, .3f, .55f), 2);
            stage.GetComponent<Image>().raycastTarget = false;
            SoulUi.Layout(stage.gameObject, -1, 300);
            var holder = SoulUi.Rect("Piece", stage);
            holder.anchorMin = holder.anchorMax = new Vector2(.5f, .55f);
            holder.sizeDelta = new Vector2(160, 160);
            if (look == null)
            {
                var empty = SoulUi.Framed("Empty", holder, SoulUi.Inset, SoulUi.PanelBorder, 2);
                SoulUi.Stretch(empty);
                SoulKit.Action(foot, "강화", SoulUi.TabInactive, false, () => { }, 64, SoulIconSet.Ui("gold"));
                holding = false;
                return;
            }
            var tile = ItemTile(holder, look, 160, false, null, null, hint: !holding);
            SoulUi.Stretch(tile);
            // its level now left of it, the next one right (a ? while the hammer falls)
            StageLevel(stage, $"+{look.Plus}", Color.white, -230);
            if (!top) StageLevel(stage, $"<size=60%><color=#{SoulUi.Hex(SoulUi.SubText)}>→</color></size> " + (holding ? "?" : $"+{look.Plus + 1}"), holding ? SoulUi.Accent : SoulUi.Good, 230);
            var name = SoulUi.Text(stage, SoulDescribe.ItemName(look), 24, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(name, 18);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(16, 10), new Vector2(-16, 46));

            // ── the nine steps ──
            Track(side, look);

            // ── base options, now → after ──
            float now = SoulItem.PlusScale(look.Plus), next = SoulItem.PlusScale(look.Plus + 1);
            if (look.Data.Bonuses.Length > 0)
            {
                var tiles = SoulKit.FitGrid(side, 300, 84, 8);
                foreach (var bonus in look.Data.Bonuses)
                {
                    float value = bonus.Value * look.BaseScale;
                    var cell = SoulUi.Panel("Stat", tiles, SoulUi.SlotBg, true).transform;
                    var icon = SoulUi.Icon(cell, SoulIconSet.Stat(bonus.Stat), 52);
                    SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -26), new Vector2(66, 26));
                    var label = SoulUi.Text(cell, SoulStatRules.CombatName(bonus.Stat), 19, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    SoulUi.Place(label.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(80, 2), new Vector2(-10, -8));
                    string after = top ? "" : $"  <color=#{SoulUi.Hex(SoulUi.SubText)}>→</color>  {SoulUi.Colored(SoulDescribe.FineValue(bonus.Stat, value / now * next), SoulUi.Good)}";
                    var number = SoulUi.Text(cell, SoulDescribe.FineValue(bonus.Stat, value) + after, 28, Color.white, TextAlignmentOptions.TopLeft);
                    number.fontStyle = FontStyles.Bold;
                    number.textWrappingMode = TextWrappingModes.NoWrap;
                    SoulUi.FitLine(number, 20);
                    SoulUi.Place(number.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(80, 6), new Vector2(-10, 2));
                }
            }

            // ── the chance ──
            if (!top) ChanceBar(side, look);
            int goal = System.Array.Find(SoulCampaign.PlusMilestones, m => m > look.Plus);
            if (goal > 0) Reward(side, goal, goal > Campaign.PlusCap);

            // ── 강화, pinned ──
            string block = holding ? "강화 중…" : Campaign.PlusBlock(item0);
            int cost = SoulCampaign.PlusCost(item0);
            var strike = SoulKit.Action(foot, block == null ? $"강화 — {cost:N0} 금화" : top || holding ? block : $"{block} · {cost:N0} 금화",
                block == null ? SoulUi.Accent : SoulUi.TabInactive, block == null, () => Strike(item0), 64, SoulIconSet.Ui("gold"));
            SoulUi.Layout(strike.gameObject, -1, 64, 1);
            SkipCheck(foot);

            if (holding)
            {
                // under the hammer: three blows — raised, brought down on the piece; sparks, a jolt and a clang each time
                float left = Mathf.Max(.05f, holdUntil - Time.unscaledTime);
                Hammer(stage, holder, left);
                SoulAlchemyArt.After(stage.gameObject, left, () => { holding = false; reveal = true; AfterForge(); });
                return;
            }
            if (forged == null) return;
            // the outcome stays as a banner on the stage's top edge
            string word = !forged.Value ? "강화 실패" : great ? "대성공! +2" : "강화 성공";
            Banner(stage, milestone != null && forged.Value ? $"{word} · {milestone}" : word, !forged.Value ? SoulUi.Bad : great ? SoulUi.Accent : SoulUi.Good);
            if (!reveal) return;
            reveal = false;
            var at = new Vector2(0, 14);
            if (forged.Value && great)
            {
                // 대성공: white-gold flash, two rings, a blast and a pillar, the word itself large
                SoulTournamentFx.Flash(stage, new Color(1f, .95f, .7f, .7f), .6f);
                SoulTournamentFx.Shockwave(stage, at, SoulUi.Accent, 620, .7f);
                SoulTournamentFx.Shockwave(stage, at, Color.white, 420, .5f);
                SoulTournamentFx.Burst(stage, at, SoulUi.Accent, 80, 900);
                SoulTournamentFx.Burst(stage, at, Color.white, 30, 600);
                SoulAlchemyArt.Play(stage, SoulFxArt.Blast(SoulFxPalette.Holy), at, 420, 16);
                SoulAlchemyArt.Play(stage, SoulFxArt.Pillar(SoulFxPalette.Holy), at + new Vector2(0, 40), 220, 14);
                SoulAlchemyArt.Punch(holder, .3f, .45f);
                SoulAlchemyArt.Shake(stage, 10, .4f);
                SoulAlchemyArt.Float(stage, "대성공!", SoulUi.Accent, at + new Vector2(0, 70), 72, 70, 1.5f);
                SoulAlchemyArt.Float(stage, $"+{item0.Plus}", Color.white, at + new Vector2(0, 0), 52, 60, 1.4f, .2f);
                if (milestone != null) SoulAlchemyArt.Float(stage, milestone, SoulItemRules.SpecialColor, at + new Vector2(0, -70), 30, 50, 1.8f, .35f);
                AudioManager.Instance?.Play(SfxKey.SKILL_BattleCry);
                AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
            }
            else if (forged.Value)
            {
                bool high = item0.Plus >= 7;
                SoulTournamentFx.Flash(stage, new Color(1f, .85f, .35f, high ? .55f : .35f), .5f);
                SoulTournamentFx.Shockwave(stage, at, SoulUi.Accent, high ? 520 : 380, .6f);
                SoulTournamentFx.Burst(stage, at, SoulUi.Accent, high ? 60 : 30, high ? 760 : 520);
                SoulAlchemyArt.Play(stage, SoulFxArt.Nova(SoulFxPalette.Holy), at, high ? 320 : 240, 16);
                if (high || milestone != null) SoulAlchemyArt.Play(stage, SoulFxArt.Pillar(SoulFxPalette.Holy), at + new Vector2(0, 40), 200, 14);
                SoulAlchemyArt.Punch(holder, high ? .25f : .16f, .4f);
                SoulAlchemyArt.Float(stage, $"+{item0.Plus}", SoulUi.Accent, at + new Vector2(0, 30), high ? 64 : 52, 90, 1.2f);
                if (milestone != null) SoulAlchemyArt.Float(stage, milestone, SoulItemRules.SpecialColor, at + new Vector2(0, -60), 30, 60, 1.6f, .25f);
                AudioManager.Instance?.Play(milestone != null || high ? SfxKey.SKILL_BattleCry : SfxKey.SKILL_WarBanner);
            }
            else
            {
                SoulTournamentFx.Flash(stage, new Color(.5f, .1f, .1f, .35f), .4f);
                SoulAlchemyArt.Play(stage, SoulFxArt.Puff(SoulFxPalette.Smoke), at + new Vector2(0, 20), 260, 12);
                SoulAlchemyArt.Punch(holder, .12f, .35f, true);
                SoulAlchemyArt.Shake(holder, 6, .3f);
                SoulAlchemyArt.Float(stage, "실패", SoulUi.Bad, at + new Vector2(0, 30), 46, 50, 1f);
                AudioManager.Instance?.Play(SfxKey.ATK_Shield);
            }
        }

        // The forge's hammer: the 드워프 망치 icon, swung from its handle at the piece's lower left — raised, then
        // brought down on it, three times over `time`; each blow throws sparks, jolts the piece and clangs.
        void Hammer(RectTransform stage, RectTransform piece, float time)
        {
            var data = System.Array.Find(Campaign.Data.AllEquipment, e => e != null && e.name == "EquipmentDwarfHammer");
            if (data == null || data.Icon == null) return;
            var image = SoulUi.Icon(stage, data.Icon, 150, "Hammer");
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .55f);
            rect.pivot = new Vector2(.1f, .1f);                  // the handle's end
            rect.sizeDelta = new Vector2(150, 150);
            rect.anchoredPosition = new Vector2(-170, -40);
            var swing = image.gameObject.AddComponent<SoulForgeHammer>();
            swing.Time = time;
            swing.Hit = () =>
            {
                if (stage == null) return;
                var spot = new Vector2(-40, 40);
                SoulTournamentFx.Burst(stage, spot, new Color(1f, .8f, .35f), 14, 420);
                SoulAlchemyArt.Shake(piece, 6, .12f);
                AudioManager.Instance?.Play(SfxKey.ATK_Knight);
            };
        }

        // A big level number on the stage, x from its middle (the piece's).
        static void StageLevel(RectTransform stage, string text, Color color, float x, float size = 60, float width = 200)
        {
            var label = SoulUi.Text(stage, text, size, color, TextAlignmentOptions.Center);
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .55f);
            rect.sizeDelta = new Vector2(width, size * 1.3f);
            rect.anchoredPosition = new Vector2(x, 0);
        }

        // 연출 생략: a tick box at the foot beside 강화 (kept in the settings) — skips the hammer only, the outcome still bursts.
        void SkipCheck(Transform foot)
        {
            bool on = BattleSettingsData.SkipForgeFx;
            var cell = SoulUi.Panel("Skip", foot, SoulUi.SlotBg, true);
            cell.raycastTarget = true;
            SoulUi.Layout(cell.gameObject, 190, 64);
            var box = SoulUi.Framed("Check", cell.transform, on ? SoulUi.Good : SoulUi.SlotBg, on ? SoulUi.Good : SoulUi.SubText, 3);
            box.GetComponent<Image>().raycastTarget = false;
            box.anchorMin = box.anchorMax = new Vector2(0, .5f);
            box.pivot = new Vector2(0, .5f);
            box.sizeDelta = new Vector2(34, 34);
            box.anchoredPosition = new Vector2(14, 0);
            if (on)
            {
                // the tick as the settings draw it: a short and a long bar
                foreach (var (at, length, angle) in new[] { (new Vector2(-5, -2), 11f, -45f), (new Vector2(4, 2), 19f, 45f) })
                {
                    var bar = SoulUi.Panel("Tick", box, new Color(.04f, .12f, .05f, 1f));
                    bar.raycastTarget = false;
                    var rect = bar.rectTransform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                    rect.sizeDelta = new Vector2(length, 5);
                    rect.anchoredPosition = at;
                    rect.localEulerAngles = new Vector3(0, 0, angle);
                }
            }
            var label = SoulUi.Text(cell.transform, "연출 생략", 21, on ? Color.white : SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(58, 0), new Vector2(-8, 0));
            SoulUi.Clickable(cell.gameObject).onClick.AddListener(() => { BattleSettingsData.Change(s => s.SetSkipForgeFx(!BattleSettingsData.SkipForgeFx)); Refresh(); });
        }

        // The next milestone as a card: what it brings, purple; locked behind the armoury's level when past its cap.
        void Reward(Transform side, int goal, bool locked)
        {
            var card = SoulUi.Framed("Reward", side, new Color(.13f, .07f, .19f, 1f), new Color(SoulItemRules.SpecialColor.r, SoulItemRules.SpecialColor.g, SoulItemRules.SpecialColor.b, locked ? .4f : 1f), 2);
            SoulUi.Layout(card.gameObject, -1, 64);
            var inner = SoulUi.Rect("Row", card);   // the frame's own fill stays out of the row
            SoulUi.Stretch(inner);
            card = inner;
            var row = SoulUi.Horizontal(card.gameObject, 12);
            row.padding = new RectOffset(14, 16, 8, 8);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandHeight = false;
            row.childForceExpandWidth = false;
            var step = SoulUi.Text(card, $"+{goal}", 30, SoulItemRules.SpecialColor, TextAlignmentOptions.MidlineLeft);
            step.fontStyle = FontStyles.Bold;
            step.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(step.gameObject, 60, 48);
            var text = SoulUi.Text(card, SoulCampaign.PlusMilestoneName(goal), 24, Color.white, TextAlignmentOptions.MidlineLeft);
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(text.gameObject, -1, 48, 1);
            if (!locked) return;
            SoulUi.Icon(card, SoulIconSet.Ui("lock"), 28);
            var need = SoulUi.Text(card, $"무기고 Lv.{SoulCampaign.StorageLevelFor(goal)}", 20, SoulUi.Bad, TextAlignmentOptions.MidlineRight);
            need.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(need.gameObject, 130, 48);
        }

        // The outcome on a dark strip along the stage's top edge.
        static void Banner(RectTransform stage, string text, Color color)
        {
            var strip = SoulUi.Panel("Outcome", stage, new Color(0, 0, 0, .7f), true);
            strip.raycastTarget = false;
            var rect = strip.rectTransform;
            rect.anchorMin = new Vector2(.5f, 1); rect.anchorMax = new Vector2(.5f, 1); rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -10);
            var label = SoulUi.Text(strip.transform, text, 24, color, TextAlignmentOptions.Center);
            label.fontSize = 24;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            SoulUi.Stretch(label.rectTransform);
            rect.sizeDelta = new Vector2(Mathf.Ceil(label.GetPreferredValues(text).x + 40), 40);
        }

        // +1 … +10 as a row of steps: reached ones gold, the next outlined white, the milestones (+3 +6 +9) purple-framed
        // with what they bring on hover, those past the armoury's cap dark with a lock.
        void Track(Transform side, SoulItem piece)
        {
            var row = SoulUi.Row(side, 58, 6);
            for (int step = 1; step <= SoulCampaign.MaxPlus; step++)
            {
                bool reached = step <= piece.Plus, nextStep = step == piece.Plus + 1, locked = step > Campaign.PlusCap;
                string reward = SoulCampaign.PlusMilestoneName(step);
                var frame = reward != null ? SoulItemRules.SpecialColor : nextStep ? Color.white : SoulUi.PanelBorder;
                var fill = reached ? new Color(.55f, .4f, .1f, 1f) : locked ? new Color(.04f, .045f, .06f, 1f) : SoulUi.SlotBg;
                var cell = SoulUi.Framed("Step", row, fill, locked && !reached ? new Color(frame.r, frame.g, frame.b, .35f) : frame, reward != null || nextStep ? 3 : 2);
                SoulUi.Layout(cell.gameObject, -1, 58, 1);
                var label = SoulUi.Text(cell, $"+{step}", 22, reached ? Color.white : locked ? new Color(.4f, .42f, .48f) : SoulUi.SubText, TextAlignmentOptions.Center);
                label.fontStyle = FontStyles.Bold;
                label.raycastTarget = false;
                SoulUi.Stretch(label.rectTransform);
                if (locked && !reached)
                {
                    var lockIcon = SoulUi.Icon(cell, SoulIconSet.Ui("lock"), 18);
                    lockIcon.raycastTarget = false;
                    lockIcon.rectTransform.anchorMin = lockIcon.rectTransform.anchorMax = lockIcon.rectTransform.pivot = new Vector2(1, 1);
                    lockIcon.rectTransform.anchoredPosition = new Vector2(-3, -3);
                }
                if (reward == null && !locked) continue;
                cell.GetComponent<Image>().raycastTarget = true;
                int s = step;
                SoulTooltip.Attach(cell, SoulIconSet.Ui("equipment"), $"+{s} 달성", () =>
                {
                    var lines = new List<SoulLine>();
                    if (reward != null) lines.Add(new SoulLine(null, SoulUi.Colored(reward, SoulItemRules.SpecialColor)));
                    lines.Add(new SoulLine(null, $"기본 능력치 ×{SoulItem.PlusScale(s):0.##}"));
                    if (s > Campaign.PlusCap) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored($"무기고 Lv.{SoulCampaign.StorageLevelFor(s)} 필요", SoulUi.Bad)));
                    return lines;
                });
            }
        }

        // The chance as a bar: the step's own chance gold, 실패 보정 green after it, the number at the right end.
        static void ChanceBar(Transform side, SoulItem piece)
        {
            float own = SoulCampaign.BasePlusChance(piece), total = SoulCampaign.PlusChance(piece);
            var row = SoulUi.Row(side, 40, 12);
            var word = SoulUi.Text(row, "성공 확률", 20, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(word.gameObject, 110, 40);
            var bar = SoulUi.Panel("Bar", row, SoulUi.Inset, true).rectTransform;
            SoulUi.Layout(bar.gameObject, -1, 26, 1);
            Fill(bar, 0, own, new Color(.85f, .62f, .18f, 1f));
            if (total > own) Fill(bar, own, total, SoulUi.Good);
            string text = $"<b>{Mathf.RoundToInt(total * 100)}%</b>";
            if (total > own) text += SoulUi.Colored($" <size=70%>+{Mathf.RoundToInt((total - own) * 100)}</size>", SoulUi.Good);
            var number = SoulUi.Text(row, text, 26, Color.white, TextAlignmentOptions.MidlineRight);
            number.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(number.gameObject, 120, 40);
            if (piece.Plus + 2 <= SoulCampaign.MaxPlus)
            {
                var chip = SoulUi.Framed("Great", row, new Color(.25f, .18f, .04f, 1f), SoulUi.Accent, 2);
                SoulUi.Layout(chip.gameObject, 150, 36);
                var great = SoulUi.Text(chip, $"대성공 {Mathf.RoundToInt(SoulCampaign.PlusGreatChance * 100)}%", 19, SoulUi.Accent, TextAlignmentOptions.Center);
                great.fontStyle = FontStyles.Bold;
                great.textWrappingMode = TextWrappingModes.NoWrap;
                great.raycastTarget = false;
                SoulUi.Stretch(great.rectTransform);
                chip.GetComponent<Image>().raycastTarget = true;
                SoulTooltip.Attach(chip, SoulIconSet.Stat(StatType.Luck), "대성공", () => new List<SoulLine> { new SoulLine(null, $"성공의 {Mathf.RoundToInt(SoulCampaign.PlusGreatChance * 100)}% — 한 번에 +2") });
            }
            SoulTooltip.Attach(bar, SoulIconSet.Stat(StatType.Luck), "성공 확률", () => new List<SoulLine>
            {
                new SoulLine(null, $"+{piece.Plus + 1} 기본 확률 {Mathf.RoundToInt(own * 100)}%"),
                new SoulLine(null, SoulUi.Colored($"실패 보정 +{Mathf.RoundToInt(SoulCampaign.PlusFailBonus * 100)}% / 실패 {piece.PlusFails}회", SoulUi.Good)),
            });
        }

        static void Fill(RectTransform bar, float from, float to, Color color)
        {
            var fill = SoulUi.Panel("Fill", bar, color, true);
            fill.raycastTarget = false;
            var rect = fill.rectTransform;
            rect.anchorMin = new Vector2(Mathf.Clamp01(from), 0);
            rect.anchorMax = new Vector2(Mathf.Clamp01(to), 1);
            rect.offsetMin = new Vector2(2, 2);
            rect.offsetMax = new Vector2(-2, -2);
        }

        // The beat is over: show the outcome (the popup may have closed meanwhile).
        void AfterForge()
        {
            if (this == null || !gameObject.activeInHierarchy) return;
            Refresh();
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
                var plain = Campaign.Inventory.FindAll(item => item.Grade == g && !item.Data.Unique && item.Specials.Count == 0 && item.Plus == 0);
                GradeChip(row, g, plain.Count > 0, plain.Count > 0 && plain.TrueForAll(marked.Contains), plain);
            }
            int gold = 0; foreach (var item in marked) gold += SoulCampaign.SellPrice(item);
            if (marked.Count > 0)
            {
                var picked = SoulKit.Grid(side, new Vector2(56, 56), 6);
                var sold = new List<SoulItem>(marked);
                sold.Sort(SoulItemRules.ByGrade);
                foreach (var item in sold) { var one = item; ItemTile(picked, item, 56, false, () => { marked.Remove(one); Refresh(); }); }
            }
            var total = SoulUi.Text(side, SoulUi.Colored($"{gold} 금화", SoulUi.Accent) + SoulDescribe.Small($"  {marked.Count}개"), 26, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Layout(total.gameObject, -1, 40);
            SoulKit.Action(side, !Shop ? "상점이 있어야 팔 수 있습니다" : marked.Count > 0 ? $"판매 — {gold} 금화" : "판매", new Color(.55f, .38f, .1f), Shop && marked.Count > 0,
                () => Confirm("bulksell", $"장비 {marked.Count}개를 판매할까요?\n<size=24>{gold} 금화</size>", () => { Campaign.SellMany(marked); marked.Clear(); }), 52, SoulIconSet.Ui("gold"));
        }
    }

    // The forge's hammer swing (unscaled time): raised back over most of a beat, slammed down at its end — Hit at each
    // blow. Rest is the head on the piece; Raised the angle it is lifted to.
    sealed class SoulForgeHammer : MonoBehaviour
    {
        public float Time = 1.2f, Rest = -18, Raised = 42;
        public int Blows = 3;
        public System.Action Hit;
        float clock;
        int struck;
        RectTransform rect;

        void Awake() { rect = (RectTransform)transform; rect.localEulerAngles = new Vector3(0, 0, Rest); }

        void Update()
        {
            clock += UnityEngine.Time.unscaledDeltaTime;
            float beat = Time / Blows;
            int blow = Mathf.FloorToInt(clock / beat);
            if (blow > struck && struck < Blows) { struck++; Hit?.Invoke(); }
            if (struck >= Blows) { rect.localEulerAngles = new Vector3(0, 0, Rest); return; }
            float p = clock / beat - blow;
            float angle = p < .7f ? Mathf.Lerp(Rest, Raised, Mathf.SmoothStep(0, 1, p / .7f)) : Mathf.Lerp(Raised, Rest, Mathf.Pow((p - .7f) / .3f, 2));
            rect.localEulerAngles = new Vector3(0, 0, angle);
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
