using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 전투 통계: 딜 / 힐 / 탱 tabs — each mercenary's share of the party's damage dealt, healing done or damage kept
    // off, biggest first; under it the picked one's patterns, skills and items by what they did, biggest first.
    // Rebuilds only itself (a tab or a pick keeps the scroll of the panel it sits in).
    public sealed class SoulMeterView
    {
        public sealed class Member
        {
            public string Name;
            public Sprite Face;
            public SoulMercenary Hero; // for the sources' icons (null: gone)
            public SoulMeter Meter;
        }

        static SoulMeterKind kind; // the tab stays where it was left
        static readonly string[] TabNames = { "딜", "힐", "탱" };
        static readonly StatType[] TabStats = { StatType.Attack, StatType.HpRegen, StatType.Armor };

        readonly RectTransform root;
        readonly List<Member> members;
        Member picked;

        SoulMeterView(Transform parent, List<Member> members)
        {
            root = SoulUi.Rect("Meter", parent);
            SoulUi.Vertical(root.gameObject, 6);
            this.members = members;
        }

        public static void Show(Transform parent, List<Member> members) => new SoulMeterView(parent, members).Render();

        // Whether there is anything to show (reports from before the meter: none).
        public static bool Any(IEnumerable<SoulMeter> meters)
        {
            foreach (var meter in meters)
                if (meter != null && meter.Damage.Count + meter.Heal.Count + meter.Prevent.Count > 0) return true;
            return false;
        }

        static Color KindColor(SoulMeterKind of) => of == SoulMeterKind.Damage ? SoulUi.Accent : of == SoulMeterKind.Heal ? SoulUi.Good : SoulUi.ManaColor;

        void Render()
        {
            SoulUi.Clear(root);
            var ranked = new List<Member>(members);
            ranked.Sort((a, b) => b.Meter.Total(kind).CompareTo(a.Meter.Total(kind)));
            if (picked == null || !members.Contains(picked)) picked = ranked.Count > 0 ? ranked[0] : null;
            float party = 0;
            foreach (var member in members) party += member.Meter.Total(kind);

            var tabs = SoulUi.Row(root, 40, 8);
            for (int i = 0; i < TabNames.Length; i++)
            {
                var tab = (SoulMeterKind)i;
                var button = SoulUi.Button(tabs, TabNames[i], tab == kind ? SoulUi.TabActive : SoulUi.TabInactive, () => { kind = tab; Render(); }, 19, SoulIconSet.Stat(TabStats[i]));
                SoulUi.Layout(button.gameObject, 96, 40);
            }
            var sum = SoulUi.Text(tabs, $"{party:N0}", 22, KindColor(kind), TextAlignmentOptions.MidlineRight);
            sum.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(sum.gameObject, -1, -1, 1);

            float top = ranked.Count > 0 ? ranked[0].Meter.Total(kind) : 0;
            foreach (var member in ranked) MemberRow(member, party, top);

            if (picked == null) return;
            var sources = picked.Meter.Ranked(kind);
            if (sources.Count == 0) return;
            float own = picked.Meter.Total(kind);
            SoulKit.Section(root, picked.Name, $"{TabNames[(int)kind]} {own:N0}");
            for (int i = 0; i < sources.Count; i++) SourceRow(i + 1, sources[i], own, sources[0].Amount);
        }

        // One mercenary: face, name, its amount against the top one, its share of the party.
        void MemberRow(Member member, float party, float top)
        {
            float amount = member.Meter.Total(kind);
            bool isPicked = member == picked;
            var row = SoulUi.Framed("Member", root, SoulKit.CardBg, isPicked ? KindColor(kind) : SoulUi.PanelBorder, isPicked ? 2 : 1);
            SoulUi.Layout(row.gameObject, -1, 50);
            row.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(row.gameObject).onClick.AddListener(() => { picked = member; Render(); });
            var face = SoulUi.Portrait(row, member.Face, 42, SoulIconSet.Ui("race"));
            SoulUi.Place(face, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, -21), new Vector2(48, 21));
            Fill(row, member.Name, 58, amount, top, party, 20);
        }

        // One pattern / skill / item of the picked mercenary: rank, icon, name, amount, share of its own total.
        void SourceRow(int rank, SoulMeterEntry entry, float own, float top)
        {
            var row = SoulUi.Panel("Source", root, SoulUi.SlotBg, true);
            row.raycastTarget = true;
            SoulUi.Layout(row.gameObject, -1, 40);
            var number = SoulUi.Text(row.rectTransform, $"{rank}", 18, rank == 1 ? KindColor(kind) : SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(number.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(4, 0), new Vector2(32, 0));
            var icon = SoulUi.Icon(row.rectTransform, SourceIcon(picked.Hero, entry.Source), 30);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(36, -15), new Vector2(66, 15));
            Fill(row.rectTransform, entry.Source, 74, entry.Amount, top, own, 18);
            SoulTooltip.Attach(row, icon.sprite, entry.Source, () => new List<SoulLine> { new SoulLine(null, $"{entry.Count:N0}회 · {entry.Amount:N0}") });
        }

        // Name from `left`, then the bar (against the biggest) and amount · share.
        void Fill(RectTransform row, string name, float left, float amount, float top, float whole, float size)
        {
            var label = SoulUi.Text(row, name, size, Color.white);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(.36f, 1), new Vector2(left, 0), new Vector2(-6, 0));
            var fill = SoulUi.Bar(row, KindColor(kind), 12);
            SoulUi.Place((RectTransform)fill.parent, new Vector2(.36f, .5f), new Vector2(.72f, .5f), new Vector2(0, -6), new Vector2(0, 6));
            SoulUi.SetRatio(fill, top > 0 ? amount / top : 0);
            var value = SoulUi.Text(row, $"{amount:N0}  {SoulUi.Colored($"{(whole > 0 ? amount / whole * 100 : 0):0}%", SoulUi.SubText)}", size, Color.white, TextAlignmentOptions.MidlineRight);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(value.rectTransform, new Vector2(.72f, 0), Vector2.one, new Vector2(8, 0), new Vector2(-10, 0));
        }

        // The skill, passive or talent action by that name on the mercenary; else the tab's own mark (items, traits, the gone).
        static Sprite SourceIcon(SoulMercenary hero, string source)
        {
            if (hero != null)
            {
                var skill = hero.AllActiveSkills().Find(s => s != null && s.SkillName == source);
                if (skill != null && skill.Icon != null) return skill.Icon;
                var pattern = hero.AllPatterns().Find(p => p != null && p.Id == source);
                if (pattern != null) return SoulDescribe.PatternIcon(pattern);
                var passive = hero.Passives().Find(p => p != null && p.SkillName == source);
                if (passive != null && passive.Icon != null) return passive.Icon;
            }
            foreach (var supply in SoulSupplies.All)
                if (supply.Name == source) return SoulIconSet.Ui(supply.Icon) ?? SoulIconSet.Ui("potion");
            return SoulIconSet.Stat(TabStats[(int)kind]);
        }
    }
}
