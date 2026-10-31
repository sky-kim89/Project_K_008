using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A new company's difficulty: 보통 · 어려움 · 최상 (the title's 새 게임, the village's 새로 시작). Harder means bigger,
    // stronger waves; only 최상 lets the dungeon kill for good. A click outside closes it.
    public static class SoulDifficultyPicker
    {
        static readonly SoulDifficulty[] Choices = { SoulDifficulty.Normal, SoulDifficulty.Hard, SoulDifficulty.Extreme };

        static string Note(SoulDifficulty difficulty)
            => difficulty == SoulDifficulty.Extreme ? "웨이브 강화 · 영구 사망" : difficulty == SoulDifficulty.Hard ? "웨이브 강화" : "";

        public static void Show(Transform root, Action<SoulDifficulty> pick)
        {
            var shade = SoulUi.Panel("DifficultyPicker", root, new Color(0, 0, 0, .7f));
            SoulUi.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            shade.gameObject.AddComponent<Button>().onClick.AddListener(() => UnityEngine.Object.Destroy(shade.gameObject));
            var window = SoulUi.Framed("Window", shade.transform, SoulUi.PanelBg, SoulUi.Accent, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(1200, 440);
            window.GetComponent<Image>().raycastTarget = true;
            var head = SoulUi.Text(window, "난이도", 30, SoulUi.Accent, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -64), new Vector2(0, -14));
            for (int i = 0; i < Choices.Length; i++)
            {
                var difficulty = Choices[i];
                string note = Note(difficulty);
                string label = SoulCampaign.DifficultyName(difficulty) + (note.Length > 0 ? $"\n<size=28>{note}</size>" : "");
                var button = SoulUi.Button(window, label, difficulty == SoulDifficulty.Extreme ? SoulUi.Bad : SoulUi.TabInactive, () =>
                {
                    UnityEngine.Object.Destroy(shade.gameObject);
                    pick(difficulty);
                }, 24);
                float from = i / 3f, to = (i + 1) / 3f;
                SoulUi.Place((RectTransform)button.transform, new Vector2(from, 0), new Vector2(to, 0), new Vector2(i == 0 ? 24 : 8, 40), new Vector2(i == 2 ? -24 : -8, 290));
            }
        }
    }
}
