using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        TMP_Text status, progress;
        float shown, target;

        void Awake()
        {
            SoulExpeditionRunner.Ensure();
            Build();
        }

        void Build()
        {
            var canvas = SoulUi.OverlayCanvas("Splash", 10, transform);
            fill = SoulLoading.BuildView(canvas, null, out status, out progress);
        }

        IEnumerator Start()
        {
            float started = Time.realtimeSinceStartup;
            yield return null; // the splash on screen first
            Step(.1f, "기록을 확인하고 있습니다", () => { var _ = UserDataManager.Instance; });
            yield return null;
            Step(.25f, "게임을 준비하고 있습니다", () => { var _ = LocalizationManager.Instance; });
            yield return null;
            Step(.4f, "게임을 준비하고 있습니다", () => { var _ = SoulIconSet.Current; var __ = SpriteManager.Instance; });
            yield return null;
            Step(.55f, "용병단을 확인하고 있습니다", () =>
            {
                // the saved company (the title's 이어하기): read now, its faces drawing in the background
                SoulTitleView.Preloaded = Data != null && SoulSave.HasSave ? SoulSave.Load(Data) : null;
                if (SoulTitleView.Preloaded != null) foreach (var hero in SoulTitleView.Preloaded.Roster) SoulPortraits.For(hero);
            });
            yield return null;
            status.text = "시작 화면을 준비하고 있습니다";
            var loading = SceneManager.LoadSceneAsync(Data != null ? Data.TitleScene : "SoulTitle");
            loading.allowSceneActivation = false;
            while (loading.progress < .9f || Time.realtimeSinceStartup - started < MinSeconds || shown < 1f)
            {
                target = Mathf.Max(target, .55f + .45f * Mathf.Clamp01(loading.progress / .9f));
                yield return null;
            }
            status.text = "준비 완료";
            yield return null;
            loading.allowSceneActivation = true;
        }

        void Step(float reached, string message, System.Action load)
        {
            status.text = message;
            try { load(); }
            catch (System.Exception e) { Debug.LogWarning("[Splash] " + e.Message); }
            target = Mathf.Max(target, reached);
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.2f);
            if (fill != null)
            {
                SoulUi.SetRatio(fill, shown);
                progress.SetText("{0}%", Mathf.FloorToInt(shown * 100));
            }
        }
    }
}
