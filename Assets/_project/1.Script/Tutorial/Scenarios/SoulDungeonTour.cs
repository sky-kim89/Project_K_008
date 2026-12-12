using System;
using System.Collections;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEngine;

// ============================================================
//  SoulDungeonTour.cs
//  던전 안내 — 첫 출정의 던전 화면. 첫 출정 안내(SoulFirstTripTutorial)에서 이어진다.
//
//  ■ 첫 출정은 고정 맵이다 (SoulFirstMap — 사용자 요청 2026-12-12)
//    시작 방 ─ 복도 ─ 몬스터 두 마리 방 ─ 복도 ─ 몬스터 무리 홀 ─ 내려가는 길.
//    한 줄로 이어져 있어서 안내가 어디에 무엇이 있는지 안다. 다음 출정부터 · 새 용병단은 원래대로 무작위.
//
//  ■ 흐름
//    빛나는 바닥 누르기 (두 번) → 직접 걸어 적 찾기 → 첫 전투: 전투는 자동이라는 것
//    → 자동 켜기 → 자동 탐험으로 무리까지 → 불리한 싸움: 두루마리 읽기 → 끝까지 지켜보기
//    → 화면 아이콘 → 탈출
//
//  ■ 읽는 동안은 던전도 멈춘다
//    TutorialManager 가 SoulExpeditionRunner.Held 까지 붙잡는다 (원정은 unscaled 시간으로 흐른다).
//
//  ⚠ 원정은 언제든 끝날 수 있다 (전멸 · 스스로 후퇴)
//    스텝마다 Over 를 먼저 보고, 끝났으면 남은 것을 조용히 건너뛴다. 화면을 떠나면 본 것으로 친다.
//  ⚠ 고정 맵이 아닐 수도 있다 (이 안내가 생기기 전에 내려간 원정 · 다른 파티와 같은 날 같은 층)
//    그때는 가리킬 바닥이 없다 — 직접 걸어 보기만 하고, 무리 대신 아무 싸움에서나 두루마리를 권한다.
// ============================================================

public class SoulDungeonTour : TutorialScenario
{
    public override TutorialId Id => TutorialId.SoulDungeonTour;
    public override bool CompleteOnAbort => true;

    static SoulHudView Hud => SoulHudView.Current;
    static SoulDungeonSession Session => Hud != null ? Hud.TourSession : null;
    static bool Over => Session == null || Session.Finished || Session.Defeated || Session.Recalled;
    static bool Fighting => Session != null && Session.InCombat;
    static bool Escaping => Session != null && (Session.Plan == SoulPartyPlan.Escape || Session.Plan == SoulPartyPlan.Retreat);
    static bool Fixed => Session != null && Session.Map.Width == SoulFirstMap.Width && Session.Layout.Halls.Count == 1
                         && Session.Layout.Halls[0].Equals(SoulFirstMap.PackHall);

    // 무리(고정 맵의 PackGroup)가 붙었다 — 고정 맵이 아니면 아무 싸움
    static bool PackEngaged => Fixed
        ? Session.Monsters.Exists(m => m.Alive && m.Group == SoulFirstMap.PackGroup && m.CurrentTarget is SoulMercenary)
        : Fighting;
    static bool PackDown => Fixed && !Session.Monsters.Exists(m => m.Alive && m.Group == SoulFirstMap.PackGroup);

    public override bool Ready => Hud != null && !Over && !SoulLoading.Busy && !SoulDoorTransition.Busy;
    public override bool Expired => Hud == null;

    const string GiftScroll = "scroll_fury";
    const float Calm = 1.5f; // 전투 중 표시는 적을 바꿀 때 잠깐씩 꺼진다 — 이만큼 조용해야 끝난 것으로 친다

