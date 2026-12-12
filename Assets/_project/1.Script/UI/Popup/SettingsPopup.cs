using System;
using System.Collections.Generic;
using SoulMercenaries;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 공통 설정 팝업. 내용은 코드로 그린다 (프리팹은 PopupBase 루트만 쓰고, 옛 자식들은 처음 열 때 숨긴다).
//
// 왼쪽 탭(게임 · 화면 · 사운드 · 시스템), 오른쪽은 그 탭의 줄 목록 — 한 줄에 설정 하나:
//   Check  : 체크 박스 (줄 어디를 눌러도 켜고 끈다)
//   Slide  : 슬라이더 + 값
//   Choice : 드롭다운
//   Act    : 버튼
// ■ 설정을 더하려면 해당 탭의 Build… 함수에 줄 하나를 넣는다 (저장은 BattleSettingsData).
// 플랫폼 전용 줄은 빌드 타깃 디파인으로 거른다 (Android: 알림 · Steam: 해상도 · 전체 화면).
public sealed class SettingsPopup : PopupBase
{
    const string ResolutionWidthPrefKey = "ProjectK.SteamResolutionWidth";
    const string ResolutionHeightPrefKey = "ProjectK.SteamResolutionHeight";
    const string FullscreenPrefKey = "ProjectK.SteamFullscreen";

    const float BoxWidth = 1280, BoxHeight = 860, TabWidth = 260, RowHeight = 80, ControlHeight = 50, ButtonMargin = 14, ButtonWidth = 240, ButtonIcon = 40, Check = 50, Pad = 24;

    enum Page { Game, Display, Sound, System }
    static readonly (Page page, string name, string icon)[] Pages =
    {
        (Page.Game, "게임", "gear"),
        (Page.Display, "화면", "look"),
        (Page.Sound, "사운드", "trigger"),
        (Page.System, "시스템", "map"),
    };

    Page page = Page.Game;
    bool built;
    RectTransform tabs, list;
    readonly List<Action> refreshers = new List<Action>(); // each row redraws its own state

    protected override void OnBeforeOpen()
    {
        if (!built) Build();
        ShowPage(page);
    }

    protected override void OnAfterClose() => SoulTooltip.Hide();

    // ── frame ────────────────────────────────────────────────

    void Build()
    {
        built = true;
        foreach (Transform child in transform) child.gameObject.SetActive(false); // the old prefab layout
        var root = (RectTransform)transform;
        SoulUi.Fullscreen(root);

        var dim = SoulUi.Panel("Dim", root, new Color(0, 0, 0, .6f));
        dim.raycastTarget = true;
        SoulUi.Stretch(dim.rectTransform);

        var box = SoulUi.Framed("Box", root, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, .5f);
        box.sizeDelta = new Vector2(BoxWidth, BoxHeight);
        box.anchoredPosition = Vector2.zero;
        box.GetComponent<Image>().raycastTarget = true;

        var header = SoulUi.Row(box, 72, 14);
        SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(Pad, -Pad - 72), new Vector2(-Pad, -Pad));
        SoulUi.Icon(header, SoulIconSet.Ui("gear"), 52);
        var title = SoulUi.Text(header, "설정", 34, Color.white);
        title.fontStyle = FontStyles.Bold;
        SoulUi.Layout(title.gameObject, -1, -1, 1);
        var close = SoulUi.Button(header, SoulIconSet.Ui("close") == null ? "X" : "", SoulUi.TabInactive, () => Close(), 26, SoulIconSet.Ui("close"));
        SoulUi.Layout(close.gameObject, 92, 72);

        tabs = SoulUi.Rect("Tabs", box);
        SoulUi.Place(tabs, Vector2.zero, new Vector2(0, 1), new Vector2(Pad, Pad), new Vector2(Pad + TabWidth, -Pad - 90));
        var tabLayout = SoulUi.Vertical(tabs.gameObject, 10);
        tabLayout.childForceExpandHeight = false;

