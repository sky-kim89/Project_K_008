using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulQuestTour.cs
//  의뢰 안내 — 첫 귀환 뒤 마을. 던전 탐사 보상 받기 → 1층 의뢰 받기 → 나가기.
//
//  ■ 언제
//    첫 의뢰 '던전 탐사' 가 끝나 보상을 기다릴 때 (Due). 귀환 결과·레벨업이 다 걷힌 뒤에 시작한다 (Ready).
//    보상을 받는 순간 게시판 맨 앞에 쉬운 1층 의뢰가 붙는다 (SoulCampaign.FirstHunt) — 그걸 받게 한다.
//
//  ■ 게시판의 첫 안내는 따로 띄우지 않는다
//    여기서 게시판을 짚었으니 게시판 건물 안내는 본 것으로 친다 (i 버튼으로는 볼 수 있다).
// ============================================================

public class SoulQuestTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulQuestTour;

    static SoulCampaign Campaign => SoulCampaign.Current;
    static SoulVillageView Village => SoulVillageView.Current;
    static bool BoardOpen => PopupManager.Instance != null && PopupManager.Instance.IsOpen(PopupType.SoulBoard);

    /// <summary>던전 탐사가 끝나 보상을 기다린다.</summary>
    public static bool Due(SoulCampaign campaign) => campaign.Active.Exists(q => q.Kind == SoulQuestKind.Explore && q.Done);

    /// <summary>이미 지나간 용병단 — 원정을 다녀왔고 던전 탐사 보상도 받았다.</summary>
    public static bool Done(SoulCampaign campaign) => campaign.Reports.Count > 0 && !campaign.Active.Exists(q => q.Kind == SoulQuestKind.Explore);

    public override bool Ready => Village != null && Village.Quiet;
    public override bool Expired => Village == null;
    public override bool CompleteOnAbort => Campaign != null && !Due(Campaign);

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(ToBoard);
        steps.Add(Claim);
        steps.Add(Take);
        steps.Add(Slots);
        steps.Add(Leave);
    }

    IEnumerator ToBoard()
    {
        yield return WaitSeconds(0.4f, dim: false);
        while (Village != null && !BoardOpen && Due(Campaign))
            yield return Show(TutorialStep.Point(() => Village != null ? Village.BuildingRect(SoulBuildingKind.Board) : null,
                    "첫 의뢰 <b>던전 탐사</b>를 마쳤습니다.\n<b>게시판</b>에서 보상을 받아 봅시다.")
                .With(() => Village != null ? Village.BuildingPlate(SoulBuildingKind.Board) : null)
                .ClickTarget().Until(() => BoardOpen));
        yield return WaitUntil(() => BoardOpen, 5f, dim: false); // (문이 열리는 동안)
        MarkSeen(TutorialId.SoulHelpBoard);
    }

    IEnumerator Claim()
    {
        if (!BoardOpen || !Due(Campaign)) yield break;
        yield return WaitUntil(() => SoulTutorialTargets.Has("board.claim.Explore"), 5f, dim: false);
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("board.claim.Explore"),
                "끝난 의뢰는 <b>보상 받기</b>를 눌러야 보상이 들어옵니다.")
            .ClickTarget().Until(() => !Due(Campaign)));
    }

    IEnumerator Take()
    {
        if (!BoardOpen || Campaign.Active.Count >= Campaign.QuestSlots) yield break;
        yield return WaitUntil(() => SoulTutorialTargets.Has("board.accept.first"), 3f, dim: false);
        if (!SoulTutorialTargets.Has("board.accept.first")) yield break;
        int before = Campaign.Active.Count;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("board.accept.first"),
                "새 의뢰를 받아 봅시다.\n받아 둔 의뢰는 다음 탐험에서 저절로 채워집니다.")
            .With(SoulTutorialTargets.Of("board.card.first"))
            .ClickTarget().Until(() => !BoardOpen || Campaign.Active.Count > before));
    }

    IEnumerator Slots()
    {
        if (!BoardOpen) yield break;
        yield return Show(TutorialStep.Say($"의뢰는 한 번에 <b>{Campaign.QuestSlots}개</b>까지 받을 수 있습니다.\n게시판을 강화하면 더 늘어납니다."));
    }

    IEnumerator Leave()
    {
        if (!BoardOpen) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("Board.close"), "<b>나가기</b>를 눌러 마을로 돌아갑니다.")
            .ClickTarget().Until(() => !BoardOpen));
    }
}
