using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 전투 통계 of a party: one 딜 / 힐 / 탱 choice for the whole party (Tabs); beside every mercenary its share of the
    // party's (Bar); right under the picked mercenary what that share came from — skills, patterns, items, biggest
    // first (Detail). 탱 is the damage kept off plus the damage taken. Only these blocks are rebuilt on a click (the
    // panel's scroll stays).
    public sealed class SoulMeterView
    {
        public sealed class Member
        {
            public string Name;
            public Sprite Face;
            public SoulMercenary Hero; // for the sources' icons (null: gone)
            public SoulMeter Meter;
        }

        static readonly string[] KindNames = { "딜", "힐", "탱" };
        static readonly StatType[] KindStats = { StatType.Attack, StatType.HpRegen, StatType.Armor };
        const string TakenSource = "받은 피해";
        const float SourceHeight = 56, SourceWidth = 560, ValueWidth = 200;

        readonly List<Member> members;
        readonly float[] party = new float[KindNames.Length];
        readonly Dictionary<Member, RectTransform> bars = new Dictionary<Member, RectTransform>(), details = new Dictionary<Member, RectTransform>();
        readonly Dictionary<Member, Image> frames = new Dictionary<Member, Image>();
        RectTransform tabs;
        Member picked;
        SoulMeterKind kind;

        public SoulMeterView(List<Member> members)
        {
            this.members = members;
            foreach (var other in members)
                for (int i = 0; i < party.Length; i++) party[i] += Amount(other, (SoulMeterKind)i);
            if (members.Count > 0) picked = members[0];
        }

        // Whether there is anything to show (reports from before the meter: none).
        public static bool Any(IEnumerable<SoulMeter> meters)
        {
            foreach (var meter in meters)
                if (meter != null && (meter.Damage.Count + meter.Heal.Count + meter.Prevent.Count > 0 || meter.Taken > 0)) return true;
            return false;
        }

        // 탱: kept off (its own or an ally's) and taken.
        static float Amount(Member member, SoulMeterKind of) => Amount(member.Meter, of);

        public static float Amount(SoulMeter meter, SoulMeterKind of)
            => meter == null ? 0 : meter.Total(of) + (of == SoulMeterKind.Prevent ? meter.Taken : 0);

        public static string KindName(SoulMeterKind of) => KindNames[(int)of];
        public static Sprite KindIcon(SoulMeterKind of) => SoulIconSet.Stat(KindStats[(int)of]);

        static List<SoulMeterEntry> Ranked(Member member, SoulMeterKind of)
        {
            var list = member.Meter.Ranked(of);
            if (of == SoulMeterKind.Prevent && member.Meter.Taken > 0)
            {
                list.Add(new SoulMeterEntry { Source = TakenSource, Amount = member.Meter.Taken });
                list.Sort((a, b) => b.Amount.CompareTo(a.Amount));
            }
            return list;
        }

        // 딜 / 힐 / 탱, once, for the whole party.
        public void Tabs(Transform parent)
        {
            tabs = SoulUi.Row(parent, 52, 8);
            RenderTabs();
        }

        // The mercenary's share of the party's picked kind, into `parent` (it takes the row's spare width).
        // `frame`: the card that lights up while the mercenary is picked.
        public void Bar(Transform parent, Member member, Image frame = null)
        {
            var bar = SoulUi.Rect("Share", parent);
            SoulUi.Layout(bar.gameObject, -1, -1, 1);
            bars[member] = bar;
            if (frame != null) frames[member] = frame;
            RenderBar(member);
        }

        // The slot under the mercenary's card where its sources open when it is picked.
        public void Detail(Transform parent, Member member)
        {
            var slot = SoulUi.Rect("Sources", parent);
            SoulUi.Vertical(slot.gameObject, 8);
            details[member] = slot;
            RenderDetail(member);
        }

        public void Pick(Member member)
        {
            var before = picked;
            picked = member == before ? null : member; // the picked one again: closed
            if (before != null) { RenderBar(before); RenderDetail(before); }
            if (member != before) { RenderBar(member); RenderDetail(member); }
        }

        void PickKind(SoulMeterKind of)
        {
            kind = of;
            RenderTabs();
            foreach (var member in members) { RenderBar(member); RenderDetail(member); }
        }

        public static Color KindColor(SoulMeterKind of) => of == SoulMeterKind.Damage ? SoulUi.Accent : of == SoulMeterKind.Heal ? SoulUi.Good : SoulUi.ManaColor;

        float Share(Member member) => party[(int)kind] > 0 ? Amount(member, kind) / party[(int)kind] : 0;

        void RenderTabs()
        {
            if (tabs == null) return;
            SoulUi.Clear(tabs);
            for (int i = 0; i < KindNames.Length; i++)
            {
                var of = (SoulMeterKind)i;
                var tab = SoulUi.Button(tabs, KindNames[i], of == kind ? SoulUi.TabActive : SoulUi.TabInactive, () => PickKind(of), 22, SoulIconSet.Stat(KindStats[i]));
                SoulUi.Layout(tab.gameObject, 150, 52);
            }
        }

        void RenderBar(Member member)
        {
            if (frames.TryGetValue(member, out var frame) && frame != null)
                frame.color = member == picked ? KindColor(kind) : SoulUi.PanelBorder;
            if (!bars.TryGetValue(member, out var bar) || bar == null) return;
            SoulUi.Clear(bar);
            float share = Share(member);
            Fill(bar, 0, Amount(member, kind), share, share, KindColor(kind), 24);
        }

        void RenderDetail(Member member)
        {
            if (!details.TryGetValue(member, out var slot) || slot == null) return;
            SoulUi.Clear(slot);
            var ranked = member == picked ? Ranked(member, kind) : new List<SoulMeterEntry>();
            slot.gameObject.SetActive(ranked.Count > 0); // closed: no gap under the card
            if (ranked.Count == 0) return;
            var grid = SoulKit.FitGrid(slot, SourceWidth, SourceHeight, 8);
            float own = Amount(member, kind);
            for (int i = 0; i < ranked.Count; i++) SourceRow(grid, member, i + 1, ranked[i], own, ranked[0].Amount);
        }

        // One skill / pattern / item: rank, icon, name, amount against the biggest, share of the mercenary's total.
        void SourceRow(Transform parent, Member member, int rank, SoulMeterEntry entry, float own, float top)
        {
            var row = SoulUi.Panel("Source", parent, SoulUi.SlotBg, true);
            row.raycastTarget = true;
            var number = SoulUi.Text(row.rectTransform, $"{rank}", 24, rank == 1 ? KindColor(kind) : SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(number.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(4, 0), new Vector2(40, 0));
            var sprite = SourceIcon(member.Hero, entry.Source);
            var icon = SoulUi.Icon(row.rectTransform, sprite, 40);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(44, -20), new Vector2(84, 20));
            var label = SoulUi.Text(row.rectTransform, entry.Source, 22, Color.white);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(.4f, 1), new Vector2(94, 0), new Vector2(-6, 0));
            Fill(row.rectTransform, .4f, entry.Amount, top > 0 ? entry.Amount / top : 0, own > 0 ? entry.Amount / own : 0, KindColor(kind), 22);
            if (entry.Count > 0) SoulTooltip.Attach(row, sprite, entry.Source, () => new List<SoulLine> { new SoulLine(null, $"{entry.Count:N0}회") });
        }

        // The bar from `from` (a fraction of the row's width), then amount · share at the right end.
        static void Fill(RectTransform row, float from, float amount, float ratio, float share, Color color, float size)
        {
            var fill = SoulUi.Bar(row, color, 14);
            SoulUi.Place((RectTransform)fill.parent, new Vector2(from, .5f), new Vector2(1, .5f), new Vector2(from > 0 ? 0 : 12, -7), new Vector2(-ValueWidth - 10, 7));
            SoulUi.SetRatio(fill, ratio);
            var value = SoulUi.Text(row, $"{amount:N0}  {SoulUi.Colored($"{share * 100:0}%", SoulUi.SubText)}", size, Color.white, TextAlignmentOptions.MidlineRight);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(value.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-ValueWidth, 0), new Vector2(-10, 0));
        }

        // The skill, passive or talent action by that name on the mercenary; else the kind's own mark (items, traits, the gone).
        Sprite SourceIcon(SoulMercenary hero, string source)
        {
            if (source == TakenSource) return SoulIconSet.Stat(StatType.MaxHp);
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
            return SoulIconSet.Stat(KindStats[(int)kind]);
        }
    }
}
