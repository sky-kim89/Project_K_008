using UnityEngine;

namespace SoulMercenaries
{
    // Full-screen mercenary details: readable, scrolling tabs for stats, equipment and abilities.
    public sealed class SoulHeroDetailPopup : SoulHeroWindow
    {
        int section;

        public static void Open(SoulMercenary hero, System.Action<Transform, SoulMercenary> actions = null) => Open(InRoster(hero), actions);

        public static void Open(System.Func<SoulMercenary> source, System.Action<Transform, SoulMercenary> actions = null)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            PopupManager.Instance.Open<SoulHeroDetailPopup>(PopupType.SoulHeroDetail)?.Bind(source, actions);
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            HeroHeading(body, hero, row => Actions?.Invoke(row, hero));
            var tabs = SoulUi.Rect("DetailTabs", body);
            SoulUi.Place(tabs, new Vector2(0, 1), Vector2.one, new Vector2(0, -HeadingHeight - 88), new Vector2(0, -HeadingHeight));
            SoulUi.Horizontal(tabs.gameObject, 12);
            var names = new[] { "능력치", "장비 · 부상", "재능 · 스킬 · 영혼" };
            for (int i = 0; i < names.Length; i++)
            {
                int selected = i;
                var button = SoulUi.Button(tabs, names[i], section == i ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => { section = selected; Restart(); }, 28);
                SoulUi.Layout(button.gameObject, 320, 80);
            }
            var area = SoulUi.Rect("DetailContent", body);
            SoulUi.Place(area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -HeadingHeight - 108));
            var column = SoulKit.Scroll(area, 12);
            if (section == 0) HeroAllStats(column, hero);
            else if (section == 1) HeroGear(column, hero);
            else
            {
                HeroTalents(column, hero, true);
                HeroSkills(column, hero);
                HeroPassives(column, hero);
                HeroSouls(column, hero, true);
            }
        }
    }
}
