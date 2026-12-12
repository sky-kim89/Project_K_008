using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ============================================================
//  TutorialOverlay.cs
//  튜토리얼 전용 UI 팔레트. TutorialManager 가 소유하며 화면 최상단에 뜬다.
//
//  ■ 구성 (전부 런타임 생성 — 프리팹 의존 없음)
//    TutorialCanvas (sortingOrder 30000)
//      ├ Dim_T / Dim_B / Dim_L / Dim_R  — 하이라이트 구멍 바깥만 덮는 네 장
//      ├ Blocker                        — 화면 전체 입력 차단 (구멍만 통과)
//      ├ Ripple                         — 눌러야 하는 곳에서 퍼지는 테두리 (ClickTarget 만)
//      ├ Frame                          — 구멍 테두리 네 줄
//      ├ BubbleGroup                    — 말풍선 묶음 (등장 연출은 묶음째 움직인다)
//      │   ├ TailEdge · Edge · TailFill · Bubble(본문 + 안내)
//      └ SkipBtn                        — 건너뛰기 (항상 오른쪽 위)
//
//  ■ 연출 (2026-11-26)
//    - 구멍이 스텝 사이를 미끄러져 옮겨 간다 — 화면 전체가 깜빡이며 바뀌면
//      "어디가 바뀌었나" 를 눈이 다시 찾아야 한다. 움직임이 시선을 끌고 간다.
//      구멍이 없던 상태에서는 대상 한가운데에서 열리고, 없어질 때는 그 자리로 닫힌다.
//    - 말풍선은 대상 반대쪽에서 살짝 다가오며 나타나고, 꼬리가 대상을 가리킨다.
//    - 눌러야 하는 스텝(ClickTarget)은 테두리 밖으로 고리가 퍼진다.
//      읽기만 하는 스텝은 테두리가 숨 쉬듯 밝기만 바뀐다 — 둘이 구분돼야 한다.
//    - "화면을 누르면 계속" 은 천천히 깜빡인다.
//    ⚠ 전부 실시간(unscaled)으로 돈다 — 읽는 스텝은 timeScale 0 이다.
//    ⚠ 장식 그림·스프라이트를 쓰지 않는다 — 평면 사각형과 선만 (꼬리도 45° 돌린 사각형).
//      예외: 눌러야 하는 스텝의 시범 손 (2026-12-12, K_004 에서) — ui_tut_hand(_press), 없으면 금색 점.
//
//  ⚠ 건너뛰기 버튼은 Blocker 보다 뒤 형제여야 한다
//    Blocker 는 화면 전체를 먹는 판이다. 앞 형제로 두면 레이캐스트가 Blocker 에
//    먼저 걸려 눌리지 않는다 — "빠져나갈 수 없는 튜토리얼" 이 된다.
//    그래서 Build() 의 맨 마지막에 만든다.
//
//  ■ 왜 딤을 네 장으로 나누나
//    한 장으로 덮으면 하이라이트 대상까지 같이 어두워져 "가리키는 중" 이
//    안 읽힌다. 기본 UI 셰이더로 구멍을 뚫으려면 스텐실이나 전용 셰이더가
//    필요한데, 사각형 네 장이면 셰이더 없이 같은 그림이 나온다.
//
//  ■ 입력 차단은 딤이 아니라 Blocker 가 한다
//    딤은 보여주는 역할만 맡는다. 차단을 딤에 맡기면 구멍의 네 모서리
//    바깥쪽에 판정이 겹치거나 비는 자리가 생긴다.
//    Blocker 는 화면 전체를 덮되 ICanvasRaycastFilter 로 구멍 안만
//    "내 것이 아니다" 라고 답해 그 아래 버튼이 눌리게 둔다.
//    ⚠ 판정 구멍은 애니메이션을 타지 않는다 — 언제나 최종 자리다.
//
//  ⚠ 폰트에 없는 글리프를 쓰지 않는다 (UI 규칙 2)
//    안내 문구에 ▶ ✔ 같은 기호를 쓰면 두부(□)로 나온다.
// ============================================================

public class TutorialOverlay : MonoBehaviour
{
    // ── 치수 ─────────────────────────────────────────────────
    const int   SortingOrder = 30000;  // 맨 위 — 다른 캔버스는 모두 500 아래 (화면 10 · 팝업 200 · 툴팁 300 · 토스트 410)
    const float BubbleMaxW   = 900f;

    // ⚠ 자리가 좁으면 말풍선을 이만큼까지 줄인다
    //   최대 폭을 고집하면 "양옆 어디에도 900 이 안 들어감 → 화면 중앙" 으로 떨어져
    //   가리키던 대상을 그대로 덮는다 (LayoutBubble 주석 참고).
    //   FontMd 기준 본문 폭 456 ≈ 한 줄 10자 — 이보다 좁으면 읽기가 더 나빠지므로
    //   그때는 차라리 중앙에 두고 겹치는 쪽을 택한다.
    const float BubbleMinW   = 520f;
    const float BubblePad    = 28f;
    const float BubbleGap    = 40f;    // 타겟과 말풍선 사이 간격 (꼬리가 들어갈 자리)
    const float BubbleEdgeW  = 2f;
    const float BodyLineGap  = 8f;     // 본문 줄 간격 (TMP lineSpacing)
    const float BodySize     = 30f;    // 게임 UI 본문 크기에 맞춘다 (SoulUi 26~30)
    const float HintSize     = 22f;
    const float HintRow      = 34f;    // 안내 한 줄 높이
    float HintRoom => string.IsNullOrEmpty(_hint.text) ? 0f : HintRow;
    const float TopBarRoom   = 96f + 24f;  // Top 말풍선: 게임 상단 바(96) 아래에서 시작
    const float TailSize     = 22f;    // 꼬리(45° 사각형) 한 변 — 말풍선 밖으로 약 18 나온다
    const float FrameThick   = 3f;
    const float RippleThick  = 3f;
    const float RippleGrow   = 26f;    // 고리가 테두리 밖으로 퍼지는 거리
    const float ScreenMargin = 24f;
    const float SkipW        = 168f;
    const float SkipH        = 56f;

    // ── 연출 시간 (실시간 초) ────────────────────────────────
    const float DimFadeSec    = 0.20f;
    const float HoleTweenSec  = 0.30f;
    const float BubbleInSec   = 0.22f;
    const float HandDelaySec  = 1.0f;   // 구멍·말풍선이 뜨고 이만큼 뒤에 시범 손이 나온다
    const float BubbleInDelay = 0.10f; // 구멍이 자리 잡는 쪽을 먼저 보여 준다
    const float BubbleSlide   = 18f;
    const float RipplePeriod  = 1.15f;
    const float BreathPeriod  = 1.6f;

