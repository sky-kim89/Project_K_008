using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The company's tournament match on screen, from the arena's opening to the bracket after it (SoulHudView adds it
    // when the trip on screen is the tournament's):
    //   개막 — "토너먼트 시작!" (later rounds: "8강 시작!", the final "결승전!"), the two teams face to face with their
    //          faces and 작전, 3 · 2 · 1 · 전투 시작 — only then is the match fought (SoulTournamentMatch.Started);
    //   종료 — "경기 종료" (KO / 시간 종료), on points the verdict's count (SoulTournamentVerdict);
    //   결과 — 승리 / 패배: a flash, the title punched in (패배 drops and shakes, the place stamped beside it), light and
    //          confetti on a win; our five popping in (the fallen greyed, the MVP crowned with its damage), the road to
    //          the cup with our mark moving on, the tokens counted up, then the next opponent or (out) the league bar;
    //   우승 — a ceremony of its own: the trophy rising in turning light, fireworks and confetti, the five on the podium,
    //          the rewards counted up, the league bar (a new league's badge on a promotion);
    //   대진표 — the results moving up (SoulTournamentBracket), then 다음 경기 (the next round's arena) or 마을로 once the
    //          company is done. There is no other way out of the arena while the tournament goes on.
    public sealed class SoulTournamentStage : MonoBehaviour
    {
        static readonly Color Gold = SoulTournamentPanel.Gold, Go = new Color(.2f, .5f, .28f);
        static readonly Color Fallen = new Color(.42f, .42f, .48f, 1f);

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
            bool final = match.Round >= SoulTournament.Rounds - 1;
            var layer = Layer("TournamentOpening", false);
            var band = SoulUi.Panel("Band", layer, new Color(.03f, .03f, .06f, .84f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -240), new Vector2(0, 240));
            var edgeTop = SoulUi.Panel("Edge", band.transform, Gold);
            SoulUi.Place(edgeTop.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -4), Vector2.zero);
            var edgeBottom = SoulUi.Panel("Edge", band.transform, Gold);
            SoulUi.Place(edgeBottom.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));

            var league = SoulTournamentPanel.TierIcon(layer, tournament.Tier, 80); // the league's badge over the title, inside the band
            SoulUi.Place(league.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-40, 142), new Vector2(40, 222));
            string head = match.Round == 0 ? "토너먼트 시작!" : final ? "결승전!" : $"{SoulTournament.RoundName(match.Round)} 시작!";
            var title = SoulUi.Text(layer, head, 72, final ? Gold : Color.white, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-700, 26), new Vector2(700, 140));

            var mine = match.Has(tournament.PlayerTeam) ? tournament.PlayerTeam : match.A;
            var theirs = match.Other(mine);
            var left = Side(layer, mine, true, SoulUi.Accent);
            var right = Side(layer, theirs, false, SoulUi.Bad);
            var versus = SoulUi.Text(layer, "VS", 64, SoulUi.Bad, TextAlignmentOptions.Center);
            versus.fontStyle = FontStyles.Bold | FontStyles.Italic;
            SoulUi.Place(versus.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-100, -150), new Vector2(100, -30));
            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);

            // in: the band opens, the title punches, the teams slide in from the sides to their places, the VS slams
            Vector2 leftAt = left.anchoredPosition, rightAt = right.anchoredPosition;
            bool slammed = false;
            for (float time = 0; time < .5f; time += Time.unscaledDeltaTime)
            {
                float k = time / .5f, ease = 1 - (1 - k) * (1 - k);
                band.rectTransform.localScale = new Vector3(1, Mathf.Lerp(.05f, 1, ease), 1);
                title.rectTransform.localScale = Vector3.one * SoulTournamentFx.Punch(k);
                left.anchoredPosition = leftAt + new Vector2(Mathf.Lerp(-1000, 0, ease), 0);
                right.anchoredPosition = rightAt + new Vector2(Mathf.Lerp(1000, 0, ease), 0);
                versus.rectTransform.localScale = Vector3.one * Mathf.Lerp(3, 1, ease);
                if (!slammed && k > .8f)
                {
                    slammed = true;
                    SoulTournamentFx.Shockwave(layer, new Vector2(0, -90), new Color(1, .45f, .4f, .8f), 120);
                    AudioManager.Instance?.Play(SfxKey.SKILL_Shockwave);
                }
                yield return null;
            }
            band.rectTransform.localScale = Vector3.one;
            title.rectTransform.localScale = left.localScale = right.localScale = Vector3.one;
            left.anchoredPosition = leftAt;
            right.anchoredPosition = rightAt;
            versus.rectTransform.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(1.7f);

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
                AudioManager.Instance?.Play(go ? SfxKey.SKILL_BattleCry : SfxKey.UI_Click);
                if (go)
                {
                    match.Started = true;
                    SoulTournamentFx.Flash(layer, new Color(1, .95f, .8f, .35f), .3f);
                    SoulTournamentFx.Shockwave(layer, new Vector2(0, 80), new Color(Gold.r, Gold.g, Gold.b, .9f), 160, .5f);
                }
                float span = go ? .8f : .6f;
                for (float time = 0; time < span; time += Time.unscaledDeltaTime)
                {
                    float k = time / span;
                    title.rectTransform.localScale = Vector3.one * (go ? SoulTournamentFx.Punch(Mathf.Min(1, k * 2)) : Mathf.Lerp(1.6f, .9f, Mathf.Sqrt(k)));
                    title.alpha = go ? 1 : 1 - Mathf.Max(0, k - .7f) / .3f;
                    yield return null;
                }
            }
            match.Started = true;
            yield return Fade(layer, .3f);
        }

        // A team on its side of the 'VS': its name, its power and 작전, its five faces.
        RectTransform Side(Transform layer, SoulTournamentTeam team, bool leftSide, Color color)
        {
            var holder = SoulUi.Rect("Side", layer);
            SoulUi.Place(holder, new Vector2(.5f, .5f), new Vector2(.5f, .5f), leftSide ? new Vector2(-820, -232) : new Vector2(130, -232), leftSide ? new Vector2(-130, -20) : new Vector2(820, -20));
            var name = SoulUi.Text(holder, $"<b>{team.Name}</b>", 40, color, leftSide ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft);
            SoulUi.FitLine(name, 24);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -62), Vector2.zero);
            var plan = match.PlanOf(team);
            var power = SoulUi.Text(holder, $"전투력 {team.Power}" + (plan != null ? "  ·  작전 " + SoulUi.Colored(SoulDuelPlans.Name(plan.Value), Gold) : ""), 22, SoulUi.SubText, leftSide ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(power, 18);
            SoulUi.Place(power.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -104), new Vector2(0, -64));
            var faces = SoulUi.Rect("Faces", holder);
            SoulUi.Place(faces, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 96));
            var layout = SoulUi.Horizontal(faces.gameObject, 10);
            layout.childAlignment = leftSide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            foreach (var hero in team.Members)
            {
                var face = SoulUi.Portrait(faces, SoulPortraits.For(hero), 88, SoulIconSet.Ui("race"), 2.4f, .34f);
                face.GetComponent<Image>().color = color;
                SoulKit.JobBadge(face, hero, 26);
            }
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
            bool knockout = match.By == SoulVerdict.Knockout;
            var how = SoulUi.Text(layer, knockout ? "K.O." : "시간 종료 — 판정", knockout ? 44 : 30, knockout ? SoulUi.Bad : SoulUi.SubText, TextAlignmentOptions.Center);
            how.fontStyle = knockout ? FontStyles.Bold | FontStyles.Italic : FontStyles.Bold;
            SoulUi.Place(how.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-600, -110), new Vector2(600, -30));
            AudioManager.Instance?.Play(knockout ? SfxKey.SKILL_BossSlam : SfxKey.SKILL_WarBanner);
            if (knockout) SoulTournamentFx.Flash(layer, new Color(1, 1, 1, .45f), .35f);
            for (float time = 0; time < 1.8f; time += Time.unscaledDeltaTime)
            {
                shade.color = new Color(0, 0, 0, Mathf.Min(.45f, time * 1.2f));
                band.rectTransform.localScale = new Vector3(1, Mathf.Min(1, time * 5), 1);
                title.rectTransform.localScale = Vector3.one * SoulTournamentFx.Punch(Mathf.Min(1, time / .35f));
                how.alpha = Mathf.Clamp01((time - .3f) * 4);
                how.rectTransform.localScale = Vector3.one * (knockout ? Mathf.Lerp(2.2f, 1, Mathf.Clamp01((time - .3f) * 5)) : 1);
                yield return null;
            }
            Destroy(layer.gameObject);
            if (match.OnPoints) SoulTournamentVerdict.Show(root, match, Tournament.PlayerTeam, ShowResult);
            else ShowResult();
        }

        // ── 결과 ──

        void ShowResult()
        {
            bool won = match.Winner == Tournament.PlayerTeam;
            StartCoroutine(won && match.Round >= SoulTournament.Rounds - 1 ? Champion() : Result(won));
        }

        IEnumerator Result(bool won)
        {
            var tournament = Tournament;
            int tokens = tournament.Settled ? tournament.TokensWon : won ? SoulCampaign.WinTokens(tournament.Tier) : 0;
            var accent = won ? Gold : SoulUi.Bad;

            var layer = Layer("TournamentResult", true);
            layer.GetComponent<Image>().color = new Color(0, 0, 0, won ? .78f : .86f);
            const float height = 920, titleY = height / 2 - 126; // the title's centre from the window's
            if (won) SoulTournamentFx.Rays(layer, new Vector2(0, titleY), Gold, 14, .035f, 12, 1600);
            var window = SoulUi.Framed("Window", layer, SoulUi.PanelBg, accent, 4);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(1120, height);
            var glow = SoulUi.Panel("Glow", window, new Color(accent.r, accent.g, accent.b, .12f), true);
            glow.raycastTarget = false;
            SoulUi.Place(glow.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -240), new Vector2(-8, -8));

            var round = SoulTournamentPanel.TierLine(window, tournament.Tier, $"토너먼트  ·  {SoulTournament.RoundName(match.Round)}", 22, SoulUi.SubText, 48);
            SoulUi.Place(round, new Vector2(0, 1), Vector2.one, new Vector2(0, -66), new Vector2(0, -14));
            var title = SoulUi.Text(window, won ? "승리!" : "패배", 104, accent, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -192), new Vector2(0, -60));
            var other = match.Other(tournament.PlayerTeam);
            string kind = match.OnPoints ? (won ? "판정승" : "판정패") : (won ? "KO 승" : "KO 패");
            var versus = SoulUi.Text(window, $"{SoulUi.Colored(tournament.PlayerTeam.Name, SoulUi.Accent)}  <size=70%>vs</size>  {other.Name}    {SoulUi.Colored($"<b>{kind}</b>", accent)}", 26, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(versus, 18);
            SoulUi.Place(versus.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -240), new Vector2(-30, -194));
            RectTransform stamp = null;
            if (!won && tournament.Settled) stamp = Stamp(window, SoulTournament.PlaceName(tournament.Place), new Vector2(290, titleY));

            // our five, the road to the cup, the tokens
            var team = TeamRow(window, 110, .45f, true);
            SoulUi.Place(team, new Vector2(0, 1), Vector2.one, new Vector2(40, -466), new Vector2(-40, -276));
            var road = Road(window, won, 1.1f);
            SoulUi.Place(road, new Vector2(0, 1), Vector2.one, new Vector2(80, -596), new Vector2(-80, -486));
            var purse = Purse(window, tokens, 1.5f);
            SoulUi.Place(purse, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-320, -706), new Vector2(320, -604));

            // what comes next: the next opponent, or (out) the league
            if (tournament.Settled)
            {
                var league = League(window, 2.1f);
                SoulUi.Place(league, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-420, -808), new Vector2(420, -718));
            }
            else if (tournament.NextFoe is SoulTournamentTeam next)
            {
                var info = SoulUi.Text(window, $"다음 경기  {SoulUi.Colored(SoulTournament.RoundName(match.Round + 1), Gold)}   vs   {SoulUi.Colored(next.Name, SoulUi.Bad)}  <size=80%>{SoulUi.Colored($"전투력 {next.Power}", SoulUi.SubText)}</size>", 26, Color.white, TextAlignmentOptions.Center);
                SoulUi.FitLine(info, 18);
                SoulUi.Place(info.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -790), new Vector2(-30, -724));
            }

            var button = SoulUi.Button(window, "대진표", SoulUi.TabActive, () => { Destroy(layer.gameObject); ShowBracket(); }, 26, SoulIconSet.Ui("map"));
            SoulUi.Place((RectTransform)button.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-180, 20), new Vector2(180, 100));
            button.gameObject.SetActive(false);

            if (won)
            {
                AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
                AudioManager.Instance?.Play(SfxKey.SKILL_BattleCry);
                SoulTournamentFx.Flash(layer, new Color(1, 1, 1, .55f), .45f);
                SoulTournamentFx.Shockwave(window, new Vector2(0, titleY), new Color(Gold.r, Gold.g, Gold.b, .9f), 180, .7f);
                SoulTournamentFx.Burst(window, new Vector2(0, titleY), Gold, 22, 640);
                SoulTournamentFx.Confetti(layer, 46);
            }
            else AudioManager.Instance?.Play(SfxKey.UI_Click_Back);

            bool landed = false;
            var titleHome = title.rectTransform.anchoredPosition;
            for (float time = 0; window != null; time += Time.unscaledDeltaTime)
            {
                float pop = Mathf.Min(1, time / .4f);
                window.localScale = Vector3.one * Mathf.Lerp(.6f, 1, SoulTournamentFx.Back(pop));
                if (won) title.rectTransform.localScale = Vector3.one * SoulTournamentFx.Punch(Mathf.Min(1, time / .45f)) * (1 + .03f * Mathf.Sin(time * 3));
                else
                {
                    // 패배 drops in from above and lands with a shake; the place is stamped beside it
                    float drop = Mathf.Clamp01(time / .35f);
                    float shake = time > .35f && time < .7f ? Mathf.Sin(time * 70) * 10 * (1 - (time - .35f) / .35f) : 0;
                    title.rectTransform.anchoredPosition = titleHome + new Vector2(shake, Mathf.Lerp(160, 0, drop * drop));
                    if (!landed && drop >= 1) { landed = true; AudioManager.Instance?.Play(SfxKey.SKILL_BossSlam); }
                    if (stamp != null) stamp.localScale = Vector3.one * (time < .8f ? 0 : Mathf.Lerp(2.4f, 1, Mathf.Clamp01((time - .8f) / .18f)));
                }
                if (time > 2.2f && !button.gameObject.activeSelf)
                {
                    button.gameObject.SetActive(true);
                    SoulTournamentFx.PopIn((RectTransform)button.transform, 0);
                }
                yield return null;
            }
        }

        // ── 우승 ──

        IEnumerator Champion()
        {
            var tournament = Tournament;
            var layer = Layer("TournamentChampion", true);
            layer.GetComponent<Image>().color = new Color(.02f, .015f, .04f, .92f);
            var trophyAt = new Vector2(0, 150);
            SoulTournamentFx.Rays(layer, trophyAt, Gold, 24, .05f, 10, 1800);
            SoulTournamentFx.Glow(layer, trophyAt, Gold, 560, .22f);
            var fireworks = SoulTournamentFx.Fireworks(layer, .5f);
            fireworks.Every = 0; // from the trophy's landing on
            SoulTournamentFx.Confetti(layer, 90);

            // the words
            var title = SoulUi.Text(layer, "우승!", 140, Gold, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-700, 330), new Vector2(700, 490));
            var line = SoulTournamentPanel.TierLine(layer, tournament.Tier, "토너먼트 우승", 30, Color.white, 64);
            SoulUi.Place(line, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-500, 262), new Vector2(500, 332));
            line.localScale = Vector3.zero;

            // the trophy rises
            var trophy = SoulUi.Icon(layer, SoulTournamentFx.Trophy, 230, "Trophy");
            var cup = trophy.rectTransform;
            cup.anchorMin = cup.anchorMax = new Vector2(.5f, .5f);
            cup.sizeDelta = new Vector2(230, 230);
            cup.anchoredPosition = trophyAt + new Vector2(0, -420);

            var name = SoulUi.Text(layer, $"<b>{tournament.PlayerTeam.Name}</b>", 44, SoulUi.Accent, TextAlignmentOptions.Center);
            SoulUi.FitLine(name, 28);
            SoulUi.Place(name.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-700, -30), new Vector2(700, 28));
            name.alpha = 0;

            // the podium: our five
            var team = TeamRow(layer, 120, 1.5f, true);
            SoulUi.Place(team, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-560, -250), new Vector2(560, -50));

            // the rewards
            var strip = SoulUi.Framed("Rewards", layer, new Color(.06f, .055f, .1f, .96f), Gold, 3);
            SoulUi.Place(strip, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-660, -404), new Vector2(660, -270));
            var rewards = SoulUi.Rect("Row", strip);
            SoulUi.Stretch(rewards, 12);
            var layout = SoulUi.Horizontal(rewards.gameObject, 24, 4);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = false;
            var purse = Purse(rewards, tournament.TokensWon, 2.7f);
            SoulUi.Layout(purse.gameObject, 440, 104);
            var points = PointsChip(rewards, tournament.PointsWon, 3.0f);
            SoulUi.Layout(points.gameObject, 220, 104);
            var league = League(rewards, 3.3f);
            SoulUi.Layout(league.gameObject, 520, 104);
            strip.localScale = Vector3.zero;

            var button = SoulUi.Button(layer, "대진표", SoulUi.TabActive, () => { Destroy(layer.gameObject); ShowBracket(); }, 26, SoulIconSet.Ui("map"));
            SoulUi.Place((RectTransform)button.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-180, -512), new Vector2(180, -428));
            button.gameObject.SetActive(false);

            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
            SoulTournamentFx.Flash(layer, Color.white, .6f);
            SoulTournamentFx.Shockwave(layer, new Vector2(0, 410), new Color(Gold.r, Gold.g, Gold.b, 1), 220, .8f);

            bool landed = false, rewardsShown = false;
            for (float time = 0; layer != null; time += Time.unscaledDeltaTime)
            {
                title.rectTransform.localScale = Vector3.one * SoulTournamentFx.Punch(Mathf.Min(1, time / .5f)) * (1 + .025f * Mathf.Sin(time * 2.6f));
                line.localScale = Vector3.one * Mathf.Clamp01((time - .3f) * 4);
                // the trophy: up from below (.6 → 1.5 s), then floating; the fireworks start as it lands
                float rise = Mathf.Clamp01((time - .6f) / .9f);
                if (!landed)
                {
                    cup.anchoredPosition = trophyAt + new Vector2(0, Mathf.Lerp(-420, 0, SoulTournamentFx.Back(rise)));
                    cup.localScale = Vector3.one * Mathf.Lerp(.5f, 1, rise);
                    if (rise >= 1)
                    {
                        landed = true;
                        fireworks.Every = .5f;
                        AudioManager.Instance?.Play(SfxKey.SKILL_BattleCry);
                        SoulTournamentFx.Shockwave(layer, trophyAt, new Color(1, .95f, .7f, .9f), 260, .7f);
                        SoulTournamentFx.Burst(layer, trophyAt, Gold, 30, 700);
                    }
                }
                else cup.anchoredPosition = trophyAt + new Vector2(0, 10 * Mathf.Sin((time - 1.5f) * 2));
                name.alpha = Mathf.Clamp01((time - 1.3f) * 3);
                if (!rewardsShown && time > 2.5f) { rewardsShown = true; SoulTournamentFx.PopIn(strip, 0, .4f); }
                if (time > 4.4f && !button.gameObject.activeSelf)
                {
                    button.gameObject.SetActive(true);
                    SoulTournamentFx.PopIn((RectTransform)button.transform, 0);
                }
                yield return null;
            }
        }

        // ── result pieces ──

        // Our five: faces popping in one after another, the fallen greyed, the MVP (most damage dealt) crowned and gold.
        RectTransform TeamRow(Transform parent, float face, float delay, bool damage)
        {
            var row = SoulUi.Rect("Team", parent);
            var layout = SoulUi.Horizontal(row.gameObject, face * .24f);
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childForceExpandHeight = false;
            var fighters = match.Session != null ? match.Session.Mercenaries : Tournament.PlayerTeam.Members;
            var dealt = match.Session != null ? match.Session.DuelDealtBy : null;
            SoulMercenary mvp = null;
            float top = 0;
            if (dealt != null) foreach (var pair in dealt) if (fighters.Contains(pair.Key) && pair.Value > top) { top = pair.Value; mvp = pair.Key; }
            for (int i = 0; i < fighters.Count; i++)
            {
                var hero = fighters[i];
                bool star = hero == mvp, down = !hero.Alive;
                var column = SoulUi.Rect("Member", row);
                SoulUi.Layout(column.gameObject, face + 24, face + SoulUi.NameHeight + (damage ? 34 : 4));
                var portrait = SoulUi.Portrait(column, SoulPortraits.For(hero), face, SoulIconSet.Ui("race"), 2.4f, .34f);
                portrait.anchorMin = portrait.anchorMax = portrait.pivot = new Vector2(.5f, 1);
                portrait.anchoredPosition = Vector2.zero;
                portrait.sizeDelta = new Vector2(face, face);
                var frame = portrait.GetComponent<Image>();
                if (down) foreach (var image in portrait.GetComponentsInChildren<Image>()) if (image != frame) image.color *= Fallen;
                frame.color = star ? Gold : down ? Fallen : SoulUi.Accent;
                SoulKit.JobBadge(portrait, hero, face * .26f);
                if (down)
                {
                    var cross = SoulUi.Icon(portrait, SoulIconSet.Ui("close"), face * .5f, "Down");
                    cross.color = new Color(1, 1, 1, .85f);
                    SoulUi.Stretch(cross.rectTransform, face * .25f);
                }
                if (star)
                {
                    var crown = SoulUi.Icon(column, SoulTournamentFx.Mvp, face * .5f, "Mvp");
                    var rect = crown.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                    rect.sizeDelta = new Vector2(face * .5f, face * .5f);
                    rect.anchoredPosition = new Vector2(0, face * .16f);
                    SoulTournamentFx.Bob(rect, 5, 3);
                    var pill = SoulUi.Panel("MvpTag", portrait, new Color(.45f, .3f, .02f, .92f), true);
                    pill.raycastTarget = false;
                    SoulUi.Place(pill.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-34, 4), new Vector2(34, 32));
                    var tag = SoulUi.Text(pill.transform, "MVP", 18, Gold, TextAlignmentOptions.Center);
                    tag.fontSize = 20;
                    tag.fontStyle = FontStyles.Bold;
                    SoulUi.Stretch(tag.rectTransform);
                }
                var label = SoulUi.Name(column, hero.Name, star ? Gold : down ? SoulUi.SubText : Color.white);
                SoulUi.Place(label.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-6, -face - 2 - SoulUi.NameHeight), new Vector2(6, -face - 2));
                if (damage && dealt != null)
                {
                    dealt.TryGetValue(hero, out float amount);
                    var number = SoulUi.Text(column, $"피해 {amount:0}", 18, star ? Gold : SoulUi.SubText, TextAlignmentOptions.Center);
                    number.fontSize = 21;
                    number.textWrappingMode = TextWrappingModes.NoWrap;
                    SoulUi.Place(number.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-10, -face - 6 - SoulUi.NameHeight - 30), new Vector2(10, -face - 6 - SoulUi.NameHeight));
                }
                SoulTournamentFx.PopIn(column, delay + i * .1f, .35f, star ? () => AudioManager.Instance?.Play(SfxKey.SKILL_HealAura) : (System.Action)null);
            }
            return row;
        }

        // The road to the cup: a stop a round and the cup at the end; the rounds won lit; our mark moves on to where the
        // company stands now (out: the stop it fell at turns red).
        RectTransform Road(Transform parent, bool won, float delay)
        {
            var road = SoulUi.Rect("Road", parent);
            int stops = SoulTournament.Rounds + 1, at = match.Round, next = won ? match.Round + 1 : match.Round;
            float X(int stop) => .06f + .88f * stop / (stops - 1);
            const float y = .66f;
            var track = SoulUi.Panel("Track", road, SoulUi.PanelBorder);
            track.raycastTarget = false;
            SoulUi.Place(track.rectTransform, new Vector2(X(0), y), new Vector2(X(stops - 1), y), new Vector2(0, -3), new Vector2(0, 3));
            var lit = SoulUi.Panel("Lit", road, Gold);
            lit.raycastTarget = false;
            SoulUi.Place(lit.rectTransform, new Vector2(X(0), y), new Vector2(X(at), y), new Vector2(0, -3), new Vector2(0, 3));
            var frames = new RectTransform[stops];
            for (int stop = 0; stop < stops; stop++)
            {
                bool cupStop = stop == stops - 1, passed = stop < at || stop == at && won;
                var node = SoulUi.Framed("Stop", road, stop < at ? new Color(.35f, .26f, .05f, 1f) : SoulKit.CardBg, stop <= at ? Gold : SoulUi.PanelBorder, 3);
                float size = cupStop ? 60 : 44;
                SoulUi.Place(node, new Vector2(X(stop), y), new Vector2(X(stop), y), new Vector2(-size / 2, -size / 2), new Vector2(size / 2, size / 2));
                frames[stop] = node;
                if (cupStop)
                {
                    var cup = SoulUi.Icon(node, SoulTournamentFx.Trophy, 46);
                    SoulUi.Stretch(cup.rectTransform, 6);
                }
                else if (stop < at)
                {
                    var mark = SoulUi.Icon(node, SoulSprites.Diamond, 20);
                    mark.color = Gold;
                    SoulUi.Stretch(mark.rectTransform, 12);
                }
                var label = SoulUi.Text(road, cupStop ? "우승" : SoulTournament.RoundName(stop), 18, stop == next ? (won ? Gold : SoulUi.Bad) : passed ? Color.white : SoulUi.SubText, TextAlignmentOptions.Center);
                label.fontSize = 22;
                label.fontStyle = stop == next ? FontStyles.Bold : FontStyles.Normal;
                SoulUi.Place(label.rectTransform, new Vector2(X(stop), 0), new Vector2(X(stop), 0), new Vector2(-70, 0), new Vector2(70, 34));
            }
            // our mark
            var flag = SoulUi.Framed("Mark", road, new Color(.12f, .11f, .07f, 1f), SoulUi.Accent, 3);
            SoulUi.Place(flag, new Vector2(X(at), y), new Vector2(X(at), y), new Vector2(-21, 24), new Vector2(21, 62));
            var badge = SoulUi.Icon(flag, SoulIconSet.Ui("party"), 40);
            SoulUi.Stretch(badge.rectTransform, 6);
            var walk = road.gameObject.AddComponent<RoadMark>();
            walk.Mark = flag; walk.Lit = lit; walk.From = X(at); walk.To = X(next); walk.Delay = delay; walk.Y = y;
            walk.Arrived = () =>
            {
                var node = frames[next];
                if (node == null) return;
                node.GetComponent<Image>().color = won ? Gold : SoulUi.Bad;
                var fill = node.Find("Fill")?.GetComponent<Image>();
                if (fill != null) fill.color = won ? new Color(.35f, .26f, .05f, 1f) : new Color(.4f, .08f, .08f, 1f);
                SoulTournamentFx.PopIn(node, 0, .3f);
                AudioManager.Instance?.Play(won ? SfxKey.SKILL_TargetHeal : SfxKey.UI_Click_Back);
            };
            return road;
        }

        // Moves the company's mark along the road (and the lit track behind it).
        sealed class RoadMark : MonoBehaviour
        {
            public RectTransform Mark;
            public Image Lit;
            public float From, To, Delay, Y;
            public System.Action Arrived;
            float time;

            void Update()
            {
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01((time - Delay) / .7f), x = Mathf.Lerp(From, To, Mathf.SmoothStep(0, 1, k));
                if (Mark != null)
                {
                    Mark.anchorMin = Mark.anchorMax = new Vector2(x, Y);
                    Mark.localScale = Vector3.one * (1 + .25f * Mathf.Sin(k * Mathf.PI)); // a hop on the way
                }
                if (Lit != null && To > From) Lit.rectTransform.anchorMax = new Vector2(x, Y);
                if (k < 1) return;
                Arrived?.Invoke();
                Destroy(this);
            }
        }

        // The tokens: the coin, the amount counted up, what the company holds now.
        RectTransform Purse(Transform parent, int tokens, float delay)
        {
            var purse = SoulUi.Framed("Tokens", parent, SoulKit.CardBg, tokens > 0 ? Gold : SoulUi.PanelBorder, 2);
            var coin = SoulUi.Icon(purse, SoulTournamentFx.Token, 72, "Coin");
            SoulUi.Place(coin.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(20, -36), new Vector2(92, 36));
            if (tokens > 0) coin.gameObject.AddComponent<SoulFxPulse>().Amount = .08f;
            var label = SoulUi.Text(purse, Tournament.Settled ? "획득 토큰" : "토너먼트 토큰", 20, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
            SoulUi.Place(label.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(108, 0), new Vector2(-150, -8));
            var have = SoulUi.Text(purse, $"보유 {Campaign.Tokens}", 20, Color.white, TextAlignmentOptions.TopLeft);
            SoulUi.Place(have.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(108, 8), new Vector2(-150, 0));
            var amount = SoulUi.Text(purse, "+0", 54, tokens > 0 ? Gold : SoulUi.SubText, TextAlignmentOptions.MidlineRight);
            amount.fontStyle = FontStyles.Bold;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(amount.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22, 0));
            var count = SoulTournamentFx.Count(amount, 0, tokens, delay, .9f, "+{0}");
            count.Done = () => { if (tokens > 0) AudioManager.Instance?.Play(SfxKey.SKILL_TargetHeal); };
            return purse;
        }

        static RectTransform PointsChip(Transform parent, int points, float delay)
        {
            var chip = SoulUi.Framed("Points", parent, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            var label = SoulUi.Text(chip, "승점", 20, SoulUi.SubText, TextAlignmentOptions.Top);
            SoulUi.Place(label.rectTransform, new Vector2(0, .55f), Vector2.one, Vector2.zero, new Vector2(0, -6));
            var amount = SoulUi.Text(chip, "+0", 44, SoulUi.Good, TextAlignmentOptions.Bottom);
            amount.fontStyle = FontStyles.Bold;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(amount.rectTransform, Vector2.zero, new Vector2(1, .7f), new Vector2(0, 6), Vector2.zero);
            SoulTournamentFx.Count(amount, 0, points, delay, .6f, "+{0}");
            return chip;
        }

        // The league: its badge and the points bar filling with this tournament's points; a promotion fills it, flashes,
        // and the new league's badge pops in with 승급!
        RectTransform League(Transform parent, float delay)
        {
            var t = Tournament;
            var box = SoulUi.Framed("League", parent, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            var badgeHolder = SoulUi.Rect("Badge", box);
            SoulUi.Place(badgeHolder, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -38), new Vector2(88, 38));
            var badge = SoulTournamentPanel.TierIcon(badgeHolder, t.Tier, 76);
            SoulUi.Stretch(badge.rectTransform);
            var label = SoulUi.Text(box, "", 22, Color.white, TextAlignmentOptions.BottomLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(label.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(100, 2), new Vector2(-14, -6));
            var barHolder = SoulUi.Rect("BarHolder", box);
            SoulUi.Place(barHolder, Vector2.zero, new Vector2(1, .5f), new Vector2(100, 14), new Vector2(-14, -8));
            SoulUi.Vertical(barHolder.gameObject, 0);
            if (t.PointsBefore < 0)
            {
                // the points did not count (the top league): the badge and a full bar
                label.text = t.Tier >= SoulCampaign.TopTier ? "최고 등급" : $"승점 +{t.PointsWon}";
                SoulTournamentFx.Bar(barHolder, Gold, 1, 1, 0, .01f, 20);
                return box;
            }
            int need = Mathf.Max(1, SoulCampaign.PromoteAt(t.Tier)), before = t.PointsBefore, after = Mathf.Min(need, before + t.PointsWon);
            var bar = SoulTournamentFx.Bar(barHolder, Gold, before / (float)need, after / (float)need, delay, .9f, 20);
            SoulTournamentFx.Count(label, before, after, delay, .75f, "승점 {0} / " + need); // done before the bar (its 승급! line wins)
            if (!t.Promoted) return box;
            bar.Done = () =>
            {
                // up a league: the new badge in the old one's place, the bar empty for the new league
                if (badge != null) Destroy(badge.gameObject);
                var up = SoulTournamentPanel.TierIcon(badgeHolder, Campaign.TournamentTier, 76);
                SoulUi.Stretch(up.rectTransform);
                SoulTournamentFx.PopIn(up.rectTransform, 0, .45f);
                SoulTournamentFx.Shockwave(badgeHolder, Vector2.zero, new Color(SoulUi.Good.r, SoulUi.Good.g, SoulUi.Good.b, .9f), 90, .6f);
                box.GetComponent<Image>().color = SoulUi.Good;
                label.text = $"{SoulUi.Colored("<b>승급!</b>", SoulUi.Good)}   승점 0 / {SoulCampaign.PromoteAt(Campaign.TournamentTier)}";
                bar.Restart(0, 0, .5f, .01f);
                AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
            };
            return box;
        }

        // A rubber stamp (the place the company finished in) slammed on the window.
        static RectTransform Stamp(RectTransform window, string text, Vector2 at)
        {
            var stamp = SoulUi.Framed("Stamp", window, new Color(.16f, .04f, .04f, .92f), SoulUi.Bad, 4);
            stamp.anchorMin = stamp.anchorMax = new Vector2(.5f, .5f);
            stamp.sizeDelta = new Vector2(170, 76);
            stamp.anchoredPosition = at;
            stamp.localRotation = Quaternion.Euler(0, 0, 12);
            stamp.localScale = Vector3.zero;
            var label = SoulUi.Text(stamp, text, 34, SoulUi.Bad, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            return stamp;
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
    }
}
