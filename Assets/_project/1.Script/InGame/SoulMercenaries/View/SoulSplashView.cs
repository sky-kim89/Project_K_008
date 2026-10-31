using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace SoulMercenaries
{
    // The splash (the first scene): the objects that live through every scene are made here first — the scene's
    // DontDestroyOnLoad root (popups, sound) and the expedition runner — then what the game needs is loaded behind a
    // bar: the save sections, the language table, icons and sprites, the saved company (its portraits start drawing),
    // and the title scene itself. It stays up at least MinSeconds.
    public sealed class SoulSplashView : MonoBehaviour
    {
        public SoulVillageData Data;
        const float MinSeconds = 1.6f;

        RectTransform fill;
        float shown, target;

        void Awake()
        {
            SoulExpeditionRunner.Ensure();
            Build();
        }

        void Build()
        {
            var canvas = SoulUi.OverlayCanvas("Splash", 10, transform);
            var root = (RectTransform)canvas.transform;
            SoulUi.Stretch(SoulUi.Panel("Backdrop", root, new Color(.02f, .022f, .04f)).rectTransform);
            var gate = SoulUi.Icon(root, SoulSprites.Object(SoulObjectKind.Escape), 220, "Gate");
            gate.rectTransform.anchorMin = gate.rectTransform.anchorMax = new Vector2(.5f, .5f);
            gate.rectTransform.anchoredPosition = new Vector2(0, 90);
            var title = SoulUi.Text(root, "영혼을 흡수하는 용병단", 60, SoulUi.Accent, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -90), new Vector2(0, -20));
            var bar = SoulUi.Framed("Loading", root, new Color(.08f, .085f, .14f), SoulUi.PanelBorder, 2);
            SoulUi.Place(bar, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-364, 86), new Vector2(364, 108));
            SoulUi.Vertical(bar.gameObject, 0, 4);
            fill = SoulUi.Bar(bar, SoulUi.Accent, 14);
            SoulUi.SetRatio(fill, 0);
        }

        IEnumerator Start()
        {
            float started = Time.realtimeSinceStartup;
            yield return null; // the splash on screen first
            Step(.1f, () => { var _ = UserDataManager.Instance; });           // save sections
            yield return null;
            Step(.25f, () => { var _ = LocalizationManager.Instance; });      // language table
            yield return null;
            Step(.4f, () => { var _ = SoulIconSet.Current; var __ = SpriteManager.Instance; });
            yield return null;
            Step(.55f, () =>
            {
                // the saved company (the title's 이어하기): read now, its faces drawing in the background
                SoulTitleView.Preloaded = Data != null && SoulSave.HasSave ? SoulSave.Load(Data) : null;
                if (SoulTitleView.Preloaded != null) foreach (var hero in SoulTitleView.Preloaded.Roster) SoulPortraits.For(hero);
            });
            yield return null;
            var loading = SceneManager.LoadSceneAsync(Data != null ? Data.TitleScene : "SoulTitle");
            loading.allowSceneActivation = false;
            while (loading.progress < .9f || Time.realtimeSinceStartup - started < MinSeconds || shown < .99f)
            {
                target = Mathf.Max(target, .55f + .45f * Mathf.Clamp01(loading.progress / .9f));
                yield return null;
            }
            loading.allowSceneActivation = true;
        }

        void Step(float reached, System.Action load)
        {
            try { load(); }
            catch (System.Exception e) { Debug.LogWarning("[Splash] " + e.Message); }
            target = Mathf.Max(target, reached);
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.2f);
            if (fill != null) SoulUi.SetRatio(fill, shown);
        }
    }
}
