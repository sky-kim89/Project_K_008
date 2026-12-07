using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 대진표: four rounds and the champion, the winners on through the lines. Drawn into any rect (the village's
    // tournament panel, the arena's bracket after a match). Animated: the results the player has not seen yet
    // (SoulTournament.ShownRound) are played round by round — the winner's row lights, the loser's greys, the winner's
    // name flies up into its place in the next round (or the champion's box) and the line it took turns bright.
    public sealed class SoulTournamentBracket : MonoBehaviour
    {
        public const float BoxHeight = 84, HeadHeight = 40;
        const int Columns = SoulTournament.Rounds + 1;
        const float Gap = .03f, Width = (1 - Gap * (Columns - 1)) / Columns;
        const float LightTime = .4f, FlyTime = .6f, LandTime = .3f;
        static readonly Color Lost = new Color(.45f, .47f, .58f);
        static readonly Color Way = new Color(.62f, .68f, .9f); // a winner's way up
        static readonly Color PlayerBox = new Color(.12f, .11f, .07f, 1f);

        sealed class Row
        {
            public RectTransform Rect;
            public TextMeshProUGUI Name, Power;
            public Image Glow;
            public SoulTournamentTeam Team;
        }

        SoulTournament t;
        RectTransform area;
        readonly Dictionary<(int round, int index, int side), Row> rows = new Dictionary<(int, int, int), Row>();
        readonly Dictionary<(int round, int index), RectTransform> boxes = new Dictionary<(int, int), RectTransform>();
        // a match's way out (its stub and its half of the upright), and the line into each box (by the box)
        readonly Dictionary<(int round, int index), Image[]> ways = new Dictionary<(int, int), Image[]>();
        readonly Dictionary<(int round, int index), Image> into = new Dictionary<(int, int), Image>();
        Row champion;
        RectTransform cup;
        Image cupLine, trophy;
        TextMeshProUGUI crown;

        public bool Playing { get; private set; }
        public System.Action Finished;

        // `animate`: play what the player has not seen yet; otherwise every result as it is.
        public static SoulTournamentBracket Draw(Transform parent, SoulTournament t, bool animate, System.Action finished = null)
        {
            var area = SoulUi.Rect("Bracket", parent);
            SoulUi.Stretch(area);
            var view = area.gameObject.AddComponent<SoulTournamentBracket>();
            view.Finished = finished;
            view.Build(area, t, animate);
            return view;
        }

        static float X(int round) => round * (Width + Gap);
        static int Count(int round) => SoulTournament.Teams >> (round + 1);
        static float Y(int round, int i) => 1 - (i + .5f) / Count(round);

        void Build(RectTransform outer, SoulTournament t, bool animate)
        {
            // the round names on top, the boxes and lines in the field under them
            area = SoulUi.Rect("Field", outer);
            SoulUi.Place(area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -HeadHeight));
            this.t = t = t ?? new SoulTournament(); // none yet: the empty draw
            int done = t.RoundsDone;
            int shown = animate ? Mathf.Min(t.ShownRound, done) : done;
            for (int round = 0; round < SoulTournament.Rounds; round++)
            {
                float x0 = X(round);
                var head = SoulUi.Text(outer, SoulTournament.RoundName(round), 20, round == t.Round && !t.Over ? SoulUi.Accent : SoulUi.SubText, TextAlignmentOptions.Center);
                SoulUi.Place(head.rectTransform, new Vector2(x0, 1), new Vector2(x0 + Width, 1), new Vector2(0, -HeadHeight), Vector2.zero);
                for (int i = 0; i < Count(round); i++)
                {
                    var match = round < t.Bracket.Count ? t.Bracket[round][i] : null;
                    SoulTournamentTeam a = match?.A, b = match?.B;
                    if (match == null && round > 0 && round - 1 < t.Bracket.Count)
                    {
                        a = t.Bracket[round - 1][i * 2].Winner;
                        b = t.Bracket[round - 1][i * 2 + 1].Winner;
                    }
                    bool live = match != null && !match.Over && match.Round == t.Round && !t.Waiting;
                    bool mine = t.PlayerTeam != null && (match != null ? match.Has(t.PlayerTeam) : a == t.PlayerTeam || b == t.PlayerTeam);
                    var box = SoulUi.Framed("Match", area, mine ? PlayerBox : SoulKit.CardBg, live ? SoulUi.Accent : SoulUi.PanelBorder, live ? 3 : 2);
                    float y = Y(round, i);
                    SoulUi.Place(box, new Vector2(x0, y), new Vector2(x0 + Width, y), new Vector2(0, -BoxHeight / 2), new Vector2(0, BoxHeight / 2));
                    boxes[(round, i)] = box;
                    bool decided = match != null && match.Over && round < shown;
                    bool hidden = round > 0 && round - 1 >= shown; // its teams have not come up on screen yet
                    for (int side = 0; side < 2; side++)
                    {
                        var team = side == 0 ? a : b;
                        var row = TeamRow(box, team, side == 0 ? .5f : 0, side == 0 ? 1 : .5f);
                        rows[(round, i, side)] = row;
                        Style(row, decided && match.Winner == team, decided && match.Winner != team, match);
                        if (hidden && row.Rect != null) row.Rect.gameObject.SetActive(false);
                    }
                    if (round < SoulTournament.Rounds - 1) Connector(round, i, decided ? match.Winner : null);
                }
            }
            // the champion
            float cx = X(SoulTournament.Rounds);
            bool crowned = t.Over && shown >= SoulTournament.Rounds;
            crown = SoulUi.Text(outer, "우승", 20, crowned ? SoulTournamentPanel.Gold : SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(crown.rectTransform, new Vector2(cx, 1), new Vector2(cx + Width, 1), new Vector2(0, -HeadHeight), Vector2.zero);
            cup = SoulUi.Framed("Champion", area, SoulKit.CardBg, crowned ? SoulTournamentPanel.Gold : SoulUi.PanelBorder, crowned ? 4 : 2);
            SoulUi.Place(cup, new Vector2(cx, .5f), new Vector2(cx + Width, .5f), new Vector2(0, -BoxHeight / 2), new Vector2(0, BoxHeight / 2));
            cupLine = Line(cx - Gap, cx, .5f, crowned ? SoulTournamentPanel.Gold : SoulUi.PanelBorder);
            champion = TeamRow(cup, t.Champion, 0, 1);
            Style(champion, t.Over, false, null);
            if (!crowned && champion.Rect != null) champion.Rect.gameObject.SetActive(false);
            // the trophy over the champion's box: dim until there is one, then gold in its glow
            trophy = SoulUi.Icon(area, SoulTournamentFx.Trophy, 120, "Trophy");
            SoulUi.Place(trophy.rectTransform, new Vector2(cx + Width / 2, .5f), new Vector2(cx + Width / 2, .5f), new Vector2(-60, BoxHeight / 2 + 10), new Vector2(60, BoxHeight / 2 + 130));
            trophy.color = new Color(.35f, .35f, .42f, .6f);
            if (crowned) Crown(false);

            if (animate && shown < done) StartCoroutine(Play(shown, done));
            else Finished?.Invoke();
        }

        // The champion is known: the trophy lights up in a breathing glow (the company's: light turning behind it too).
        void Crown(bool burst)
        {
            if (trophy == null) return;
            trophy.color = Color.white;
            var at = trophy.rectTransform;
            var glow = SoulUi.Icon(area, SoulTournamentFx.SoftDisc, 200, "TrophyGlow");
            glow.color = new Color(1f, .82f, .35f, .3f);
            SoulUi.Place(glow.rectTransform, at.anchorMin, at.anchorMax, at.offsetMin - new Vector2(40, 40), at.offsetMax + new Vector2(40, 40));
            var pulse = glow.gameObject.AddComponent<SoulFxPulse>();
            pulse.Alpha = .3f;
            glow.transform.SetSiblingIndex(at.GetSiblingIndex());
            if (t.Champion != null && t.Champion.Player)
            {
                var rays = SoulTournamentFx.Rays(glow.rectTransform, Vector2.zero, SoulTournamentPanel.Gold, 12, .05f, 16, 320);
                rays.SetAsFirstSibling();
            }
            SoulTournamentFx.Bob(at, 6, 2);
            if (burst) StartCoroutine(Pop(at));
        }

        Row TeamRow(RectTransform box, SoulTournamentTeam team, float yMin, float yMax)
        {
            var row = new Row { Team = team };
            if (team == null) return row;
            row.Rect = SoulUi.Rect("Team", box);
            SoulUi.Place(row.Rect, new Vector2(0, yMin), new Vector2(1, yMax), Vector2.zero, Vector2.zero);
            row.Glow = row.Rect.gameObject.AddComponent<Image>();
            row.Glow.color = new Color(0, 0, 0, 0);
            row.Name = SoulUi.Text(row.Rect, "", 18, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(row.Name, 13);
            row.Name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(row.Name.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-84, 0));
            row.Power = SoulUi.Text(row.Rect, $"{team.Power}", 15, SoulUi.SubText, TextAlignmentOptions.MidlineRight);
            SoulUi.Place(row.Power.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-10, 0));
            SoulTooltip.Attach(row.Rect, SoulIconSet.Ui("party"), team.Name, () =>
            {
                var lines = new List<SoulLine> { new SoulLine(null, $"전투력 {team.Power}") };
                foreach (var hero in team.Members)
                {
                    var face = SoulPortraits.For(hero);
                    lines.Add(new SoulLine(face ?? SoulIconSet.Ui("race"), $"{hero.Name}  {hero.LevelText}  {hero.Job}") { Face = face != null });
                }
                return lines;
            });
            return row;
        }

        static void Style(Row row, bool won, bool lost, SoulTournamentMatch match)
        {
            if (row.Team == null || row.Name == null) return;
            string name = row.Team.Player ? SoulUi.Colored(row.Team.Name, SoulUi.Accent) : row.Team.Name;
            if (won && match != null && match.OnPoints) name += $"  <size=16>{SoulUi.Colored("판정", SoulUi.Good)}</size>";
            row.Name.text = won ? $"<b>{name}</b>" : name;
            row.Name.color = lost ? Lost : Color.white;
            row.Power.color = lost ? Lost : SoulUi.SubText;
        }

        Color WayColor(SoulTournamentTeam winner) => winner == null ? SoulUi.PanelBorder : winner.Player ? SoulUi.Accent : Way;

        // From a match to the next round's: out to the middle of the gap, up (or down) to its pair's level, on into the box.
        void Connector(int round, int i, SoulTournamentTeam winner)
        {
            float x = X(round) + Width, y = Y(round, i), next = Y(round + 1, i / 2);
            var color = WayColor(winner);
            var stub = Line(x, x + Gap / 2, y, color);
            var upright = SoulUi.Panel("Line", area, color);
            upright.raycastTarget = false;
            SoulUi.Place(upright.rectTransform, new Vector2(x + Gap / 2, Mathf.Min(y, next)), new Vector2(x + Gap / 2, Mathf.Max(y, next)), new Vector2(-1, -1), new Vector2(1, 1));
            ways[(round, i)] = new[] { stub, upright };
            if (i % 2 == 0) into[(round + 1, i / 2)] = Line(x + Gap / 2, x + Gap, next, winner != null ? Way : SoulUi.PanelBorder);
        }

        Image Line(float from, float to, float y, Color color)
        {
            var line = SoulUi.Panel("Line", area, color);
            line.raycastTarget = false;
            SoulUi.Place(line.rectTransform, new Vector2(from, y), new Vector2(to, y), new Vector2(0, -1), new Vector2(0, 1));
            return line;
        }

        // Where a team's row sits in the area: its box's anchors and the half (or the whole, the champion's) it takes.
        static void RowPlace(int round, int i, int side, out Vector2 min, out Vector2 max, out Vector2 offMin, out Vector2 offMax)
        {
            if (round >= SoulTournament.Rounds)
            {
                float cx = X(SoulTournament.Rounds);
                min = new Vector2(cx, .5f); max = new Vector2(cx + Width, .5f);
                offMin = new Vector2(0, -BoxHeight / 2); offMax = new Vector2(0, BoxHeight / 2);
                return;
            }
            float x0 = X(round), y = Y(round, i);
            min = new Vector2(x0, y); max = new Vector2(x0 + Width, y);
            offMin = side == 0 ? Vector2.zero : new Vector2(0, -BoxHeight / 2);
            offMax = side == 0 ? new Vector2(0, BoxHeight / 2) : Vector2.zero;
        }

        sealed class Flight
        {
            public RectTransform Chip;
            public Vector2 FromMin, FromMax, FromOffMin, FromOffMax, ToMin, ToMax, ToOffMin, ToOffMax;
            public Row Target;
            public Image[] Way;
            public Image Into;
            public Color Color;
        }

        IEnumerator Play(int from, int to)
        {
            Playing = true;
            yield return new WaitForSecondsRealtime(.35f);
            for (int round = from; round < to; round++)
            {
                var matches = t.Bracket[round];
                // the winners light up, the losers grey out
                var flights = new List<Flight>();
                foreach (var match in matches)
                {
                    int side = match.Winner == match.A ? 0 : 1;
                    var won = rows[(round, match.Index, side)];
                    var lost = rows[(round, match.Index, 1 - side)];
                    Style(won, true, false, match);
                    Style(lost, false, true, match);
                    var flight = new Flight { Color = WayColor(match.Winner) };
                    RowPlace(round, match.Index, side, out flight.FromMin, out flight.FromMax, out flight.FromOffMin, out flight.FromOffMax);
                    bool last = round + 1 >= SoulTournament.Rounds;
                    RowPlace(round + 1, match.Index / 2, match.Index % 2, out flight.ToMin, out flight.ToMax, out flight.ToOffMin, out flight.ToOffMax);
                    flight.Target = last ? champion : rows.TryGetValue((round + 1, match.Index / 2, match.Index % 2), out var target) ? target : null;
                    ways.TryGetValue((round, match.Index), out flight.Way);
                    if (last) flight.Into = cupLine;
                    else into.TryGetValue((round + 1, match.Index / 2), out flight.Into);
                    flight.Chip = Chip(match.Winner, flight);
                    flight.Chip.gameObject.SetActive(false);
                    flights.Add(flight);
                    if (won.Glow != null) StartCoroutine(Glow(won.Glow, flight.Color));
                }
                AudioManager.Instance?.Play(SfxKey.UI_Click);
                yield return new WaitForSecondsRealtime(LightTime);

                // up they go
                foreach (var flight in flights) flight.Chip.gameObject.SetActive(true);
                for (float time = 0; time < FlyTime; time += Time.unscaledDeltaTime)
                {
                    float k = Mathf.SmoothStep(0, 1, time / FlyTime);
                    foreach (var flight in flights)
                    {
                        Move(flight, k);
                        if (flight.Way != null)
                        {
                            if (k > .05f && flight.Way.Length > 0) flight.Way[0].color = flight.Color;
                            if (k > .4f && flight.Way.Length > 1) flight.Way[1].color = flight.Color;
                        }
                        if (k > .75f && flight.Into != null) flight.Into.color = flight.Color;
                    }
                    yield return null;
                }
                foreach (var flight in flights)
                {
                    Move(flight, 1);
                    Destroy(flight.Chip.gameObject);
                    if (flight.Target?.Rect != null)
                    {
                        flight.Target.Rect.gameObject.SetActive(true);
                        StartCoroutine(Pop(flight.Target.Rect));
                    }
                }
                if (round + 1 >= SoulTournament.Rounds)
                {
                    // the champion's box goes gold
                    cup.GetComponent<Image>().color = SoulTournamentPanel.Gold;
                    cupLine.color = SoulTournamentPanel.Gold;
                    crown.color = SoulTournamentPanel.Gold;
                    StartCoroutine(Pop(cup));
                    Crown(true);
                    AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
                }
                yield return new WaitForSecondsRealtime(LandTime);
            }
            t.ShownRound = Mathf.Max(t.ShownRound, to);
            Playing = false;
            Finished?.Invoke();
        }

        RectTransform Chip(SoulTournamentTeam team, Flight flight)
        {
            var chip = SoulUi.Framed("Flying", area, team.Player ? PlayerBox : SoulKit.CardBg, flight.Color, 3);
            var name = SoulUi.Text(chip, $"<b>{(team.Player ? SoulUi.Colored(team.Name, SoulUi.Accent) : team.Name)}</b>", 18, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(name, 13);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-10, 0));
            chip.SetAsLastSibling();
            Move(flight, 0, chip);
            return chip;
        }

        static void Move(Flight flight, float k, RectTransform chip = null)
        {
            chip = chip != null ? chip : flight.Chip;
            chip.anchorMin = Vector2.Lerp(flight.FromMin, flight.ToMin, k);
            chip.anchorMax = Vector2.Lerp(flight.FromMax, flight.ToMax, k);
            chip.offsetMin = Vector2.Lerp(flight.FromOffMin, flight.ToOffMin, k);
            chip.offsetMax = Vector2.Lerp(flight.FromOffMax, flight.ToOffMax, k);
            chip.localScale = Vector3.one * (1 + .12f * Mathf.Sin(k * Mathf.PI)); // lifted on the way
        }

        static IEnumerator Glow(Image glow, Color color)
        {
            for (float time = 0; time < LightTime + FlyTime; time += Time.unscaledDeltaTime)
            {
                if (glow == null) yield break;
                float k = time / (LightTime + FlyTime);
                glow.color = new Color(color.r, color.g, color.b, .35f * Mathf.Sin(Mathf.Min(1, k * 2.5f) * Mathf.PI * .5f) * (1 - k * .6f));
                yield return null;
            }
            if (glow != null) glow.color = new Color(color.r, color.g, color.b, .12f);
        }

        static IEnumerator Pop(RectTransform rect)
        {
            for (float time = 0; time < LandTime; time += Time.unscaledDeltaTime)
            {
                if (rect == null) yield break;
                float k = time / LandTime;
                rect.localScale = Vector3.one * (1 + .18f * (1 - k) * Mathf.Sin(k * Mathf.PI * 2 + Mathf.PI * .5f));
                yield return null;
            }
            if (rect != null) rect.localScale = Vector3.one;
        }
    }
}
