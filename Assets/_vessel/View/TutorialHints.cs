namespace Vessel.View
{
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Bridge;
    using Vessel.Core.Meta;
    using Vessel.Core.Sim;

    /// <summary>
    /// 첫 실행 튜토리얼 말풍선 (기획서 12.3 S17): 판 안에서 조건이 되면 한 번씩만, 4초. 판단은 코어 Tutorial.Next,
    /// 본 것은 MetaState.TutorialShown(판 끝 저장에 같이 들어감). 문구는 기획서 그대로.
    /// M7b: uGUI — 원작 튜토리얼 손 아이콘(ui_tut_hand) + 밝은 말풍선 + 꼬리. 카드 창 위에도 보이게 맨 앞 층(Top).
    /// 원작 SoulHudTutorial·SoulTutorialTargets는 원작 HUD 대상에 묶여 있어 안 씀. 성소의 "혼불로 각인을 새겨."도 같은 말풍선(Bubble).
    /// </summary>
    public sealed class TutorialHints
    {
        const float Show = 4f;
        float left;
        RectTransform root;
        CanvasGroup group;
        TextMeshProUGUI text;

        public void Attach(RectTransform layer, IconBridge icons)
        {
            root = Bubble(layer, icons, 120f, out text);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            root.gameObject.SetActive(false);
        }

        /// <summary>말풍선 하나(화면 위 가운데, top = 위에서 거리): 크림색 둥근 판 + 손 아이콘 + 아래 꼬리.</summary>
        public static RectTransform Bubble(RectTransform layer, IconBridge icons, float top, out TextMeshProUGUI label)
        {
            var box = VUi.Panel(layer, new Color(0.98f, 0.95f, 0.85f, 0.95f), true, "Bubble");
            var rt = box.rectTransform;
            VUi.Edge(rt, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(820f, 74f));
            var tail = VUi.Panel(rt, new Color(0.98f, 0.95f, 0.85f, 0.95f), false, "Tail");
            VUi.PlaceCentered(tail.rectTransform, 410f, 76f, 18f, 18f);
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var hand = VUi.Icon(rt, icons != null ? icons.Icon("ui:tut_hand") : null);
            VUi.Place(hand.rectTransform, 16f, 9f, 56f, 56f);
            label = VUi.Line(rt, "", 26f, new Color(0.1f, 0.08f, 0.15f), TextAlignmentOptions.Center, 16f);
            VUi.Place(label.rectTransform, 80f, 0f, 820f - 100f, 74f);
            return rt;
        }

        public void Update(RunState s, MetaState meta)
        {
            if (s == null || meta == null || root == null) return;
            if (left > 0f)
            {
                left -= Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(left / 0.4f) * Mathf.Clamp01((Show - left) / 0.2f + 0.2f);
                if (left <= 0f) root.gameObject.SetActive(false);
                return;
            }
            string key = Tutorial.Next(s, meta.TutorialShown);
            if (key == null) return;
            text.text = Tutorial.Text(key);
            left = Show;
            root.gameObject.SetActive(true);
        }

        public void Destroy()
        {
            if (root != null) SoulUiPool.Release(root.gameObject);
            root = null;
        }
    }
}
