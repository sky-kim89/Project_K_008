using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The ending (the last wave of the company's difficulty held, SoulCampaign.Victory): on black, a short epilogue a line
    // at a time (a tap skips it), then the company's record — its name, how long it took, its leading mercenaries, what
    // the win opened for the next company — and the choice: 계속 하기 (the same company plays on) or 처음으로 (the title).
    // Shown once (SoulCampaign.EndingSeen, saved): a company won while the game was closed gets it on the next visit.
    public sealed class SoulEndingPanel
    {
        const float Width = 1480, Height = 920, LineGap = 1.9f, LineFade = .8f, CardFade = .6f;
        static readonly Color Ink = new Color(.93f, .9f, .82f, 1f), Body = new Color(.045f, .05f, .09f, 1f), CardFill = new Color(.08f, .09f, .15f, 1f);

        readonly RectTransform shade;
        readonly CanvasGroup storyGroup, cardGroup;
        readonly List<CanvasGroup> lines = new List<CanvasGroup>();
        readonly List<(CanvasGroup group, float delay)> reveal = new List<(CanvasGroup, float)>();
        readonly float openedAt;
        float cardAt = -1;
        readonly Action stay, title;

        bool closed;
        public bool Visible => !closed;

        SoulEndingPanel(Transform root, SoulCampaign campaign, Action stay, Action title)
        {
            this.stay = stay; this.title = title;
            var black = SoulUi.Panel("Ending", root, Color.black);
            black.raycastTarget = true;
            shade = black.rectTransform;
            SoulUi.Stretch(shade);
            black.gameObject.AddComponent<Button>().onClick.AddListener(Skip); // a tap: the record at once

            // the epilogue
            var story = new GameObject("Story", typeof(RectTransform)).GetComponent<RectTransform>();
            story.SetParent(shade, false);
            SoulUi.Stretch(story);
            storyGroup = story.gameObject.AddComponent<CanvasGroup>();
            storyGroup.blocksRaycasts = false;
            var epilogue = Epilogue(campaign);
            float top = 40 + (epilogue.Count * 96) / 2f;
            for (int i = 0; i < epilogue.Count; i++)
            {
                var text = SoulUi.Text(story, epilogue[i], 40, Ink, TextAlignmentOptions.Center);
                SoulUi.Place(text.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(120, top - i * 96 - 80), new Vector2(-120, top - i * 96));
                var group = text.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0;
                lines.Add(group);
            }

            // the record
            var card = new GameObject("Record", typeof(RectTransform)).GetComponent<RectTransform>();
            card.SetParent(shade, false);
            SoulUi.Stretch(card);
            cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0;
            cardGroup.blocksRaycasts = false;
            BuildRecord(card, campaign);
            openedAt = Time.unscaledTime;
        }

        public static SoulEndingPanel Show(Transform root, SoulCampaign campaign, Action stay, Action title) => new SoulEndingPanel(root, campaign, stay, title);

        // ── the epilogue ──

        // A few lines, by how deep this difficulty went: 보통 ends at the dragon's throne with a hint of the way below it,
        // 어려움 at the ninth floor with something still alive deeper, 최상 at the bottom with the fallen remembered.
        static List<string> Epilogue(SoulCampaign c)
        {
            string guild = string.IsNullOrEmpty(c.GuildName) ? "용병단" : c.GuildName;
            var lines = new List<string> { $"{c.WaveCount}차 군단이 무너지고, 심연에서 올라오던 울음이 그쳤다." };
            switch (c.Difficulty)
            {
                case SoulDifficulty.Extreme:
                    lines.Add($"{guild}{Topic(guild)} 던전의 맨 밑바닥, {c.FinalFloor}층까지 내려갔다가 돌아왔다.");
                    lines.Add(c.Fallen.Count > 0 ? $"돌아오지 못한 {c.Fallen.Count}명의 이름은 기념비에 새겨졌다." : "단 한 명의 동료도 잃지 않은 채였다.");
                    lines.Add("이제 이 마을의 밤을 위협하는 것은 없다.");
                    break;
                case SoulDifficulty.Hard:
                    lines.Add($"왕좌 밑 {c.FinalFloor}층까지 내려간 용병단은 {guild}{Subject(guild)} 처음이었다.");
                    lines.Add("그곳에서 가져온 영혼들은 오래도록 마을의 이야깃거리가 되었다.");
                    lines.Add("그러나 더 깊은 곳에서, 무언가가 아직 숨 쉬고 있다.");
                    break;
                default:
                    lines.Add($"{guild}{Topic(guild)} 심연의 왕좌에서 고룡을 쓰러뜨리고 돌아왔다.");
                    lines.Add("마을은 오랜만에 경보 없는 밤을 맞았다.");
                    lines.Add("하지만 왕좌 아래로, 아직 아무도 내려가 보지 못한 길이 남아 있다.");
                    break;
            }
            return lines;
        }

        // 은/는 and 이/가 by the name's last syllable.
        static bool Final(string word)
        {
            char last = word.Length > 0 ? word[word.Length - 1] : ' ';
            return last >= 0xAC00 && last <= 0xD7A3 && (last - 0xAC00) % 28 != 0;
        }
        static string Topic(string word) => Final(word) ? "은" : "는";
        static string Subject(string word) => Final(word) ? "이" : "가";

        // ── the record ──

        void BuildRecord(RectTransform root, SoulCampaign c)
        {
            var window = SoulUi.Framed("Window", root, Body, SoulUi.Accent, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(Width, Height);

            var head = SoulUi.Text(window, "마을 수호 완료", 30, SoulUi.Accent, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -78), new Vector2(0, -30));
            var name = SoulUi.Text(window, string.IsNullOrEmpty(c.GuildName) ? "용병단" : c.GuildName, 60, Color.white, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(40, -160), new Vector2(-40, -84));
            var sub = SoulUi.Text(window, $"{SoulCampaign.DifficultyName(c.Difficulty)} · {c.FinalFloor}층 정복 · {c.WaveCount}차 웨이브 격퇴", 28, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(sub.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(40, -206), new Vector2(-40, -164));
            Reveal(name, .15f); Reveal(sub, .3f);

            // four numbers
            var company = Company(c);
            int souls = 0;
            foreach (var hero in company) souls += hero.Souls.Count;
            var stats = new List<(string label, string value)>
            {
                ("걸린 날", $"{SoulClock.Day(c.Clock)}일"),
                ("출정", $"{c.Expeditions}회"),
                ("흡수한 영혼", $"{souls}"),
                c.Permadeath ? ("잠든 동료", $"{c.Fallen.Count}명") : ("용병", $"{company.Count}명"),
            };
            const float statTop = -236, statHeight = 104;
            for (int i = 0; i < stats.Count; i++)
            {
                float from = i / (float)stats.Count, to = (i + 1) / (float)stats.Count;
                var tile = SoulUi.Framed("Stat", window, CardFill, SoulUi.PanelBorder, 2);
                SoulUi.Place(tile, new Vector2(from, 1), new Vector2(to, 1), new Vector2(i == 0 ? 40 : 8, statTop - statHeight), new Vector2(i == stats.Count - 1 ? -40 : -8, statTop));
                var value = SoulUi.Text(tile, stats[i].value, 40, Color.white, TextAlignmentOptions.Center);
                value.fontStyle = FontStyles.Bold;
                SoulUi.Place(value.rectTransform, new Vector2(0, .4f), Vector2.one, new Vector2(8, 0), new Vector2(-8, -6));
                var label = SoulUi.Text(tile, stats[i].label, 24, SoulUi.SubText, TextAlignmentOptions.Center);
                SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(1, .4f), new Vector2(8, 6), new Vector2(-8, 0));
                Reveal(tile, .45f + i * .08f);
            }

            // the leading mercenaries: the highest levels, the most souls
            company.Sort((a, b) => a.ShownLevel != b.ShownLevel ? b.ShownLevel.CompareTo(a.ShownLevel) : b.Souls.Count.CompareTo(a.Souls.Count));
            int shown = Mathf.Min(5, company.Count);
            const float heroTop = -372, heroHeight = 300, face = 150;
            var caption = SoulUi.Text(window, "주역", 26, SoulUi.SectionLbl, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(caption.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(44, heroTop - 6), new Vector2(-44, heroTop + 30));
            for (int i = 0; i < shown; i++)
            {
                var hero = company[i];
                float from = i / 5f, to = (i + 1) / 5f;
                var tile = SoulUi.Framed("Hero", window, CardFill, i == 0 ? SoulUi.Accent : SoulUi.PanelBorder, i == 0 ? 3 : 2);
                SoulUi.Place(tile, new Vector2(from, 1), new Vector2(to, 1), new Vector2(i == 0 ? 40 : 8, heroTop - 12 - heroHeight), new Vector2(i == 4 ? -40 : -8, heroTop - 12));
                var portrait = SoulUi.Portrait(tile, SoulPortraits.For(hero), face, SoulIconSet.Ui("race"), 2.4f, .34f);
                portrait.anchorMin = portrait.anchorMax = portrait.pivot = new Vector2(.5f, 1);
                portrait.anchoredPosition = new Vector2(0, -16);
                portrait.sizeDelta = new Vector2(face, face);
                var heroName = SoulUi.Name(tile, $"<b>{hero.Name}</b>", Color.white);
                SoulUi.Place(heroName.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -16 - face - 12 - SoulUi.NameHeight), new Vector2(-8, -16 - face - 12));
                var about = SoulUi.Text(tile, $"{hero.Job} · {hero.LevelText}", 24, SoulUi.SubText, TextAlignmentOptions.Center);
                SoulUi.FitLine(about, 18);
                SoulUi.Place(about.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -16 - face - 16 - SoulUi.NameHeight - 36), new Vector2(-8, -16 - face - 16 - SoulUi.NameHeight));
                var soulLine = SoulUi.Text(tile, $"영혼 {hero.Souls.Count}", 22, SoulUi.Soul, TextAlignmentOptions.Center);
                SoulUi.Place(soulLine.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 10), new Vector2(-8, 42));
                Reveal(tile, .8f + i * .1f);
            }

            // what the win opened for the next company
            if (!string.IsNullOrEmpty(c.EndingNote))
            {
                var opened = SoulUi.Text(window, c.EndingNote, 28, SoulUi.Good, TextAlignmentOptions.Center);
                SoulUi.FitLine(opened, 20);
                // (two lines: what opened, then the 전승 — SoulLegacy.OpenedText)
                opened.lineSpacing = -10;
                SoulUi.Place(opened.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 120), new Vector2(-40, 228));
                Reveal(opened, 1.5f);
            }

            var keep = SoulUi.Button(window, "계속 하기", SoulUi.TabInactive, () => Close(stay), 26);
            SoulUi.Place((RectTransform)keep.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-330, 34), new Vector2(-14, 110));
            var leave = SoulUi.Button(window, "처음으로", SoulUi.TabActive, () => Close(title), 26);
            SoulUi.Place((RectTransform)leave.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(14, 34), new Vector2(330, 110));
            Reveal(keep, 1.7f); Reveal(leave, 1.7f);
        }

        // Everyone of the company, home or away (none should be away by now, but a party may still walk back).
        static List<SoulMercenary> Company(SoulCampaign c)
        {
            var all = new List<SoulMercenary>(c.Roster);
            foreach (var trip in c.Away) foreach (var hero in trip.Party) if (!all.Contains(hero)) all.Add(hero);
            return all;
        }

        void Reveal(Component part, float delay)
        {
            var group = part.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            reveal.Add((group, delay));
        }

        // ── running ──

        float StoryLength => .8f + lines.Count * LineGap + 1.6f;

        void Skip()
        {
            if (cardAt < 0) cardAt = Time.unscaledTime;
        }

        public void Tick()
        {
            if (!Visible) return;
            float now = Time.unscaledTime, t = now - openedAt;
            if (cardAt < 0)
            {
                for (int i = 0; i < lines.Count; i++) lines[i].alpha = Mathf.Clamp01((t - .8f - i * LineGap) / LineFade);
                if (t >= StoryLength) cardAt = now;
                return;
            }
            float k = now - cardAt;
            storyGroup.alpha = 1 - Mathf.Clamp01(k / CardFade);
            cardGroup.alpha = Mathf.Clamp01((k - CardFade * .5f) / CardFade);
            bool ready = cardGroup.alpha >= 1;
            cardGroup.blocksRaycasts = ready || k > CardFade;
            float r = k - CardFade;
            foreach (var (group, delay) in reveal)
            {
                if (group == null) continue;
                float a = Mathf.Clamp01((r - delay) / .25f);
                group.alpha = a;
                group.transform.localScale = Vector3.one * Mathf.Lerp(.9f, 1f, 1 - (1 - a) * (1 - a));
            }
        }

        void Close(Action then)
        {
            if (closed) return;
            closed = true;
            UnityEngine.Object.Destroy(shade.gameObject);
            then?.Invoke();
        }
    }
}