    protected override void Build(List<Func<IEnumerator>> steps)
    {
        steps.Add(Begin);
        steps.Add(TapWalk);
        steps.Add(WalkOn);
        steps.Add(FirstFight);
        steps.Add(AutoOn);
        steps.Add(AutoWalk);
        steps.Add(Scroll);
        steps.Add(PackFight);
        steps.Add(Cards);
        steps.Add(Loot);
        steps.Add(Speed);
        steps.Add(Aim);
        steps.Add(PartyMove);
        steps.Add(SoulsAndBag);
        steps.Add(Map);
        steps.Add(Escape);
        steps.Add(End);
    }

    /// <summary>덮개가 걷히면 자동을 끄고 말을 건다.</summary>
    IEnumerator Begin()
    {
        yield return WaitUntilFree(() => Over || (!SoulLoading.Busy && !SoulDoorTransition.Busy), 30f);
        if (Over) yield break;
        Session.AutoExplore = false; // (이번 원정만 — 설정의 기본값은 그대로)
        SoulWorldView.Orders = 0;
        yield return Show(TutorialStep.Say("던전에 들어왔습니다!\n처음엔 파티를 직접 움직여 봅시다."));
    }

    /// <summary>
    /// 빛나는 바닥을 눌러 걷는다 — 첫 복도에서 파티 맨 앞보다 몇 칸 앞 (SoulFirstMap.Walk*), 두 번.
    /// 구멍 안만 눌리니 그 자리로 간다. 도착할 때까지 기다렸다가 다음 자리를 보인다.
    /// ⚠ 화면이 뜨기 전에 용병들이 조금 흩어져 있을 수 있다 — 자리는 정해 두지 않고 맨 앞 용병에서 잰다.
    /// </summary>
    IEnumerator TapWalk()
    {
        if (!Fixed) yield break;
        for (int i = 0; i < SoulFirstMap.WalkTaps; i++)
        {
            if (Over || Fighting) yield break;
            int front = 0;
            foreach (var hero in Session.Mercenaries) if (hero.Alive) front = Mathf.Max(front, Session.Map.Cell(hero.Position).x);
            if (front + 2 >= SoulFirstMap.WalkEnd) yield break;
            var spot = new Vector2Int(Mathf.Min(front + SoulFirstMap.WalkAhead, SoulFirstMap.WalkEnd), SoulFirstMap.WalkRow);
            int before = SoulWorldView.Orders;
            string say = i == 0 ? "빛나는 곳을 <b>눌러</b> 파티를 움직여 보세요." : "잘했습니다! 한 번 더 눌러 앞으로 가 봅시다.";
            yield return Show(TutorialStep.Point(() => Hud != null ? Hud.TourSpot(spot) : null, say)
                .ClickTarget().Until(() => Over || SoulWorldView.Orders > before));
            yield return WaitUntil(() => Over || Fighting || Near(spot, 2.5f), 8f, dim: false);
        }
    }

    // 이제 혼자 — 적이 나올 때까지 바닥을 눌러 걷는다
    IEnumerator WalkOn()
    {
        if (Over || Fighting) yield break;
        string say = Fixed
            ? "이제 직접 바닥을 눌러 앞으로 나아가세요.\n어두운 곳은 가까이 가면 보입니다."
            : "밝게 보이는 <b>바닥을 눌러</b> 파티를 움직여 보세요.\n적과 마주칠 때까지 나아가 봅시다.";
        yield return Show(TutorialStep.Free(say, () => Over || Fighting, 120f));
    }

    /// <summary>첫 전투 — 싸움은 용병들이 알아서 한다는 것을 알리고 끝까지 보게 한다.</summary>
    IEnumerator FirstFight()
    {
        if (Over || !Fighting) yield break;
        yield return Show(TutorialStep.Say("몬스터와 마주쳤습니다!\n<b>전투는 자동</b>입니다. 용병들이 알아서 싸웁니다.", TutorialAnchor.Top));
        yield return Show(TutorialStep.Free("전투가 끝날 때까지 지켜보세요.", QuietFor(), 120f));
    }