    // ── 누르기 시범 손 (Project_K_004 에서 가져왔다) ─────────
    //  눌러야 하는 스텝(ClickTarget)에서 손이 오른쪽 아래에서 다가와 대상을 꾹 누르고 물결이 퍼진다.
    //  그림: Icons/SoulMercenaries/ui_tut_hand.png · ui_tut_hand_press.png (128px, 손끝 = 왼쪽 위에서 16,16 px).
    //  없으면 금색 점이 대신 누른다.
    public const string HandKey      = "tut_hand";
    public const string HandPressKey = "tut_hand_press";
    const float HandSize     = 112f;
    const float HandDotSize  = 36f;
    const float TapRingSize  = 120f;
    const float TapCycle     = 1.3f;
    const float TapRingLife  = 0.55f;
    static readonly Vector2 FingerTip = new(16f / 128f, 1f - 16f / 128f);
    static readonly Vector2 HandRest  = new(16f, -16f);   // 손끝이 대상에서 살짝 비킨 자리
    static readonly Vector2 HandFar   = new(70f, -70f);   // 다가오기 시작하는 자리

    // ── 색상 ─────────────────────────────────────────────────
    static readonly Color DimColor    = new(0f,     0f,     0f,     0.72f);
    // 게임 UI 와 같은 토큰 (SoulUi — 흑연 판 · 얇은 테두리 · 작은 둥근 모서리). 가리키는 테두리만 금색(눈여겨볼 것).
    static readonly Color FrameColor  = SoulMercenaries.SoulUi.Accent;
    static readonly Color BubbleBg    = SoulMercenaries.SoulUi.HeaderBg;
    static readonly Color BubbleEdge  = SoulMercenaries.SoulUi.PanelBorder;
    static readonly Color BodyColor   = new(0.95f,  0.96f,  0.98f,  1f);
    static readonly Color HintColor   = SoulMercenaries.SoulUi.SubText;
    static readonly Color SkipLabel   = SoulMercenaries.SoulUi.SubText;

    // ── 구성 요소 ────────────────────────────────────────────
    Canvas          _canvas;
    RectTransform   _root;
    TutorialBlocker _blocker;
    readonly RectTransform[] _dims    = new RectTransform[4];
    readonly Image[]         _dimImg  = new Image[4];
    readonly RectTransform[] _frame   = new RectTransform[4];
    readonly Image[]         _frameImg = new Image[4];
    readonly RectTransform[] _ripple  = new RectTransform[4];
    readonly Image[]         _rippleImg = new Image[4];
    RectTransform   _bubbleGroup;
    CanvasGroup     _bubbleCg;
    RectTransform   _bubble;
    RectTransform   _bubbleEdge;
    RectTransform   _tailEdge;
    RectTransform   _tailFill;
    TextMeshProUGUI _body;
    TextMeshProUGUI _hint;

    RectTransform _skipRoot;

    // 누르기 시범
    CanvasGroup   _demoCg;
    RectTransform _hand;
    Image         _handImg;
    Sprite        _handUp, _handDown;
    RectTransform _tapRing;
    Image         _tapRingImg;
    bool          _demoOn;
    float         _demoT0;
    bool          _pointerWasDown;

    Action _onAnyClick;
    Action _onSkip;

    TutorialStep _shownStep;
    RectTransform _shownTarget;
    string _shownHint;
    bool _blockOnlyDim;
    Vector2 _layoutSize;
    float _layoutScale;

    // ── 연출 상태 ────────────────────────────────────────────
    //  구멍은 언제나 사각형 하나로 표현한다.
    //    대상 있음   → 대상 사각형
    //    구멍 없음   → 크기 0 (그 자리에서 닫힌 것) — 딤이 화면 전체
    //    딤 없음     → 화면 전체 (딤 네 장이 전부 크기 0)
    enum Move { Snap, Tween, Follow }

    Rect  _holeFrom, _holeTo, _holeCur;
    float _holeT0 = float.NegativeInfinity;
    Rect  _trackedHole;                    // 대상이 움직였는지 견줄 마지막 자리
    float _frameAlpha, _frameGoal;
    float _dimAlpha = 1f;
    float _bubbleT0;
    Vector2 _bubbleSlide;
    bool  _pulse;                          // 눌러야 하는 스텝 — 고리를 퍼뜨린다
    bool  _blinkHint;
    bool  _noDim;                          // 직접 해 보는 스텝 — 딤을 깔지 않는다                      // 아무 데나 누르는 스텝 — 안내를 깜빡인다

    static float Now => Time.realtimeSinceStartup;

    // ── 생성 ─────────────────────────────────────────────────

