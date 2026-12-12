using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace SoulMercenaries
{
    // Going to a heavy scene (a new company, 이어하기, the village and the dungeon): a cover goes up and is drawn first —
    // the title backdrop, progress and a tip — then `prepare` runs behind it, the scene loads in the background, and the cover fades off
    // the new scene. It lives through the scene change on its own overlay canvas above everything (sorting 300).
    // Village ↔ dungeon: the village is not thrown away but parked (hidden, still loaded) while the dungeon is loaded beside
    // it — back there it only shows again. After the first time such a change gets a short dark fade instead of the full cover.
    public sealed class SoulLoading : MonoBehaviour
    {
        const float FadeTime = .25f, SettleMax = 1.5f, QuickIn = .12f, QuickOut = .18f;
        const int SweepEvery = 5; // assets left behind by the dungeons swept now and then (a full scene load used to do it each time)
        static SoulLoading running;
        static int lastTip = -1;
        static Scene parked;
        static readonly List<GameObject> parkedRoots = new List<GameObject>();
        static readonly HashSet<string> seen = new HashSet<string>();
        static int besideLoads;

        // One of these under the bar, never the same twice running.
        internal static readonly string[] Tips = // (also slid along the village's tip strip: SoulTipTicker)
        {
            "하루가 지나면 던전 지형이 바뀝니다.",
            "자정이 되면 던전에 있던 파티는 모두 밖으로 나옵니다.",
            "같은 날 내려간 파티들은 같은 던전을 탐험합니다.",
            "파티는 출정하고 6시간 뒤, 늦어도 자정에는 마을로 돌아옵니다.",
            "야영 도구로 야영하면 피로가 풀리고 부상이 회복됩니다.",
            "마을에 머무는 용병은 한 시간마다 부상이 하나씩 낫습니다.",
            "성당에서 치료하면 부상이 더 빨리 낫습니다.",
            "컨디션은 마을에서 쉬는 동안 돌아옵니다.",
            "피로가 쌓이면 피곤, 지침, 탈진 순으로 능력치가 떨어집니다.",
            "파티 설정에서 회복 포션을 마실 HP와 야영할 때를 정할 수 있습니다.",
            "영혼석에 담은 영혼은 파티가 전멸해도 사라지지 않습니다.",
            "같은 영혼을 다시 흡수하면 그 영혼의 레벨이 오릅니다.",
            "공격 범위 안에 서 있으면 맞습니다. 범위 밖으로 벗어나는 것이 가장 좋은 방어입니다.",
            "떨어진 장비는 눌러서 주울 수 있습니다.",
            "탈출을 명령하면 파티가 출구까지 걸어서 빠져나옵니다.",
            "층을 돌파하면 그 층의 웨이브가 열립니다.",
            "길드 레벨이 오르면 건물을 더 높은 레벨로 강화할 수 있습니다.",
            "깃발대에 세운 깃발의 효과는 원정 중인 파티까지 모든 용병에게 적용됩니다.",
            "웨이브에서 탈출하면 살아남은 용병 모두 부상을 하나 입습니다.",
            "이동 속도가 느린 파티원이 있으면 던전 탐험이 느려질 수 있습니다.",
        };

        static string NextTip()
        {
            int pick = UnityEngine.Random.Range(0, Tips.Length - 1);
            if (pick >= lastTip && lastTip >= 0) pick++; // (skips the last one)
            lastTip = pick;
            return Tips[pick];
        }

        RectTransform fill;
        TMP_Text status, progress;
        CanvasGroup group;
        float shown, target;

        public static bool Busy => running != null;

        static bool Parked => parked.IsValid() && parked.isLoaded;

        // `keep`: the scene on screen (the village) is parked, not unloaded, and `scene` (the dungeon) loads beside it.
        // Back to the parked scene: it only shows again. The dungeon again while the village is parked (another party,
        // the next floor): reloaded beside it. Anything else: a plain scene load (a parked village goes with it).
        public static void Go(string scene, Action prepare = null, bool keep = false)
        {
            if (running != null) return;
            bool back = Parked && parked.name == scene;
            bool beside = !back && (keep || Parked && SceneManager.GetActiveScene().name == scene);
            bool quick = back || beside && seen.Contains(scene);
            var canvas = SoulUi.OverlayCanvas("Loading", 300);
            DontDestroyOnLoad(canvas.gameObject);
            running = canvas.gameObject.AddComponent<SoulLoading>();
            running.Build((RectTransform)canvas.transform, quick);
            running.StartCoroutine(quick ? running.Quick(scene, prepare, beside, keep) : running.Run(scene, prepare, beside, keep));
        }

        // Under every scene from the first frame on: a camera that only clears to black (untagged, so Camera.main never
        // finds it; it draws nothing of the scenes), for the frames no other camera is on — the village parked before
        // the dungeon's camera is up, a scene swapped, a camera off.
        // ⚠ Only while no other camera is on (BackdropSwitch): beside the scene's own camera (URP 2D) the editor's Game
        //   view stopped showing new frames — the title stayed the camera's plain colour, the dungeon froze on its first
        //   frame, until something forced a repaint (selecting the Main Camera).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Backdrop()
        {
            var blank = new GameObject("BlackBackdrop").AddComponent<Camera>();
            DontDestroyOnLoad(blank.gameObject);
            blank.clearFlags = CameraClearFlags.SolidColor;
            blank.backgroundColor = Color.black;
            blank.cullingMask = 0;
            blank.depth = -100;
            blank.useOcclusionCulling = false;
            blank.enabled = false;
            blank.gameObject.AddComponent<BackdropSwitch>().Blank = blank;
        }

        // On only in the frames no other camera is on at all (checked late every frame, before anything is drawn) —
        // never beside another one, the dungeon's either (what it leaves outside its map area sits under the HUD bars).
        sealed class BackdropSwitch : MonoBehaviour
        {
            public Camera Blank;

            void LateUpdate()
            {
                bool alone = Camera.allCamerasCount - (Blank.enabled ? 1 : 0) <= 0; // (allCameras: the enabled ones)
                if (Blank.enabled != alone) Blank.enabled = alone;
            }
        }

        void Build(RectTransform root, bool quick)
        {
            group = gameObject.AddComponent<CanvasGroup>();
            if (!quick)
            {
                fill = BuildView(root.GetComponent<Canvas>(), NextTip(), out status, out progress);
                return;
            }
            SoulUi.Stretch(SoulUi.Panel("Shade", root, Color.black).rectTransform); // (also keeps taps off the scene going)
            group.alpha = 0;
        }

        internal static RectTransform BuildView(Canvas canvas, string tip, out TMP_Text status, out TMP_Text progress)
        {
            var root = SoulTitleView.BuildFront(canvas, true);
            var window = SoulUi.Framed("LoadingPanel", root, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.pivot = new Vector2(.5f, 1);
            window.anchoredPosition = new Vector2(0, 100);
            window.sizeDelta = new Vector2(800, tip != null ? 300 : 164);
            status = SoulUi.Text(window, "게임을 준비하고 있습니다", 26, Color.white, name: "Status");
            SoulUi.FitLine(status, 24);
            SoulUi.Place(status.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(28, -82), new Vector2(-136, -24));
            progress = SoulUi.Text(window, "0%", 24, SoulUi.SubText, TextAlignmentOptions.MidlineRight, "Progress");
            SoulUi.Place(progress.rectTransform, new Vector2(1, 1), Vector2.one, new Vector2(-124, -82), new Vector2(-28, -24));
            var bar = SoulUi.Framed("ProgressBar", window, SoulUi.Inset, SoulUi.PanelBorder, 2);
            SoulUi.Place(bar, new Vector2(0, 1), Vector2.one, new Vector2(28, -120), new Vector2(-28, -96));
            var fill = SoulUi.Bar(bar, SoulUi.TabActive, 16);
            SoulUi.Stretch((RectTransform)fill.parent, 4);
            SoulUi.SetRatio(fill, 0);
            if (tip != null)
            {
                var label = SoulUi.Text(window, "도움말", 20, SoulUi.SectionLbl);
                SoulUi.Place(label.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(28, -176), new Vector2(-28, -138));
                var text = SoulUi.Text(window, tip, 22, SoulUi.SubText, TextAlignmentOptions.TopLeft, "Tip");
                SoulUi.Place(text.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(28, -276), new Vector2(-28, -184));
            }
            return fill;
        }

        IEnumerator Run(string scene, Action prepare, bool beside, bool keep)
        {
            target = .1f;
            yield return null; // the cover on screen before anything heavy
            try { prepare?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            target = .3f;
            status.text = "새로운 장소를 불러오고 있습니다";
            yield return null;
            yield return Switch(scene, beside, keep, done => target = Mathf.Max(target, .3f + .65f * Mathf.Clamp01(done)));
            target = 1;
            status.text = "모험을 준비하고 있습니다";
            while (shown < 1f) yield return null;
            yield return Settle();
            status.text = "준비 완료";
            yield return Fade(FadeTime);
        }

        // Again (or back to the parked village): a dark veil, the change behind it, the veil off.
        IEnumerator Quick(string scene, Action prepare, bool beside, bool keep)
        {
            for (float t = 0; t < QuickIn; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / QuickIn;
                yield return null;
            }
            group.alpha = 1;
            yield return null; // drawn dark before anything heavy
            try { prepare?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            yield return Switch(scene, beside, keep, null);
            yield return Settle();
            yield return Fade(QuickOut);
        }

        // The new scene's first frame (its views built) under the cover, and its heavy first frames (a field of monsters
        // coming into view): off only once frames run smooth again.
        static IEnumerator Settle()
        {
            yield return null;
            int smooth = 0;
            for (float waited = 0; waited < SettleMax && smooth < 3; waited += Time.unscaledDeltaTime)
            {
                smooth = Time.unscaledDeltaTime < .05f ? smooth + 1 : 0;
                yield return null;
            }
        }

        IEnumerator Fade(float time)
        {
            for (float t = 0; t < time; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - t / time;
                yield return null;
            }
            running = null;
            Destroy(gameObject);
        }

        static IEnumerator Switch(string scene, bool beside, bool keep, Action<float> progress)
        {
            var from = SceneManager.GetActiveScene();
            if (Parked && parked.name == scene)
            {
                if (from != parked) yield return Unload(from);
                Unpark();
                yield break;
            }
            if (!beside)
            {
                parked = default;
                parkedRoots.Clear();
                ReleaseLooks(); // (a full scene load sweeps unused assets by itself: let the old looks go with it)
                var single = SceneManager.LoadSceneAsync(scene);
                while (!single.isDone)
                {
                    progress?.Invoke(single.progress / .9f);
                    yield return null;
                }
                seen.Add(scene);
                yield break;
            }
            if (keep) Park(from);
            else yield return Unload(from); // the dungeon once more, the village still parked
            if (++besideLoads % SweepEvery == 0)
            {
                ReleaseLooks();
                yield return Resources.UnloadUnusedAssets();
            }
            // the new scene active before its Start runs (sceneLoaded comes between Awake and Start), so what its views
            // make at run time lands in it and leaves with it — not in the parked village
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> activate = (loaded, mode) => { if (loaded.name == scene) SceneManager.SetActiveScene(loaded); };
            SceneManager.sceneLoaded += activate;
            var loading = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            while (!loading.isDone)
            {
                progress?.Invoke(loading.progress / .9f);
                yield return null;
            }
            SceneManager.sceneLoaded -= activate;
            seen.Add(scene);
        }

        // The characters' merged sheets (CharacterBuilder's shared cache: up to 48 of 576×928, ~2 MB each) were held for
        // good — looks long gone (gear changed, a floor's people left behind) kept ~100 MB once it filled. Let go here,
        // right before a sweep: a sheet some unit still wears stays (that unit holds it), the rest is freed; the instance
        // keys go with the cache (UnitAppearanceBridge: a stale key would skip a rebuild and point at a freed sheet).
        static void ReleaseLooks()
        {
            global::Assets.PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts.CharacterBuilder.ClearSharedCache();
            UnitAppearanceBridge.InvalidateAll();
        }

        static IEnumerator Unload(Scene scene)
        {
            var unloading = SceneManager.UnloadSceneAsync(scene);
            while (unloading != null && !unloading.isDone) yield return null;
        }

        // Hidden, still loaded: the scene's own view, its camera and event system (shared overlays such as the tooltip
        // stay on, and the DontDestroyOnLoad managers are not in it).
        static void Park(Scene scene)
        {
            parked = scene;
            parkedRoots.Clear();
            foreach (var root in scene.GetRootGameObjects())
                if (root.activeSelf && (root.GetComponent<SoulVillageView>() != null || root.GetComponent<Camera>() != null || root.GetComponent<EventSystem>() != null))
                {
                    root.SetActive(false);
                    parkedRoots.Add(root);
                }
        }

        static void Unpark()
        {
            SceneManager.SetActiveScene(parked);
            foreach (var root in parkedRoots) if (root != null) root.SetActive(true);
            parkedRoots.Clear();
            parked = default;
        }

        void Update()
        {
            if (fill == null) return; // (the quick veil has no bar)
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); // a long frame (a scene waking) does not jump the bar
            shown = Mathf.MoveTowards(shown, target, dt * 2.5f);
            SoulUi.SetRatio(fill, shown);
            progress.SetText("{0}%", Mathf.FloorToInt(shown * 100));
        }
    }
}
