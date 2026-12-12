using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulWaveTour.cs
//  웨이브 안내 — 처음으로 층을 돌파하고(2층 도달) 마을에 돌아왔을 때, 한 번.
//  웨이브 포탈 → 웨이브 창 (보스 · 출전 파티 · 도전) → 한 줄 정리.
//
//  ■ 도전은 누르게 하지 않는다
//    언제 부를지는 플레이어 몫이다 (시간 제한이 없다). 창을 열어 둔 채 끝난다.
// ============================================================

public class SoulWaveTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulWaveTour;

    static SoulCampaign Campaign => SoulCampaign.Current;
    static SoulVillageView Village => SoulVillageView.Current;
    static bool PanelOpen => Village != null && Village.WavePanel != null && Village.WavePanel.Visible;
    static bool PortalShown => Village != null && Village.WavePortal != null && Village.WavePortal.gameObject.activeInHierarchy;

    /// <summary>첫 웨이브가 열렸고 아직 부르지 않았다.</summary>
    public static bool Due(SoulCampaign campaign) =>
        campaign != null && campaign.FloorsCleared >= 1 && campaign.WavesCleared == 0 && !campaign.WaveActive;

    public override bool Ready => Village != null && Village.Quiet && PortalShown;
    public override bool Expired => Village == null || !Due(Campaign);
    public override bool CompleteOnAbort => true;

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Portal);
        steps.Add(Open);
        steps.Add(Boss);
        steps.Add(Parties);
        steps.Add(Challenge);
        steps.Add(Goal);
    }

    IEnumerator Portal()
    {
        yield return WaitSeconds(0.4f, dim: false);
        if (!PortalShown) yield break;
        yield return Show(TutorialStep.Point(() => Village != null ? Village.WavePortal : null,
                "층을 돌파하면 그 층의 <b>웨이브</b>가 열립니다.\n그 층의 몬스터와 보스가 군단이 되어 마을로 쳐들어옵니다.")
            .With(() => Village != null ? Village.WavePortalPlate : null));
    }

    IEnumerator Open()
    {
        if (!PortalShown || PanelOpen) yield break;
        yield return Show(TutorialStep.Point(() => Village != null ? Village.WavePortal : null, "웨이브 포탈을 눌러 보세요.")
            .With(() => Village != null ? Village.WavePortalPlate : null)
            .ClickTarget().Until(() => PanelOpen || Village == null));
        yield return WaitUntil(() => SoulTutorialTargets.Has("wave.go"), 3f, dim: false);
    }

    IEnumerator Boss()
    {
        if (!PanelOpen || !SoulTutorialTargets.Has("wave.boss")) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("wave.boss"),
            "군단을 이끄는 <b>보스</b>입니다.\n웨이브를 막아 내면 보스의 영혼을 반드시 얻습니다.", TutorialAnchor.Below));
    }

    IEnumerator Parties()
    {
        if (!PanelOpen || !SoulTutorialTargets.Has("wave.parties") || Campaign == null) yield break;
        // (마을에 파티가 없으면 칸도 없다 — 풀에서 다시 쓰인 옛 표시를 짚지 않게)
        if (!Campaign.Parties.Exists(p => p.Members.Count > 0 && !Campaign.IsAway(p))) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("wave.parties"),
            "마을에 있는 파티가 모두 함께 막습니다. 던전에 내려간 파티는 싸울 수 없습니다.\n<b>대기</b>로 바꾼 파티는 이번 웨이브에 나가지 않습니다.",
            TutorialAnchor.Above));
    }

    IEnumerator Challenge()
    {
        if (!PanelOpen || !SoulTutorialTargets.Has("wave.go")) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("wave.go"),
            "준비가 되면 <b>도전</b>을 누르세요.\n시간 제한은 없으니 용병을 충분히 키운 뒤에 도전해도 됩니다.\n막지 못해도 웨이브는 다시 도전할 수 있습니다.",
            TutorialAnchor.Above));
    }

    IEnumerator Goal()
    {
        if (Village == null) yield break;
        yield return Show(TutorialStep.Say("웨이브를 하나씩 막아 마지막 웨이브까지 마을을 지켜 내면 용병단의 승리입니다!"));
    }
}