    /// <summary>
    /// 팔레트를 만든다. onSkip 은 건너뛰기 버튼이 부를 콜백
    /// (TutorialManager.Skip — 완료로 기록해 다시 뜨지 않게 한다).
    /// </summary>
    public static TutorialOverlay Create(Transform parent, Action onSkip)
    {
        var go = new GameObject("TutorialOverlay", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var overlay = go.AddComponent<TutorialOverlay>();
        overlay._onSkip = onSkip;
        overlay.Build();
        return overlay;
    }

    void Build()
    {
        // ── 전용 캔버스 ──────────────────────────────────────
        //  팝업 캔버스를 빌려 쓰지 않는다 — 팝업이 닫히면 같이 사라지고,
        //  팝업 위를 덮어야 하는데 같은 캔버스 안에서는 순서 싸움이 된다.
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = SortingOrder;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        _root = GetComponent<RectTransform>();

        // ── 딤 네 장 (구멍 바깥) ─────────────────────────────
        for (int i = 0; i < 4; i++) _dims[i] = MakeQuad(_root, $"Dim_{i}", DimColor, out _dimImg[i]);

        // ── 입력 차단 ────────────────────────────────────────
        var blockerGo = new GameObject("Blocker", typeof(RectTransform));
        blockerGo.transform.SetParent(_root, false);
        _blocker = blockerGo.AddComponent<TutorialBlocker>();
        _blocker.color         = new Color(0f, 0f, 0f, 0f);   // 보이지 않지만 판정은 있다
        _blocker.raycastTarget = true;
        Stretch(blockerGo.GetComponent<RectTransform>());

        var btn = blockerGo.AddComponent<Button>();
        btn.transition    = Selectable.Transition.None;
        btn.targetGraphic = _blocker;
        btn.onClick.AddListener(() => _onAnyClick?.Invoke());

        // ── 하이라이트 고리·테두리 ───────────────────────────
        for (int i = 0; i < 4; i++) _ripple[i] = MakeQuad(_root, $"Ripple_{i}", FrameColor, out _rippleImg[i]);
        for (int i = 0; i < 4; i++) _frame[i]  = MakeQuad(_root, $"Frame_{i}",  FrameColor, out _frameImg[i]);

        // ── 말풍선 ───────────────────────────────────────────
        BuildBubble();

        // ── 누르기 시범 손 — 말풍선 위에 그린다 (손이 말풍선 밑으로 숨으면 시범이 끊겨 보인다)
        BuildDemo();

        // ── 건너뛰기 ─────────────────────────────────────────
        //  반드시 마지막이다 — Blocker 뒤 형제라야 클릭이 여기로 온다.
        BuildSkipButton();

        SetActive(false);
    }

    /// <summary>
    /// 말풍선 묶음.
    ///
    /// ⚠ 그리는 순서가 곧 모양이다 (UI 규칙 3 — 자식은 부모 Image 뒤로 못 간다)
    ///   TailEdge(파란 큰 마름모) → Edge(파란 테두리 판) → TailFill(어두운 작은 마름모) → Bubble(본문 판)
    ///   TailFill 이 Edge 의 테두리 띠를 꼬리 자리만 끊고, Bubble 이 마름모 안쪽 절반을 덮는다.
    ///   그래서 테두리 선이 끊김 없이 꼬리 바깥으로 이어진다.
    ///
    /// ■ 묶음(BubbleGroup)은 화면 전체 크기다
    ///   자식들이 _root 와 같은 중심 앵커 좌표를 그대로 쓰게 하려는 것이다.
    ///   등장 연출은 묶음의 위치·투명도만 만진다 — 레이아웃 계산과 섞이지 않는다.
    /// </summary>
    void BuildBubble()
    {
        var groupGo = new GameObject("BubbleGroup", typeof(RectTransform), typeof(CanvasGroup));
        groupGo.transform.SetParent(_root, false);
        _bubbleGroup = groupGo.GetComponent<RectTransform>();
        Stretch(_bubbleGroup);
        _bubbleCg = groupGo.GetComponent<CanvasGroup>();
        _bubbleCg.interactable   = false;
        _bubbleCg.blocksRaycasts = false;

        _tailEdge   = MakeQuad(_bubbleGroup, "TailEdge", BubbleEdge, out _);
        _bubbleEdge = MakeQuad(_bubbleGroup, "Edge",     BubbleEdge, out _);
        _tailFill   = MakeQuad(_bubbleGroup, "TailFill", BubbleBg,   out _);
        _bubble     = MakeQuad(_bubbleGroup, "Bubble",   BubbleBg,   out _);
        _tailEdge.localRotation = _tailFill.localRotation = Quaternion.Euler(0f, 0f, 45f);
        SoulMercenaries.SoulUi.Round(_bubbleEdge.GetComponent<Image>());
        SoulMercenaries.SoulUi.Round(_bubble.GetComponent<Image>());

        var go = _bubble.gameObject;
        _body = MakeText(go, "Body", BodySize, BodyColor, FontStyles.Normal);
        _body.alignment   = TextAlignmentOptions.TopLeft;
        _body.lineSpacing = BodyLineGap;
        var brt = _body.rectTransform;
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(BubblePad, BubblePad + HintRow);
        brt.offsetMax = new Vector2(-BubblePad, -BubblePad);

        _hint = MakeText(go, "Hint", HintSize, HintColor, FontStyles.Normal);
        _hint.alignment = TextAlignmentOptions.MidlineRight;
        var hrt = _hint.rectTransform;
        hrt.anchorMin = new Vector2(0f, 0f); hrt.anchorMax = new Vector2(1f, 0f);
        hrt.offsetMin = new Vector2(BubblePad, BubblePad * 0.5f);
        hrt.offsetMax = new Vector2(-BubblePad, BubblePad * 0.5f + HintRow);
    }

    /// <summary>시범 손과 누른 자리의 물결. 입력은 받지 않는다.</summary>
    void BuildDemo()
    {
        var layerGo = new GameObject("Demo", typeof(RectTransform), typeof(CanvasGroup));
        layerGo.transform.SetParent(_root, false);
        var layer = layerGo.GetComponent<RectTransform>();
        Stretch(layer);
        _demoCg = layerGo.GetComponent<CanvasGroup>();
        _demoCg.blocksRaycasts = false;
        _demoCg.interactable   = false;

        _tapRing = MakeQuad(layer, "TapRing", FrameColor, out _tapRingImg);
        _tapRingImg.sprite = RingSprite;

        _handUp   = SoulMercenaries.SoulIconSet.Ui(HandKey);
        _handDown = SoulMercenaries.SoulIconSet.Ui(HandPressKey) ?? _handUp;
        _hand = MakeQuad(layer, "Hand", _handUp != null ? Color.white : FrameColor, out _handImg);
        _handImg.preserveAspect = true;
        if (_handUp != null)
        {
            _handImg.sprite = _handUp;
            _hand.pivot     = FingerTip;   // UI Image 는 스프라이트 피벗을 보지 않는다 — 손끝을 여기서 맞춘다
            _hand.sizeDelta = new Vector2(HandSize, HandSize);
        }
        else
        {
            _handImg.sprite = DotSprite;
            _hand.sizeDelta = new Vector2(HandDotSize, HandDotSize);
        }

        layerGo.SetActive(false);
    }

    /// <summary>
    /// 오른쪽 위 건너뛰기 버튼.
    ///
    /// ⚠ EditorUIBuilder.RaisedBtn 을 못 쓴다 — 그쪽은 에디터 전용 스크립트다
    ///   이 팔레트는 런타임에 통째로 만들어지므로 음각 구조(그림자·본체·모서리)를
    ///   여기서 직접 쌓는다. 모양 규칙은 UI 규칙 1 과 같다.
    ///
    /// ⚠ 라벨은 Body 아래에 넣는다
    ///   루트에 넣으면 눌려도 같이 안 내려가서 눌린 느낌이 사라진다.
    ///
    /// ⚠ 눌림 색은 targetGraphic 색에 곱해진다
    ///   normalColor 를 흰색으로 두면 Body 의 face 색이 그대로 나오고,
    ///   pressedColor 만 어둡게 잡으면 누를 때만 눌린 색이 된다.
    /// </summary>
    void BuildSkipButton()
    {
        var rootGo = new GameObject("SkipBtn", typeof(RectTransform), typeof(Image));
        rootGo.transform.SetParent(_root, false);
        var rootRt = rootGo.GetComponent<RectTransform>();
        _skipRoot = rootRt;
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(1f, 0f);
        rootRt.pivot     = new Vector2(1f, 0f);
        rootRt.anchoredPosition = new Vector2(-ScreenMargin, ScreenMargin);
        rootRt.sizeDelta        = new Vector2(SkipW, SkipH);
        var face = rootGo.GetComponent<Image>();
        face.color = SoulMercenaries.SoulUi.TabInactive;
        SoulMercenaries.SoulUi.Round(face);

        var label = MakeText(rootGo, "Label", HintSize, SkipLabel, FontStyles.Bold);
        label.text      = "건너뛰기";
        label.alignment = TextAlignmentOptions.Center;
        Stretch(label.rectTransform);

        var skipBtn = rootGo.AddComponent<Button>();
        skipBtn.targetGraphic = face;
        var colors = skipBtn.colors;
        colors.normalColor      = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor     = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.selectedColor    = Color.white;
        skipBtn.colors          = colors;
        skipBtn.onClick.AddListener(() => _onSkip?.Invoke());
    }

    // ── 표시 ─────────────────────────────────────────────────

    public void SetActive(bool on)
    {
        gameObject.SetActive(on);
        if (on) _root.ForceUpdateRectTransforms();
    }

    /// <summary>켠다. 꺼져 있다가 막 켜진 것이면 true — 이때는 연출 없이 제자리에 놓고 딤만 서서히 깐다.</summary>
    bool Activate()
    {
        bool appearing = !gameObject.activeSelf;
        SetActive(true);
        if (appearing) _dimAlpha = 0f;
        return appearing;
    }

    void LateUpdate()
    {
        bool resized = _layoutSize != _root.rect.size || !Mathf.Approximately(_layoutScale, _canvas.scaleFactor);

        if (resized)
        {
            if (_shownStep != null) Layout(Move.Snap);
            else ApplyBlockOnly(Move.Snap);
        }
        else if (_shownStep != null && (_shownTarget = Retarget()) != null)
        {
            // ⚠ 대상을 매 프레임 따라간다
            //   팝업은 열리면서 크기가 커지고(열기 애니메이션), 목록은 한 프레임 뒤에 자리를 잡는다.
            //   스텝이 시작된 순간의 자리만 쓰면 구멍이 엉뚱한 곳에 남고 판정 구멍까지 어긋난다.
            Rect now = HoleOf(_shownStep, _shownTarget);
            if (!Near(now, _trackedHole)) Layout(Move.Follow);
        }

        Animate();
    }

    // ⚠ 이 게임의 화면은 코드로 다시 그려진다 (SoulUiPool) — 처음 받은 타겟이 사라지거나 다른 것으로 쓰일 수 있다.
    //   스텝의 Target 을 매 프레임 다시 찾고, 못 찾으면(다시 그리는 중) 마지막 것을 그대로 둔다.
    RectTransform Retarget()
    {
        var found = _shownStep.Target != null ? _shownStep.ResolveTarget() : null;
        if (found != null && found.gameObject.activeInHierarchy) return found;
        return _shownTarget != null && _shownTarget.gameObject.activeInHierarchy ? _shownTarget : null;
    }

    /// <summary>타겟과 함께 가리킬 대상(Also)을 모두 감싸는 구멍.</summary>
    Rect HoleOf(TutorialStep step, RectTransform target)
    {
        Rect hole = WorldRectOf(target, step.Padding);
        if (step.Also == null) return hole;
        foreach (var also in step.Also)
        {
            var other = also?.Invoke();
            if (other == null || !other.gameObject.activeInHierarchy) continue;
            Rect r = WorldRectOf(other, step.Padding);
            hole = Rect.MinMaxRect(Mathf.Min(hole.xMin, r.xMin), Mathf.Min(hole.yMin, r.yMin),
                                   Mathf.Max(hole.xMax, r.xMax), Mathf.Max(hole.yMax, r.yMax));
        }
        return hole;
    }

    /// <summary>입력을 모두 흘려보내는 구멍 — 화면보다 넓다.</summary>
    static readonly Rect AllInput = new(-100000f, -100000f, 200000f, 200000f);

    void RememberLayout()
    {
        _layoutSize = _root.rect.size;
        _layoutScale = _canvas.scaleFactor;
    }

    /// <summary>
    /// 건너뛰기 버튼 노출. 강제 진행 튜토리얼에서는 끈다.
    ///
    /// ⚠ 버튼 자리가 배속·오토 버튼 자리와 겹친다
    ///   화면 오른쪽 위에 상주하는데, 인게임 시나리오는 바로 그 두 버튼을
    ///   가리키며 설명한다. 켜 둔 채로는 설명 대상이 버튼에 가린다.
    /// </summary>
    public void SetSkipVisible(bool on)
    {
        if (_skipRoot != null) _skipRoot.gameObject.SetActive(on);
    }

    /// <summary>가장 위로 끌어올린다 — 뒤늦게 만들어진 캔버스에 밀리지 않게.</summary>
    public void BringToFront() => _canvas.sortingOrder = SortingOrder;

    /// <summary>
    /// 스텝 하나를 화면에 올린다.
    /// onAnyClick 은 화면(구멍 바깥) 클릭 콜백 — 넘어갈 필요가 없으면 null.
    /// </summary>
    public void Show(TutorialStep step, RectTransform target, string hint, Action onAnyClick)
    {
        bool newStep = step != _shownStep;
        _onAnyClick  = onAnyClick;
        _shownStep   = step;
        _shownTarget = target;
        _shownHint   = hint;
        bool appearing = Activate();

        _hint.text = LocalizationManager.Instance.LocalizeText(hint ?? "");
        _body.rectTransform.offsetMin = new Vector2(BubblePad, BubblePad + HintRoom); // 안내가 없는 스텝(직접 해 보기)은 그 줄을 비우지 않는다
        bool showBubble = !string.IsNullOrEmpty(step.Message) || !string.IsNullOrEmpty(hint);
        _bubbleGroup.gameObject.SetActive(showBubble);

        _pulse     = step.Advance == TutorialAdvance.ClickTarget;
        _blinkHint = step.Advance == TutorialAdvance.AnyClick;

        Layout(appearing ? Move.Snap : Move.Tween);

        if (newStep || appearing)
        {
            _bubbleT0 = Now + (appearing ? 0f : BubbleInDelay);
            _demoT0   = _bubbleT0 + HandDelaySec; // 글을 먼저 읽게 — 손은 조금 뒤에
            Animate();   // 첫 프레임부터 투명에서 시작한다 — 한 프레임 완성본이 번쩍이지 않게
        }
    }

    /// <summary>지금 스텝의 구멍·판정·말풍선 자리를 다시 잡는다.</summary>
    void Layout(Move move)
    {
        var step = _shownStep;
        bool hasTarget = _shownTarget != null && _shownTarget.gameObject.activeInHierarchy;
        Rect hole = hasTarget ? HoleOf(step, _shownTarget) : Rect.zero;
        bool hasHole = hasTarget && hole.width > 1f && hole.height > 1f;
        _trackedHole = hole;

        // 타겟을 직접 눌러야 하는 스텝만 구멍으로 입력을 흘린다.
        // 설명 스텝에서 구멍을 열어 두면 아무 버튼이나 눌러 시나리오가 어긋난다.
        bool passThrough = hasHole && step.Advance == TutorialAdvance.ClickTarget;
        // 플레이어가 직접 해 보는 스텝(PassInput): 막지도 덮지도 않는다 — 말풍선(과 가리킬 테두리)만
        _blocker.SetHole(step.PassInput ? AllInput : passThrough ? hole : (Rect?)null);
        _noDim = step.PassInput;
        SetDemo(passThrough && !step.PassInput);

        SetHoleGoal(hasHole ? hole : Rect.zero, hasHole, move);

        string message = LocalizationManager.Instance.LocalizeText(step.Message ?? "");
        LayoutBubble(step, hasHole ? hole : (Rect?)null, message);
        RememberLayout();
    }

    /// <summary>
    /// 스텝 사이 — 아무것도 안 보여주고 입력만 막는다.
    ///
    /// dim=false 면 어둡게 하지 않는다.
    /// ⚠ 기다리는 구간을 어둡게 덮으면 안 된다
    ///   쿨타임처럼 몇 초씩 기다리는 스텝에서 화면을 깔아 두면, 정작 봐야 할
    ///   전투가 안 보이는 채로 "설명도 없이 어두운 화면" 만 남는다.
    ///   막는 것과 가리는 것은 다른 일이다.
    /// </summary>
    public void ShowBlockOnly(bool dim = true)
    {
        _onAnyClick   = null;
        _shownStep    = null;
        _shownTarget  = null;
        _blockOnlyDim = dim;
        _noDim        = false;
        bool appearing = Activate();
        _blocker.SetHole(null);
        _bubbleGroup.gameObject.SetActive(false);
        SetDemo(false);
        ApplyBlockOnly(appearing ? Move.Snap : Move.Tween);
        Animate();
    }

    void ApplyBlockOnly(Move move)
    {
        // 딤 = 구멍이 닫힌 것(크기 0), 딤 없음 = 구멍이 화면 전체
        SetHoleGoal(_blockOnlyDim ? Rect.zero : FullScreenHole, false, move);
        RememberLayout();
    }

    /// <summary>화면 전체가 구멍 = 딤이 한 장도 안 그려진다 (테두리는 따로 끈다).</summary>
    Rect FullScreenHole => _root.rect;

    public void Hide()
    {
        _onAnyClick = null;
        _shownStep  = null;
        _blocker.SetHole(null);
        SetDemo(false);
        SetActive(false);
    }

    void SetDemo(bool on)
    {
        _demoOn = on;
        _demoCg.gameObject.SetActive(on);
        if (!on) _pointerWasDown = false;
    }

    // ── 연출 ─────────────────────────────────────────────────

    /// <summary>
    /// 구멍이 갈 자리를 정한다. goal 의 크기가 0 이면 "구멍 없음".
    ///
    ///   Snap   — 그 자리에 바로 (막 켜졌을 때 · 화면 크기가 바뀌었을 때)
    ///   Tween  — 지금 자리에서 미끄러져 간다 (스텝이 바뀌었을 때)
    ///   Follow — 같은 스텝인데 대상이 움직였다. 이동 중이면 도착점만 바꾸고, 아니면 바로 붙는다
    ///            (따라가는 데까지 늦으면 대상이 구멍에서 삐져나와 보인다)
    ///
    /// ⚠ 닫힌 구멍(크기 0)은 '어디서' 닫혔는지가 중요하다
    ///   열릴 때는 새 대상 한가운데에서, 닫힐 때는 지금 구멍 한가운데로 접힌다.
    ///   화면 구석 (0,0) 에서 열리면 구멍이 화면을 가로질러 날아온다.
    /// </summary>
    void SetHoleGoal(Rect goal, bool frame, Move move)
    {
        _frameGoal = frame ? 1f : 0f;
        if (IsClosed(goal)) goal = new Rect(_holeCur.center, Vector2.zero);

        switch (move)
        {
            case Move.Snap:
                _holeFrom = _holeTo = _holeCur = goal;
                _holeT0 = float.NegativeInfinity;
                _frameAlpha = _frameGoal;
                break;

            case Move.Tween:
                _holeFrom = IsClosed(_holeCur) ? new Rect(goal.center, Vector2.zero) : _holeCur;
                _holeTo   = goal;
                _holeT0   = Now;
                break;

            case Move.Follow:
                _holeTo = goal;
                if (Now - _holeT0 >= HoleTweenSec) _holeFrom = _holeCur = goal;
                break;
        }
    }

    /// <summary>매 프레임 — 딤 투명도·구멍 위치·테두리·고리·말풍선 등장·안내 깜빡임.</summary>
    void Animate()
    {
        float now = Now;
        float dt  = Time.unscaledDeltaTime;

        // ── 딤 ───────────────────────────────────────────────
        _dimAlpha = Mathf.MoveTowards(_dimAlpha, 1f, dt / DimFadeSec);
        float ht  = Mathf.Clamp01((now - _holeT0) / HoleTweenSec);
        _holeCur  = LerpRect(_holeFrom, _holeTo, EaseOutCubic(ht));
        LayoutDim(_holeCur);
        var dim = DimColor;
        dim.a *= _noDim ? 0f : _dimAlpha;
        for (int i = 0; i < 4; i++) _dimImg[i].color = dim;

        // ── 테두리 — 숨 쉬듯 밝기만 바뀐다 ───────────────────
        _frameAlpha = Mathf.MoveTowards(_frameAlpha, _frameGoal, dt / HoleTweenSec);
        bool frameOn = _frameAlpha > 0.01f && !IsClosed(_holeCur);
        float breath = 0.82f + 0.18f * Mathf.Cos(now * Mathf.PI * 2f / BreathPeriod);
        var fc = FrameColor;
        fc.a *= _frameAlpha * breath * _dimAlpha;
        LayoutRing(_frame, _frameImg, frameOn ? _holeCur : (Rect?)null, FrameThick, fc);

        // ── 고리 — 눌러야 하는 곳에서만, 구멍이 자리 잡은 뒤에 ─
        bool rippleOn = frameOn && _pulse && ht >= 1f;
        if (rippleOn)
        {
            float phase = Mathf.Repeat(now - _bubbleT0, RipplePeriod) / RipplePeriod;
            float grow  = FrameThick + RippleGrow * EaseOutCubic(phase);
            var rc = FrameColor;
            rc.a *= (1f - phase) * 0.85f * _frameAlpha;
            Rect r = _holeCur;
            r.xMin -= grow; r.yMin -= grow; r.xMax += grow; r.yMax += grow;
            LayoutRing(_ripple, _rippleImg, r, RippleThick, rc);
        }
        else
        {
            LayoutRing(_ripple, _rippleImg, null, RippleThick, FrameColor);
        }

        // ── 시범 손 — 구멍이 자리 잡은 뒤에 ─────────────────────
        AnimateDemo(now, frameOn && ht >= 1f);

        // ── 말풍선 등장 — 대상 반대쪽에서 다가오며 나타난다 ───
        float bt = Mathf.Clamp01((now - _bubbleT0) / BubbleInSec);
        float be = EaseOutCubic(bt);
        _bubbleCg.alpha = be;
        _bubbleGroup.anchoredPosition = _bubbleSlide * (1f - be);

        // ── 안내 깜빡임 — "누르면 계속" 이 눈에 들어오게 ──────
        _hint.alpha = _blinkHint
            ? 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Cos((now - _bubbleT0) * Mathf.PI * 2f / BreathPeriod))
            : 1f;
    }

