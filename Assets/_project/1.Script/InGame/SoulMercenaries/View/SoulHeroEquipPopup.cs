using UnityEngine;

namespace SoulMercenaries
{
    // Putting gear on a mercenary (PopupType.SoulHeroEquip), opened from a gear slot of the rough look
    // (SoulHeroPopup): the paper doll with the picked slot lit on the left, that slot's swap on the right
    // (what it wears → the one picked, what changes, 교체 · 취소, the storehouse's pieces for it).
    public sealed class SoulHeroEquipPopup : SoulHeroWindow
    {
        const float DollWidth = 440, Gap = 24;

        public static void Open(SoulMercenary hero, SoulEquipSlot slot, int index)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null || !SoulCampaign.Current.Roster.Contains(hero)) return;
            var popup = PopupManager.Instance.Open<SoulHeroEquipPopup>(PopupType.SoulHeroEquip);
            if (popup == null) return;
            popup.Bind(InRoster(hero), null);
            popup.gearSlot = slot;
            popup.gearAccessory = index;
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            HeroHeading(body, hero, null);
            var left = HeroColumn(body, 0, DollWidth);
            GearDoll(left, hero, (slot, index) => slot == gearSlot && index == gearAccessory,
                (slot, index) => { gearSlot = slot; gearAccessory = index; pending = pendingReplace = null; Refresh(); });
            HeroWounds(left, hero, true);
            SlotSwap(HeroColumn(body, DollWidth + Gap, 0), hero);
        }
    }
}
