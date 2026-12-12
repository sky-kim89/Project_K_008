using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A new company's difficulty: 보통 · 어려움 · 최상 (the title's 새 게임). Harder means more floors and bigger, stronger
    // waves; only 최상 lets the dungeon kill for good. Pictures first (user 2026-12-04: the plain cards read empty): each
    // card shows its deepest floor's ground and guardian, skulls for how hard it is, icon chips for floors / waves / death.
    // Nothing about clearing (what a win opens lives in the 도감's job list). A click outside closes it.
    public static class SoulDifficultyPicker
    {
        static readonly SoulDifficulty[] Choices = { SoulDifficulty.Normal, SoulDifficulty.Hard, SoulDifficulty.Extreme };
        const float WindowWidth = 1500, WindowHeight = 780, Edge = 24, Gap = 8, Pad = 16, BannerHeight = 300;

        static Color Tint(SoulDifficulty difficulty)
            => difficulty == SoulDifficulty.Extreme ? SoulUi.Bad : difficulty == SoulDifficulty.Hard ? new Color(.98f, .62f, .25f) : SoulUi.Good;

        // The picker on screen (the tutorial walks it: SoulDifficultyTour), and the moment it shows.
        static Image current;
        public static bool Visible => current != null && current.gameObject.activeInHierarchy;
        public static event Action Opened;

        public static void Show(Transform root, SoulVillageData data, Action<SoulDifficulty> pick)
        {
            var shade = SoulUi.Panel("DifficultyPicker", root, new Color(0, 0, 0, .7f));
            current = shade;
            SoulUi.Stretch(shade.rectTransform);
            shade.raycastTarget = false;
            void Close() { SoulTooltip.Hide(); UnityEngine.Object.Destroy(shade.gameObject); }
            // The dismiss target is a sibling of the window, so clicks inside cannot bubble up to it.
            var dismiss = SoulUi.Panel("Dismiss", shade.transform, Color.clear);
            SoulUi.Stretch(dismiss.rectTransform);
            dismiss.raycastTarget = true;
            SoulUi.Clickable(dismiss.gameObject, true).onClick.AddListener(Close);
            var window = SoulUi.Framed("Window", shade.transform, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(WindowWidth, WindowHeight);
            window.GetComponent<Image>().raycastTarget = true;
            var header = SoulUi.Panel("Header", window, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(2, -98), new Vector2(-2, -2));
            var head = SoulUi.Text(header, "난이도 선택", 32, Color.white);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-184, 0));
            var close = SoulUi.Button(header, "닫기", SoulUi.TabInactive, Close, 24);
            SoulUi.Place((RectTransform)close.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-160, -40), new Vector2(-16, 40));
            for (int i = 0; i < Choices.Length; i++)
            {
                var difficulty = Choices[i];
                float from = i / 3f, to = (i + 1) / 3f;
                bool open = SoulLegacy.DifficultyOpen(difficulty);
                var card = SoulUi.Framed("Choice", window, SoulUi.Inset, open ? Color.Lerp(SoulUi.PanelBorder, Tint(difficulty), .55f) : SoulUi.PanelBorder, 2);
                SoulUi.Place(card, new Vector2(from, 0), new Vector2(to, 1), new Vector2(i == 0 ? Edge : Gap, Edge), new Vector2(i == 2 ? -Edge : -Gap, -98 - 20));
                Card(card, difficulty, open, data, () => { Close(); pick(difficulty); });
                SoulTutorialTargets.Mark("difficulty.card." + i, card);
            }
            Opened?.Invoke();
        }

        static void Card(RectTransform card, SoulDifficulty difficulty, bool open, SoulVillageData data, Action start)
        {
            int floors = SoulCampaign.FloorsOf(difficulty);
            var roster = data != null && data.Dungeon != null ? data.Dungeon.Roster(floors) : null;
            Banner(card, difficulty, open, floors, roster);

            if (!open) return; // locked: the banner's one big padlock — no chips, no button

            Chips(card, difficulty, floors);
            var button = SoulUi.Button(card, "시작", difficulty == SoulDifficulty.Extreme ? SoulUi.Bad : SoulUi.TabActive, () => start(), 24);
            SoulTutorialTargets.Mark("difficulty.start." + (int)difficulty, button);
            SoulUi.Place((RectTransform)button.transform, Vector2.zero, Vector2.right, new Vector2(Pad, Pad), new Vector2(-Pad, Pad + 80));
        }

        // floors · waves · what falling costs · how fast bosses fight (two a row: four fill the grid)
        static void Chips(RectTransform card, SoulDifficulty difficulty, int floors)
        {
            float width = (WindowWidth - 2 * Edge - 4 * Gap) / 3f - 2 * Pad;
            var chips = SoulUi.Rect("Chips", card);
            SoulUi.Place(chips, new Vector2(0, 1), Vector2.one, new Vector2(Pad, -BannerHeight - 144), new Vector2(-Pad, -BannerHeight - 22));
            var grid = SoulUi.Grid(chips.gameObject, new Vector2((width - 8) / 2f, 57), new Vector2(8, 8));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            Color value = Color.white;
            var floorChip = SoulKit.IconValue(chips, SoulIconSet.Ui("map"), $"{floors}층", value, 57);
            SoulTooltip.Attach(floorChip, SoulIconSet.Ui("map"), $"던전 {floors}층", () => new List<SoulLine>());
            var waveChip = SoulKit.IconValue(chips, SoulIconSet.Ui("exit"), $"웨이브 {floors}", value, 57);
            SoulTooltip.Attach(waveChip, SoulIconSet.Ui("exit"), $"웨이브 {floors}회", () => WaveLines(difficulty));
            bool final = difficulty == SoulDifficulty.Extreme;
            var deathIcon = final ? SoulIconSet.Ui("kills") : SoulIconSet.Status(SoulStatus.Bleed);
            var deathChip = SoulKit.IconValue(chips, deathIcon, final ? "영구 사망" : $"부상 {SoulCampaign.FallenWounds}", final ? SoulUi.Bad : value, 57);
            SoulTooltip.Attach(deathChip, deathIcon, final ? "영구 사망" : "쓰러지면 부상", () => new List<SoulLine>
            {
                new SoulLine(null, final ? "던전에서 쓰러진 용병은 돌아오지 않습니다" : $"던전에서 쓰러진 용병은 부상 {SoulCampaign.FallenWounds}로 마을에 돌아옵니다"),
            });
            // 보스 템포 (SoulCombat.BossTempoFor): every boss, in the dungeon and in the waves — in words, not numbers
            var bossIcon = SoulIconSet.Stat(StatType.ActionSpeed);
            var bossChip = SoulKit.IconValue(chips, bossIcon, BossPace(difficulty), value, 57);
            SoulTooltip.Attach(bossChip, bossIcon, "보스 속도", () => new List<SoulLine>
            {
                new SoulLine(null, difficulty == SoulDifficulty.Extreme ? "던전과 웨이브의 보스가 훨씬 더 빠르게 공격합니다"
                    : difficulty == SoulDifficulty.Hard ? "던전과 웨이브의 보스가 조금 더 빠르게 공격합니다" : "던전과 웨이브의 보스가 평소 속도로 공격합니다"),
            });
            // two chips a row: no wider than half the card — the text takes what the icon leaves and shrinks to fit
            // (French/German run long: "Boss : plus rapides", "Mort définitive")
            foreach (var text in chips.GetComponentsInChildren<TextMeshProUGUI>())
            {
                text.fontSize = 28;
                SoulUi.Layout(text.gameObject, 0, -1, 1);
                SoulUi.FitLine(text, 18);
            }
            SoulTutorialTargets.Mark("difficulty.chips." + (int)difficulty, chips);
        }

        // The deepest floor of this difficulty: its ground, its guardian, its name; skulls for how hard. Locked: the whole card dark — the name, the skulls and one big padlock, nothing more.
        static void Banner(RectTransform card, SoulDifficulty difficulty, bool open, int floors, SoulFloorRoster roster)
        {
            var banner = SoulUi.Panel("Banner", card, SoulUi.Inset, true).rectTransform;
            if (open) SoulUi.Place(banner, new Vector2(0, 1), Vector2.one, new Vector2(10, -10 - BannerHeight), new Vector2(-10, -10));
            else SoulUi.Place(banner, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -10)); // locked: one dark panel, the whole card
            banner.gameObject.AddComponent<RectMask2D>();
            var groundSprite = open ? SoulSprites.FloorGround(floors) : null; // locked: not even its ground
            if (groundSprite != null)
            {
                var ground = SoulUi.Panel("Ground", banner, open ? new Color(.62f, .62f, .68f) : new Color(.22f, .22f, .26f));
                ground.sprite = groundSprite;
                ground.type = Image.Type.Tiled; // a 32 px tile at about three times its size
                ground.pixelsPerUnitMultiplier = 1;
                ground.raycastTarget = false;
                SoulUi.Stretch(ground.rectTransform);
            }
            var top = SoulUi.Panel("TopShade", banner, new Color(0, 0, 0, .55f));
            top.raycastTarget = false;
            SoulUi.Place(top.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -100), Vector2.zero);
            var strip = SoulUi.Panel("Strip", banner, open ? Tint(difficulty) : SoulUi.PanelBorder);
            strip.raycastTarget = false;
            SoulUi.Place(strip.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -6), Vector2.zero);

            var boss = open && roster != null ? roster.Boss : null; // locked: nothing of what waits there
            if (boss != null)
            {
                var figure = SoulUi.Rect("Boss", banner);
                SoulUi.Place(figure, Vector2.zero, Vector2.one, new Vector2(20, 6), new Vector2(-20, -96));
                SoulKit.MonsterFigure(figure, boss, 6, new Vector2((WindowWidth - 2 * Edge - 4 * Gap) / 3f - 60, BannerHeight - 110));
            }

            var name = SoulUi.Text(banner, SoulCampaign.DifficultyName(difficulty), 34, open ? Color.white : SoulUi.SubText);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(18, -60), new Vector2(-150, -12));
            if (open && roster != null && !string.IsNullOrEmpty(roster.Name))
            {
                var place = SoulUi.Text(banner, roster.Name, 20, SoulUi.SubText);
                SoulUi.FitLine(place, 20);
                SoulUi.Place(place.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(18, -96), new Vector2(-18, -58));
            }
            var skulls = SoulUi.Rect("Skulls", banner);
            SoulUi.Place(skulls, Vector2.one, Vector2.one, new Vector2(-150, -58), new Vector2(-12, -14));
            var row = SoulUi.Horizontal(skulls.gameObject, 2);
            row.childAlignment = TextAnchor.MiddleRight;
            row.childForceExpandHeight = false;
            for (int i = 0; i <= (int)difficulty; i++)
            {
                var skull = SoulUi.Icon(skulls, SoulIconSet.Ui("kills"), 42);
                if (!open) skull.color = new Color(.4f, .4f, .45f, .8f);
            }
            if (!open)
            {
                var padlock = SoulUi.Icon(banner, SoulIconSet.Ui("lock"), 200);
                var rect = padlock.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(0, -50); // centred under the name strip
            }
        }

        static string BossPace(SoulDifficulty difficulty)
            => difficulty == SoulDifficulty.Extreme ? "보스 더 빠름" : difficulty == SoulDifficulty.Hard ? "보스 빠름" : "보스 보통";

        // The waves: what they are, and (어려움 조금 더 · 극한 훨씬 더) how much bigger and stronger the horde comes
        // (SoulCampaign.WaveCountScale / WavePowerScale — the waves only, not the dungeon's own monsters).
        static List<SoulLine> WaveLines(SoulDifficulty difficulty)
        {
            var lines = new List<SoulLine> { new SoulLine(null, "층을 돌파할 때마다 그 층의 군단이 마을로 쳐들어옵니다") };
            if (difficulty != SoulDifficulty.Normal)
                lines.Add(new SoulLine(SoulIconSet.Ui("dot_monster"), difficulty == SoulDifficulty.Extreme
                    ? "군단의 몬스터가 훨씬 더 많아지고 강해집니다" : "군단의 몬스터가 조금 더 많아지고 강해집니다"));
            return lines;
        }
    }
}