    IEnumerator AutoOn()
    {
        if (Over || Session.AutoExplore) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.auto"),
                "잘했습니다! 이번엔 <b>자동</b>을 눌러 보세요.\n켜 두면 파티가 스스로 길을 찾고, 적을 찾아 싸웁니다.")
            .ClickTarget().Until(() => Over || Session.AutoExplore));
    }

    /// <summary>자동 탐험으로 무리까지 — 플레이어는 지켜보기만 한다.</summary>
    IEnumerator AutoWalk()
    {
        if (Over || PackEngaged) yield break;
        string say = Fixed ? "자동 탐험 중입니다. 파티가 알아서 다음 적을 찾아갑니다." : "자동 탐험 중입니다. 파티가 알아서 적을 찾아갑니다.";
        yield return Show(TutorialStep.Free(say, () => Over || PackEngaged, 150f));
    }

    /// <summary>
    /// 무리와 붙었다 — 몰려드는 것을 잠깐 보여 주고 (멈춘 채) 두루마리를 권한다.
    /// 주머니에 읽을 것이 없으면 한 장 넣어 준다 (투지의 두루마리: 싸움 중에 읽어 보기 좋다).
    /// 눌러서 읽으면 파티 전체가 그 색으로 빛난다 (SoulScrollFx).
    /// </summary>
    IEnumerator Scroll()
    {
        if (Over) yield break;
        if (PackEngaged) yield return WaitSeconds(1f, dim: false); // (무리가 몰려드는 것을 보게)
        if (Over) yield break;
        string id = null;
        foreach (var supply in SoulSupplies.All)
            if (supply.Kind == SoulSupplyKind.Scroll && SoulSupplies.PlayerScroll(supply.Id) && SoulDungeonSession.Count(Session.Pouch, supply.Id) > 0) { id = supply.Id; break; }
        bool gift = id == null;
        if (gift)
        {
            id = GiftScroll;
            Session.Pouch[id] = SoulDungeonSession.Count(Session.Pouch, id) + 1;
        }
        string key = "hud.scroll." + id;
        yield return WaitUntil(() => Over || SoulTutorialTargets.Has(key), 3f, dim: false); // (주머니 줄이 다시 그려질 때까지)
        if (Over || !SoulTutorialTargets.Has(key)) yield break;

        int before = SoulDungeonSession.Count(Session.Pouch, id);
        string name = SoulSupplies.Get(id)?.Name ?? "두루마리";
        string head = Fighting ? "<b>몬스터 무리</b>입니다! 불리한 싸움에서는 <b>두루마리</b>를 써 보세요!" : "싸움이 힘들 때는 <b>두루마리</b>를 써 보세요!";
        string tail = gift ? $"<b>{name}</b>를 한 장 챙겨 드렸습니다. 눌러서 읽으세요." : $"<b>{name}</b>를 눌러서 읽으세요.";
        string say = head + "\n" + tail; // (줄마다 따로 번역된다 — 줄 앞에 \n 을 붙여 두면 번역 줄과 안 맞는다)
        // (읽는 동안은 멈춘다 — 두루마리는 멈춘 채로도 읽힌다: SoulDungeonSession.UseSupply)
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of(key), say)
            .ClickTarget()
            .Until(() => Over || SoulDungeonSession.Count(Session.Pouch, id) < before));
        yield return WaitSeconds(1.8f, dim: false); // 빛나는 것을 보게
    }

    /// <summary>무리를 끝까지 — 다 쓰러뜨리거나 싸움이 잦아들 때까지.</summary>
    IEnumerator PackFight()
    {
        if (Over) yield break;
        if (Fighting)
        {
            var quiet = QuietFor(2f);
            yield return Show(TutorialStep.Free("두루마리의 힘이 파티를 감쌉니다!\n싸움이 끝날 때까지 지켜보세요.", () => quiet() || PackDown, 150f));
        }
        if (Over) yield break;
        yield return Show(TutorialStep.Say("무리를 물리쳤습니다!\n돌아가기 전에 화면을 살펴봅시다."));
    }

    IEnumerator Cards()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.cards"),
            "<b>용병 카드</b>입니다. 체력, 스태미나, 마나와 상태 이상이 보입니다.\n카드를 누르면 그 용병을 따라가고, 한 번 더 누르면 자세히 볼 수 있습니다.",
            TutorialAnchor.Above));
    }

    IEnumerator Loot()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.gold"),
                "왼쪽부터 <b>금화</b>, <b>영혼석</b>, <b>보관한 영혼</b>입니다.\n영혼석에 담은 영혼은 파티가 전멸해도 사라지지 않습니다.", TutorialAnchor.Below)
            .With(SoulTutorialTargets.Of("hud.preserve"), SoulTutorialTargets.Of("hud.vault")));
    }

    IEnumerator Speed()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.speed"),
            "<b>배속</b> — 누를 때마다 게임 속도가 바뀝니다.", TutorialAnchor.Below));
    }

    IEnumerator Aim()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.aim"),
            "<b>탐험 방식</b> — 파티가 무엇을 먼저 할지 정합니다. 탈출도 여기서 명령합니다.", TutorialAnchor.Below));
    }

    IEnumerator PartyMove()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.party"),
            "<b>파티 이동</b> — 바닥을 누르면 파티 전체가 움직입니다.\n누르면 고른 용병 한 명만 움직이도록 바뀝니다.", TutorialAnchor.Below));
    }

    IEnumerator SoulsAndBag()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.soul"),
                "몬스터를 쓰러뜨리면 가끔 <b>영혼</b>과 <b>장비</b>를 얻습니다.\n얻은 영혼은 여기, 주운 장비는 가방에 모입니다.", TutorialAnchor.Below)
            .With(SoulTutorialTargets.Of("hud.bag")));
    }

    IEnumerator Map()
    {
        if (Over) yield break;
        yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.minimap"),
            "<b>지도</b>입니다. 지나온 길과 찾은 출구가 표시됩니다."));
    }

    IEnumerator Escape()
    {
        if (Over || Escaping || !Session.EscapeAllowed) yield break;
        while (!Over && !Escaping)
        {
            string say = Session.CanChooseRoute
                ? "잘 싸웠습니다. <b>탈출</b>이 나올 때까지 이 버튼을 눌러 마을로 돌아갑시다."
                : "잘 싸웠습니다. 이제 <b>탈출</b>을 눌러 마을로 돌아갑시다.";
            yield return Show(TutorialStep.Point(SoulTutorialTargets.Of("hud.aim"), say, TutorialAnchor.Below)
                .ClickTarget().Until(() => Over || Escaping));
        }
    }

    IEnumerator End()
    {
        if (Over && Session == null) yield break;
        yield return Show(TutorialStep.Say("파티가 출구까지 걸어가 던전을 빠져나옵니다.\n마을로 돌아가면 게시판에서 의뢰 보상을 받아 봅시다."));
    }

    // ── 도우미 ──

    /// <summary>파티 누군가가 그 칸 가까이 왔다.</summary>
    static bool Near(Vector2Int cell, float tiles)
    {
        if (Session == null) return false;
        var point = Session.Map.Center(cell);
        foreach (var hero in Session.Mercenaries)
            if (hero.Alive && Vector2.Distance(hero.Position, point) <= tiles) return true;
        return false;
    }

    /// <summary>싸움이 `seconds` 넘게 조용하다 (끝났다) — 원정이 끝나도 참.</summary>
    static Func<bool> QuietFor(float seconds = Calm)
    {
        float calm = Time.realtimeSinceStartup;
        return () =>
        {
            if (Fighting) calm = Time.realtimeSinceStartup;
            return Over || Time.realtimeSinceStartup - calm > seconds;
        };
    }
}