        var pane = SoulUi.Panel("Pane", box, SoulKit.PaneDark, true).rectTransform;
        SoulUi.Place(pane, Vector2.zero, Vector2.one, new Vector2(Pad + TabWidth + 18, Pad), new Vector2(-Pad, -Pad - 90));
        list = SoulKit.Scroll(pane, 16);
        list.GetComponent<VerticalLayoutGroup>().spacing = 10;
    }

    void ShowPage(Page shown)
    {
        page = shown;
        SoulTooltip.Hide();
        SoulUi.Clear(tabs);
        foreach (var (each, name, icon) in Pages)
        {
            var one = each;
            var tab = SoulUi.Button(tabs, name, each == page ? SoulUi.TabActive : SoulUi.TabInactive, () => ShowPage(one), 24, SoulIconSet.Ui(icon));
            SoulUi.Layout(tab.gameObject, -1, 76);
        }

        refreshers.Clear();
        SoulUi.Clear(list);
        switch (page)
        {
            case Page.Game: BuildGame(); break;
            case Page.Display: BuildDisplay(); break;
            case Page.Sound: BuildSound(); break;
            case Page.System: BuildSystem(); break;
        }
        Refresh();
    }

    void Refresh()
    {
        foreach (var refresh in refreshers) refresh();
    }

    // ── pages ────────────────────────────────────────────────

    void BuildGame()
    {
        Section("확인 창");
        Act("다시 묻지 않기로 한 확인 창", "다시 묻기", () => Settings != null && Settings.SkipsAnyConfirm,
            () => BattleSettingsData.Change(s => s.ResetSkipConfirm()));
        // Every tour unseen again: 새 게임 asks about the tutorial again, building tours play on their next first open.
        // In a running company the manager marks the tours it has already passed as seen (by the company's state).
        Section("튜토리얼");
        Act("튜토리얼 기록", "초기화", () => TutorialSeen,
            () => ConfirmPopup.AskAlways("튜토리얼과 건물 안내를 처음부터 다시 봅니다.\n초기화하시겠습니까?", () =>
            {
                Tutorial.ResetAll();
                UserDataManager.Instance.RequestSave();
                Refresh();
            }));
        if (SoulCampaign.Current == null) return; // (the title: nothing to wipe yet)
        Section("용병단");
        Act("저장된 용병단 삭제", "새로 시작", () => SoulCampaign.Current != null,
            () => ConfirmPopup.Ask("start_over", "저장된 용병단이 삭제되고 처음 화면으로 돌아갑니다.\n새로 시작하시겠습니까?", SoulTitleView.StartOver), SoulUi.Bad);
    }

    void BuildDisplay()
    {
        Section("전투 표시");
        Toggle("피해 숫자", () => BattleSettingsData.ShowDamageNumbers, on => BattleSettingsData.Change(s => s.SetShowDamageNumbers(on)));
        Toggle("회복 숫자", () => BattleSettingsData.ShowHealNumbers, on => BattleSettingsData.Change(s => s.SetShowHealNumbers(on)));
        Toggle("떨어진 장비 · 영혼 이름", () => BattleSettingsData.ShowLootNames, on => BattleSettingsData.Change(s => s.SetShowLootNames(on)));
        Toggle("화면 흔들림", () => BattleSettingsData.ScreenShake, on => BattleSettingsData.Change(s => s.SetScreenShake(on)));
        Section("공격 범위 표시");
        Toggle("몬스터", () => BattleSettingsData.ShowMonsterAreas, on => BattleSettingsData.Change(s => s.SetShowMonsterAreas(on)));
        Toggle("보스", () => BattleSettingsData.ShowBossAreas, on => BattleSettingsData.Change(s => s.SetShowBossAreas(on)));
        Toggle("아군", () => BattleSettingsData.ShowAllyAreas, on => BattleSettingsData.Change(s => s.SetShowAllyAreas(on)));
    }

    void BuildSound()
    {
        Section("볼륨");
        Slide("효과음", 0, 1, .05f, () => Settings != null ? Settings.SavedSfxVolume : 1f, value => BattleSettingsData.Change(s => s.SetSfxVolume(value)), Percent);
        Slide("배경음", 0, 1, .05f, () => Settings != null ? Settings.SavedBgmVolume : 1f, value => BattleSettingsData.Change(s => s.SetBgmVolume(value)), Percent);
    }

    void BuildSystem()
    {
        Section("언어");
        var localization = LocalizationManager.Instance;
        if (localization != null)
            Choice("언어", new List<string>(LocalizationManager.SupportedLanguageNames), () => localization.CurrentLanguageIndex,
                index => { localization.SetLanguageIndex(index); ShowPage(page); }, false);
#if UNITY_ANDROID
        Section("알림");
        Toggle("알림", () => AndroidLocalNotificationManager.Enabled && !AndroidLocalNotificationManager.PermissionNeeded,
            _ => AndroidLocalNotificationManager.ToggleFromSettings());
#elif UNITY_STANDALONE
        Section("화면");
        var resolutions = AvailableResolutions();
        var names = resolutions.ConvertAll(size => $"{size.x} × {size.y}");
        Choice("해상도", names, () => Mathf.Max(0, FindResolutionIndex(resolutions, SelectedResolution)), index =>
        {
            var selected = resolutions[Mathf.Clamp(index, 0, resolutions.Count - 1)];
            PlayerPrefs.SetInt(ResolutionWidthPrefKey, selected.x);
            PlayerPrefs.SetInt(ResolutionHeightPrefKey, selected.y);
            PlayerPrefs.Save();
            ApplySteamDisplay();
        }, true);
        Toggle("전체 화면", () => Fullscreen, on =>
        {
            PlayerPrefs.SetInt(FullscreenPrefKey, on ? 1 : 0);
            PlayerPrefs.Save();
            ApplySteamDisplay();
        });
#endif
        Section("고객 지원");
        Act($"문의 메일  <color=#{ColorUtility.ToHtmlStringRGB(SoulUi.SubText)}><size=20>{SupportEmail}</size></color>", "메일 보내기", () => true, OpenSupportMail, icon: SoulIconSet.Ui("mail"));
        Act("공식 홈페이지", "바로 가기", () => true, () => Application.OpenURL(Site), icon: SoulIconSet.Ui("studio"));
        PolicyLinks();
    }

    // 고객 지원 — Project_K_001 · 004 와 같은 스튜디오 주소. 주소를 줄에 적어 두는 건 PC 에 메일 앱이 없으면 mailto 가 아무 일도 안 해서.
    const string SupportEmail = "support@funfungamesstudio.com";
    const string Site = "https://funfungamesstudio.com/";

    // 기기의 메일 앱으로 문의 메일 쓰기 창을 연다. 본문 아래에 버전·기기·OS·언어를 미리 적어 둔다 (버그 문의마다 되묻지 않게).
    static void OpenSupportMail()
    {
        var localization = LocalizationManager.Instance;
        string subject = $"[{Application.productName}] 문의";
        string body =
            "문의 내용을 여기에 적어 주세요.\n\n\n" +
            "----------\n" +
            $"Version: {Application.version}\n" +
            $"Platform: {Application.platform}\n" +
            $"Device: {SystemInfo.deviceModel}\n" +
            $"OS: {SystemInfo.operatingSystem}\n" +
            (localization != null ? $"Language: {LocalizationManager.SupportedLanguageNames[localization.CurrentLanguageIndex]}\n" : "");
        // mailto 는 공백을 '+' 가 아니라 %20 으로 받아야 한다 — Uri.EscapeDataString 이 그렇게 만든다
        Application.OpenURL($"mailto:{SupportEmail}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(body)}");
    }

    // 개인정보처리방침 · 이용약관: 맨 아래 작고 흐린 글자 링크 (눈에 덜 띄고 무심코 누르지 않게). 기기 언어가 한국어면 한국어 페이지.
    void PolicyLinks()
    {
        var row = SoulUi.Rect("PolicyLinks", list);
        SoulUi.Layout(row.gameObject, -1, 64);
        var layout = SoulUi.Horizontal(row.gameObject, 36);
        layout.childAlignment = TextAnchor.LowerRight;
        layout.childForceExpandHeight = false;
        PolicyLink(row, "개인정보처리방침", "privacy");
        PolicyLink(row, "이용약관", "terms");
    }

    static void PolicyLink(RectTransform row, string label, string page)
    {
        var text = SoulUi.Text(row, $"<u>{label}</u>", 16, SoulUi.SubText, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = true;
        SoulUi.Layout(text.gameObject, -1, 36, 0);
        SoulUi.Clickable(text.gameObject).onClick.AddListener(() => Application.OpenURL(PolicyUrl(page)));
    }

    static string PolicyUrl(string page) => Application.systemLanguage == SystemLanguage.Korean
        ? $"https://funfungamesstudio.com/{page}.html"
        : $"https://funfungamesstudio.com/en/{page}.html";

    static BattleSettingsData Settings => UserDataManager.Instance != null ? UserDataManager.Instance.Get<BattleSettingsData>() : null;
    static TutorialData Tutorial => UserDataManager.Instance != null ? UserDataManager.Instance.Get<TutorialData>() : null;

    static bool TutorialSeen
    {
        get
        {
            var tutorial = Tutorial;
            if (tutorial == null) return false;
            foreach (TutorialId id in Enum.GetValues(typeof(TutorialId)))
                if (tutorial.IsCompleted(id)) return true;
            return false;
        }
    }
    static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";

    // ── rows ─────────────────────────────────────────────────

    void Section(string title)
    {
        var label = SoulUi.Text(list, title, 22, SoulUi.SectionLbl, TextAlignmentOptions.BottomLeft);
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        SoulUi.Layout(label.gameObject, -1, 48);
    }

    // A row's frame and its label (left); the control goes on the returned row.
    RectTransform Row(string label, out TextMeshProUGUI text)
    {
        var row = SoulUi.Framed("Row", list, SoulKit.CardBg, SoulUi.PanelBorder, 2);
        SoulUi.Layout(row.gameObject, -1, RowHeight);
        var content = SoulUi.Rect("Content", row);
        SoulUi.Stretch(content);
        var layout = SoulUi.Horizontal(content.gameObject, 16, 0);
        layout.padding = new RectOffset(22, 18, 0, 0);
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;
        text = SoulUi.Text(content, label, 24, Color.white);
        SoulUi.FitLine(text, 20);
        SoulUi.Layout(text.gameObject, -1, RowHeight, 1);
        return content;
    }

    // A check box: the whole row toggles it.
    void Toggle(string label, Func<bool> get, Action<bool> set)
    {
        var row = Row(label, out var text);
        var box = SoulUi.Framed("Check", row, SoulUi.SlotBg, SoulUi.SubText, 3);
        SoulUi.Layout(box.gameObject, Check, Check);
        var fill = SoulUi.Panel("On", box, SoulUi.Good, true);
        fill.raycastTarget = false;
        SoulUi.Stretch(fill.rectTransform, 7);
        // the tick: a short and a long bar
        Bar(fill.transform, new Vector2(-7, -2), 14, -45);
        Bar(fill.transform, new Vector2(5, 2), 24, 45);
        var frame = row.parent.GetComponent<Image>();
        frame.raycastTarget = true;
        SoulUi.Clickable(frame.gameObject).onClick.AddListener(() => { set(!get()); Refresh(); });
        refreshers.Add(() =>
        {
            bool on = get();
            fill.gameObject.SetActive(on);
            box.GetComponent<Image>().color = on ? SoulUi.Good : SoulUi.SubText;
            text.color = on ? Color.white : SoulUi.SubText;
        });
    }

    static void Bar(Transform parent, Vector2 at, float length, float angle)
    {
        var bar = SoulUi.Panel("Tick", parent, new Color(.04f, .12f, .05f, 1f));
        bar.raycastTarget = false;
        var rect = bar.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(length, 6);
        rect.anchoredPosition = at;
        rect.localEulerAngles = new Vector3(0, 0, angle);
    }

    // A slider with its value at the right end; step: the value snaps to it.
    void Slide(string label, float min, float max, float step, Func<float> get, Action<float> set, Func<float, string> format)
    {
        var row = Row(label, out var text);
        SoulUi.Layout(text.gameObject, 220, RowHeight, 0);
        var area = SoulUi.Rect("Slider", row);
        SoulUi.Layout(area.gameObject, -1, RowHeight, 1);
        var value = SoulUi.Text(row, "", 24, SoulUi.Accent, TextAlignmentOptions.MidlineRight);
        value.textWrappingMode = TextWrappingModes.NoWrap;
        SoulUi.Layout(value.gameObject, 100, RowHeight, 0);

        var slider = MakeSlider(area);
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(get());
        slider.onValueChanged.AddListener(raw =>
        {
            float snapped = Mathf.Clamp(Mathf.Round((raw - min) / step) * step + min, min, max);
            if (!Mathf.Approximately(snapped, raw)) slider.SetValueWithoutNotify(snapped);
            set(snapped);
            value.text = format(snapped);
        });
        refreshers.Add(() => value.text = format(get()));
    }

    static Slider MakeSlider(RectTransform area)
    {
        var track = SoulUi.Panel("Track", area, SoulUi.SlotBg, true);
        track.raycastTarget = true;
        SoulUi.Place(track.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -8), new Vector2(0, 8));
        var fillArea = SoulUi.Rect("FillArea", area);
        SoulUi.Place(fillArea, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -8), new Vector2(0, 8));
        var fill = SoulUi.Panel("Fill", fillArea, SoulUi.TabActive, true);
        fill.raycastTarget = false;
        SoulUi.Stretch(fill.rectTransform);
        var handleArea = SoulUi.Rect("HandleArea", area);
        SoulUi.Place(handleArea, Vector2.zero, Vector2.one, new Vector2(16, 14), new Vector2(-16, -14));
        var handle = SoulUi.Panel("Handle", handleArea, SoulUi.Accent, true);
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(32, 0);
        var slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    // A drop-down choice. rebuildOnChange: the page is redrawn after a change (the choice moves other rows).
    void Choice(string label, List<string> options, Func<int> get, Action<int> set, bool refreshAfter)
    {
        var row = Row(label, out _);
        var dropdown = SoulUi.Dropdown(row, options, Mathf.Clamp(get(), 0, Mathf.Max(0, options.Count - 1)), index => { set(index); if (refreshAfter) Refresh(); }, 20);
        SoulUi.Layout(dropdown.gameObject, 380, ControlHeight, 0);
        // language names stay in their own language (LanguagePickerFont draws kana / kanji from the font fallbacks)
        foreach (var localized in dropdown.GetComponentsInChildren<LocalizedText>(true)) localized.enabled = false;
        refreshers.Add(() => { dropdown.SetValueWithoutNotify(Mathf.Clamp(get(), 0, Mathf.Max(0, options.Count - 1))); dropdown.RefreshShownValue(); });
    }

    // A button at the right end (enabled: when there is something to do). A button can't be shorter than SoulUi.TouchSize,
    // so its row grows instead: ButtonMargin above and below the button.
    void Act(string label, string button, Func<bool> enabled, Action act, Color? color = null, Sprite icon = null)
    {
        var row = Row(label, out _);
        SoulUi.Layout(row.parent.gameObject, -1, SoulUi.TouchSize + ButtonMargin * 2);
        var action = SoulUi.Button(row, button, color ?? SoulUi.TabActive, () => { act(); Refresh(); }, 20, icon);
        SoulUi.Layout(action.gameObject, ButtonWidth, SoulUi.TouchSize, 0);
        if (icon != null) LineUp(action);
        refreshers.Add(() => action.interactable = enabled());
    }

    // Icon buttons look alike: the icon at the same place and size at the left, the label centred in the room after it.
    static void LineUp(Button action)
    {
        var content = action.transform.Find("Content");
        var layout = content.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.padding = new RectOffset(16, 14, 0, 0);
        layout.spacing = 10;
        var icon = (RectTransform)content.Find("Icon");
        icon.sizeDelta = new Vector2(ButtonIcon, ButtonIcon);
        SoulUi.Layout(icon.gameObject, ButtonIcon, ButtonIcon, 0);
        var label = content.Find("Label").GetComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        SoulUi.Layout(label.gameObject, -1, -1, 1);
    }

    // ── PC display (Steam) ───────────────────────────────────

    static Vector2Int SelectedResolution
    {
        get
        {
            List<Vector2Int> resolutions = AvailableResolutions();
            var saved = new Vector2Int(
                PlayerPrefs.GetInt(ResolutionWidthPrefKey, Screen.width),
                PlayerPrefs.GetInt(ResolutionHeightPrefKey, Screen.height));
            int index = FindResolutionIndex(resolutions, saved);
            return index >= 0 ? resolutions[index] : resolutions[^1];
        }
    }

    static bool Fullscreen => PlayerPrefs.HasKey(FullscreenPrefKey)
        ? PlayerPrefs.GetInt(FullscreenPrefKey) != 0
        : Screen.fullScreenMode != FullScreenMode.Windowed;

