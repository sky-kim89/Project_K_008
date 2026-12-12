using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ============================================================
//  LocalizedText
//  TMP 의 현재 한국어 문구를 키로 보관하고 언어 변경·동적 갱신 때 번역한다.
//  런타임에 만든 TMP 는 TEXT_CHANGED_EVENT 에서 저절로 붙는다 (화면 글자 · 월드 글자 둘 다 — 2026-12-07 부터 TMP_Text).
//
//  ■ 번역문이 칸을 넘을 때 (Project_K_004 이식, 2026-12-07)
//    번역문은 한국어보다 대개 길다. 한국어가 아닌 글이 들어간 화면 글자(TextMeshProUGUI)는
//    자동 크기로 칸 안에 맞춘다 (바닥 = 원래 크기의 60%, 최소 16). 한 줄짜리 칸은 줄을 바꾸지 않는다.
//    한국어는 손대지 않는다 — 원래 설정 그대로다.
// ============================================================

[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public sealed class LocalizedText : MonoBehaviour
{
    TMP_Text _text;
    TextMeshProUGUI _ui;   // 화면 글자일 때만 — 칸 맞춤은 이쪽만 한다
    string _sourceText;
    string _renderedText;
    bool _isSplash;
    bool _needsMeshRefresh;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InstallRuntimeHook()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnAnyTextChanged);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnAnyTextChanged);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            EnsureIn(root);
    }

    /// <summary>
    /// 하위 TMP 를 모두 로컬라이징한다. 이미 붙어 있는 컴포넌트는 그대로 두므로 반복 호출해도 안전하다.
    /// </summary>
    public static void EnsureIn(GameObject root)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            if (!text.TryGetComponent(out LocalizedText _) && !IsTyped(text))
                text.gameObject.AddComponent<LocalizedText>();
    }

    // 입력창이 보여 주는 글(플레이어가 친 길드 이름 등)은 번역하지 않는다 — 친 그대로여야 한다
    static bool IsTyped(TMP_Text text)
    {
        var input = text.GetComponentInParent<TMP_InputField>(true);
        return input != null && input.textComponent == text;
    }

    static void OnAnyTextChanged(UnityEngine.Object changed)
    {
        if (!Application.isPlaying || changed is not TMP_Text text) return;

        var localized = text.GetComponent<LocalizedText>();
        if (localized == null)
        {
            if (IsTyped(text)) return;
            string drawn = text.text;
            localized = text.gameObject.AddComponent<LocalizedText>();
            localized._needsMeshRefresh = true;
            // 번역문을 이 프레임에 바로 다시 그린다 — 매 프레임 새로 짓는 창(초상화가 하나씩 들어오는 동안의 고용 목록)은
            //   다음 프레임의 LateUpdate 가 오기 전에 글을 버리고 다시 만들어, 한국어만 보이게 된다
            if (!_redrawing && text.text != drawn)
            {
                _redrawing = true;
                try { text.ForceMeshUpdate(); }
                finally { _redrawing = false; }
            }
        }
        // Existing components capture assignments in LateUpdate, before TMP builds meshes.
    }

    static bool _redrawing;

    void Awake()
    {
        _text       = GetComponent<TMP_Text>();
        _ui         = _text as TextMeshProUGUI;
        _sourceText = LocalizationManager.Instance.SourceForRendered(_text.text);
        _isSplash   = gameObject.scene.name == "Splash";
    }

    // 켜져 있는 모든 LocalizedText. 언어 변경 이벤트에는 RefreshAll 하나만 구독한다.
    //   ⚠ 컴포넌트마다 LanguageChanged 를 +=/-= 하면 멀티캐스트 델리게이트가 매번 전체 목록을 복사해
    //     텍스트 수의 제곱으로 느려진다 — 수천 개가 한꺼번에 꺼지는 플레이 종료가 20초 넘게 걸렸다.
    static readonly System.Collections.Generic.HashSet<LocalizedText> _live = new System.Collections.Generic.HashSet<LocalizedText>();
    static LocalizationManager _hooked;

    static void RefreshAll()
    {
        foreach (var text in new System.Collections.Generic.List<LocalizedText>(_live))
            if (text != null) text.Refresh();
    }

    void OnEnable()
    {
        _live.Add(this);
        var manager = LocalizationManager.Instance;
        if (_hooked != manager)
        {
            if (_hooked != null) _hooked.LanguageChanged -= RefreshAll;
            manager.LanguageChanged += RefreshAll;
            _hooked = manager;
        }

        // ⚠ 꺼져 있는 동안 코드가 바꿔 놓은 문구를 여기서 다시 잡아야 한다
        //   _sourceText 는 TMP 의 TEXT_CHANGED_EVENT 로만 갱신되는데, 그 이벤트는 활성 상태에서만 온다.
        if (_text.text != _renderedText)
            _sourceText = LocalizationManager.Instance.SourceForRendered(_text.text);

        Refresh();
    }

    void OnDisable()
    {
        _live.Remove(this);
    }

    void CaptureExternalText()
    {
        if (_text.text == _renderedText) return;

        _sourceText = LocalizationManager.Instance.SourceForRendered(_text.text);
        Refresh();
    }

    // TEXT_CHANGED_EVENT runs during TMP mesh generation. Changing text there can
    // lose the dirty flag; capture runtime assignments before the canvas rebuild.
    void LateUpdate()
    {
        CaptureExternalText();
        if (_needsMeshRefresh)
        {
            _needsMeshRefresh = false;
            _text.SetAllDirty();
        }
    }

    void Refresh()
    {
        string translated = LocalizationManager.Instance.LocalizeText(_sourceText, _isSplash);
        _renderedText = translated;

        if (_ui != null) ApplyFit(translated != _sourceText, translated);

        if (_text.text != translated)
            _text.text = translated;
    }

    // ── 번역문 칸 맞춤 ──────────────────────────────────────

    const float FloorRatio   = 0.6f;
    const float FloorMin     = 16f;
    const float TwoLineRatio = 2.4f;   // 칸 높이가 글자 크기의 이 배 미만이면 한 줄짜리 칸이다

    bool              _fitCaptured;
    bool              _fitApplied;
    bool              _origAutoSize;
    float             _origSize, _origMin, _origMax;
    TextWrappingModes _origWrap;
    TextOverflowModes _origOverflow;

    void ApplyFit(bool localized, string translated)
    {
        if (!localized)
        {
            if (_fitApplied) RestoreFit();
            return;
        }

        if (!_fitCaptured)
        {
            _origAutoSize = _ui.enableAutoSizing;
            _origSize     = _ui.fontSize;
            _origMin      = _ui.fontSizeMin;
            _origMax      = _ui.fontSizeMax;
            _origWrap     = _ui.textWrappingMode;
            _origOverflow = _ui.overflowMode;
            _fitCaptured  = true;
        }

        // 레이아웃이 높이를 정하는 글(내용에 맞춰 늘어나는 칸)은 줄이 늘면 그만이다 — 크기를 건드리지 않는다
        if (LayoutDrivesHeight())
        {
            if (_fitApplied) RestoreFit();
            return;
        }

        _fitApplied = true;

        float baseSize = _origAutoSize ? _origMax : _origSize;
        float h        = _ui.rectTransform.rect.height;
        // 가로 줄 안의 글(버튼 글씨)은 줄 높이까지만 받으니 두 줄로 접혀도 넘치지 않는다 — 낱말 하나만 한 줄로 ("Expédit/ion" 방지)
        bool  inRow    = transform.parent != null && transform.parent.TryGetComponent(out HorizontalLayoutGroup _);
        // 코드가 줄 수를 정해 둔 글(maxVisibleLines 2~9)은 그 줄까지 접는다 — 한 줄 칸으로 보지 않는다
        bool  lines    = _ui.maxVisibleLines > 1 && _ui.maxVisibleLines < 10;
        bool  oneLine  = _origWrap == TextWrappingModes.NoWrap
                         || (!lines && (inRow ? translated.IndexOf(' ') < 0 : h > 0f && h < baseSize * TwoLineRatio));

        _ui.enableAutoSizing = true;
        _ui.fontSizeMax      = baseSize;
        // 코드가 자동 크기의 최소를 직접 정했으면(FitLine(…, 13)) 그 값까지는 줄여도 된다 — 넘쳐 잘리는 것보다 낫다
        float floor = _origAutoSize ? Mathf.Min(FloorMin, _origMin) : FloorMin;
        _ui.fontSizeMin      = Mathf.Min(baseSize, Mathf.Max(floor, Mathf.Min(_origAutoSize ? _origMin : baseSize, baseSize * FloorRatio)));
        _ui.textWrappingMode = oneLine ? TextWrappingModes.NoWrap : _origWrap;
        // 말줄임 칸(이름·스탯명처럼 옆 칸과 붙은 한 줄)은 최소 크기까지 줄인 뒤에도 넘치면 "…" — 옆 숫자를 덮지 않는다
        _ui.overflowMode     = _origOverflow == TextOverflowModes.Truncate ? TextOverflowModes.Overflow : _origOverflow;
    }

    void RestoreFit()
    {
        _fitApplied          = false;
        _ui.enableAutoSizing = _origAutoSize;
        _ui.fontSizeMin      = _origMin;
        _ui.fontSizeMax      = _origMax;
        _ui.fontSize         = _origSize;
        _ui.textWrappingMode = _origWrap;
        _ui.overflowMode     = _origOverflow;
    }

    bool LayoutDrivesHeight()
    {
        if (TryGetComponent(out ContentSizeFitter fitter) && fitter.verticalFit != ContentSizeFitter.FitMode.Unconstrained) return true;

        Transform parent = transform.parent;
        if (parent == null || !parent.TryGetComponent(out HorizontalOrVerticalLayoutGroup group) || !group.childControlHeight)
            return false;
        // 가로 줄(버튼 안 글 등)은 높이를 줄 높이까지만 받는다 — 맞춰 줄여도 된다 ("Expédit/ion" 처럼 낱말이 쪼개지지 않게)
        return !(group is HorizontalLayoutGroup);
    }
}
