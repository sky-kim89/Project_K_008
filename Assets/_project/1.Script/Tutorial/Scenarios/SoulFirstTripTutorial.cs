using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulFirstTripTutorial.cs
//  영혼 용병단 — 마을의 첫 출정. 포탈 → 파티 출정 → 보내기.
//
//  ■ 직접 누르게 한다 (ClickTarget)
//    이 안내의 목적이 '던전에 한 번 들어가 보는 것' 이다. 구멍 안의 버튼만
//    눌리고 나머지는 막혀 있으니, 세 번 누르면 첫 파티가 던전에 내려간다.
//
//  ⚠ 출정 패널의 카드는 수시로 다시 그려진다
//    파티 카드는 Refresh 마다 새로 만들어진다 (금화·초상화가 바뀔 때도).
//    가리키던 버튼이 사라져 스텝이 끝나도, 아직 출정을 고르지 않았으면
//    같은 스텝을 다시 띄운다 — 그래서 스텝마다 while 로 감싼다.
//
//  ⚠ '보내기' 가 끝이다
//    보내면 곧장 던전 씬으로 넘어가 마을이 사라지고, 매니저가 그 순간 Abort 한다
//    (TutorialManager.HandleVillageHidden). 파티가 내려갔으면 완료로 친다.
// ============================================================

public class SoulFirstTripTutorial : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulFirstTrip;

    public override bool CompleteOnAbort => SoulCampaign.Current != null && SoulCampaign.Current.Away.Count > 0;

    static SoulVillageView Village => SoulVillageView.Current;
    static SoulDispatchPanel Dispatch => Village != null ? Village.Dispatch : null;

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(WaitForVillage);
        steps.Add(PointPortal);
        steps.Add(PointParty);
        steps.Add(PointSend);
    }

    /// <summary>
    /// 마을이 화면에 다 올라올 때까지 — 로딩 덮개(SoulLoading)가 걷히기 전에
    /// 말을 걸면 덮개 위에 말풍선이 뜬다.
    /// </summary>
    IEnumerator WaitForVillage()
    {
        yield return WaitUntilFree(() => Village != null && !SoulLoading.Busy && !SoulDoorTransition.Busy, timeout: 30f);
        yield return WaitSeconds(0.4f, dim: false);
    }

    IEnumerator PointPortal()
    {
        while (Dispatch != null && !Dispatch.Visible)
            yield return Show(TutorialStep.Point(
                    () => Village != null ? Village.Portal : null,
                    "<b>던전 포탈</b>을 눌러 출정을 준비하세요.")
                .ClickTarget().KeepRunning()
                .Until(() => Dispatch == null || Dispatch.Visible));
    }

    /// <summary>
    /// 첫 번째로 나갈 수 있는 파티의 출정 토글.
    /// ⚠ 나갈 파티가 없으면(웨이브 방어 중 등) 가리킬 것이 없다 — 붙잡지 않고 넘어간다.
    /// </summary>
    IEnumerator PointParty()
    {
        while (Dispatch != null && Dispatch.Visible && !Dispatch.Picked && Dispatch.FirstToggle != null)
            yield return Show(TutorialStep.Point(
                    () => Dispatch?.FirstToggle,
                    "출정할 파티의 <b>대기</b>를 눌러 <b>출정</b>으로 바꾸세요.")
                .ClickTarget().KeepRunning()
                .Until(() => Dispatch == null || Dispatch.Picked));
    }

    IEnumerator PointSend()
    {
        while (Dispatch != null && Dispatch.Visible && Dispatch.Picked)
            yield return Show(TutorialStep.Point(
                    () => Dispatch?.SendButton,
                    "<b>보내기</b>를 누르면 파티가 던전으로 내려갑니다.")
                .ClickTarget().KeepRunning()
                .Until(() => Dispatch == null || !Dispatch.Visible));
    }
}