#if UNITY_STANDALONE && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
#endif
    static void ApplySteamDisplay()
    {
#if UNITY_STANDALONE && !UNITY_EDITOR
        Application.runInBackground = true; // PC: the game keeps playing while another window has focus
        if (!PlayerPrefs.HasKey(ResolutionWidthPrefKey) &&
            !PlayerPrefs.HasKey(FullscreenPrefKey))
            return;

        Vector2Int resolution = SelectedResolution;
        Screen.SetResolution(resolution.x, resolution.y,
            Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
    }

    static List<Vector2Int> AvailableResolutions()
    {
        var result = new List<Vector2Int>();
        foreach (Resolution resolution in Screen.resolutions)
        {
            var size = new Vector2Int(resolution.width, resolution.height);
            if (size.x < 1024 || size.y < 576 || result.Contains(size)) continue;
            result.Add(size);
        }

        var current = new Vector2Int(Screen.width, Screen.height);
        if (current.x >= 1024 && current.y >= 576 && !result.Contains(current))
            result.Add(current);

        if (result.Count == 0)
            result.Add(current);

        result.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return result;
    }

    static int FindResolutionIndex(IReadOnlyList<Vector2Int> resolutions, Vector2Int target)
    {
        for (int i = 0; i < resolutions.Count; i++)
            if (resolutions[i] == target) return i;
        return -1;
    }

    void OnApplicationFocus(bool hasFocus)
    {
#if UNITY_ANDROID
        if (hasFocus && IsOpen) Refresh(); // back from the system's permission screen
#endif
    }

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void CheckResolutionSelection()
    {
        var resolutions = new List<Vector2Int> { new(1280, 720), new(1280, 800) };
        Debug.Assert(FindResolutionIndex(resolutions, new Vector2Int(1280, 800)) == 1);
    }
#endif
}
