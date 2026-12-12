using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // The storehouse over its room after a trip, and 강화. (분해 and 장비 파편 are gone: gear is only sold.)
    public sealed partial class SoulCampaign
    {
        // ── 강화 (무기고) ────────────────────────────────────────
        // A piece at home (kept or worn by a mercenary at home) goes up a level for gold: its base options grow, more
        // the higher it goes (SoulItem.PlusScale). The armoury's level is how far it goes (user 2026-12-10: none at Lv.1,
        // +5 at Lv.2, +10 at Lv.3). A try may fail — the gold is gone, the piece stays as it was (never breaks). Dearer by
        // grade, and steeply by the level it is going for: 50 × grade × 1, 3, 6, 12, 22, 40, 70, 120, 200, 320
        // (a 3등급 piece: 150 for +1 … 48,000 for +10).
        public const int MaxPlus = 10, PlusCostBase = 50;
        static readonly float[] PlusChances = { 1f, .9f, .8f, .7f, .6f, .5f, .4f, .3f, .25f, .2f };
        static readonly int[] PlusCostSteps = { 1, 3, 6, 12, 22, 40, 70, 120, 200, 320 };

        // How far an armoury of this level raises gear, and the level that a step needs.
        public static int PlusCapAt(int storageLevel) => storageLevel >= 3 ? MaxPlus : storageLevel == 2 ? 5 : 0;
        public static int StorageLevelFor(int plus) => plus <= 0 ? 1 : plus <= 5 ? 2 : 3;
        public int PlusCap => PlusCapAt(StorageLevel);
        public static float BasePlusChance(SoulItem item) => PlusChances[Mathf.Clamp(item.Plus, 0, PlusChances.Length - 1)];
        // 실패 보정: every failed try since the last success adds this to the next one (kept on the piece, saved).
        public const float PlusFailBonus = .1f;
        public static float PlusChance(SoulItem item) => Mathf.Min(1f, BasePlusChance(item) + PlusFailBonus * item.PlusFails);
        // The levels that bring more than numbers (SoulItemRules.PlusMilestone) and what each brings, for the forge's display.
        public static readonly int[] PlusMilestones = { 3, 6, 9 };
        public static string PlusMilestoneName(int plus) => plus == 3 ? "새 옵션" : plus == 6 ? "옵션 전부 등급 +1" : plus == 9 ? "최상급 옵션" : null;
        public static int PlusCost(SoulItem item) => PlusCostBase * Mathf.Max(1, item.Grade) * PlusCostSteps[Mathf.Clamp(item.Plus, 0, PlusCostSteps.Length - 1)];

        // Who at home wears it (null: kept, or away).
        public SoulMercenary Wearer(SoulItem item) => item == null ? null : Roster.Find(hero => hero.Equipment.Contains(item));

        // Why it cannot go up now (null: it can).
        public string PlusBlock(SoulItem item)
        {
            if (item == null) return "장비를 고르세요";
            if (!Inventory.Contains(item) && Wearer(item) == null) return "원정 중";
            if (item.Plus >= MaxPlus) return "최대 강화";
            if (item.Plus >= PlusCap) return $"무기고 Lv.{StorageLevel + 1} 필요";
            if (Gold < PlusCost(item)) return "금화 부족";
            return null;
        }

        // 대성공: this share of successes goes up two levels at once (one when the cap leaves room for one only).
        public const float PlusGreatChance = .1f;

        // One try: the gold goes either way; true when the piece went up. milestone: what a +3/+6/+9 brought (else null);
        // great: a 대성공 (two levels, every milestone passed on the way counted).
        public bool Enhance(SoulItem item) => Enhance(item, out _, out _);

        public bool Enhance(SoulItem item, out string milestone, out bool great)
        {
            milestone = null;
            great = false;
            if (PlusBlock(item) != null || !Spend(PlusCost(item))) return false;
            bool up = random.NextDouble() < PlusChance(item);
            if (up)
            {
                great = item.Plus + 2 <= PlusCap && random.NextDouble() < PlusGreatChance;
                var gifts = new List<string>();
                for (int step = great ? 2 : 1; step > 0; step--)
                {
                    item.Plus++;
                    string gift = SoulItemRules.PlusMilestone(item, item.Plus, random);
                    if (gift != null) gifts.Add(gift);
                }
                if (gifts.Count > 0) milestone = string.Join(" · ", gifts);
                item.PlusFails = 0;
                Wearer(item)?.Rebuild(Rules);
            }
            else item.PlusFails++;
            Changed(up ? $"{(great ? "강화 대성공" : "강화 성공")} — {item.Name}" : $"강화 실패 — {item.Name}");
            return up;
        }

        // Nobody home or away would wear it better, and nothing makes it worth keeping for itself.
        bool Unwanted(SoulItem item)
            => Surplus(item) && Away.TrueForAll(trip => trip.Party.TrueForAll(hero => UpgradeGain(hero, item, out _) <= 0));

        // After a trip, the storehouse over its room: the plainest spare pieces are sold until it fits (with no shop they
        // are left behind). A piece someone could use is never taken.
        void ClearOverflow(List<string> report, SoulTripReport trip)
        {
            int over = Inventory.Count - StorageCapacity;
            if (over <= 0) return;
            var spare = Inventory.FindAll(Unwanted);
            spare.Sort((a, b) => a.Grade != b.Grade ? a.Grade.CompareTo(b.Grade) : a.Price.CompareTo(b.Price));
            var lot = spare.GetRange(0, Mathf.Min(over, spare.Count));
            if (lot.Count == 0) return;
            if (trip != null)
            {
                trip.SoldCount = lot.Count;
                foreach (var find in trip.Found) if (find.Item != null && lot.Contains(find.Item)) find.Sold = true;
            }
            if (Level(SoulBuildingKind.Shop) > 0)
            {
                int gold = SellMany(lot);
                if (trip != null) trip.SoldGold = gold;
                report.Add($"무기고가 가득 차 안 쓰는 장비 {lot.Count}개 자동 판매 — {gold} 금화");
                return;
            }
            if (trip != null) trip.Dumped = true;
            foreach (var item in lot) Inventory.Remove(item);
            Changed();
            report.Add($"무기고가 가득 차 안 쓰는 장비 {lot.Count}개를 버렸습니다");
        }
    }
}
