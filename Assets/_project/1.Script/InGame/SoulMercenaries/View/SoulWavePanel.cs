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
        const float Width = 1360, Height = 940, BandHeight = 150, FooterHeight = 124;
        const float BossBox = 230, TileSize = 104, Face = 84;
        static readonly Color Body = new Color(.045f, .05f, .09f, 1f), CardFill = new Color(.08f, .09f, .15f, 1f);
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
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -96), new Vector2(-30, -14));
            subtitle = SoulUi.Text(window, "", 26, SoulUi.SubText, TextAlignmentOptions.Center);
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(subtitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -140), new Vector2(-30, -96));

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
            var plan = campaign.PlanWave(wave, defenders.Count);
            title.text = $"{wave}차 웨이브";
            subtitle.text = $"{wave}층 {SoulFloorTheme.For(wave).Name}의 군단  ·  몬스터 {plan.Monsters}마리 + 보스";

            SoulUi.Clear(body);
            bossImage = null;
            bossFrames = null;
            if (boss != null) Boss(boss, wave, plan);

            // the floor's monsters (the boss aside), elites marked
            var kinds = roster.All().FindAll(m => m != null && !m.Guardian);
            SoulKit.Section(body, "군단", $"{kinds.Count}종 · {plan.Monsters}마리");
            var tiles = SoulKit.TileGrid(body, TileSize, 10);
            foreach (var monster in kinds)
            {
                var tile = SoulSheetKit.MonsterTile(tiles, monster, TileSize, monster.Elite ? "정예" : null);
                SoulTooltip.Attach(tile, SoulIconSet.Ui("kills"), monster.Name, () => new List<SoulLine>());
            }

            // the parties that would go out (only the company's parties; the church keeps its own)
            var going = campaign.Parties.FindAll(p => p.Members.Exists(defenders.Contains));
            SoulKit.Section(body, "출전", going.Count > 0 ? $"{going.Count}파티 · {defenders.Count}명" : "없음");
            if (going.Count > 0)
            {
                var cards = SoulKit.FitGrid(body, 400, Face + 70, 12);
                foreach (var party in going) Party(cards, party, defenders);
            }

            // what holding it opens
            var opens = new List<string> { "보스 영혼 확정" };
            int level = Array.IndexOf(SoulCampaign.WavesForLevel, wave);
            if (level > 0) opens.Add($"건물 Lv.{level} 강화");
            if (wave == SoulCampaign.WaveCount) opens.Add("마을 수호 완료");
            SoulKit.Section(body, "격퇴 보상", null);
            var rewards = SoulUi.Row(body, 44, 12);
            foreach (var text in opens) SoulUi.Layout(SoulKit.IconValue(rewards, SoulIconSet.Ui(text.StartsWith("보스") ? "soul" : "map"), text, SoulUi.Accent, 44).gameObject, -1, 44);

            SoulUi.Clear(footer);
            var close = SoulUi.Button(footer, "닫기", SoulUi.TabInactive, Hide, 26);
            SoulUi.Layout(close.gameObject, 280, 84);
            string block = campaign.WaveBlock();
            var go = SoulUi.Button(footer, block ?? "도전", block == null ? new Color(.72f, .36f, .12f) : SoulUi.TabInactive, () =>
            {
                if (Campaign.WaveBlock() != null) return;
                Hide();
                start?.Invoke();
            }, 30, block == null ? SoulIconSet.Ui("follow") : null);
            go.interactable = block == null;
            SoulUi.Layout(go.gameObject, 440, 84);
        }

        // The boss: drawn large (idling, when it has its own drawing), its name, how strong it comes.
        void Boss(SoulMonsterData boss, int wave, SoulWavePlan plan)
        {
            var card = SoulUi.Framed("Boss", body, new Color(.12f, .06f, .06f, 1f), new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, .8f), 2);
            SoulUi.Layout(card.gameObject, -1, BossBox + 24);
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

            float x = BossBox + 40;
            var tag = SoulUi.Text(card, "보스", 24, SoulUi.Bad, TextAlignmentOptions.BottomLeft);
            tag.fontStyle = FontStyles.Bold;
            SoulUi.Place(tag.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(x, 64), new Vector2(-20, -16));
            var name = SoulUi.Text(card, $"<b>{boss.Name}</b>", 50, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(name, 30);
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(x, -10), new Vector2(-20, 64));
            var stats = SoulUi.Row(card, 44, 12);
            SoulUi.Place(stats, new Vector2(0, 0), new Vector2(1, .5f), new Vector2(x, 24), new Vector2(-20, -22));
            float power = SoulDungeonSession.MonsterPower(wave) * SoulDungeonSession.WaveBossPower(wave) * plan.Power;
            SoulUi.Layout(SoulKit.IconValue(stats, SoulIconSet.Stat(StatType.Attack), $"강도 ×{power:0.#}", SoulUi.Bad, 44).gameObject, -1, 44);
            if (boss.CanEnrage) SoulUi.Layout(SoulKit.IconValue(stats, SoulIconSet.Stat(StatType.Strength), "광폭화", new Color(1f, .5f, .3f), 44).gameObject, -1, 44);
        }

        // A party that would go out: its number and the faces of who would stand (the rest of it dim).
        void Party(Transform grid, SoulParty party, List<SoulMercenary> defenders)
        {
            var card = SoulUi.Framed("Party", grid, CardFill, SoulUi.PanelBorder, 2);
            var label = SoulUi.Text(card, $"<b>{party.Number}파티</b>", 26, SoulUi.Accent, TextAlignmentOptions.TopLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(label.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -48), new Vector2(-14, -8));
            var faces = SoulUi.Row(card, Face, 8);
            faces.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            SoulUi.Place(faces, Vector2.zero, new Vector2(1, 0), new Vector2(14, 10), new Vector2(-14, 10 + Face));
            foreach (var hero in party.Members)
            {
                var face = SoulUi.Portrait(faces, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"));
                SoulUi.Layout(face.gameObject, Face, Face);
                if (!defenders.Contains(hero)) face.gameObject.AddComponent<CanvasGroup>().alpha = .3f;
            }
        }
    }
}
