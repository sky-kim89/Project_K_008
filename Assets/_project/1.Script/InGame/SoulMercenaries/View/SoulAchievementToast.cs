using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // An achievement just reached (SoulHall.Unlocked): a card slides in at the top right over everything, holds and
    // slides out; several in a row come one after another. Tapping it sends it off early (업적 are looked at from the title).
    public sealed class SoulAchievementToast : MonoBehaviour
    {
        const float Width = 560, Height = 112, SlideTime = .28f, HoldTime = 2.8f, Margin = 24, Top = 112;
        static Canvas canvas;
        static SoulAchievementToast current;
        static readonly Queue<SoulAchievement> waiting = new Queue<SoulAchievement>();

        RectTransform card;
        float age;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SoulHall.Unlocked -= Show;
            SoulHall.Unlocked += Show;
        }

        public static void Show(SoulAchievement achievement)
        {
            if (achievement == null) return;
            waiting.Enqueue(achievement);
            if (current == null) Next();
        }

        static void Next()
        {
            if (waiting.Count == 0) return;
            if (canvas == null)
            {
                canvas = SoulUi.OverlayCanvas("SoulAchievementCanvas", 410);
                DontDestroyOnLoad(canvas.gameObject);
            }
            var root = SoulUi.Rect("Achievement", canvas.transform);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one;
            root.sizeDelta = new Vector2(Width, Height);
            root.anchoredPosition = new Vector2(-Margin, -Top);
            current = root.gameObject.AddComponent<SoulAchievementToast>();
            current.Build(root, waiting.Dequeue());
            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
        }

        void Build(RectTransform root, SoulAchievement achievement)
        {
            card = SoulUi.Framed("Card", root, SoulUi.HeaderBg, SoulUi.Accent, 3);
            SoulUi.Stretch(card);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => age = Mathf.Max(age, SlideTime + HoldTime)); // tapped: it leaves
            var medal = SoulUi.Framed("Medal", card, SoulUi.Inset, SoulUi.Accent, 2);
            SoulUi.Place(medal, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -40), new Vector2(94, 40));
            var icon = SoulUi.Icon(medal, SoulIconSet.Ui(achievement.Icon) ?? SoulIconSet.Ui("trophy"), 60);
            SoulUi.Stretch(icon.rectTransform, 10);
            var head = SoulUi.Text(card, "업적 달성", 20, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
            head.fontSize = 20;
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(110, 18), new Vector2(-16, -8));
            var name = SoulUi.Text(card, $"<b>{achievement.Name}</b>  <size=70%><color=#{SoulUi.Hex(SoulUi.SubText)}>{achievement.About}</color></size>", 30, Color.white, TextAlignmentOptions.TopLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(110, 6), new Vector2(-16, 16));
            card.anchoredPosition = new Vector2(Width + Margin * 2, 0);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float total = SlideTime * 2 + HoldTime;
            float slide = age < SlideTime ? 1 - age / SlideTime : age > total - SlideTime ? (age - (total - SlideTime)) / SlideTime : 0;
            slide = Mathf.Clamp01(slide);
            card.anchoredPosition = new Vector2((Width + Margin * 2) * slide * slide, 0);
            if (age < total) return;
            current = null;
            Destroy(gameObject);
            Next();
        }
    }
}
