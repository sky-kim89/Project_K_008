using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A tournament match's result over whatever is on screen (the village, the arena). On time (판정): the living of each
    // team counted up side by side; only on a tie the health left comes up and is counted, and only on a tie again the
    // damage dealt. The line that decides it lights the winner; whatever came after it is never shown. A knockout: just
    // who won.
    public sealed class SoulTournamentVerdict : MonoBehaviour
    {
        const float Width = 960, LineHeight = 96, CountTime = .9f, Gap = .45f;
        static readonly Color Win = SoulUi.Accent, Lose = new Color(.55f, .58f, .7f);

        SoulTournamentMatch match;
        SoulTournamentTeam left, right;
        RectTransform window, lines;
        Action closed;

        public static bool Showing { get; private set; }

        // `side`: the team shown on the left (the company's).
        public static void Show(Transform root, SoulTournamentMatch match, SoulTournamentTeam side, Action closed = null)
        {
            if (match == null || !match.Over || root == null) return;
            match.Seen = true;
            var shade = SoulUi.Panel("TournamentVerdict", root, new Color(0, 0, 0, .78f));
            SoulUi.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            shade.transform.SetAsLastSibling();
            var view = shade.gameObject.AddComponent<SoulTournamentVerdict>();
            view.match = match;
            view.left = match.Has(side) ? side : match.A;
            view.right = match.Other(view.left);
            view.closed = closed;
            Showing = true;
            view.Build();
        }

        void OnDestroy() => Showing = false;

        void Build()
        {
            bool onPoints = match.OnPoints, won = match.Winner == left;
            int rows = onPoints ? Steps() : 0;
            float height = 330 + rows * (LineHeight + 10);
            window = SoulUi.Framed("Window", transform, SoulUi.PanelBg, won ? SoulUi.Accent : SoulUi.PanelBorder, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(Width, height);
            var round = SoulUi.Text(window, $"토너먼트 {SoulTournament.RoundName(match.Round)}", 20, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(round.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -54), new Vector2(0, -16));
            var head = SoulUi.Text(window, onPoints ? "판정" : won ? "승리" : "패배", 40, onPoints ? Color.white : won ? SoulUi.Accent : SoulUi.Bad, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -112), new Vector2(0, -52));
            Name(left, new Vector2(0, 1), new Vector2(.5f, 1));
            Name(right, new Vector2(.5f, 1), Vector2.one);
            lines = SoulUi.Rect("Lines", window);
            SoulUi.Place(lines, new Vector2(0, 1), Vector2.one, new Vector2(24, -170 - rows * (LineHeight + 10)), new Vector2(-24, -170));
            var button = SoulUi.Button(window, "확인", SoulUi.TabActive, Close, 24);
            SoulUi.Place((RectTransform)button.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-130, 24), new Vector2(130, 92));
            if (onPoints) StartCoroutine(Count());
        }

        void Name(SoulTournamentTeam team, Vector2 min, Vector2 max)
        {
            var text = SoulUi.Text(window, team.Player ? SoulUi.Colored(team.Name, SoulUi.Accent) : team.Name, 24, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(text, 18);
            text.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(text.rectTransform, min, max, new Vector2(20, -160), new Vector2(-20, -116));
        }

        // How many lines it took: 남은 아군, then 남은 체력, then 가한 피해량 (then the draw).
        int Steps() => match.By == SoulVerdict.Alive ? 1 : match.By == SoulVerdict.Health ? 2 : match.By == SoulVerdict.Damage ? 3 : 4;

        float Value(SoulTournamentTeam team, int step)
        {
            bool a = team == match.A;
            return step == 0 ? (a ? match.AliveA : match.AliveB) : step == 1 ? (a ? match.HealthA : match.HealthB) : step == 2 ? (a ? match.DamageA : match.DamageB) : 0;
        }

        static string Shown(int step, float value) => step == 0 ? $"{value:0}명" : step == 1 ? $"{value:0.0}%" : $"{value:N0}";
        static readonly string[] Titles = { "남은 아군", "남은 체력 합계", "가한 피해량", "추첨" };

        IEnumerator Count()
        {
            int steps = Steps();
            for (int step = 0; step < steps; step++)
            {
                bool deciding = step == steps - 1;
                var row = SoulUi.Framed("Line", lines, SoulKit.CardBg, SoulUi.PanelBorder, 2);
                SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -(step + 1) * (LineHeight + 10) + 10), new Vector2(0, -step * (LineHeight + 10)));
                var title = SoulUi.Text(row, Titles[step], 20, SoulUi.SubText, TextAlignmentOptions.Center);
                SoulUi.Place(title.rectTransform, new Vector2(.35f, 0), new Vector2(.65f, 1), Vector2.zero, Vector2.zero);
                var mine = SoulUi.Text(row, "", 34, Color.white, TextAlignmentOptions.Center);
                mine.fontStyle = FontStyles.Bold;
                SoulUi.Place(mine.rectTransform, Vector2.zero, new Vector2(.35f, 1), Vector2.zero, Vector2.zero);
                var theirs = SoulUi.Text(row, "", 34, Color.white, TextAlignmentOptions.Center);
                theirs.fontStyle = FontStyles.Bold;
                SoulUi.Place(theirs.rectTransform, new Vector2(.65f, 0), Vector2.one, Vector2.zero, Vector2.zero);
                if (step == 3)
                {
                    mine.text = match.Winner == left ? "당첨" : "-";
                    theirs.text = match.Winner == right ? "당첨" : "-";
                }
                else
                {
                    float a = Value(left, step), b = Value(right, step);
                    for (float t = 0; t < CountTime; t += Time.unscaledDeltaTime)
                    {
                        float k = Mathf.SmoothStep(0, 1, t / CountTime);
                        mine.text = Shown(step, a * k);
                        theirs.text = Shown(step, b * k);
                        yield return null;
                    }
                    mine.text = Shown(step, a);
                    theirs.text = Shown(step, b);
                }
                if (deciding)
                {
                    (match.Winner == left ? mine : theirs).color = Win;
                    (match.Winner == left ? theirs : mine).color = Lose;
                    row.GetComponent<Image>().color = SoulUi.Accent;
                    break;
                }
                mine.color = theirs.color = Lose; // a tie: on to the next line
                yield return new WaitForSecondsRealtime(Gap);
            }
            bool won = match.Winner == left;
            var stamp = SoulUi.Text(window, won ? "판정승" : "판정패", 40, won ? SoulUi.Accent : SoulUi.Bad, TextAlignmentOptions.Center);
            stamp.fontStyle = FontStyles.Bold;
            SoulUi.Place(stamp.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -112), new Vector2(0, -52));
            var head = window.GetComponentsInChildren<TextMeshProUGUI>()[1];
            if (head != stamp) head.gameObject.SetActive(false);
        }

        void Close()
        {
            Destroy(gameObject);
            closed?.Invoke();
        }
    }
}
