using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Going to a heavy scene (a new company, 이어하기): a cover goes up and is drawn first — the turning gate and a bar
    // as on the splash — then `prepare` runs behind it, the scene loads in the background, and the cover fades off
    // the new scene. It lives through the scene change on its own overlay canvas above everything (sorting 300).
    public sealed class SoulLoading : MonoBehaviour
    {
        const float FadeTime = .25f, SettleMax = 1.5f;
        static SoulLoading running;

        RectTransform gate, fill;
        CanvasGroup group;
        float shown, target;

        public static bool Busy => running != null;

        public static void Go(string scene, Action prepare = null)
        {
            if (running != null) return;
            var canvas = SoulUi.OverlayCanvas("Loading", 300);
            DontDestroyOnLoad(canvas.gameObject);
            running = canvas.gameObject.AddComponent<SoulLoading>();
            running.Build((RectTransform)canvas.transform);
            running.StartCoroutine(running.Run(scene, prepare));
        }

        void Build(RectTransform root)
        {
            group = gameObject.AddComponent<CanvasGroup>();
            var backdrop = SoulUi.Panel("Backdrop", root, new Color(.02f, .022f, .04f));
            SoulUi.Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true; // nothing is clicked while it loads
            var icon = SoulUi.Icon(root, SoulSprites.Object(SoulObjectKind.Escape), 160, "Gate");
            gate = icon.rectTransform;
            gate.anchorMin = gate.anchorMax = new Vector2(.5f, .5f);
            gate.anchoredPosition = new Vector2(0, 40);
            var bar = SoulUi.Framed("Bar", root, new Color(.08f, .085f, .14f), SoulUi.PanelBorder, 2);
            SoulUi.Place(bar, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-260, -110), new Vector2(260, -92));
            SoulUi.Vertical(bar.gameObject, 0, 4);
            fill = SoulUi.Bar(bar, SoulUi.Accent, 10);
            SoulUi.SetRatio(fill, 0);
        }

        IEnumerator Run(string scene, Action prepare)
        {
            target = .1f;
            yield return null; // the cover on screen before anything heavy
            try { prepare?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            target = .3f;
            yield return null;
            var loading = SceneManager.LoadSceneAsync(scene);
            while (!loading.isDone)
            {
                target = Mathf.Max(target, .3f + .65f * Mathf.Clamp01(loading.progress / .9f));
                yield return null;
            }
            target = 1;
            while (shown < .99f) yield return null;
            yield return null; // the new scene's first frame (its views built) under the cover
            // and its heavy first frames (a field of monsters coming into view): off only once frames run smooth again
            int smooth = 0;
            for (float waited = 0; waited < SettleMax && smooth < 3; waited += Time.unscaledDeltaTime)
            {
                smooth = Time.unscaledDeltaTime < .05f ? smooth + 1 : 0;
                yield return null;
            }
            for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - t / FadeTime;
                yield return null;
            }
            running = null;
            Destroy(gameObject);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); // a long frame (a scene waking) does not jump the bar
            shown = Mathf.MoveTowards(shown, target, dt * 2.5f);
            SoulUi.SetRatio(fill, shown);
            gate.localRotation = Quaternion.Euler(0, 0, -Time.unscaledTime * 90);
            gate.localScale = Vector3.one * (1 + .06f * Mathf.Sin(Time.unscaledTime * 4));
        }
    }
}
