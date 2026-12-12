namespace Vessel.Bridge
{
    using System;
    using SoulMercenaries;
    using UnityEngine;

    /// <summary>
    /// 피해 숫자 → 원작 SoulDamageNumbers(코드로 그린 픽셀 글꼴, 한 화면 한 메시):
    ///   SoulDamageNumbers.Show(Transform parent, Vector3 worldPosition, float amount, SoulNumberKind kind) — SoulDamageNumbers.cs 129행.
    ///   종류: Hit(흰) · Taken(내가 맞음) · Heal · Crit(금→주황, "크게") · CritTaken (같은 파일 29행).
    /// 합산(적당 0.2초)은 코어 HitTally가 하고 여기는 띄우기만. 원작 호출이 실패하면 그 뒤로는 TMP 글자로 대신(UpdateFallback, M7b).
    /// </summary>
    public sealed class NumbersBridge
    {
        const int Max = 48;
        readonly Transform parent;
        bool useOriginal = true;
        readonly Vector3[] pos = new Vector3[Max];
        readonly float[] age = new float[Max];
        readonly string[] text = new string[Max];
        readonly Color[] color = new Color[Max];
        int count;

        public NumbersBridge(Transform parent) { this.parent = parent; }

        /// <summary>big = 완성 스킬·큰 한 방(금색 크게), taken = 내가 맞은 피해.</summary>
        public void Show(Vector3 world, float amount, bool big, bool taken)
        {
            if (amount < 0.5f) return;
            if (useOriginal)
            {
                try
                {
                    SoulNumberKind kind = taken ? SoulNumberKind.Taken : big ? SoulNumberKind.Crit : SoulNumberKind.Hit;
                    SoulDamageNumbers.Show(parent, world, amount, kind);
                    return;
                }
                catch (Exception e)
                {
                    useOriginal = false;
                    Debug.LogWarning("[Vessel] 원작 피해 숫자 호출 실패 → 단순 글자로 대신함: " + e.Message);
                }
            }
            if (count >= Max) return;
            pos[count] = world;
            age[count] = 0f;
            text[count] = Mathf.RoundToInt(amount).ToString();
            color[count] = taken ? new Color(1f, 0.45f, 0.4f) : big ? new Color(1f, 0.8f, 0.3f) : Color.white;
            count++;
        }

        // ---- 대체 글자(원작 호출이 실패했을 때만): M7b부터 TMP 글자 48개를 처음 실패할 때 한 번 만들어 재사용 ----
        RectTransform layer;
        Canvas canvas;
        TMPro.TextMeshProUGUI[] labels;

        /// <summary>대체 글자를 띄울 층(VesselGame이 UI 층을 줌).</summary>
        public void Attach(RectTransform uiLayer)
        {
            layer = uiLayer;
            canvas = uiLayer != null ? uiLayer.GetComponentInParent<Canvas>() : null;
        }

        /// <summary>매 프레임(판 안): 대체 글자 위치·흐려짐. 원작 호출이 되는 동안은 아무것도 안 함.</summary>
        public void UpdateFallback(Camera cam)
        {
            if (useOriginal || cam == null || layer == null) return;
            if (labels == null)
            {
                labels = new TMPro.TextMeshProUGUI[Max];
                for (int i = 0; i < Max; i++)
                {
                    labels[i] = Vessel.View.VUi.Line(layer, "", 26f, Color.white, TMPro.TextAlignmentOptions.Center);
                    var rt = labels[i].rectTransform;
                    rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(120f, 34f);
                    labels[i].gameObject.SetActive(false);
                }
            }
            float dt = Time.unscaledDeltaTime;
            float k = canvas != null && canvas.scaleFactor > 0f ? 1f / canvas.scaleFactor : 1f;
            for (int i = count - 1; i >= 0; i--)
            {
                age[i] += dt;
                if (age[i] >= 0.7f)
                {
                    int last = --count;
                    pos[i] = pos[last]; age[i] = age[last]; text[i] = text[last]; color[i] = color[last];
                }
            }
            for (int i = 0; i < Max; i++)
            {
                bool on = i < count;
                if (labels[i].gameObject.activeSelf != on) labels[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 sp = cam.WorldToScreenPoint(pos[i] + new Vector3(0f, 0.6f + age[i], 0f));
                labels[i].rectTransform.anchoredPosition = new Vector2(sp.x * k, sp.y * k);
                if (labels[i].text != text[i]) labels[i].text = text[i];
                Color c = color[i];
                c.a = 1f - age[i] / 0.7f;
                labels[i].color = c;
            }
        }
    }
}
