using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulVillageTour.cs
//  마을 브리핑 — 길드 안내 다음, 마지막 강제 안내. 지어진 건물을 한 줄씩 짚고, 보스 훈련소, 마무리 인사.
//  (빈 터 · 훈련소 · 깃발대는 짚지 않는다 — 깃발대는 1차 웨이브 뒤 SoulFlagTour 가 맡는다)
//
//  ■ 이미 들어가 본 곳은 건너뛴다
//    길드 회관 · 게시판은 앞의 안내에서 들어가 봤다. 포탈은 첫 출정에서 짚었다.
//  ■ 건물 안은 보여 주지 않는다
//    마을 지도에서 이름표와 함께 짚기만 한다. 자세한 설명은 처음 들어갈 때 건물 안내가 맡는다.
// ============================================================

public class SoulVillageTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulVillageTour;

    static SoulCampaign Campaign => SoulCampaign.Current;
    static SoulVillageView Village => SoulVillageView.Current;

    public override bool Ready => Village != null && Village.Quiet;
    public override bool Expired => Village == null;
    public override bool CompleteOnAbort => false; // 마을을 떠나 끊겼으면 다음에 돌아와서 마저 본다

    // 짚는 순서와 한 줄 (지어지지 않은 건물은 건너뛴다)
    static readonly (SoulBuildingKind kind, string line)[] Lines =
    {
        (SoulBuildingKind.Shop,      "<b>상점</b>\n물약, 두루마리, 야영 도구 같은 소모품을 삽니다."),
        (SoulBuildingKind.Storage,   "<b>무기고</b>\n던전에서 주운 장비를 보관하고, 용병에게 입힙니다."),
        (SoulBuildingKind.Church,    "<b>성당</b>\n다친 용병의 부상을 치료하고, 출정 전에 가호를 받습니다."),
        (SoulBuildingKind.Library,   "<b>서고</b>\n던전에서 가져온 스킬북으로 스킬을 익힙니다."),
        (SoulBuildingKind.SoulAltar, "<b>영혼 제단</b>\n모아 둔 영혼을 용병에게 흡수시킵니다."),
        (SoulBuildingKind.Alchemy,   "<b>연금술 공방</b>\n운에 맡겨 영약을 만들고 강화합니다."),
        (SoulBuildingKind.Merchant,  "<b>떠돌이 상인</b>\n가끔 광장에 들르는 행상입니다. 흔치 않은 물건을 팝니다."),
        (SoulBuildingKind.Memorial,  "<b>기념비</b>\n용병단과 함께한 용병들의 이야기가 남습니다."),
    };

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Intro);
        foreach (var (kind, line) in Lines)
        {
            var k = kind; var l = line;
            steps.Add(() => Building(k, l));
        }
        steps.Add(BossGate);
        steps.Add(Farewell);
    }

    static bool Built(SoulBuildingKind kind)
    {
        if (Village == null || Campaign == null || Campaign.Level(kind) <= 0) return false;
        var rect = Village.BuildingRect(kind);
        return rect != null && rect.gameObject.activeInHierarchy;
    }

    IEnumerator Intro()
    {
        yield return WaitSeconds(0.4f, dim: false);
        if (Village == null) yield break;
        yield return Show(TutorialStep.Say("마지막으로 마을을 한 바퀴 둘러봅시다."));
    }

    IEnumerator Building(SoulBuildingKind kind, string line)
    {
        if (!Built(kind)) yield break;
        yield return Show(TutorialStep.Point(() => Village != null ? Village.BuildingRect(kind) : null, line)
            .With(() => Village != null ? Village.BuildingPlate(kind) : null));
    }

    IEnumerator BossGate()
    {
        if (Village == null || Village.BossPortal == null || !Village.BossPortal.gameObject.activeInHierarchy) yield break;
        yield return Show(TutorialStep.Point(() => Village != null ? Village.BossPortal : null,
                "<b>보스 훈련소</b>\n보스와 겨뤄 보는 곳입니다. 여기서는 용병이 죽지 않습니다.")
            .With(() => Village != null ? Village.BossPortalPlate : null));
    }

    IEnumerator Farewell()
    {
        if (Village == null || Campaign == null) yield break;
        string guild = string.IsNullOrEmpty(Campaign.GuildName) ? "용병단" : $"<b>{Campaign.GuildName}</b>";
        // (줄마다 따로 번역된다 — 줄 끝에 \n 을 붙여 두면 번역 줄과 안 맞는다)
        yield return Show(TutorialStep.Say(string.Join("\n",
            "안내는 여기까지입니다. 이제부터는 당신의 길드입니다!",
            "던전 깊은 곳을 탐험하고, 용병들을 키우고, 길드를 마음껏 운영해 보세요.",
            $"{guild}의 전설이 지금 시작됩니다.")));
    }
}
