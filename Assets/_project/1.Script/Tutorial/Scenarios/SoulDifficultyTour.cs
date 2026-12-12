using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulDifficultyTour.cs
//  난이도 안내 — 새 게임에서 튜토리얼을 '예' 로 고른 직후의 난이도 선택 (SoulDifficultyPicker).
//
//  ■ 흐름
//    세 난이도 → 보통 카드의 층 · 웨이브 · 쓰러졌을 때 → 보통의 시작
//    (처음에는 보통만 열려 있다 — 다른 난이도를 고르게 하지 않는다)
//
//  ⚠ 닫기를 누르면 그만 둔다 — 완료로 치지 않으니 다음 새 게임에서 다시 본다.
// ============================================================

public class SoulDifficultyTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulDifficulty;
    public override bool CompleteOnAbort => false;

    static bool Open => SoulDifficultyPicker.Visible;
    const int Normal = (int)SoulDifficulty.Normal;

    public override bool Ready => Open && !SoulLoading.Busy;
    public override bool Expired => !Open;

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Choices);
        steps.Add(Chips);
        steps.Add(Start);
    }

    IEnumerator Choices()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("difficulty.card.0"),
                "먼저 <b>난이도</b>를 고릅니다.\n어려울수록 던전이 깊고, 웨이브가 많아집니다. 잠긴 난이도는 나중에 열립니다.", TutorialAnchor.Below)
            .With(SoulTutorialTargets.Of("difficulty.card.1"), SoulTutorialTargets.Of("difficulty.card.2")));
    }

    IEnumerator Chips()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("difficulty.chips." + Normal),
            "던전의 층 수, 막아야 할 웨이브 수, 쓰러진 용병이 받는 벌칙입니다.\n아이콘을 누르면 자세한 설명이 나옵니다."));
    }

    IEnumerator Start()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("difficulty.start." + Normal),
                "처음이라면 <b>보통</b>으로 시작해 봅시다. <b>시작</b>을 누르세요.")
            .ClickTarget().Until(() => !Open));
    }
}
