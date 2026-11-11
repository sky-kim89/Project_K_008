using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The title (after the splash, SoulSplashView): 이어하기 with the saved company, 새 게임 with a difficulty
    // (SoulDifficultyPicker — a saved company is wiped first, after a confirm), 설정, 종료.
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
            Build();
        }

        void Start() => AudioManager.Instance?.PlayBgm(BgmKey.Lobby);

        void Build()
        {
            var canvas = SoulUi.OverlayCanvas("Title", 10, transform);
            root = SoulUi.SafeRoot(canvas);
            SoulUi.Stretch(SoulUi.Panel("Backdrop", root, new Color(.035f, .04f, .07f)).rectTransform);
            var gate = SoulUi.Icon(root, SoulSprites.Object(SoulObjectKind.Escape), 180, "Gate");
            gate.rectTransform.anchorMin = gate.rectTransform.anchorMax = new Vector2(.5f, .5f);
            gate.rectTransform.anchoredPosition = new Vector2(0, 300);
            var title = SoulUi.Text(root, "영혼을 흡수하는 용병단", 76, SoulUi.Accent, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, 110), new Vector2(0, 200));

            var menu = SoulUi.Rect("Menu", root); // under the title
            SoulUi.Place(menu, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-300, -400), new Vector2(300, 60));
            SoulUi.Vertical(menu.gameObject, 14);

            var saved = Saved;
            if (saved != null)
            {
                string note = $"{SoulClock.Day(saved.Clock)}일차 · {SoulCampaign.DifficultyName(saved.Difficulty)}";
                if (!string.IsNullOrEmpty(saved.GuildName)) note = $"{saved.GuildName} · {note}";
                Item(menu, $"이어하기\n<size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>{note}</color></size>", new Color(.2f, .5f, .28f), Continue, 84);
            }
            Item(menu, "새 게임", SoulUi.TabActive, NewGame, 64);
            Item(menu, "설정", SoulUi.TabInactive, () => PopupManager.Instance?.Open(PopupType.Settings), 64);
            Item(menu, "종료", SoulUi.TabInactive, Quit, 64);
        }

        static void Item(Transform menu, string label, Color color, UnityEngine.Events.UnityAction click, float height)
        {
            var button = SoulUi.Button(menu, label, color, click, 26);
            SoulUi.Layout(button.gameObject, -1, height);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.textWrappingMode = TextWrappingModes.Normal;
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
                ConfirmPopup.Ask("new_game", "저장된 용병단이 삭제됩니다.\n새로 시작하시겠습니까?", () => SoulDifficultyPicker.Show(root, difficulty => StartNew(Data, difficulty)));
            else SoulDifficultyPicker.Show(root, difficulty => StartNew(Data, difficulty));
        }

        // A new company at `difficulty` (the old save wiped), into the village at its 창단 table (SoulFoundingPanel) — made
        // behind the loading cover.
        public static void StartNew(SoulVillageData data, SoulDifficulty difficulty) => SoulLoading.Go(data.VillageScene, () =>
        {
            SoulSave.Delete();
            Preloaded = null;
            SoulCampaign.Current = new SoulCampaign(data, System.Environment.TickCount & int.MaxValue, SoulSave.Wallet, founding: true) { Difficulty = difficulty };
            SoulSave.Save(SoulCampaign.Current, true);
        });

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
