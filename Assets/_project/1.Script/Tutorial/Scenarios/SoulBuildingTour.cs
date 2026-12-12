using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;

// ============================================================
//  SoulBuildingTour.cs
//  건물 안내 — 건물 화면을 처음 열면 한 번 저절로, 그 뒤로는 머리줄의 i 버튼으로.
//
//  ■ 건물 하나 = 표 한 줄
//    시나리오 클래스를 건물마다 만들지 않는다. 모든 건물 화면은 같은 틀(SoulBuildingPopup)이라
//    짚을 곳이 같다: 머리줄(이름·설명) → 탭마다 한 줄 → 작업 칸 → 강화 → i 버튼.
//    건물마다 다른 것은 '탭과 작업 칸에 무슨 말을 할지' 뿐이라 그것만 표에 적는다.
//    첫 줄(건물이 하는 일)은 마을 데이터의 건물 설명을 그대로 쓴다 — 같은 말을 두 곳에 두지 않는다.
//
//  ■ 화면이 닫히면 거기서 끝난다
//    가리킬 화면이 사라졌으니 남은 스텝은 건너뛰고, 본 것으로 친다 (CompleteOnAbort).
// ============================================================

public class SoulBuildingTour : TutorialScenario
{
    readonly SoulBuildingKind _kind;
    readonly string _body;      // 작업 칸에 대한 한 줄 (null: 없음)
    readonly string[] _tabs;    // 탭마다 한 줄 (탭 순서대로, null: 그 탭은 말하지 않음)

    SoulBuildingTour(SoulBuildingKind kind, string body, params string[] tabs)
    {
        _kind = kind;
        _body = body;
        _tabs = tabs ?? new string[0];
    }

    // ── 건물별 표 ────────────────────────────────────────────
    //  말은 짧게, 그 화면에서 처음 보는 사람이 놓치기 쉬운 것만.

    static readonly SoulBuildingTour[] Table =
    {
        new(SoulBuildingKind.Guild, null,
            "<b>파티 편성</b> — 출정할 파티를 짜고 자리를 바꿉니다.",
            "<b>용병 명부</b> — 용병단의 모든 용병입니다. 누르면 자세히 볼 수 있습니다.",
            "<b>용병 고용</b> — 후보를 골라 금화로 고용합니다.",
            "<b>길드 관리</b> — 금화로 길드 능력과 건물을 올립니다. 길드 회관 레벨이 오르면 더 많은 칸이 열립니다."),
        new(SoulBuildingKind.Shop, null,
            "<b>구매</b> — 물약, 두루마리, 야영 도구 같은 소모품을 삽니다.",
            "<b>보관품</b> — 가진 소모품과 보관한 영혼을 봅니다."),
        new(SoulBuildingKind.Church,
            "부상이 많을수록 스킬이 비싸지고 실패하기 쉽습니다. 출정 전에 치료해 두세요."),
        new(SoulBuildingKind.Training, null,
            "<b>훈련</b> — 용병을 훈련에 보냅니다. 끝나면 레벨업처럼 하나를 고릅니다.",
            "<b>대련장</b> — 용병끼리 맞붙어 봅니다."),
        new(SoulBuildingKind.Storage,
            "더 좋은 장비를 쓸 수 있는 용병이 있으면 마을의 무기고에 표시가 뜹니다."),
        new(SoulBuildingKind.Library, null),
        new(SoulBuildingKind.Memorial, null),
        new(SoulBuildingKind.SoulAltar, null),
        new(SoulBuildingKind.Merchant, null),
        new(SoulBuildingKind.Board,
            "위는 받아 둔 의뢰, 아래는 받을 수 있는 의뢰입니다. 끝난 의뢰는 <b>보상 받기</b>를 눌러야 보상이 들어옵니다."),
        new(SoulBuildingKind.Alchemy, null),
        new(SoulBuildingKind.FlagStand, null,
            "<b>깃발대</b> — 얻은 깃발을 세웁니다. 깃발은 저절로 세워지지 않습니다.",
            "<b>깃발 도감</b> — 모든 깃발을 모아 봅니다."),
    };

    public static IEnumerable<SoulBuildingTour> All() => Table;

    /// <summary>건물의 안내 번호 (20 + 건물 종류). 안내가 없는 건물은 None.</summary>
    public static TutorialId IdOf(SoulBuildingKind kind)
    {
        var id = (TutorialId)(20 + (int)kind);
        return Enum.IsDefined(typeof(TutorialId), id) ? id : TutorialId.None;
    }

    public static bool Has(SoulBuildingKind kind) => IdOf(kind) != TutorialId.None && Array.Exists(Table, t => t._kind == kind);

    // ── 시나리오 ─────────────────────────────────────────────

    public override TutorialId Id => IdOf(_kind);
    public override PopupType StagePopup => SoulBuildingPopup.PopupFor(_kind);
    public override bool Expired => !Open;
    public override bool CompleteOnAbort => true;
    public override bool Skippable => true;          // 처음 저절로 뜰 때도 — 이미 아는 사람이 있다
    public override bool SkipFoldsQueue => false;    // 건물 안내를 건너뛴 것이 의뢰·길드 안내까지 접으면 안 된다

    bool Open => PopupManager.Instance != null && PopupManager.Instance.IsOpen(StagePopup);
    string Key(string part) => $"{_kind}.{part}";

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(WaitBuilt);
        steps.Add(Intro);
        for (int i = 0; i < _tabs.Length; i++)
        {
            int tab = i;
            if (_tabs[tab] != null) steps.Add(() => Tab(tab));
        }
        if (_body != null) steps.Add(Body);
        steps.Add(Upgrade);
        steps.Add(Help);
    }

    /// <summary>화면이 다 그려질 때까지 (머리줄이 생겨야 가리킬 수 있다).</summary>
    IEnumerator WaitBuilt()
    {
        yield return WaitUntil(() => !Open || SoulTutorialTargets.Has(Key("header")), timeout: 5f, dim: false);
    }

    IEnumerator Intro()
    {
        var campaign = SoulCampaign.Current;
        if (!Open || campaign == null) yield break;
        var def = campaign.Building(_kind);
        string text = string.IsNullOrEmpty(def.Description) ? $"<b>{def.Name}</b>" : $"<b>{def.Name}</b>\n{def.Description}";
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of(Key("header")), text, TutorialAnchor.Below));
    }

    IEnumerator Tab(int index)
    {
        if (!Open || !SoulTutorialTargets.Has(Key($"tab.{index}"))) yield break; // (탭 줄이 숨은 화면: 빈 터)
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of(Key($"tab.{index}")), _tabs[index], TutorialAnchor.Below));
    }

    IEnumerator Body()
    {
        if (!Open) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of(Key("body")), _body, TutorialAnchor.Center));
    }

    IEnumerator Upgrade()
    {
        if (!Open || !SoulTutorialTargets.Has(Key("upgrade"))) yield break; // (최고 레벨 · 길드 회관: 강화 버튼이 없다)
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of(Key("upgrade")),
            "<b>강화</b>하면 건물 레벨이 오릅니다. 다음 레벨에서 좋아지는 점은 이름 아래에 적혀 있습니다.", TutorialAnchor.Below));
    }

    IEnumerator Help()
    {
        if (!Open || Replaying) yield break; // (i 로 다시 보는 사람에게 i 를 가르칠 필요는 없다)
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of(Key("help")),
            "이 설명은 <b>i</b> 버튼으로 언제든 다시 볼 수 있습니다.", TutorialAnchor.Below));
    }
}
