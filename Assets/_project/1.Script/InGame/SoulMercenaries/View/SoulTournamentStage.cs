using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The company's tournament match on screen, from the arena's opening to the bracket after it (SoulHudView adds it
    // when the trip on screen is the tournament's):
    //   개막 — "토너먼트 시작!" (later rounds: "8강 시작!"), the two teams face to face, 3 · 2 · 1 · 전투 시작 — only
    //          then is the match fought (SoulTournamentMatch.Started);
    //   종료 — "경기 종료" (KO / 시간 종료), on points the verdict's count (SoulTournamentVerdict);
    //   결과 — 승리 / 우승 / 패배: the title punched in, light turning behind it, sparks and confetti on a win, the tokens
    //          counted up, the next opponent or the final place;
    //   대진표 — the results moving up (SoulTournamentBracket), then 다음 경기 (the next round's arena) or 마을로 once the
    //          company is done. There is no other way out of the arena while the tournament goes on.
    public sealed class SoulTournamentStage : MonoBehaviour
    {
        static readonly Color Gold = SoulTournamentPanel.Gold, Go = new Color(.2f, .5f, .28f);
        static readonly Color[] Confetti =
        {
            new Color(1f, .82f, .35f), new Color(.45f, .85f, .45f), new Color(.45f, .75f, 1f), new Color(.95f, .45f, .4f), new Color(.85f, .6f, 1f), Color.white,
        };

        SoulGameplayController controller;
        Transform root;
        SoulTournamentMatch match;
        bool ending;

        SoulCampaign Campaign => SoulCampaign.Current;
        SoulTournament Tournament => Campaign?.Tournament;

        public static SoulTournamentStage Attach(GameObject host, SoulGameplayController controller, Transform root)
        {
            var stage = host.AddComponent<SoulTournamentStage>();
            stage.controller = controller;
            stage.root = root;
            return stage;
        }

        void Start()
        {
            var tournament = Tournament;
            if (tournament == null) return;
            foreach (var round in tournament.Bracket)
                foreach (var fought in round)
                    if (fought.Session != null && fought.Session == controller.Session) match = fought;
            if (match == null) return;
            if (match.Over && match.Seen) { ending = true; ShowBracket(); } // back on a match already shown
            else if (!match.Over && !match.Started) StartCoroutine(Opening());
        }

        void Update()
        {
            if (match == null || ending || !match.Over || match.Seen) return;
            ending = true;
            match.Seen = true;
            StartCoroutine(Ending());
        }

        // ── 개막 ──

        IEnumerator Opening()
        {
            var tournament = Tournament;
            var layer = Layer("TournamentOpening", false);
            var band = SoulUi.Panel("Band", layer, new Color(.03f, .03f, .06f, .82f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -190), new Vector2(0, 190));
            var edgeTop = SoulUi.Panel("Edge", band.transform, Gold);
            SoulUi.Place(edgeTop.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -4), Vector2.zero);
            var edgeBottom = SoulUi.Panel("Edge", band.transform, Gold);
            SoulUi.Place(edgeBottom.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));

            var league = SoulTournamentPanel.TierIcon(layer, tournament.Tier, 72); // the league's badge over the title, inside the band
            SoulUi.Place(league.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-36, 112), new Vector2(36, 184));
            string head = match.Round == 0 ? "토너먼트 시작!" : $"{SoulTournament.RoundName(match.Round)} 시작!";
            var title = SoulUi.Text(layer, head, 72, Color.white, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-700, 10), new Vector2(700, 124));

            var mine = match.Has(tournament.PlayerTeam) ? tournament.PlayerTeam : match.A;
            var theirs = match.Other(mine);
            var left = Side(layer, mine, TextAlignmentOptions.Right, SoulUi.Accent);
            var right = Side(layer, theirs, TextAlignmentOptions.Left, SoulUi.Bad);
            var versus = SoulUi.Text(layer, "VS", 54, SoulUi.Bad, TextAlignmentOptions.Center);
            versus.fontStyle = FontStyles.Bold | FontStyles.Italic;
            SoulUi.Place(versus.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-90, -150), new Vector2(90, -40));
            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);

            // in: the band opens, the title punches, the names slide in from the sides to their places
            Vector2 leftAt = left.anchoredPosition, rightAt = right.anchoredPosition;
            for (float time = 0; time < .45f; time += Time.unscaledDeltaTime)
            {
                float k = time / .45f, ease = 1 - (1 - k) * (1 - k);
                band.rectTransform.localScale = new Vector3(1, Mathf.Lerp(.05f, 1, ease), 1);
                title.rectTransform.localScale = Vector3.one * Punch(k);
                left.anchoredPosition = leftAt + new Vector2(Mathf.Lerp(-900, 0, ease), 0);
                right.anchoredPosition = rightAt + new Vector2(Mathf.Lerp(900, 0, ease), 0);
                versus.rectTransform.localScale = Vector3.one * Mathf.Lerp(3, 1, ease);
                yield return null;
            }
            band.rectTransform.localScale = Vector3.one;
            title.rectTransform.localScale = left.localScale = right.localScale = Vector3.one;
            left.anchoredPosition = leftAt;
            right.anchoredPosition = rightAt;
            versus.rectTransform.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(1.5f);

            // the count
            league.gameObject.SetActive(false);
            left.gameObject.SetActive(false);
            right.gameObject.SetActive(false);
            versus.gameObject.SetActive(false);
            foreach (var count in new[] { "3", "2", "1", "전투 시작!" })
            {
                bool go = count.Length > 1;
                title.text = count;
                title.color = go ? Gold : Color.white;
                title.fontSize = SoulUi.ReadableSize(go ? 80 : 110);
                AudioManager.Instance?.Play(go ? SfxKey.SKILL_WarBanner : SfxKey.UI_Click);
                if (go) match.Started = true;
                float span = go ? .8f : .6f;
                for (float time = 0; time < span; time += Time.unscaledDeltaTime)
                {
                    float k = time / span;
                    title.rectTransform.localScale = Vector3.one * (go ? Punch(Mathf.Min(1, k * 2)) : Mathf.Lerp(1.6f, .9f, Mathf.Sqrt(k)));
                    title.alpha = go ? 1 : 1 - Mathf.Max(0, k - .7f) / .3f;
                    yield return null;
                }
            }
            match.Started = true;
            yield return Fade(layer, .3f);
        }

        // A team's name and power on its side of the 'VS'.
        RectTransform Side(Transform layer, SoulTournamentTeam team, TextAlignmentOptions align, Color color)
        {
            bool leftSide = align == TextAlignmentOptions.Right;
            var holder = SoulUi.Rect("Side", layer);
            SoulUi.Place(holder, new Vector2(.5f, .5f), new Vector2(.5f, .5f), leftSide ? new Vector2(-760, -160) : new Vector2(110, -160), leftSide ? new Vector2(-110, -30) : new Vector2(760, -30));
            var name = SoulUi.Text(holder, $"<b>{team.Name}</b>", 40, color, leftSide ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft);
            SoulUi.FitLine(name, 24);
            SoulUi.Place(name.rectTransform, new Vector2(0, .4f), Vector2.one, Vector2.zero, Vector2.zero);
            var power = SoulUi.Text(holder, $"전투력 {team.Power}", 22, SoulUi.SubText, leftSide ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft);
            SoulUi.Place(power.rectTransform, Vector2.zero, new Vector2(1, .4f), Vector2.zero, Vector2.zero);
            return holder;
        }

        // ── 종료 ──

        IEnumerator Ending()
        {
            yield return new WaitForSecondsRealtime(.8f); // the last blow lands first
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            var layer = Layer("TournamentEnd", true);
            var shade = layer.GetComponent<Image>();
            var band = SoulUi.Panel("Band", layer, new Color(.03f, .03f, .06f, .85f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -130), new Vector2(0, 130));
            var title = SoulUi.Text(layer, "경기 종료", 80, Color.white, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-700, -20), new Vector2(700, 100));
            var how = SoulUi.Text(layer, match.By == SoulVerdict.Knockout ? "K.O." : "시간 종료 — 판정", 30, match.By == SoulVerdict.Knockout ? SoulUi.Bad : SoulUi.SubText, TextAlignmentOptions.Center);
            how.fontStyle = FontStyles.Bold;
            SoulUi.Place(how.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-600, -100), new Vector2(600, -30));
            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
            for (float time = 0; time < 1.8f; time += Time.unscaledDeltaTime)
            {
                float k = time / 1.8f;
                shade.color = new Color(0, 0, 0, Mathf.Min(.45f, time * 1.2f));
                band.rectTransform.localScale = new Vector3(1, Mathf.Min(1, time * 5), 1);
                title.rectTransform.localScale = Vector3.one * Punch(Mathf.Min(1, time / .35f));
                how.alpha = Mathf.Clamp01((time - .3f) * 4);
                yield return null;
            }
            Destroy(layer.gameObject);
            if (match.OnPoints) SoulTournamentVerdict.Show(root, match, Tournament.PlayerTeam, ShowResult);
            else ShowResult();
        }

        // ── 결과 ──

        void ShowResult() => StartCoroutine(Result());

        IEnumerator Result()
        {
            var tournament = Tournament;
            bool won = match.Winner == tournament.PlayerTeam;
            bool champion = won && match.Round >= SoulTournament.Rounds - 1;
            int tokens = tournament.Settled ? tournament.TokensWon : won ? SoulCampaign.WinTokens(tournament.Tier) : 0;
            var accent = won ? Gold : SoulUi.Bad;

            var layer = Layer("TournamentResult", true);
            layer.GetComponent<Image>().color = new Color(0, 0, 0, .8f);
            RectTransform rays = null;
            if (won)
            {
                rays = SoulUi.Rect("Rays", layer);
                rays.anchorMin = rays.anchorMax = new Vector2(.5f, .5f);
                rays.anchoredPosition = new Vector2(0, 120);
                rays.sizeDelta = Vector2.zero;
                for (int i = 0; i < 12; i++)
                {
                    var ray = SoulUi.Panel("Ray", rays, new Color(Gold.r, Gold.g, Gold.b, champion ? .14f : .09f));
                    ray.raycastTarget = false;
                    ray.rectTransform.sizeDelta = new Vector2(i % 2 == 0 ? 70 : 34, 2400);
                    ray.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 15);
                }
            }
            float height = tournament.Settled ? (tournament.Promoted ? 700 : 640) : 600;
            var window = SoulUi.Framed("Window", layer, SoulUi.PanelBg, accent, 4);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(1000, height);
            var glow = SoulUi.Panel("Glow", window, new Color(accent.r, accent.g, accent.b, .1f), true);
            glow.raycastTarget = false;
            SoulUi.Place(glow.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -230), new Vector2(-8, -8));

            var round = SoulTournamentPanel.TierLine(window, tournament.Tier, $"토너먼트  ·  {SoulTournament.RoundName(match.Round)}", 22, SoulUi.SubText, 48);
            SoulUi.Place(round, new Vector2(0, 1), Vector2.one, new Vector2(0, -70), new Vector2(0, -16));
            var title = SoulUi.Text(window, champion ? "우승!" : won ? "승리!" : "패배", champion ? 110 : 96, accent, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -196), new Vector2(0, -64));
            var other = match.Other(tournament.PlayerTeam);
            string kind = match.OnPoints ? (won ? "판정승" : "판정패") : (won ? "KO 승" : "KO 패");
            var versus = SoulUi.Text(window, $"{SoulUi.Colored(tournament.PlayerTeam.Name, SoulUi.Accent)}  <size=70%>vs</size>  {other.Name}    {SoulUi.Colored($"<b>{kind}</b>", accent)}", 26, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(versus, 18);
            SoulUi.Place(versus.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -250), new Vector2(-30, -200));

            // the tokens, counted up
            var purse = SoulUi.Framed("Tokens", window, SoulKit.CardBg, tokens > 0 ? Gold : SoulUi.PanelBorder, 2);
            SoulUi.Place(purse, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-300, -380), new Vector2(300, -270));
            var coin = SoulUi.Icon(purse, SoulIconSet.Ui("leader"), 76, "Coin");
            SoulUi.Place(coin.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(24, -38), new Vector2(100, 38));
            var label = SoulUi.Text(purse, tournament.Settled ? "획득 토큰 합계" : "토너먼트 토큰", 20, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(label.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(120, 0), new Vector2(-20, -6));
            var have = SoulUi.Text(purse, $"보유 {Campaign.Tokens}", 18, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(have.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(120, 6), new Vector2(-20, 0));
            var amount = SoulUi.Text(purse, "+0", 54, tokens > 0 ? Gold : SoulUi.SubText, TextAlignmentOptions.MidlineRight);
            amount.fontStyle = FontStyles.Bold;
            SoulUi.Place(amount.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-24, 0));

            // what comes next: the next opponent, or the finish
            var lines = new List<string>();
            if (tournament.Settled)
            {
                lines.Add($"최종 성적 {SoulUi.Colored(SoulTournament.PlaceName(tournament.Place), accent)}   ·   승점 +{tournament.PointsWon}");
            }
            else if (tournament.NextFoe is SoulTournamentTeam next)
                lines.Add($"다음 경기  {SoulUi.Colored(SoulTournament.RoundName(match.Round + 1), Gold)}   vs   {SoulUi.Colored(next.Name, SoulUi.Bad)}  <size=80%>{SoulUi.Colored($"전투력 {next.Power}", SoulUi.SubText)}</size>");
            var info = SoulUi.Text(window, string.Join("\n", lines), 24, Color.white, TextAlignmentOptions.Top);
            SoulUi.Place(info.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -(height - 110)), new Vector2(-30, -400));
            if (tournament.Settled && tournament.Promoted)
            {
                // up a league: the new league's badge
                var up = SoulTournamentPanel.TierLine(window, Campaign.TournamentTier, SoulUi.Colored("<b>승급!</b>", SoulUi.Good), 28, Color.white, 64);
                SoulUi.Place(up, new Vector2(0, 1), Vector2.one, new Vector2(0, -526), new Vector2(0, -446));
            }

            var button = SoulUi.Button(window, "대진표", SoulUi.TabActive, () => { Destroy(layer.gameObject); ShowBracket(); }, 26, SoulIconSet.Ui("map"));
            SoulUi.Place((RectTransform)button.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-170, 24), new Vector2(170, 100));
            button.gameObject.SetActive(false);

            AudioManager.Instance?.Play(won ? SfxKey.SKILL_WarBanner : SfxKey.UI_Click_Back);
            var sparks = won ? Sparks(window, champion ? 22 : 14) : null;
            var falling = won ? Confettis(layer, champion ? 70 : 40) : null;

            for (float time = 0; window != null; time += Time.unscaledDeltaTime)
            {
                float pop = Mathf.Min(1, time / .4f);
                window.localScale = Vector3.one * Mathf.Lerp(.6f, 1, 1 - (1 - pop) * (1 - pop));
                title.rectTransform.localScale = Vector3.one * (won ? Punch(Mathf.Min(1, time / .45f)) * (1 + .03f * Mathf.Sin(time * 3)) : Mathf.Lerp(1.4f, 1, pop));
                if (rays != null) { rays.localRotation = Quaternion.Euler(0, 0, time * 12); rays.localScale = Vector3.one * Mathf.Min(1, time * 2); }
                if (sparks != null) MoveSparks(sparks, time);
                if (falling != null) MoveConfetti(falling, time);
                float count = Mathf.Clamp01((time - .5f) / .8f);
                amount.text = $"+{Mathf.RoundToInt(tokens * Mathf.SmoothStep(0, 1, count))}";
                if (count >= 1 && !button.gameObject.activeSelf) button.gameObject.SetActive(true);
                yield return null;
            }
        }

        // ── 대진표 ──

        void ShowBracket()
        {
            var tournament = Tournament;
            var layer = Layer("TournamentBracket", true);
            layer.GetComponent<Image>().color = new Color(0, 0, 0, .8f);
            var box = SoulUi.Framed("Window", layer, SoulUi.PanelBg, SoulUi.Accent, 3);
            SoulUi.Stretch(box, 24);
            var solid = SoulUi.Panel("Body", box, new Color(.045f, .05f, .09f, 1f), true);
            solid.raycastTarget = false;
            SoulUi.Stretch(solid.rectTransform, 3);
            var header = SoulUi.Panel("Header", box, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(6, -96), new Vector2(-6, -6));
            var icon = SoulTournamentPanel.TierIcon(header, tournament.Tier, 76);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -38), new Vector2(90, 38));
            var title = SoulUi.Text(header, "대진표", 32, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(100, 0), new Vector2(-20, 0));

            var body = SoulUi.Rect("Pane", box);
            SoulUi.Place(body, Vector2.zero, Vector2.one, new Vector2(24, 112), new Vector2(-24, -110));
            var footer = SoulUi.Row(box, 72, 12);
            SoulUi.Place(footer, Vector2.zero, new Vector2(1, 0), new Vector2(24, 18), new Vector2(-24, 90));
            var status = SoulUi.Text(footer, Status(tournament), 24, Color.white);
            SoulUi.FitLine(status, 16);
            SoulUi.Layout(status.gameObject, -1, -1, 1);
            bool next = tournament.Waiting;
            Button go = null;
            go = SoulUi.Button(footer, next ? $"다음 경기 · {SoulTournament.RoundName(tournament.Round)}" : "마을로", next ? Go : SoulUi.TabActive, () =>
            {
                go.interactable = false;
                if (Tournament != null) Tournament.ShownRound = Mathf.Max(Tournament.ShownRound, Tournament.RoundsDone); // (skipped: not played again)
                if (Tournament != null && Tournament.Waiting) Campaign.NextTournamentRound(); // the new round's arena: the scene reloads on it
                else controller.ReturnToVillage();
            }, 26, SoulIconSet.Ui(next ? "exit" : "map"));
            SoulUi.Layout(go.gameObject, 360, 72);
            // the button works from the start: the results moving up are to be watched, not waited for
            SoulTournamentBracket.Draw(body, tournament, true);
        }

        string Status(SoulTournament t)
        {
            if (t.Waiting && t.NextFoe is SoulTournamentTeam next)
                return $"{SoulUi.Colored(SoulTournament.RoundName(t.Round), Gold)} 상대  {SoulUi.Colored(next.Name, SoulUi.Bad)}  <size=80%>{SoulUi.Colored($"전투력 {next.Power}", SoulUi.SubText)}</size>";
            var parts = new List<string>();
            if (t.Settled) parts.Add(SoulUi.Colored($"{SoulTournament.PlaceName(t.Place)} · 승점 +{t.PointsWon} · 토큰 {t.TokensWon}개", SoulUi.Accent) + (t.Promoted ? "   " + SoulUi.Colored("등급 승급!", SoulUi.Good) : ""));
            if (t.Over) parts.Add($"우승 {t.Champion.Name}");
            return string.Join("   ·   ", parts);
        }

        // ── pieces ──

        // A full-screen layer over the HUD (blocking clicks or not); destroyed, never pooled away.
        RectTransform Layer(string name, bool block)
        {
            var shade = SoulUi.Panel(name, root, new Color(0, 0, 0, 0));
            shade.raycastTarget = block;
            SoulUi.Stretch(shade.rectTransform);
            shade.transform.SetAsLastSibling();
            return shade.rectTransform;
        }

        static IEnumerator Fade(RectTransform layer, float time)
        {
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < time && layer != null; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - t / time;
                yield return null;
            }
            if (layer != null) Destroy(layer.gameObject);
        }

        // In past full size and back: 0 → 1 gives .4 → 1.15 → 1.
        static float Punch(float k) => k < .7f ? Mathf.Lerp(.4f, 1.15f, k / .7f) : Mathf.Lerp(1.15f, 1f, (k - .7f) / .3f);

        sealed class Bit { public RectTransform Rect; public Vector2 Start, Velocity; public float Spin, Delay; }

        static List<Bit> Sparks(RectTransform window, int count)
        {
            var bits = new List<Bit>();
            for (int i = 0; i < count; i++)
            {
                var spark = SoulUi.Icon(window, SoulSprites.Diamond, Random.Range(18, 30), "Spark");
                spark.color = Random.value < .7f ? Gold : Color.white;
                spark.rectTransform.anchorMin = spark.rectTransform.anchorMax = new Vector2(.5f, 1);
                float angle = i * Mathf.PI * 2 / count + Random.Range(-.2f, .2f);
                bits.Add(new Bit { Rect = spark.rectTransform, Start = new Vector2(0, -130), Velocity = new Vector2(Mathf.Cos(angle) * 620, Mathf.Sin(angle) * 300) * Random.Range(.7f, 1.2f), Spin = Random.Range(200, 500) });
            }
            return bits;
        }

        static void MoveSparks(List<Bit> bits, float time)
        {
            float t = Mathf.Clamp01(time / .9f);
            foreach (var bit in bits)
            {
                if (bit.Rect == null) continue;
                bit.Rect.anchoredPosition = bit.Start + bit.Velocity * t * (1 - t * .45f);
                bit.Rect.localScale = Vector3.one * (1 - t);
                bit.Rect.localRotation = Quaternion.Euler(0, 0, time * bit.Spin);
            }
        }

        static List<Bit> Confettis(RectTransform layer, int count)
        {
            var bits = new List<Bit>();
            for (int i = 0; i < count; i++)
            {
                var piece = SoulUi.Panel("Confetti", layer, Confetti[Random.Range(0, Confetti.Length)]);
                piece.raycastTarget = false;
                var rect = piece.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                rect.sizeDelta = new Vector2(Random.Range(10, 16), Random.Range(18, 28));
                bits.Add(new Bit { Rect = rect, Start = new Vector2(Random.Range(-1000f, 1000f), Random.Range(40f, 300f)), Velocity = new Vector2(Random.Range(-60f, 60f), -Random.Range(180f, 320f)), Spin = Random.Range(-400f, 400f), Delay = Random.Range(0, 1.2f) });
            }
            return bits;
        }

        static void MoveConfetti(List<Bit> bits, float time)
        {
            foreach (var bit in bits)
            {
                if (bit.Rect == null) continue;
                float t = Mathf.Max(0, time - bit.Delay);
                // falls through the screen, swaying; starts over at the top
                float fall = (t * -bit.Velocity.y) % 1500;
                bit.Rect.anchoredPosition = new Vector2(bit.Start.x + bit.Velocity.x * Mathf.Sin(t * 2 + bit.Start.x), bit.Start.y - fall);
                bit.Rect.localRotation = Quaternion.Euler(0, 0, t * bit.Spin);
                bit.Rect.localScale = new Vector3(Mathf.Cos(t * 5 + bit.Start.y), 1, 1);
            }
        }
    }
}
