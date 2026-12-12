namespace Vessel.View
{
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// 보스 등장 (기획서 12.3 S12): 화면이 어두워지고 보스 이름 띠 1.5초 → 보스 체력 막대(HudView). BGM Boss.
    /// M6: 코어 Sim.Boss가 12:00에 BossSpawned를 내면 뜸. 그동안 코어는 Phase = BossIntro로 판을 멈춤(같은 1.5초).
    /// M7b: uGUI — 검붉은 띠 + 위아래 붉은 선 + 가운데 보스 이름(굵게), 왼쪽에서 밀려 들어옴. 처음 한 번 짓고 켜고 끄기만.
    /// </summary>
    public sealed class BossIntro
    {
        const float Length = 1.5f;
        float left;
        RectTransform root, band;
        Image dim, back, top, bottom;
        TextMeshProUGUI title, under;

        public void Attach(RectTransform layer)
        {
            root = VUi.Rect(layer, "BossIntro");
            VUi.Stretch(root);
            dim = VUi.Panel(root, new Color(0.02f, 0.02f, 0.05f, 0f), false, "Dim");
            VUi.Stretch(dim.rectTransform);
            var b = VUi.Rect(root, "Band");
            b.anchorMin = new Vector2(0f, 0.5f); b.anchorMax = new Vector2(1f, 0.5f); b.pivot = new Vector2(0.5f, 0.5f);
            b.anchoredPosition = new Vector2(0f, 60f); b.sizeDelta = new Vector2(0f, 150f);
            band = b;
            back = VUi.Panel(band, new Color(0.05f, 0f, 0.02f, 0.85f), false, "Back");
            VUi.Stretch(back.rectTransform);
            top = Edge(band, 1f);
            bottom = Edge(band, 0f);
            title = VUi.Line(band, "", 72f, new Color(1f, 0.92f, 0.85f), TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 0f); tr.anchorMax = new Vector2(1f, 1f); tr.offsetMin = new Vector2(0f, 30f); tr.offsetMax = Vector2.zero;
            under = VUi.Line(band, "보스", 22f, new Color(0.95f, 0.45f, 0.45f), TextAlignmentOptions.Center);
            var ur = under.rectTransform;
            ur.anchorMin = new Vector2(0f, 0f); ur.anchorMax = new Vector2(1f, 0f); ur.pivot = new Vector2(0.5f, 0f); ur.anchoredPosition = new Vector2(0f, 12f); ur.sizeDelta = new Vector2(0f, 30f);
            root.gameObject.SetActive(false);
        }

        static Image Edge(RectTransform band, float y)
        {
            var e = VUi.Panel(band, new Color(0.9f, 0.2f, 0.2f, 1f), false, "Edge");
            var rt = e.rectTransform;
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y); rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(0f, 4f);
            return e;
        }

        public void Start(string bossName)
        {
            if (title != null) title.text = bossName ?? "";
            left = Length;
            if (root != null) root.gameObject.SetActive(true);
        }

        public bool Active { get { return left > 0f; } }

        public void Update()
        {
            if (root == null || left <= 0f) return;
            left -= Time.unscaledDeltaTime;
            if (left <= 0f) { root.gameObject.SetActive(false); return; }
            float t = 1f - left / Length;
            float a = t < 0.2f ? t / 0.2f : t > 0.8f ? (1f - t) / 0.2f : 1f;
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.45f * a);
            back.color = new Color(0.05f, 0f, 0.02f, 0.85f * a);
            top.color = bottom.color = new Color(0.9f, 0.2f, 0.2f, a);
            title.alpha = a;
            under.alpha = a;
            float slide = t < 0.2f ? (1f - t / 0.2f) : 0f;
            title.rectTransform.anchoredPosition = new Vector2(-400f * slide * slide, 15f); // 위쪽 30 비운 채(offsetMin.y 30 → 가운데 15)
        }

        public void Destroy()
        {
            if (root != null) SoulUiPool.Release(root.gameObject);
            root = null;
        }
    }
}
