using UnityEngine;

namespace SoulMercenaries
{
    // 세부 스탯 (PopupType.SoulHeroDetail), opened from the rough look: every stat in the dungeon popup's four grouped columns, nothing else (gear, talents
    // and skills are on the rough look already), no buttons.
    public sealed class SoulHeroDetailPopup : SoulHeroWindow
    {
        public static void Open(SoulMercenary hero) => Open(InRoster(hero));

        public static void Open(System.Func<SoulMercenary> source)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            PopupManager.Instance.Open<SoulHeroDetailPopup>(PopupType.SoulHeroDetail)?.Bind(source, null);
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            HeroHeading(body, hero, null);
            var area = SoulUi.Rect("DetailContent", body);
            SoulUi.Place(area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -HeadingHeight - 16));
            SoulSheetKit.Details(SoulKit.Scroll(area, 12), hero, Campaign.Rules); // the dungeon popup's 상세 스탯
        }
    }
}
