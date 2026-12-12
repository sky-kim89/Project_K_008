using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulFlagTour.cs
//  깃발대 안내 — 1차 웨이브를 처음 막아 깃발대가 저절로 세워진 뒤, 한 번.
//  마을의 깃발대를 짚고 → 깃발이 무엇인지 → 눌러서 들어가게 한다.
//  들어가면 깃발대 건물 안내(SoulHelpFlagStand)가 이어서 뜬다.
// ============================================================

public class SoulFlagTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulFlagTour;

    static SoulCampaign Campaign => SoulCampaign.Current;
    static SoulVillageView Village => SoulVillageView.Current;
    static bool StandOpen => PopupManager.Instance != null && PopupManager.Instance.IsOpen(PopupType.SoulFlagStand);
    static bool StandShown
    {
        get
        {
            if (Village == null || Campaign == null || Campaign.Level(SoulBuildingKind.FlagStand) <= 0) return false;
            var rect = Village.BuildingRect(SoulBuildingKind.FlagStand);
            return rect != null && rect.gameObject.activeInHierarchy;
        }
    }

    /// <summary>첫 웨이브를 막아 깃발대가 섰다.</summary>
    public static bool Due(SoulCampaign campaign) =>
        campaign != null && campaign.WavesCleared >= 1 && campaign.Level(SoulBuildingKind.FlagStand) > 0;

    public override bool Ready => Village != null && Village.Quiet && StandShown;
    public override bool Expired => Village == null;
    public override bool CompleteOnAbort => false; // 마을을 떠나 끊겼으면 다음에 돌아와서 마저 본다

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Raised);
        steps.Add(Flags);
        steps.Add(Enter);
    }

    static Func<UnityEngine.RectTransform> Stand => () => Village != null ? Village.BuildingRect(SoulBuildingKind.FlagStand) : null;
    static Func<UnityEngine.RectTransform> Plate => () => Village != null ? Village.BuildingPlate(SoulBuildingKind.FlagStand) : null;

    IEnumerator Raised()
    {
        yield return WaitSeconds(0.4f, dim: false);
        if (!StandShown) yield break;
        yield return Show(TutorialStep.Point(Stand, "<b>1차 웨이브</b>를 막아 내자 마을에 <b>깃발대</b>가 세워졌습니다!").With(Plate));
    }

    IEnumerator Flags()
    {
        if (!StandShown) yield break;
        yield return Show(TutorialStep.Point(Stand,
            "보스 처치, 웨이브 방어 같은 업적을 이루면 <b>깃발</b>을 얻습니다.\n깃발대에 세운 깃발은 모든 용병에게 힘을 줍니다.").With(Plate));
    }

    IEnumerator Enter()
    {
        if (!StandShown || StandOpen) yield break;
        yield return Show(TutorialStep.Point(Stand, "깃발대를 눌러 들어가 보세요.").With(Plate)
            .ClickTarget().Until(() => StandOpen || Village == null));
    }
}