    /// <summary>
    /// 누르기 — 오른쪽 아래에서 손이 다가와 꾹 누르고, 누른 자리에 물결이 퍼진다.
    /// 사람이 직접 누르고 있는 동안은 감춘다 (손 둘이 겹치면 무엇을 따라 하는지 헷갈린다). 떼면 처음부터.
    /// </summary>
    void AnimateDemo(float now, bool ready)
    {
        if (!_demoOn) return;
        bool down = Input.GetMouseButton(0) || Input.touchCount > 0;
        if (down) _pointerWasDown = true;
        else if (_pointerWasDown) { _pointerWasDown = false; _demoT0 = now; }
        if (!ready || down || now < _demoT0) { _demoCg.alpha = 0f; return; }
        _demoCg.alpha = _dimAlpha;

        // 손은 누를 대상(Target)을 짚는다 — 구멍이 Also 까지 넓게 감싸도 한가운데를 누르지 않게
        Vector2 at = _shownTarget != null && _shownTarget.gameObject.activeInHierarchy
            ? WorldRectOf(_shownTarget, 0f).center
            : _holeCur.center;
        float t = now - _demoT0;
        float p = (t % TapCycle) / TapCycle;

        Vector2 rest = at + HandRest, far = at + HandFar, pos;
        float alpha = 1f, scale = 1f;
        bool pressed = false;
        if      (p < 0.25f) { float u = EaseOutCubic(p / 0.25f); pos = Vector2.Lerp(far, rest, u); alpha = u; }
        else if (p < 0.38f) { float u = EaseOutCubic((p - 0.25f) / 0.13f); pos = Vector2.Lerp(rest, at, u); scale = Mathf.Lerp(1f, 0.86f, u); pressed = u > 0.5f; }
        else if (p < 0.52f) { float u = EaseOutCubic((p - 0.38f) / 0.14f); pos = Vector2.Lerp(at, rest, u); scale = Mathf.Lerp(0.86f, 1f, u); }
        else if (p < 0.82f) { pos = rest; }
        else                { pos = rest; alpha = 1f - (p - 0.82f) / 0.18f; }

        _hand.anchoredPosition = pos;
        _hand.localScale = new Vector3(scale, scale, 1f);
        if (_handUp != null) _handImg.sprite = pressed ? _handDown : _handUp;
        var hc = _handImg.color;
        _handImg.color = new Color(hc.r, hc.g, hc.b, alpha);

        // 물결 — 손끝이 닿는 순간(p ≈ 0.33) 터져 TapRingLife 초 동안 퍼지며 사라진다
        float age = (p - 0.33f) * TapCycle;
        bool ringOn = age >= 0f && age < TapRingLife;
        _tapRing.gameObject.SetActive(ringOn);
        if (ringOn)
        {
            float u = age / TapRingLife;
            float size = TapRingSize * Mathf.Lerp(0.3f, 1f, EaseOutCubic(u));
            _tapRing.anchoredPosition = at;
            _tapRing.sizeDelta = new Vector2(size, size);
            var rc = FrameColor;
            rc.a *= 1f - u;
            _tapRingImg.color = rc;
        }
    }

