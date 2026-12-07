using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A wave over: one result for the whole defence, not one a party. How it ended (방어 성공 / 실패) and the totals;
    // one 딜 / 힐 / 탱 choice for the panel; a card a party — its share of the wave's total and every member's share of
    // the party's. A party clicked: its 전투 통계 over this at once (SoulReportPanel). 확인 marks
    // the wave's reports read and hands them on for the level-ups (SoulVillageView).
    public sealed class SoulWaveResultPanel
    {
        const float Width = 1560, Height = 1000, BandHeight = 170, FooterHeight = 124;
        const float RowHeight = 64, Face = 56, HeadHeight = 70;
        static readonly Color Body = new Color(.045f, .05f, .09f, 1f), CardFill = new Color(.08f, .09f, .15f, 1f);

        readonly RectTransform shade, window, body;
        readonly CanvasGroup fade;
        readonly Image band, bandEdge;
        readonly TextMeshProUGUI title, subtitle;
        readonly Action<SoulTripReport> openParty;
        Action<List<SoulTripReport>> done;
        List<SoulTripReport> shown = new List<SoulTripReport>();
        int wave;
        int challengeDay;
        bool challenge;
        SoulMeterKind kind;
        float openedAt;

        SoulCampaign Campaign => SoulCampaign.Current;
        public bool Visible => shade.gameObject.activeSelf;

        public SoulWaveResultPanel(Transform root, Action<SoulTripReport> onParty)
        {
            openParty = onParty;
            var dim = SoulUi.Panel("WaveResult", root, new Color(0, 0, 0, .82f));
            dim.raycastTarget = true;
            shade = dim.rectTransform;
            SoulUi.Stretch(shade);

            window = SoulUi.Framed("Window", shade, Body, SoulUi.Accent, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(Width, Height);
            fade = window.gameObject.AddComponent<CanvasGroup>();

            band = SoulUi.Panel("Band", window, Color.clear);
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(4, -BandHeight), new Vector2(-4, -4));
            bandEdge = SoulUi.Panel("Edge", window, Color.clear);
            bandEdge.raycastTarget = false;
            SoulUi.Place(bandEdge.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(4, -BandHeight - 3), new Vector2(-4, -BandHeight));
            title = SoulUi.Text(window, "", 68, SoulUi.Good, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -112), new Vector2(-30, -16));
            subtitle = SoulUi.Text(window, "", 26, SoulUi.SubText, TextAlignmentOptions.Center);
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.FitLine(subtitle, 20);
            SoulUi.Place(subtitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -160), new Vector2(-30, -112));

            var area = SoulUi.Rect("Content", window);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(30, FooterHeight), new Vector2(-30, -BandHeight - 16));
            body = SoulKit.Scroll(area);
            body.GetComponent<VerticalLayoutGroup>().spacing = 14;

            var footer = SoulUi.Row(window, 84, 24);
            footer.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            SoulUi.Place(footer, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-220, 22), new Vector2(220, 106));
            var ok = SoulUi.Button(footer, "확인", new Color(.72f, .52f, .16f), Close, 30);
            SoulUi.Layout(ok.gameObject, 400, 84);
            shade.gameObject.SetActive(false);
        }

        public void Show(int number, Action<List<SoulTripReport>> onDone)
        {
            if (Campaign == null) return;
            wave = number;
            challenge = false;
            shown = Campaign.WaveReports(number);
            Open(onDone);
        }

        public void ShowChallenge(int day, Action<List<SoulTripReport>> onDone)
        {
            if (Campaign == null) return;
            challenge = true;
            challengeDay = day;
            shown = Campaign.ChallengeReports(day);
            Open(onDone);
        }

        void Open(Action<List<SoulTripReport>> onDone)
        {
            if (shown.Count == 0) return;
            done = onDone;
            kind = SoulMeterKind.Damage;
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            openedAt = Time.unscaledTime;
            Build();
        }

        public void Refresh() { if (Visible) Build(); }

        void Close()
        {
            shade.gameObject.SetActive(false);
            var reports = shown;
            shown = new List<SoulTripReport>();
            bool changed = false;
            foreach (var report in reports) if (!report.Seen) { report.Seen = true; changed = true; }
            if (changed) Campaign?.Touch();
            done?.Invoke(reports);
        }

        public void Tick()
        {
            if (!Visible) return;
            float k = Mathf.Clamp01((Time.unscaledTime - openedAt) / .25f), ease = 1 - (1 - k) * (1 - k) * (1 - k);
            window.localScale = Vector3.one * Mathf.Lerp(.9f, 1f, ease);
            fade.alpha = ease;
        }

        void Build()
        {
            bool held = challenge ? shown.Exists(r => r.ChallengeCompleted)
                : Campaign.WavesCleared >= wave || shown.Exists(r => r.Outcome.Contains("격퇴"));
            var tone = held ? SoulUi.Good : SoulUi.Bad;
            int limit = 1;
            foreach (var report in shown) limit = Mathf.Max(limit, report.ChallengeLimit > 0 ? report.ChallengeLimit : report.Floor);
            title.text = challenge ? (held ? limit == Campaign.FinalFloor ? "보스 훈련소 완전 정복" : "보스 훈련소 도전 성공" : "보스 훈련소 도전 종료") : held ? "방어 성공" : "방어 실패";
            title.color = tone;
            band.color = new Color(tone.r * .16f + .03f, tone.g * .16f + .035f, tone.b * .16f + .06f, 1f);
            bandEdge.color = new Color(tone.r, tone.g, tone.b, .7f);
            int members = 0, alive = 0, kills = 0, gold = 0;
            foreach (var report in shown)
            {
                gold += report.Gold;
                foreach (var hero in report.Heroes) { members++; if (hero.Alive) alive++; kills += hero.Kills; }
            }
            string label = challenge ? $"{challengeDay}일차 보스 훈련소 · 1–{limit}층 누적" : $"{wave}차 웨이브";
            subtitle.text = $"<b>{label}</b>  ·  {shown.Count}파티  ·  생존 {SoulUi.Colored($"{alive}/{members}", alive < members ? SoulUi.Bad : SoulUi.Good)}"
                + $"  ·  처치 {kills:N0}  ·  금화 {SoulUi.Colored($"+{gold:N0}", new Color(1f, .82f, .36f))}";

            SoulUi.Clear(body);
            var tabs = SoulUi.Row(body, 52, 8);
            for (int i = 0; i < 3; i++)
            {
                var of = (SoulMeterKind)i;
                var tab = SoulUi.Button(tabs, SoulMeterView.KindName(of), of == kind ? SoulUi.TabActive : SoulUi.TabInactive, () => { kind = of; Build(); }, 22, SoulMeterView.KindIcon(of));
                SoulUi.Layout(tab.gameObject, 150, 52);
            }

            float total = 0;
            foreach (var report in shown) total += PartyAmount(report);
            int most = 1;
            foreach (var report in shown) most = Mathf.Max(most, report.Heroes.Count);
            var grid = SoulKit.FitGrid(body, 640, HeadHeight + most * (RowHeight + 6) + 16, 14);
            foreach (var report in shown) Party(grid, report, total);
        }

        float PartyAmount(SoulTripReport report)
        {
            float sum = 0;
            foreach (var hero in report.Heroes) sum += SoulMeterView.Amount(hero.Meter, kind);
            return sum;
        }

        // A party: number and how it came out of it, its share of the wave's total; a row a member, its share of the party's.
        void Party(Transform grid, SoulTripReport report, float waveTotal)
        {
            var color = SoulMeterView.KindColor(kind);
            var card = SoulUi.Framed("Party", grid, CardFill, SoulUi.PanelBorder, 2);
            var frame = card.GetComponent<Image>();
            frame.raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => openParty?.Invoke(report));

            bool wiped = report.Outcome == "전멸", fled = report.Outcome == "탈출";
            string outcome = wiped ? SoulUi.Colored("전멸", SoulUi.Bad) : fled ? SoulUi.Colored("탈출", SoulUi.Accent)
                : SoulUi.Colored(challenge ? (report.ChallengeCompleted ? $"{report.Floor}층 돌파" : report.Outcome) : "격퇴", SoulUi.Good);
            var head = SoulUi.Text(card, $"<b>{report.Party}파티</b>  <size=24>{outcome}</size>", 32, Color.white, TextAlignmentOptions.MidlineLeft);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), new Vector2(.4f, 1), new Vector2(16, -HeadHeight + 6), new Vector2(0, -6));
            float own = PartyAmount(report);
            Fill(card, new Vector2(.4f, 1), new Vector2(1, 1), new Vector2(0, -HeadHeight + 20), new Vector2(-16, -20), own, waveTotal > 0 ? own / waveTotal : 0, color, 26);

            for (int i = 0; i < report.Heroes.Count; i++)
            {
                var hero = report.Heroes[i];
                float top = HeadHeight + i * (RowHeight + 6);
                var row = SoulUi.Panel("Member", card, SoulUi.SlotBg, true).rectTransform;
                row.GetComponent<Image>().raycastTarget = false;
                SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(10, -top - RowHeight), new Vector2(-10, -top));
                var face = SoulUi.Portrait(row, SoulReportPanel.Face(hero), Face, SoulIconSet.Ui("race"));
                face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
                face.anchoredPosition = new Vector2(6, 0);
                face.sizeDelta = new Vector2(Face, Face);
                if (!hero.Alive) face.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
                foreach (var graphic in face.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
                var name = SoulUi.Name(row, hero.Alive && !string.IsNullOrEmpty(hero.Revived) ? $"{hero.Name} {SoulUi.Colored(hero.Revived, SoulUi.Accent)}" : hero.Name,
                    hero.Alive ? Color.white : SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
                name.raycastTarget = false;
                SoulUi.Place(name.rectTransform, new Vector2(0, .5f), new Vector2(.36f, .5f), new Vector2(Face + 16, -SoulUi.NameHeight / 2), new Vector2(0, SoulUi.NameHeight / 2));
                float amount = SoulMeterView.Amount(hero.Meter, kind);
                Fill(row, new Vector2(.36f, 0), Vector2.one, Vector2.zero, Vector2.zero, amount, own > 0 ? amount / own : 0, color, 22);
            }
        }

        // A share bar and its amount · % at the right end, inside the given rect of `parent`.
        static void Fill(RectTransform parent, Vector2 min, Vector2 max, Vector2 from, Vector2 to, float amount, float share, Color color, float size)
        {
            var holder = SoulUi.Rect("Share", parent);
            SoulUi.Place(holder, min, max, from, to);
            var fill = SoulUi.Bar(holder, color, 14);
            SoulUi.Place((RectTransform)fill.parent, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(4, -7), new Vector2(-190, 7));
            SoulUi.SetRatio(fill, share);
            var value = SoulUi.Text(holder, $"{amount:N0}  {SoulUi.Colored($"{share * 100:0}%", SoulUi.SubText)}", size, Color.white, TextAlignmentOptions.MidlineRight);
            value.fontSize = size;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(value.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-184, 0), new Vector2(-8, 0));
            foreach (var graphic in holder.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }
    }
}
