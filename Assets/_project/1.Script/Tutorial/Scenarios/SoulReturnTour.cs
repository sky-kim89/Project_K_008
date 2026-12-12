using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulReturnTour.cs
//  귀환 결과 안내 — 첫 원정의 결과 창. 네 칸(도달 · 금화 · 처치 · 획득) → 용병 → 전투 통계 → 확인.
//
//  ■ 언제
//    첫 원정의 결과 창이 떴을 때 (TutorialManager.HandleReturnOpened). 칸들이 다 들어온 뒤에 시작한다.
//    결과 창이 닫히면 거기서 끝 — 본 것으로 친다.
// ============================================================

public class SoulReturnTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulReturnTour;

    static SoulReturnPanel Panel => SoulVillageView.Current != null ? SoulVillageView.Current.ReturnPanel : null;
    static bool Open => Panel != null && Panel.Visible;

    // 칸이 하나씩 들어오는 연출(약 1초)이 끝난 뒤에
    public override bool Ready => Open && Panel.ShownFor > 1.1f;
    public override bool Expired => !Open;
    public override bool CompleteOnAbort => true;

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Sums);
        steps.Add(Members);
        steps.Add(Stats);
        steps.Add(Confirm);
    }

    IEnumerator Sums()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("return.sums"),
            "원정에서 돌아오면 결과가 나옵니다.\n내려간 <b>층</b>, 번 <b>금화</b>, <b>처치</b>한 몬스터, <b>획득</b>한 물건입니다.",
            TutorialAnchor.Below));
    }

    IEnumerator Members()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("return.members"),
            "함께 다녀온 용병들입니다.\n레벨이 오른 용병에게는 <b>레벨업</b> 표시가 붙습니다.",
            TutorialAnchor.Below));
    }

    IEnumerator Stats()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("return.more"),
            "<b>전투 통계</b>에서는 용병마다 어떻게 싸웠는지 자세히 볼 수 있습니다.",
            TutorialAnchor.Above));
    }

    IEnumerator Confirm()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("return.ok"),
                "<b>확인</b>을 눌러 마을로 돌아갑니다.", TutorialAnchor.Above)
            .ClickTarget().Until(() => !Open));
    }
}