    // ── 시범 손 자리표시 (코드가 그린다) ────────────────────────

    static Sprite _dot, _ringShape;
    static Sprite DotSprite  => _dot       ??= MakeRound("TutorialOverlay.Dot",  inner: 0f);
    static Sprite RingSprite => _ringShape ??= MakeRound("TutorialOverlay.Ring", inner: 0.78f);

    /// <summary>가장자리가 부드러운 흰 점(inner 0) 또는 고리 64px.</summary>
    static Sprite MakeRound(string name, float inner)
    {
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
        var px  = new Color32[N * N];
        float c = (N - 1) * 0.5f;
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;   // 0 = 가운데, 1 = 가장자리
            float a = Mathf.Clamp01((1f - d) * 12f);
            if (inner > 0f) a *= Mathf.Clamp01((d - inner) * 12f);
            px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = name;
        return sprite;
    }

    // ── 레이아웃 ─────────────────────────────────────────────

    void LayoutDim(Rect hole)
    {
        Rect full = _root.rect;
        if (IsClosed(hole))
        {
            SetRect(_dims[0], full);
            for (int i = 1; i < 4; i++) SetRect(_dims[i], Rect.zero);
            return;
        }

        // 화면 밖으로 삐져나간 구멍은 화면 안으로 자른다 — 딤 조각이 레터박스 위로 번지지 않게
        Rect h = Rect.MinMaxRect(Mathf.Max(hole.xMin, full.xMin), Mathf.Max(hole.yMin, full.yMin),
                                 Mathf.Min(hole.xMax, full.xMax), Mathf.Min(hole.yMax, full.yMax));
        float xMin = full.xMin, xMax = full.xMax, yMin = full.yMin, yMax = full.yMax;

        SetRect(_dims[0], Rect.MinMaxRect(xMin, h.yMax, xMax, yMax));   // 위
        SetRect(_dims[1], Rect.MinMaxRect(xMin, yMin, xMax, h.yMin));   // 아래
        SetRect(_dims[2], Rect.MinMaxRect(xMin, h.yMin, h.xMin, h.yMax)); // 좌
        SetRect(_dims[3], Rect.MinMaxRect(h.xMax, h.yMin, xMax, h.yMax)); // 우
    }

