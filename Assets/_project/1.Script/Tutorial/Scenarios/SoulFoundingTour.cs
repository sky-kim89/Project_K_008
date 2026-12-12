using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulFoundingTour.cs
//  창단 안내 — 새 게임에서 튜토리얼을 '예' 로 고른 용병단의 첫 화면 (SoulFoundingPanel).
//
//  ■ 흐름
//    인사 → 용병 세 명 → 교체 (설명만 — 고르게 짜 둔 첫 상을 억지로 바꾸게 하지 않는다)
//    → 결정 → 길드 이름 (직접 쓰기 · 주사위) → 창단
//    창단하면 마을이 뜨고 첫 출정 안내(SoulFirstTripTutorial)가 이어진다.
//
//  ⚠ 두 장(용병 선택 · 길드 이름)을 오간다 — '이전' 으로 돌아갈 수 있다
//    결정 · 창단은 지금 떠 있는 장을 보고 고른다 (while 로 감싼다).
// ============================================================

public class SoulFoundingTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulFounding;
    public override bool CompleteOnAbort => !Founding;

    static SoulFoundingPanel Panel => SoulFoundingPanel.Current;
    static bool Founding => SoulCampaign.Current != null && SoulCampaign.Current.Founding;
    static bool Open => Panel != null && Panel.Visible && Founding;
    static bool Naming => SoulTutorialTargets.Has("found.go");

    public override bool Ready => Open && !SoulLoading.Busy;
    public override bool Expired => !Open;

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Welcome);
        steps.Add(Cards);
        steps.Add(Swap);
        steps.Add(Decide);
    }

    IEnumerator Welcome()
    {
        yield return WaitUntilFree(() => !Open || !SoulLoading.Busy, 30f);
        if (!Open) yield break;
        yield return WaitSeconds(0.3f, dim: false);
        yield return Show(TutorialStep.Say("영혼 용병단에 오신 것을 환영합니다!\n먼저 용병단을 <b>창단</b>해 봅시다."));
    }

    IEnumerator Cards()
    {
        if (!Open || Naming) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("found.card.0"),
                "처음 함께할 용병 세 명입니다.\n앞에서 버티는 용병, 적을 공격하는 용병, 동료를 돕는 용병이 고르게 모였습니다.", TutorialAnchor.Below)
            .With(SoulTutorialTargets.Of("found.card.1"), SoulTutorialTargets.Of("found.card.2")));
    }

    IEnumerator Swap()
    {
        if (!Open || Naming) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("found.swap.0"),
            "마음에 들지 않는 용병은 <b>교체</b>로 다른 후보와 바꿀 수 있습니다.\n몇 번이든 바꿀 수 있습니다.", TutorialAnchor.Below));
    }

    /// <summary>결정 → 길드 이름 → 창단. 지금 떠 있는 장에 맞춰 가리킨다.</summary>
    IEnumerator Decide()
    {
        bool named = false;
        while (Open)
        {
            if (Naming)
            {
                if (!named)
                {
                    named = true;
                    yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("found.name"),
                            "<b>길드 이름</b>을 정합니다.\n칸을 눌러 직접 쓰거나, 주사위로 추천 이름을 받을 수 있습니다.", TutorialAnchor.Below)
                        .With(SoulTutorialTargets.Of("found.roll")));
                    continue;
                }
                // (이름 칸과 주사위도 함께 열어 둔다 — 이름을 바꾸다 창단을 눌러도 된다)
                yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("found.go"),
                        "이름이 정해졌으면 <b>창단</b>을 누르세요.", TutorialAnchor.Below)
                    .With(SoulTutorialTargets.Of("found.name"), SoulTutorialTargets.Of("found.roll"))
                    .ClickTarget().Until(() => !Open || !Naming));
            }
            else if (SoulTutorialTargets.Has("found.next"))
                yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("found.next"),
                        "용병이 마음에 들면 <b>결정</b>을 누르세요.", TutorialAnchor.Above)
                    .ClickTarget().Until(() => !Open || Naming));
            else yield return WaitUntil(() => !Open || Naming || SoulTutorialTargets.Has("found.next"), 2f, dim: false);
        }
    }
}
