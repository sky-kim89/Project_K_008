using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace SoulMercenaries
{
    // 가방 (the in-game HUD's bag button): every piece of gear this trip has found, best grade first (newest first within a grade) — a tile each, worn ones
    // marked; a tap picks one and shows it on the right (who wears it, its numbers). Nothing to do with it here.
    public sealed partial class SoulHudView
    {
        const float BagTile = 124, BagSide = 560;

        RectTransform bagPanel, bagGrid, bagSide;
        TextMeshProUGUI bagCount;
        SoulItem bagPicked;
        string bagKey;
        bool bagOpen;

        void ToggleBag()
        {
            bagOpen = !bagOpen;
            if (bagOpen && bagPanel == null) BuildBag();
            if (bagPanel != null) bagPanel.gameObject.SetActive(bagOpen);
            if (bagOpen) { bagKey = null; bagPanel.SetAsLastSibling(); }
        }

        void BuildBag()
        {
            // between the bars: the top bar's bag button closes it again, the cards stay in sight
            var dim = SoulUi.Panel("Bag", hudRoot, new Color(0, 0, 0, .55f));
            dim.raycastTarget = true; // the map behind takes no taps while it is open
            bagPanel = dim.rectTransform;
            SoulUi.Place(bagPanel, Vector2.zero, Vector2.one, new Vector2(0, BottomHeight), new Vector2(0, -TopHeight));
            var box = SoulUi.Framed("Box", bagPanel, SoulUi.PanelBg, SoulUi.PanelBorder, 3);
            SoulUi.Place(box, Vector2.zero, Vector2.one, new Vector2(24, 16), new Vector2(-24, -16));

            var header = SoulUi.Row(box, 72, 14);
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(20, -84), new Vector2(-20, -12));
            SoulUi.Icon(header, SoulLootArt.Bag, 52);
            var title = SoulUi.Text(header, "가방", 32, Color.white);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Layout(title.gameObject, 110, -1);
            bagCount = SoulUi.Text(header, "", 24, SoulUi.SubText);
            SoulUi.Layout(bagCount.gameObject, -1, -1, 1);
            var close = SoulUi.Button(header, SoulIconSet.Ui("close") == null ? "X" : "", SoulUi.Bad, ToggleBag, 26, SoulIconSet.Ui("close"));
            SoulUi.Layout(close.gameObject, 92, 72);

            var body = SoulUi.Rect("Body", box);
            SoulUi.Place(body, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -96));
            var (main, side) = SoulKit.Split(body, BagSide);
            bagGrid = SoulKit.TileGrid(SoulKit.Scroll(main, 6), BagTile, 10);
            var pane = SoulUi.Panel("Pane", side, SoulKit.PaneDark, true).rectTransform;
            SoulUi.Stretch(pane);
            bagSide = SoulKit.Scroll(pane, 14);
        }

        // Rebuilt only when what it shows changes (a new find, someone putting one on, another pick).
        void RefreshBag()
        {
            if (!bagOpen || bagPanel == null) return;
            var items = Session.Tally.Items;
            if (bagPicked != null && !items.Contains(bagPicked)) bagPicked = null;
            if (bagPicked == null && items.Count > 0) bagPicked = items[items.Count - 1];
            var key = new StringBuilder();
            key.Append(items.Count).Append('|').Append(bagPicked?.GetHashCode());
            foreach (var item in items) key.Append(',').Append(Wearer(item)?.Id);
            if (key.ToString() == bagKey) return;
            bagKey = key.ToString();

            int worn = 0;
            foreach (var item in items) if (Wearer(item) != null) worn++;
            bagCount.text = items.Count > 0 ? $"장비 {items.Count}  ·  장착 {worn}" : "";

            SoulUi.Clear(bagGrid);
            // best grade first; within a grade the newest find first
            var shown = new List<SoulItem>(items);
            shown.Reverse();
            for (int i = 1; i < shown.Count; i++) // stable insertion by grade only
            {
                var next = shown[i];
                int at = i;
                while (at > 0 && shown[at - 1].Grade < next.Grade) { shown[at] = shown[at - 1]; at--; }
                shown[at] = next;
            }
            foreach (var item in shown)
            {
                bool on = Wearer(item) != null;
                var tile = SoulKit.Tile(bagGrid, SoulDescribe.ItemIcon(item), BagTile, item.GradeColor, on ? "장착" : null, SoulUi.Good, item == bagPicked, false,
                    () => { bagPicked = item; bagKey = null; }, 5);
                SoulBuildingPopup.OptionMarks(tile, item, BagTile);
                SoulBuildingPopup.SpecialMarks(tile, item, BagTile);
                // PC: the mouse over a piece shows its tooltip (touch has no hover: a tap shows it on the right)
                var hover = tile.gameObject.AddComponent<SoulHoverHook>();
                hover.Enter = () => SoulTooltip.Show(tile, SoulDescribe.ItemIcon(item), item.Name, SoulDescribe.EquipmentLines(item, Controller.StatRules, Wearer(item)));
                hover.Exit = SoulTooltip.HideSoon;
            }

            SoulUi.Clear(bagSide);
            if (bagPicked == null) return;
            var wearer = Wearer(bagPicked);
            var picture = SoulKit.Tile(bagSide, SoulDescribe.ItemIcon(bagPicked), 104, bagPicked.GradeColor, pad: 5);
            string where = wearer != null ? $"{wearer.Name} 장착" : Session.Inventory.Contains(bagPicked) ? "가방" : "";
            SoulKit.Header(bagSide, picture, SoulDescribe.ItemName(bagPicked), where);
            SoulKit.Lines(bagSide, SoulDescribe.EquipmentLines(bagPicked, Controller.StatRules, wearer));
        }

        SoulMercenary Wearer(SoulItem item) => Session.Mercenaries.Find(hero => hero.Equipment.Contains(item));
    }
}