    /// <summary>사각형 바깥에 두께 t 짜리 테두리 네 줄을 두른다. rect 가 null 이면 전부 숨긴다.</summary>
    void LayoutRing(RectTransform[] sides, Image[] imgs, Rect? rect, float t, Color color)
    {
        if (rect == null)
        {
            for (int i = 0; i < 4; i++) SetRect(sides[i], Rect.zero);
            return;
        }

        Rect h = rect.Value;
        SetRect(sides[0], Rect.MinMaxRect(h.xMin - t, h.yMax,     h.xMax + t, h.yMax + t));
        SetRect(sides[1], Rect.MinMaxRect(h.xMin - t, h.yMin - t, h.xMax + t, h.yMin));
        SetRect(sides[2], Rect.MinMaxRect(h.xMin - t, h.yMin,     h.xMin,     h.yMax));
        SetRect(sides[3], Rect.MinMaxRect(h.xMax,     h.yMin,     h.xMax + t, h.yMax));
        for (int i = 0; i < 4; i++) imgs[i].color = color;
    }

    /// <summary>
    /// 말풍선 자리를 잡는다.
    ///
    /// ⚠ 폭을 고정해 두면 가운데 열을 가리킬 때 대상을 덮는다
    ///   장수 상세의 스탯 열처럼 **세로로 길고 화면 가운데 있는** 타겟은
    ///   위·아래에 자리가 없고, 좌우에 남는 폭도 BubbleMaxW(900)보다 좁다.
    ///   그러면 TryPlaceBeside 가 전부 실패해 화면 중앙으로 떨어지고,
    ///   가리키던 스탯 목록을 설명 글이 그대로 가렸다. (2026-08-26)
    ///
    ///   실제 수치 — StatColumn 좌우 여유 646 / 786, 필요 폭 952.
    ///   오른쪽에 786 이 남아 있는데 900 을 고집하다 못 쓴 것이다.
    ///
    /// 그래서 최대 폭으로 실패하면 **남는 쪽 폭에 맞춰 줄여** 다시 시도한다.
    /// BubbleMinW 보다도 좁으면 그때는 중앙에 둔다 — 읽을 수 없는 폭보다는 겹치는 편이 낫다.
    /// </summary>
    void LayoutBubble(TutorialStep step, Rect? hole, string message)
    {
        _body.text = message;

        Rect  full = _root.rect;
        float maxW = Mathf.Min(BubbleMaxW, full.width - ScreenMargin * 2f);

        var anchor = step.Anchor;
        if (hole == null && anchor != TutorialAnchor.Top) anchor = TutorialAnchor.Center;

        float   w = maxW;
        float   h = MeasureHeight(message, w);
        Vector2 center;

        if (anchor == TutorialAnchor.Top)
        {
            // 상단 바(96) 바로 아래 가운데 — 플레이어가 만지는 화면 한가운데를 비워 둔다
            center = new Vector2(full.center.x, full.yMax - TopBarRoom - h * 0.5f);
        }
        else if (anchor == TutorialAnchor.Center)
        {
            center = full.center;
        }
        else if (!TryPlaceBeside(full, hole.Value, w, h, anchor, out center))
        {
            // 좌우 중 넓은 쪽에 맞춰 줄여 본다.
            // (세로 여유는 폭을 줄이면 오히려 나빠진다 — 줄바꿈이 늘어 h 가 커진다)
            float side = Mathf.Max(hole.Value.xMin - full.xMin,
                                   full.xMax - hole.Value.xMax) - BubbleGap - ScreenMargin;

            if (side >= BubbleMinW)
            {
                // ⚠ 1px 뺀다 — 딱 맞추면 부동소수점에 걸려 다시 실패한다
                //   needH = w + Gap + Margin 이므로 w = side 로 두면
                //   needH 가 남는 폭과 '정확히' 같아진다. + 와 - 를 거친 값이라
                //   마지막 자리가 어긋나면 조건이 거짓이 되고 그대로 중앙으로 떨어진다.
                w = Mathf.Min(w, side) - 1f;
                h = MeasureHeight(message, w);
                TryPlaceBeside(full, hole.Value, w, h, anchor, out center);
            }
            else
            {
                center = full.center;
            }
        }

        var rect = new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
        SetRect(_bubble, rect);
        SetRect(_bubbleEdge, new Rect(rect.x - BubbleEdgeW, rect.y - BubbleEdgeW,
                                      rect.width + BubbleEdgeW * 2f, rect.height + BubbleEdgeW * 2f));
        PlaceTail(rect, anchor == TutorialAnchor.Center ? null : hole);
    }

