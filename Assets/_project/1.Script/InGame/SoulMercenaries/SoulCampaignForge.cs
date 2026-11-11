using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // The storehouse over its room after a trip. (분해 and 장비 파편 are gone: gear is only sold.)
    public sealed partial class SoulCampaign
    {
        // Nobody home or away would wear it better, and nothing makes it worth keeping for itself.
        bool Unwanted(SoulItem item)
            => Surplus(item) && Away.TrueForAll(trip => trip.Party.TrueForAll(hero => UpgradeGain(hero, item, out _) <= 0));

        // After a trip, the storehouse over its room: the plainest spare pieces are sold until it fits (with no shop they
        // are left behind). A piece someone could use is never taken.
        void ClearOverflow(List<string> report)
        {
            int over = Inventory.Count - StorageCapacity;
            if (over <= 0) return;
            var spare = Inventory.FindAll(Unwanted);
            spare.Sort((a, b) => a.Grade != b.Grade ? a.Grade.CompareTo(b.Grade) : a.Price.CompareTo(b.Price));
            var lot = spare.GetRange(0, Mathf.Min(over, spare.Count));
            if (lot.Count == 0) return;
            if (Level(SoulBuildingKind.Shop) > 0)
            {
                int gold = SellMany(lot);
                report.Add($"무기고가 가득 차 안 쓰는 장비 {lot.Count}개 판매 — {gold} 금화");
                return;
            }
            foreach (var item in lot) Inventory.Remove(item);
            Changed();
            report.Add($"무기고가 가득 차 안 쓰는 장비 {lot.Count}개를 버렸습니다");
        }
    }
}
