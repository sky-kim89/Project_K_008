using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A mercenary's way of fighting (PopupType.SoulHeroStyle), opened from the rough look: its 성향, 반응 and what it does
    // now in a card on the left; the style axes in two cards (StyleBoard: 방어 · 공격 · 진입 | 포지션 · 교전) as chips to
    // pick — marked 추천 (the job's), 선호 (its nature's), 능숙 or how far its practice has come, and 몰입 when it acts
    // without hesitating. Its 숙련 against monsters is on the rough look (SoulHeroPopup).
    public sealed class SoulHeroStylePopup : SoulHeroWindow
    {
        const float LeftWidth = 480;

        public static void Open(SoulMercenary hero) => Open(InRoster(hero));

        public static void Open(System.Func<SoulMercenary> source)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            PopupManager.Instance.Open<SoulHeroStylePopup>(PopupType.SoulHeroStyle)?.Bind(source, null);
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            HeroHeading(body, hero, null);
            var left = Card(HeroColumn(body, 0, LeftWidth), CardHeight(body, HeadingHeight + 16));
            SoulKit.Section(left, "성향");
            var nature = hero.Nature;
            var prefer = new List<string>();
            foreach (SoulStyleAxis axis in System.Enum.GetValues(typeof(SoulStyleAxis))) prefer.Add(SoulTemper.OptionName(axis, SoulTemper.Preferred(nature, axis)));
            var box = FeatureBox(left, SoulIconSet.Stat(StatType.Will), SoulTemper.Name(nature),
                $"{SoulTemper.Effect(nature)}\n<color=#{SoulUi.Hex(SoulUi.SubText)}>선호  {string.Join(" · ", prefer)}</color>", SoulKit.NatureColor, 96);
            SoulTooltip.Attach(box, SoulIconSet.Stat(StatType.Will), "성향 · " + SoulTemper.Name(nature), () => SoulDescribe.NatureLines(hero, Campaign.PartyOf(hero)?.Members));
            SoulKit.Section(left, "반응", $"{SoulTemper.ReactChance(hero) * 100:0}%");
            SoulKit.Lines(left, new List<SoulLine> { new SoulLine(null, $"레벨 {SoulTemper.ReactLevel(hero) * 100:0}% · 훈련 +{SoulTemper.ReactTraining(hero) * 100:0}% · 방어 스타일 +{SoulTemper.ReactStyle(hero) * 100:0}%") });
            SoulKit.Section(left, "현재 행동");
            SoulKit.Lines(left, SoulTemper.Behaviors(hero).ConvertAll(line => new SoulLine(null, line)));

            bool owned = Campaign.InCompany(hero); // a style can change down in the dungeon too
            StyleBoard(body, LeftWidth + CardGap, HeadingHeight + 16, hero, owned);
        }
    }
}