    /// <summary>
    /// 꼬리를 대상 쪽 변에 붙이고, 등장 연출이 어느 쪽에서 다가올지 정한다.
    ///
    /// ⚠ 말풍선이 대상과 겹친 자리(중앙 대피)면 꼬리를 숨긴다
    ///   어느 변도 대상을 향하지 않는데 꼬리를 달면 엉뚱한 곳을 가리킨다.
    /// </summary>
    void PlaceTail(Rect bubble, Rect? hole)
    {
        _bubbleSlide = new Vector2(0f, -BubbleSlide);   // 대상이 없으면 아래에서 떠오른다

        if (hole == null)
        {
            SetRect(_tailEdge, Rect.zero);
            SetRect(_tailFill, Rect.zero);
            return;
        }

        Rect h = hole.Value;
        float inset = BubblePad + TailSize * 0.5f;      // 모서리에 꼬리가 걸리지 않게
        float cx = Mathf.Clamp(h.center.x, bubble.xMin + inset, bubble.xMax - inset);
        float cy = Mathf.Clamp(h.center.y, bubble.yMin + inset, bubble.yMax - inset);

        Vector2 dir, pos;
        if      (bubble.yMin >= h.yMax - 0.5f) { dir = Vector2.down;  pos = new Vector2(cx, bubble.yMin); }
        else if (bubble.yMax <= h.yMin + 0.5f) { dir = Vector2.up;    pos = new Vector2(cx, bubble.yMax); }
        else if (bubble.xMax <= h.xMin + 0.5f) { dir = Vector2.right; pos = new Vector2(bubble.xMax, cy); }
        else if (bubble.xMin >= h.xMax - 0.5f) { dir = Vector2.left;  pos = new Vector2(bubble.xMin, cy); }
        else
        {
            SetRect(_tailEdge, Rect.zero);
            SetRect(_tailFill, Rect.zero);
            return;
        }

        // 마름모 중심을 변 위에 둔다 — 절반은 말풍선 판에 덮이고 절반이 꼬리로 나온다.
        // 테두리 마름모는 각 변을 BubbleEdgeW 만큼 밖으로 민 것 = 한 변 + 2 × 두께.
        float edgeSize = TailSize + BubbleEdgeW * 2f;
        SetRect(_tailFill, new Rect(pos - Vector2.one * (TailSize * 0.5f), Vector2.one * TailSize));
        SetRect(_tailEdge, new Rect(pos - Vector2.one * (edgeSize * 0.5f), Vector2.one * edgeSize));

        _bubbleSlide = -dir * BubbleSlide;              // 대상 반대쪽에서 다가온다
    }

    /// <summary>본문 높이를 먼저 재고 그만큼만 칸을 잡는다 — 고정 높이는 글자를 자른다.</summary>
    float MeasureHeight(string message, float w)
    {
        float textH = string.IsNullOrEmpty(message)
            ? 0f
            : _body.GetPreferredValues(message, w - BubblePad * 2f, 0f).y;
        return textH + BubblePad * 2f + HintRoom;
    }


