using System;
using SoulMercenaries;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ============================================================
//  ConfirmPopup.cs
//  확인/취소 팝업 (PopupType.Confirm).
//
//  사용법:
//    ConfirmPopup.Ask("dismiss", "정말 해고하시겠습니까?", () => { ... });
//
//  "다시 묻지 않기" 를 체크하면 그 종류(kind)는 이후 묻지 않고 바로 실행한다.
//  기록은 BattleSettingsData 에 남는다 (설정이므로 환생과 무관).
//  화면은 런타임에 만든다 (프리팹은 루트 + 이 컴포넌트뿐 — SoulMercenariesAssetBuilder).
// ============================================================
public sealed class ConfirmPopup : PopupBase
{
    string _kind;
    Action _yes, _no;
    bool _skip;
    TextMeshProUGUI _question;
    Image _tick;

    static BattleSettingsData Settings => UserDataManager.Instance.Get<BattleSettingsData>();

    RectTransform _check;

    public static void Ask(string kind, string question, Action yes)
    {
        if (Settings != null && Settings.SkipsConfirm(kind)) { yes?.Invoke(); return; }
        var popup = PopupManager.Instance != null ? PopupManager.Instance.Open<ConfirmPopup>(PopupType.Confirm) : null;
        if (popup == null) { yes?.Invoke(); return; }
        popup.Show(kind, question, yes);
    }

    // A question asked every time (no "다시 묻지 않기"): the company wiped out (SoulVillageView).
    public static void AskAlways(string question, Action yes)
    {
        var popup = PopupManager.Instance != null ? PopupManager.Instance.Open<ConfirmPopup>(PopupType.Confirm) : null;
        if (popup == null) return;
        popup.Show(null, question, yes);
    }

    /// <summary>예 / 아니오 가 각각 할 일이 있는 질문 (다시 묻지 않기 없음). 바깥을 누르면 아무것도 하지 않고 닫힌다.</summary>
    public static void AskChoice(string question, Action yes, Action no)
    {
        var popup = PopupManager.Instance != null ? PopupManager.Instance.Open<ConfirmPopup>(PopupType.Confirm) : null;
        if (popup == null) { yes?.Invoke(); return; }
        popup.Show(null, question, yes);
        popup._no = no;
    }

    void Show(string kind, string question, Action yes)
    {
        if (_question == null) Build();
        _kind = kind;
        _yes = yes;
        _no = null;
        _skip = false;
        _tick.enabled = false;
        _check.gameObject.SetActive(kind != null);
        _question.text = question;
    }

    void Build()
    {
        var root = (RectTransform)transform;
        SoulUi.Stretch(root);
        var shade = SoulUi.Panel("Shade", transform, new Color(0, 0, 0, .7f));
        SoulUi.Stretch(shade.rectTransform);
        shade.gameObject.AddComponent<Button>().onClick.AddListener(() => Close());

        var window = SoulUi.Framed("Window", transform, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
        window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
        window.sizeDelta = new Vector2(1000, 480);
        window.GetComponent<Image>().raycastTarget = true;
        _question = SoulUi.Text(window, "", 28, Color.white, TextAlignmentOptions.Center);
        SoulUi.Place(_question.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(36, -250), new Vector2(-36, -32));

        var check = _check = SoulUi.Rect("DontAsk", window);
        SoulUi.Place(check, Vector2.zero, Vector2.zero, new Vector2(36, 136), new Vector2(500, 216));
        check.gameObject.AddComponent<Image>().color = Color.clear;
        var box = SoulUi.Framed("Box", check, SoulUi.SlotBg, SoulUi.PanelBorder, 2);
        SoulUi.Place(box, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -26), new Vector2(52, 26));
        _tick = SoulUi.Panel("Tick", box, SoulUi.Accent, true);
        SoulUi.Stretch(_tick.rectTransform, 6);
        var label = SoulUi.Text(check, "다시 묻지 않기", 20, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
        SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(72, 0), Vector2.zero);
        check.gameObject.AddComponent<Button>().onClick.AddListener(() => { _skip = !_skip; _tick.enabled = _skip; });

        var no = SoulUi.Button(window, "아니오", SoulUi.TabInactive, Decline, 22);
        SoulUi.Place((RectTransform)no.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-280, 28), new Vector2(-36, 108));
        var ok = SoulUi.Button(window, "예", SoulUi.Confirm, Accept, 22);
        SoulUi.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-540, 28), new Vector2(-296, 108));
        SoulTutorialTargets.Mark("confirm.yes", (RectTransform)ok.transform); // (the tutorial points at it: 고용 확인)
    }

    void Decline()
    {
        var no = _no;
        _no = null;
        _yes = null;
        Close();
        no?.Invoke();
    }

    void Accept()
    {
        if (_skip && _kind != null && Settings != null)
        {
            Settings.SetSkipConfirm(_kind, true);
            UserDataManager.Instance.RequestSave();
        }
        var yes = _yes;
        _yes = null;
        _no = null;
        Close();
        yes?.Invoke();
    }
}
