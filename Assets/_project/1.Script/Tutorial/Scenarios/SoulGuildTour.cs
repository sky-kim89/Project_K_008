using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulGuildTour.cs
//  길드 안내 — 의뢰 안내 다음. 길드 회관 → 길드 관리 → 파티 정원 → 용병 고용 → 파티 편성 → 나가기.
//
//  ■ 언제
//    파티 정원을 아직 안 올렸고, 지금 올릴 수 있을 때 (금화 포함, Due). 마을이 조용할 때 시작한다.
//    금화가 모자라면 예약하지 않는다 — 다음에 마을에 들를 때 다시 본다 (TutorialManager.QueueVillageTours).
//
//  ■ 고용은 금화가 있을 때만 시킨다
//    파티 정원 뒤에 남은 금화로 고를 후보를 못 사면, 모으라고만 하고 끝낸다.
//    고용한 용병은 빈 파티 자리에 저절로 들어간다 (SoulCampaign.Hire → SeatFor).
// ============================================================

public class SoulGuildTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulGuildTour;

    static SoulCampaign Campaign => SoulCampaign.Current;
    static SoulVillageView Village => SoulVillageView.Current;
    static bool GuildOpen => PopupManager.Instance != null && PopupManager.Instance.IsOpen(PopupType.SoulGuild);

    public static bool Done(SoulCampaign campaign) => campaign.PerkLevel(SoulPerk.PartySize) > 0;
    public static bool Due(SoulCampaign campaign) => !Done(campaign) && campaign.PerkBlock(SoulPerk.PartySize) == null;

    public override bool Ready => Village != null && Village.Quiet;
    public override bool Expired => Village == null;
    public override bool CompleteOnAbort => Campaign != null && Done(Campaign);

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(ToGuild);
        steps.Add(Management);
        steps.Add(Lines);
        steps.Add(PickSeats);
        steps.Add(BuySeats);
        steps.Add(ToHiring);
        steps.Add(Candidates);
        steps.Add(Hire);
        steps.Add(ToParties);
        steps.Add(Seats);
        steps.Add(Roster);
        steps.Add(Settings);
        steps.Add(Leave);
    }

    IEnumerator ToGuild()
    {
        yield return WaitSeconds(0.4f, dim: false);
        while (Village != null && !GuildOpen)
            yield return Show(TutorialStep.Point(() => Village != null ? Village.BuildingRect(SoulBuildingKind.Guild) : null,
                    "금화가 모였습니다. <b>길드 회관</b>에서 용병단을 키워 봅시다.")
                .With(() => Village != null ? Village.BuildingPlate(SoulBuildingKind.Guild) : null)
                .ClickTarget().Until(() => GuildOpen));
        yield return WaitUntil(() => GuildOpen, 5f, dim: false);
        MarkSeen(TutorialId.SoulHelpGuild);
    }

    IEnumerator Management()
    {
        if (!GuildOpen) yield break;
        yield return WaitUntil(() => SoulTutorialTargets.Has("Guild.tab.3"), 5f, dim: false);
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("Guild.tab.3"), "<b>길드 관리</b>를 눌러 보세요.", TutorialAnchor.Below)
            .ClickTarget().Until(() => !GuildOpen || SoulTutorialTargets.Has("guild.trees")));
    }

    IEnumerator Lines()
    {
        if (!GuildOpen) yield break;
        yield return WaitUntil(() => SoulTutorialTargets.Has("guild.trees"), 3f, dim: false);
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.trees"),
            "금화를 내고 길드를 키우는 곳입니다.\n<b>운영</b>, <b>성장</b>, <b>건물</b> 세 갈래가 있고, 길드 회관 레벨이 오르면 더 많은 칸이 열립니다.",
            TutorialAnchor.Center));
    }

    IEnumerator PickSeats()
    {
        if (!GuildOpen || Done(Campaign)) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.perk.PartySize"), "<b>파티 정원</b>을 골라 보세요.")
            .ClickTarget().Until(() => !GuildOpen || SoulTutorialTargets.Has("guild.buy.PartySize")));
    }

    IEnumerator BuySeats()
    {
        if (!GuildOpen || Done(Campaign)) yield break;
        if (Campaign.PerkBlock(SoulPerk.PartySize) != null)
        {
            yield return Show(TutorialStep.Say("금화가 모이면 <b>파티 정원</b>을 올려 파티를 4명으로 늘려 보세요."));
            yield break;
        }
        yield return WaitUntil(() => SoulTutorialTargets.Has("guild.buy.PartySize"), 3f, dim: false);
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.buy.PartySize"),
                "<b>파티 정원</b>을 배우면 파티가 3명에서 4명으로 늘어납니다.\n<b>배우기</b>를 누르세요.")
            .ClickTarget().Until(() => !GuildOpen || Done(Campaign)));
    }

    IEnumerator ToHiring()
    {
        if (!GuildOpen || !Done(Campaign)) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("Guild.tab.2"),
                "빈자리를 채울 용병을 데려옵시다. <b>용병 고용</b>을 누르세요.", TutorialAnchor.Below)
            .ClickTarget().Until(() => !GuildOpen || SoulTutorialTargets.Has("guild.hire.list")));
    }

    IEnumerator Candidates()
    {
        if (!GuildOpen || !SoulTutorialTargets.Has("guild.hire.list")) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.hire.list"),
            "고용할 수 있는 후보들입니다. 누르면 오른쪽에 자세한 정보가 나옵니다."));
    }

    IEnumerator Hire()
    {
        if (!GuildOpen || !SoulTutorialTargets.Has("guild.hire.list")) yield break;
        var button = SoulTutorialTargets.Get("guild.hire.button");
        var hire = button != null ? button.GetComponent<UnityEngine.UI.Button>() : null;
        if (hire == null || !hire.interactable)
        {
            yield return Show(TutorialStep.Say("금화가 모자랍니다. 탐험과 의뢰로 금화를 모아 고용해 보세요."));
            yield break;
        }
        int before = Campaign.HeadCount;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.hire.button"), "<b>고용</b>을 누르세요.")
            .ClickTarget().Until(() => !GuildOpen || Campaign.HeadCount > before || PopupManager.Instance.OpenCount > 1));
        // 묻는 창(정말 고용하시겠습니까?)이 떴으면 그 창의 '예' 를 가리킨다
        if (GuildOpen && Campaign.HeadCount <= before && PopupManager.Instance.OpenCount > 1)
            yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("confirm.yes"), "<b>예</b>를 누르면 고용합니다.")
                .ClickTarget().Until(() => Campaign.HeadCount > before || PopupManager.Instance.OpenCount <= 1));
        if (Campaign.HeadCount > before)
            yield return Show(TutorialStep.Say("새 용병은 빈 파티 자리에 바로 들어갑니다."));
    }

    // ── 파티 편성 — 짧게: 자리 · 명단 · 파티 설정 ──────────────

    static bool PartiesShown => SoulTutorialTargets.Has("guild.party.bar");

    IEnumerator ToParties()
    {
        if (!GuildOpen) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("Guild.tab.0"),
                "파티를 확인해 봅시다. <b>파티 편성</b>을 누르세요.", TutorialAnchor.Below)
            .ClickTarget().Until(() => !GuildOpen || PartiesShown));
        yield return WaitUntil(() => !GuildOpen || PartiesShown, 3f, dim: false);
    }

    IEnumerator Seats()
    {
        if (!GuildOpen || !PartiesShown) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.party.bar"),
            "출정할 파티의 자리입니다.\n용병을 고른 뒤 <b>편성</b>이나 <b>빼기</b>를 눌러 자리를 바꿉니다.", TutorialAnchor.Below));
    }

    IEnumerator Roster()
    {
        if (!GuildOpen || !SoulTutorialTargets.Has("guild.party.roster")) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.party.roster"),
            "아래는 용병 명단입니다. <b>미편성</b>은 파티에 들지 않은 용병만, <b>전체</b>는 모든 용병을 보여 줍니다.\n용병을 누르면 오른쪽에 능력치가 나옵니다.", TutorialAnchor.Above));
    }

    IEnumerator Settings()
    {
        if (!GuildOpen || !SoulTutorialTargets.Has("guild.party.settings")) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("guild.party.settings"),
            "<b>파티 설정</b>에서는 목표 층, 탐색 전략, 물약을 쓸 때 같은 작전을 정합니다.", TutorialAnchor.Below));
    }

    IEnumerator Leave()
    {
        if (!GuildOpen) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("Guild.close"), "<b>나가기</b>를 눌러 마을로 돌아갑니다.", TutorialAnchor.Below)
            .ClickTarget().Until(() => !GuildOpen));
    }
}
