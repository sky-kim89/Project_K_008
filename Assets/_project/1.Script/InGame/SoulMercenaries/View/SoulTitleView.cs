using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The title (after the splash, SoulSplashView): 이어하기 with the saved company, 새 게임 with a difficulty
    // (SoulDifficultyPicker — a saved company is wiped first, after a confirm), 도감 and 업적 (what the game has and what
    // every company did, outside any one game), 설정, 종료.
    public sealed class SoulTitleView : MonoBehaviour
    {
        public SoulVillageData Data;
        // The saved company, read while the splash was up (null: none, or read it now).
        public static SoulCampaign Preloaded;

        RectTransform root;

        SoulCampaign Saved => Preloaded != null && Preloaded.Data == Data ? Preloaded : SoulSave.HasSave ? Preloaded = SoulSave.Load(Data) : null;

        void Awake()
        {
            SoulExpeditionRunner.Ensure();
            SoulCampaign.Current = null; // nothing runs on the title
            SoulCodexPopup.Source = Data; // 도감 reads the game's data without a company
            Build();
        }

        void Start() => AudioManager.Instance?.PlayBgm(BgmKey.Title);

        void Build()
        {
            var canvas = SoulUi.OverlayCanvas("Title", 10, transform);
            root = BuildFront(canvas);

            var saved = Saved;
            var frame = SoulUi.Framed("MenuPanel", root, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
            frame.anchorMin = frame.anchorMax = new Vector2(.5f, .5f);
            frame.pivot = new Vector2(.5f, 1);
            frame.anchoredPosition = new Vector2(0, 100);
            frame.sizeDelta = new Vector2(560, saved != null ? 454 : 312);
            var menu = SoulUi.Rect("Menu", frame);
            SoulUi.Stretch(menu, 24);
            SoulUi.Vertical(menu.gameObject, 12);
            if (saved != null)
            {
                string note = $"{SoulClock.Day(saved.Clock)}일차 · {SoulCampaign.DifficultyName(saved.Difficulty)}";
                if (!string.IsNullOrEmpty(saved.GuildName)) note = $"{saved.GuildName} · {note}";
                var info = SoulUi.Text(menu, note, 20, SoulUi.SubText, TextAlignmentOptions.Center, "SaveInfo");
                info.richText = false;
                SoulUi.FitLine(info, 22);
                info.overflowMode = TextOverflowModes.Ellipsis;
                SoulUi.Layout(info.gameObject, -1, 38);
                Item(menu, "이어하기", SoulUi.Confirm, Continue, SoulUi.TouchSize);
            }
            Item(menu, "새 게임", saved != null ? SoulUi.TabInactive : SoulUi.TabActive, NewGame, SoulUi.TouchSize);
            var records = SoulUi.Row(menu, SoulUi.TouchSize, 12);
            Item(records, "도감", SoulUi.TabInactive, () => SoulCodexPopup.Open(), SoulUi.TouchSize);
            Item(records, "업적", SoulUi.TabInactive, () => SoulHallPopup.Open(), SoulUi.TouchSize);
            var utility = SoulUi.Row(menu, SoulUi.TouchSize, 12);
            Item(utility, "설정", SoulUi.TabInactive, () => PopupManager.Instance?.Open(PopupType.Settings), SoulUi.TouchSize);
            Item(utility, "종료", SoulUi.TabInactive, Quit, SoulUi.TouchSize);
        }

        // The title, splash and loading cover share the same backdrop and heading placement.
        internal static RectTransform BuildFront(Canvas canvas, bool blockInput = false)
        {
            var backdrop = SoulUi.Panel("Backdrop", canvas.transform, Color.white);
            backdrop.sprite = Resources.Load<Sprite>("SoulTitleBackground");
            backdrop.raycastTarget = blockInput;
            SoulUi.Stretch(backdrop.rectTransform);
            var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = backdrop.sprite.rect.width / backdrop.sprite.rect.height;
            var area = SoulUi.SafeRoot(canvas);
            var title = SoulUi.Panel("TitleLogo", area, Color.white);
            title.preserveAspect = true;
            title.raycastTarget = false;
            SoulUi.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-450, 140), new Vector2(450, 500));
            title.gameObject.AddComponent<SoulTitleLogo>();
            SoulTitleAmbience.Build(backdrop.rectTransform, title.rectTransform);
            return area;
        }

        static void Item(Transform menu, string label, Color color, UnityEngine.Events.UnityAction click, float height)
        {
            var button = SoulUi.Button(menu, label, color, click, 26);
            SoulUi.Layout(button.gameObject, -1, height, 1);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) SoulUi.FitLine(text, 24);
        }

        void Continue()
        {
            var saved = Saved;
            if (saved == null || SoulLoading.Busy) return;
            SoulCampaign.Current = saved;
            Preloaded = null;
            SoulLoading.Go(Data.VillageScene);
        }

        void NewGame()
        {
            if (SoulSave.HasSave)
                ConfirmPopup.Ask("new_game", "저장된 용병단이 삭제됩니다.\n새로 시작하시겠습니까?", AskTutorial);
            else AskTutorial();
        }

        // While the tutorial has not been played (or turned down): yes = every tour from the start (창단 → the first
        // dungeon → quests → guild), no = every tour marked seen and an ordinary game. Then the difficulty.
        void AskTutorial()
        {
            var tutorial = UserDataManager.Instance?.Get<TutorialData>();
            if (tutorial == null || !TutorialPending(tutorial)) { PickDifficulty(false); return; }
            ConfirmPopup.AskChoice("튜토리얼을 진행하시겠습니까?\n처음 하신다면 진행을 권장합니다.", () =>
            {
                tutorial.ResetAll();
                UserDataManager.Instance.RequestSave();
                PickDifficulty(true);
            }, () =>
            {
                tutorial.CompleteAllForced();
                UserDataManager.Instance.RequestSave();
                PickDifficulty(false);
            });
        }

        static bool TutorialPending(TutorialData tutorial)
        {
            foreach (TutorialId id in System.Enum.GetValues(typeof(TutorialId)))
                if (id.IsForced() && !tutorial.IsCompleted(id)) return true;
            return false;
        }

        void PickDifficulty(bool tutorial) => SoulDifficultyPicker.Show(root, Data, difficulty => StartNew(Data, difficulty, tutorial));

        // A new company at `difficulty` (the old save wiped), into the village at its 창단 table (SoulFoundingPanel) — made
        // behind the loading cover.
        public static void StartNew(SoulVillageData data, SoulDifficulty difficulty, bool tutorial = false) => SoulLoading.Go(data.VillageScene, () =>
        {
            SoulSave.Delete();
            Preloaded = null;
            SoulCampaign.Current = new SoulCampaign(data, System.Environment.TickCount & int.MaxValue, SoulSave.Wallet, founding: true, jobBundles: SoulLegacy.Bundles, tutorial: tutorial) { Difficulty = difficulty };
            SoulSave.Save(SoulCampaign.Current, true);
        });

        // 새로 시작 (설정): the company wiped, back to the title (a new one is made there, 새 게임).
        public static void StartOver()
        {
            var data = SoulCampaign.Current != null ? SoulCampaign.Current.Data : null;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            SoulSave.Delete();
            UserDataManager.Instance?.SaveAll();
            Preloaded = null;
            SoulCampaign.Current = null;
            SceneManager.LoadScene(data != null ? data.TitleScene : "SoulTitle");
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
