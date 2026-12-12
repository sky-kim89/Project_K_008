using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The wave portal clicked: what the next wave brings before it is called — its boss (drawn, idling), the floor's
    // monsters and how many, the parties that would stand in its way, what holding it opens. 도전 calls it out
    // (SoulVillageView: behind the loading cover, then the boss's entrance); blocked, the button says why.
    public sealed class SoulWavePanel
    {
        const float Width = 1360, Height = 900, BandHeight = 130, FooterHeight = 124;
        const float BossCard = 220, BossBox = 196, RewardWidth = 400, TileSize = 96, Face = 80, FaceGap = 8;
        static readonly Color Body = new Color(.045f, .05f, .09f, 1f), CardFill = new Color(.08f, .09f, .15f, 1f);
        static readonly Color EliteBack = new Color(.24f, .12f, .12f, 1f), LockedFill = new Color(.13f, .09f, .1f, 1f);
        public static readonly Color Tint = new Color(1f, .68f, .28f);

        readonly RectTransform shade, window, body, footer;
        readonly TextMeshProUGUI title, subtitle;
        readonly Action start;
        Image bossImage;
        Sprite[] bossFrames;
        float openedAt;

        SoulCampaign Campaign => SoulCampaign.Current;
        public bool Visible => shade.gameObject.activeSelf;

        public SoulWavePanel(Transform root, Action onStart)
        {
            start = onStart;
            var dim = SoulUi.Panel("Wave", root, new Color(0, 0, 0, .78f));
            dim.raycastTarget = true;
            shade = dim.rectTransform;
            SoulUi.Stretch(shade);

            window = SoulUi.Framed("Window", shade, Body, Tint, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(Width, Height);

            var band = SoulUi.Panel("Band", window, new Color(.2f, .12f, .05f, 1f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(4, -BandHeight), new Vector2(-4, -4));
            var edge = SoulUi.Panel("Edge", window, new Color(Tint.r, Tint.g, Tint.b, .7f));
            edge.raycastTarget = false;
            SoulUi.Place(edge.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(4, -BandHeight - 3), new Vector2(-4, -BandHeight));
            title = SoulUi.Text(window, "", 60, Tint, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -86), new Vector2(-30, -10));
            subtitle = SoulUi.Text(window, "", 26, SoulUi.SubText, TextAlignmentOptions.Center);
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(subtitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -122), new Vector2(-30, -86));

            var area = SoulUi.Rect("Content", window);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(30, FooterHeight), new Vector2(-30, -BandHeight - 16));
            body = SoulKit.Scroll(area);
            body.GetComponent<VerticalLayoutGroup>().spacing = 12;

            footer = SoulUi.Row(window, 84, 24);
            footer.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            SoulUi.Place(footer, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-440, 22), new Vector2(440, 106));
            shade.gameObject.SetActive(false);
        }

        public void Show()
        {
            if (Campaign == null) return;
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            openedAt = Time.unscaledTime;
            Build();
        }

        public void Hide() => shade.gameObject.SetActive(false);

        public void Refresh() { if (Visible) Build(); }

        // The boss idles in its box; the window comes up.
        public void Tick()
        {
            if (!Visible) return;
            float k = Mathf.Clamp01((Time.unscaledTime - openedAt) / .2f);
            window.localScale = Vector3.one * Mathf.Lerp(.92f, 1f, 1 - (1 - k) * (1 - k));
            if (bossImage != null && bossFrames != null && bossFrames.Length > 1)
                bossImage.sprite = bossFrames[Mathf.FloorToInt(Time.unscaledTime * 8) % bossFrames.Length];
        }

        void Build()
        {
            var campaign = Campaign;
            int wave = campaign.NextWave;
            var dungeon = campaign.Data.Dungeon;
            var roster = dungeon.Roster(wave);
            var boss = SoulDungeonGenerator.WaveBoss(dungeon, wave);
            var defenders = campaign.Defenders;
            var plan = campaign.PlanWave(wave);
            title.text = $"{wave}차 웨이브";
            subtitle.text = $"{wave}층 {SoulFloorTheme.For(wave).Name}의 군단  ·  몬스터 {plan.Monsters}마리 + 보스";

            SoulUi.Clear(body);
            bossImage = null;
            bossFrames = null;
            if (boss != null) Boss(boss, wave, plan, Rewards(wave));

            // the floor's monsters (the boss aside), elites marked
            var kinds = roster.All().FindAll(m => m != null && !m.Guardian);
            SoulKit.Section(body, "군단", $"{kinds.Count}종 · {plan.Monsters}마리");
            var tiles = SoulKit.TileGrid(body, TileSize, 10);
            foreach (var monster in kinds)
            {
                var tile = SoulSheetKit.MonsterTile(tiles, monster, TileSize, monster.Elite ? "정예" : null, monster.Elite ? EliteBack : (Color?)null);
                SoulTooltip.Attach(tile, SoulIconSet.Ui("kills"), monster.Name, () => new List<SoulLine>());
            }

            // the parties at home: each goes out or is kept back (대기); the church keeps its own
            var home = campaign.Parties.FindAll(p => p.Members.Count > 0 && !campaign.IsAway(p));
            int going = home.FindAll(p => p.Members.Exists(defenders.Contains)).Count;
            SoulKit.Section(body, "출전", going > 0 ? $"{going}파티 · {defenders.Count}명" : "없음");
            if (home.Count > 0)
            {
                // every card wide enough for the biggest party's faces, so none spill over the edge
                int most = 1;
                foreach (var party in home) most = Mathf.Max(most, party.Members.Count);
                var cards = SoulKit.FitGrid(body, Mathf.Max(28 + most * Face + (most - 1) * FaceGap, 420), Face + 60, 12);
                SoulTutorialTargets.Mark("wave.parties", cards);
                foreach (var party in home) Party(cards, party, defenders);
            }

            SoulUi.Clear(footer);
            var close = SoulUi.Button(footer, "닫기", SoulUi.TabInactive, Hide, 26);
            SoulUi.Layout(close.gameObject, 280, 84);
            string block = campaign.WaveBlock();
            var go = SoulUi.Button(footer, block ?? "도전", block == null ? new Color(.72f, .36f, .12f) : LockedFill, () =>
            {
                if (Campaign.WaveBlock() != null) return;
                Hide();
                start?.Invoke();
            }, 28, SoulIconSet.Ui(block == null ? "follow" : "lock"));
            SoulUi.Layout(go.gameObject, 440, 84);
            SoulTutorialTargets.Mark("wave.go", go);
            if (block != null)
            {
                // locked: still reads as a button (its own dark fill, not the faded disabled tint), the reason in red
                go.interactable = false;
                var colors = go.colors;
                colors.disabledColor = Color.white;
                go.colors = colors;
                var label = go.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.color = SoulUi.Bad;
                foreach (var icon in go.GetComponentsInChildren<Image>())
                    if (icon.gameObject != go.gameObject) icon.color = new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, .9f);
            }
        }

        // What holding the wave opens.
        List<string> Rewards(int wave)
        {
            var opens = new List<string> { "보스 영혼 확정" };
            if (wave == Campaign.WaveCount) opens.Add("마을 수호 완료");
            return opens;
        }

        // The boss: drawn large (idling, when it has its own drawing), its name, how strong it comes; what holding the
        // wave opens fills the card's right side.
        void Boss(SoulMonsterData boss, int wave, SoulWavePlan plan, List<string> rewards)
        {
            var card = SoulUi.Framed("Boss", body, new Color(.12f, .06f, .06f, 1f), new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, .8f), 2);
            SoulUi.Layout(card.gameObject, -1, BossCard);
            SoulTutorialTargets.Mark("wave.boss", card);
            var box = SoulUi.Panel("Picture", card, new Color(.05f, .03f, .04f, 1f), true).rectTransform;
            SoulUi.Place(box, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -BossBox / 2), new Vector2(12 + BossBox, BossBox / 2));
            var frames = boss.BossVisual != null ? boss.BossVisual.Idle : null;
            if (frames != null && frames.Length > 0)
            {
                bossFrames = frames;
                bossImage = SoulUi.Icon(box, frames[0], BossBox, "Boss");
                bossImage.preserveAspect = true;
                SoulUi.Stretch(bossImage.rectTransform, 8);
            }
            else SoulKit.MonsterPicture(box, boss, BossBox);

            float x = BossBox + 36, right = -RewardWidth - 24;
            var tag = SoulUi.Text(card, "보스", 24, SoulUi.Bad, TextAlignmentOptions.BottomLeft);
            tag.fontStyle = FontStyles.Bold;
            SoulUi.Place(tag.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(x, 60), new Vector2(right, -18));
            var name = SoulUi.Text(card, $"<b>{boss.Name}</b>", 50, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(name, 30);
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(x, -6), new Vector2(right, 60));
            var stats = SoulUi.Row(card, 56, 12);
            SoulUi.Place(stats, new Vector2(0, 0), new Vector2(1, .5f), new Vector2(x, 20), new Vector2(right, -14));
            float power = SoulDungeonSession.GuardianPower(wave) * SoulDungeonSession.WaveBossPower(wave) * plan.Power;
            SoulUi.Layout(SoulKit.IconValue(stats, SoulIconSet.Stat(StatType.Attack), $"강도 ×{power:0.#}", SoulUi.Bad, 44).gameObject, -1, 44);
            if (boss.CanEnrage) SoulUi.Layout(SoulKit.IconValue(stats, SoulIconSet.Stat(StatType.Strength), "광폭화", new Color(1f, .5f, .3f), 44).gameObject, -1, 44);

            // 격퇴 보상: a column behind a thin divider on the card's right
            var divider = SoulUi.Panel("Divider", card, new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, .35f));
            divider.raycastTarget = false;
            SoulUi.Place(divider.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-RewardWidth - 2, 22), new Vector2(-RewardWidth, -22));
            var column = SoulUi.Rect("Rewards", card);
            SoulUi.Place(column, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-RewardWidth + 24, 18), new Vector2(-20, -18));
            SoulUi.Vertical(column.gameObject, 6).childAlignment = TextAnchor.MiddleLeft;
            var head = SoulUi.Text(column, "격퇴 보상", 22, SoulUi.SectionLbl, TextAlignmentOptions.MidlineLeft);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Layout(head.gameObject, -1, 36);
            foreach (var text in rewards)
            {
                var row = SoulUi.Row(column, 44, 10);
                SoulUi.Layout(SoulUi.Icon(row, SoulIconSet.Ui(text.StartsWith("보스") ? "soul" : "map"), 38).gameObject, 38, 38);
                var label = SoulUi.Text(row, text, 25, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(label.gameObject, -1, -1, 1);
            }
        }

        // A party at home: its number, average level and 웨이브 후퇴 order, the faces of who would stand (wounds and
        // 컨디션 at their feet; the rest of it dim), and 출전/대기 at the top right.
        void Party(Transform grid, SoulParty party, List<SoulMercenary> defenders)
        {
            bool benched = Campaign.WaveBench.Contains(party.Number);
            var card = SoulUi.Framed("Party", grid, CardFill, benched ? SoulUi.PanelBorder : Tint, 2);
            float level = 0;
            foreach (var hero in party.Members) level += hero.Level;
            level /= Mathf.Max(1, party.Members.Count);
            var label = SoulUi.Text(card, $"<b>{party.Number}파티</b>  <size=22>{SoulUi.Colored($"평균 Lv.{level:0}", SoulUi.SubText)}</size>", 26, SoulUi.Accent, TextAlignmentOptions.TopLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(label.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -44), new Vector2(-136, -8));
            var toggle = SoulUi.Button(card, benched ? "대기" : "출전", benched ? SoulUi.TabInactive : SoulUi.TabActive, () => { Campaign.ToggleWaveBench(party); Build(); }, 20);
            SoulUi.Place((RectTransform)toggle.transform, Vector2.one, Vector2.one, new Vector2(-126, -48), new Vector2(-10, -8));
            var faces = SoulUi.Row(card, Face, FaceGap);
            faces.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            SoulUi.Place(faces, Vector2.zero, new Vector2(1, 0), new Vector2(14, 12), new Vector2(-14, 12 + Face));
            foreach (var hero in party.Members)
            {
                var face = SoulUi.Portrait(faces, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"));
                SoulUi.Layout(face.gameObject, Face, Face);
                SoulBuildingPopup.HeroVitals(face, hero);
                if (!defenders.Contains(hero)) face.gameObject.AddComponent<CanvasGroup>().alpha = .3f;
            }
        }
    }
}