    /// <summary>
    /// 말풍선을 타겟 <b>옆</b>에 놓는다. 화면 안에 들어가면서 타겟을 가리지 않는 자리를 고른다.
    ///
    /// ⚠ 화면 안으로 당기는 것만으로는 부족하다
    ///   예전엔 위/아래만 계산하고 화면 밖으로 나가면 안쪽으로 clamp 만 했다.
    ///   출전 화면의 배치 칸(DeployArea)처럼 **세로로 화면을 꽉 채운 타겟**은
    ///   위에도 아래에도 자리가 없어서, 당겨진 말풍선이 그대로 그 칸 위에 얹혔다
    ///   — 눌러 보라고 가리킨 병사 슬롯을 설명 글이 덮어 버렸다.
    ///
    /// ■ 고르는 순서
    ///   ① 요청받은 방향이 들어가면 그대로
    ///   ② 위·아래 중 자리가 있는 쪽 (넓은 쪽 우선)
    ///   ③ 좌·우 중 자리가 있는 쪽 — 세로로 긴 타겟은 여기서 풀린다
    ///
    /// ⚠ 못 찾으면 <b>중앙으로 떠넘기지 않고 false 를 돌려준다</b>
    ///   예전엔 여기서 바로 화면 중앙을 반환했다. 그러면 부르는 쪽은 "자리를 못 찾았다" 를
    ///   알 수 없어 말풍선 폭을 줄여 다시 시도할 기회가 없었다 (LayoutBubble 주석 참고).
    ///   겹치는 자리를 고르는 판단은 부르는 쪽이 마지막에 한다.
    /// </summary>
    bool TryPlaceBeside(Rect full, Rect hole, float w, float h,
                        TutorialAnchor requested, out Vector2 result)
    {
        float needV = h + BubbleGap + ScreenMargin;
        float needH = w + BubbleGap + ScreenMargin;

        float above = full.yMax - hole.yMax;
        float below = hole.yMin - full.yMin;
        float left  = hole.xMin - full.xMin;
        float right = full.xMax - hole.xMax;

        // 타겟 중심을 따라가되 화면 밖으로 나가지 않게 묶는다
        float cxAligned = Mathf.Clamp(hole.center.x, full.xMin + w * 0.5f + ScreenMargin,
                                                     full.xMax - w * 0.5f - ScreenMargin);
        float cyAligned = Mathf.Clamp(hole.center.y, full.yMin + h * 0.5f + ScreenMargin,
                                                     full.yMax - h * 0.5f - ScreenMargin);

        // ⚠ 화면 가장자리가 아니라 **타겟 바로 옆**에 붙인다
        //   예전엔 Above 가 full.yMax(화면 맨 위)로 보냈다. 그래서 화면 아래쪽
        //   스킬 슬롯을 가리키면 말풍선만 화면 꼭대기로 날아가, 무엇을 가리키는지
        //   눈으로 이을 수 없었다 ("지금 눌러 보세요" 가 아이콘에서 멀던 이유).
        //   타겟에서 BubbleGap 만큼만 띄우고, 화면을 벗어날 때만 안으로 당긴다.
        Vector2 Above() => new(cxAligned,
            Mathf.Min(hole.yMax + BubbleGap + h * 0.5f,
                      full.yMax - ScreenMargin - h * 0.5f));

        Vector2 Below() => new(cxAligned,
            Mathf.Max(hole.yMin - BubbleGap - h * 0.5f,
                      full.yMin + ScreenMargin + h * 0.5f));

        Vector2 Left()  => new(
            Mathf.Max(hole.xMin - BubbleGap - w * 0.5f,
                      full.xMin + ScreenMargin + w * 0.5f), cyAligned);

        Vector2 Right() => new(
            Mathf.Min(hole.xMax + BubbleGap + w * 0.5f,
                      full.xMax - ScreenMargin - w * 0.5f), cyAligned);

        // ① 요청받은 방향
        if (requested == TutorialAnchor.Above && above >= needV) { result = Above(); return true; }
        if (requested == TutorialAnchor.Below && below >= needV) { result = Below(); return true; }

        // ② 위·아래
        if (above >= needV || below >= needV)
        {
            result = above >= below ? Above() : Below();
            return true;
        }

        // ③ 좌·우 — 세로로 긴 타겟(배치 칸 같은 열)이 여기서 풀린다
        if (left >= needH || right >= needH)
        {
            result = right >= left ? Right() : Left();
            return true;
        }

        // ④ 어디에도 자리가 없다 (화면을 거의 다 가리키는 구멍) — 요청한 쪽 화면 가장자리에 붙인다.
        //    가운데에 띄우면 가리키는 것의 한복판(카드의 숫자들)을 덮는다.
        if (requested == TutorialAnchor.Below) { result = Below(); return true; }
        if (requested == TutorialAnchor.Above) { result = Above(); return true; }

        result = full.center;
        return false;
    }

    // ── 유틸 ─────────────────────────────────────────────────

    static bool IsClosed(Rect r) => r.width < 1f || r.height < 1f;

    static bool Near(Rect a, Rect b) =>
        Mathf.Abs(a.xMin - b.xMin) < 0.5f && Mathf.Abs(a.yMin - b.yMin) < 0.5f &&
        Mathf.Abs(a.xMax - b.xMax) < 0.5f && Mathf.Abs(a.yMax - b.yMax) < 0.5f;

    static Rect LerpRect(Rect a, Rect b, float t) => Rect.MinMaxRect(
        Mathf.LerpUnclamped(a.xMin, b.xMin, t), Mathf.LerpUnclamped(a.yMin, b.yMin, t),
        Mathf.LerpUnclamped(a.xMax, b.xMax, t), Mathf.LerpUnclamped(a.yMax, b.yMax, t));

    static float EaseOutCubic(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }

    // 매 프레임 대상을 따라가므로 모서리 배열을 재사용한다 (GC 방지)
    readonly Vector3[] _corners = new Vector3[4];

    /// <summary>타겟의 화면 사각형을 오버레이 로컬 좌표로 옮긴다.</summary>
    Rect WorldRectOf(RectTransform target, float pad)
    {
        target.GetWorldCorners(_corners);

        var cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, _corners[i]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, cam, out var local);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        return Rect.MinMaxRect(min.x - pad, min.y - pad, max.x + pad, max.y + pad);
    }

    /// <summary>임의의 부모 밑에 붙이는 사각형 (건너뛰기 버튼의 그림자·모서리용).</summary>
    static RectTransform MakeChildQuad(GameObject parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent.transform, false);
        var img = go.GetComponent<Image>();
        img.color         = color;
        img.raycastTarget = false;
        return go.GetComponent<RectTransform>();
    }

    /// <summary>중심 앵커 사각형 — SetRect 로 위치·크기를 한 번에 넣는다. 입력은 받지 않는다.</summary>
    static RectTransform MakeQuad(Transform parent, string name, Color color, out Image img)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        img = go.GetComponent<Image>();
        img.color         = color;
        img.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    static TextMeshProUGUI MakeText(GameObject parent, string name, float size,
                                    Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent.transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize      = size;
        tmp.color         = color;
        tmp.fontStyle     = style;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    // 중심 기준 앵커라 위치·크기를 한 번에 넣는다
    static void SetRect(RectTransform rt, Rect r)
    {
        if (r.width <= 0f || r.height <= 0f)
        {
            rt.sizeDelta = Vector2.zero;
            return;
        }
        rt.anchoredPosition = r.center;
        rt.sizeDelta        = r.size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
