using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 참가자 명단: today's draw before the company enters. Left, the draw as it is played — the eight 16강 matches as
    // cards (the bracket's top half in the left column, the bottom half in the right), each team a row with its five
    // faces and its power. Right, the team picked there: its five mercenaries as cards (a card opens that mercenary's
    // sheet, SoulHeroPopup: stats, gear, skills), its power against the company's and the round the two would meet in.
    // The company's first opponent is picked to begin with. Until every face is drawn a loading screen covers it.
    // 참가 enters the tournament; 취소 throws the draw away.
    public sealed class SoulTournamentRoster : MonoBehaviour
    {
        const float HeaderHeight = 104, FooterHeight = 100, Mini = 52, Face = 140, LoadLimit = 10f;
        static readonly Color Go = new Color(.2f, .5f, .28f);

        SoulTournament draw;
        Action enter;
        SoulTournamentTeam picked;
        RectTransform board, inspector, loading;
        Image loadFill;
        TextMeshProUGUI loadText;
        Button join;
        float loadTime;
        bool loaded;
        readonly List<SoulMercenary> everyone = new List<SoulMercenary>();

        SoulTournamentTeam Foe => SoulCampaign.FirstFoe(draw);

        public static void Show(Transform root, SoulTournament draw, Action enter)
        {
            if (root == null || draw == null) return;
            var shade = SoulUi.Panel("TournamentRoster", root, new Color(0, 0, 0, .78f));
            shade.raycastTarget = true;
            SoulUi.Stretch(shade.rectTransform);
            shade.transform.SetAsLastSibling();
            var view = shade.gameObject.AddComponent<SoulTournamentRoster>();
            view.draw = draw;
            view.enter = enter;
            view.Build();
        }

        void Build()
        {
            picked = Foe ?? draw.PlayerTeam;
            var box = SoulUi.Framed("Window", transform, SoulUi.PanelBg, SoulUi.Accent, 3);
            SoulUi.Stretch(box, 24);
            var solid = SoulUi.Panel("Body", box, new Color(.045f, .05f, .09f, 1f), true);
            solid.raycastTarget = false;
            SoulUi.Stretch(solid.rectTransform, 3);

            var header = SoulUi.Panel("Header", box, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(6, -HeaderHeight), new Vector2(-6, -6));
            var crest = SoulTournamentPanel.TierIcon(header, draw.Tier, 84);
            SoulUi.Place(crest.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -42), new Vector2(98, 42));
            var title = SoulUi.Text(header, "참가자 명단", 34, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(112, -2), new Vector2(-200, -8));
            var subtitle = SoulUi.Text(header, $"{SoulTournament.Teams}팀  ·  {SoulTournament.RoundName(0)} 상대 {SoulUi.Colored(Foe?.Name ?? "-", SoulUi.Bad)}", 19, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(subtitle, 14);
            SoulUi.Place(subtitle.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(114, 8), new Vector2(-200, -4));
            var cancel = SoulUi.Button(header, "취소", SoulUi.TabInactive, () => Destroy(gameObject), 22);
            SoulUi.Place((RectTransform)cancel.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-170, -36), new Vector2(-16, 36));

            var body = SoulUi.Rect("Pane", box);
            SoulUi.Place(body, Vector2.zero, Vector2.one, new Vector2(20, FooterHeight), new Vector2(-20, -HeaderHeight - 14));
            board = SoulUi.Rect("Draw", body);
            SoulUi.Place(board, Vector2.zero, new Vector2(.56f, 1), Vector2.zero, Vector2.zero);
            var side = SoulUi.Panel("Inspector", body, new Color(.07f, .08f, .13f, 1f), true).rectTransform;
            SoulUi.Place(side, new Vector2(.57f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            inspector = SoulUi.Rect("Content", side);
            SoulUi.Stretch(inspector, 14);

            var footer = SoulUi.Row(box, 72, 12);
            SoulUi.Place(footer, Vector2.zero, new Vector2(1, 0), new Vector2(24, 16), new Vector2(-24, 88));
            var reward = SoulUi.Text(footer, $"{SoulUi.Colored("승리마다", SoulUi.SubText)} 토큰 +{SoulCampaign.WinTokens(draw.Tier)}   ·   {SoulUi.Colored("우승", SoulUi.SubText)} 승점 +{SoulCampaign.PlacePoints[0]}", 22, Color.white);
            SoulUi.FitLine(reward, 16);
            SoulUi.Layout(reward.gameObject, -1, -1, 1);
            join = SoulUi.Button(footer, "참가", Go, () => { Destroy(gameObject); enter?.Invoke(); }, 26, SoulIconSet.Ui("exit"));
            SoulUi.Layout(join.gameObject, 280, 72);

            // the faces first: every portrait asked for now, the screen covered until they are drawn
            foreach (var team in draw.Slots) foreach (var hero in team.Members) { everyone.Add(hero); SoulPortraits.For(hero); }
            loading = SoulUi.Panel("Loading", body, new Color(.045f, .05f, .09f, 1f), true).rectTransform;
            ((Image)loading.GetComponent<Image>()).raycastTarget = true;
            SoulUi.Stretch(loading);
            var glass = SoulUi.Icon(loading, SoulIconSet.Ui("cooldown"), 96, "Spinner");
            SoulUi.Place(glass.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-48, 40), new Vector2(48, 136));
            loadText = SoulUi.Text(loading, "", 24, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(loadText.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-400, -20), new Vector2(400, 30));
            var track = SoulUi.Panel("Track", loading, new Color(0, 0, 0, .6f), true);
            SoulUi.Place(track.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-300, -64), new Vector2(300, -44));
            loadFill = SoulUi.Panel("Fill", track.transform, SoulTournamentPanel.Gold, true);
            SoulUi.Place(loadFill.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(2, 2), new Vector2(-2, -2));
            join.interactable = false;
            Loading();
        }

        int Drawn() { int drawn = 0; foreach (var hero in everyone) if (SoulPortraits.For(hero) != null) drawn++; return drawn; }

        void Update()
        {
            if (!loaded) Loading();
        }

        void Loading()
        {
            loadTime += Time.unscaledDeltaTime;
            int drawn = Drawn(), all = Mathf.Max(1, everyone.Count);
            float share = (float)drawn / all;
            loadText.text = $"참가자 정보를 불러오는 중  {drawn}/{everyone.Count}";
            loadFill.rectTransform.anchorMax = new Vector2(share, 1);
            var spinner = loading.Find("Spinner");
            if (spinner != null) spinner.localRotation = Quaternion.Euler(0, 0, -Mathf.Floor(loadTime * 4) * 45);
            if (drawn < everyone.Count && loadTime < LoadLimit) return;
            loaded = true;
            Destroy(loading.gameObject);
            join.interactable = true;
            Refresh();
        }

        void Pick(SoulTournamentTeam team)
        {
            picked = team;
            Refresh();
        }

        void Refresh()
        {
            SoulUi.Clear(board);
            SoulUi.Clear(inspector);
            Board();
            Inspect(picked);
        }

        // ── the draw: eight cards, the bracket's two halves side by side ──

        void Board()
        {
            const float gap = 12;
            int matches = SoulTournament.Teams / 2, rows = matches / 2;
            for (int m = 0; m < matches; m++)
            {
                int column = m / rows, row = m % rows;
                SoulTournamentTeam a = draw.Slots[m * 2], b = draw.Slots[m * 2 + 1];
                bool ours = a.Player || b.Player, chosen = a == picked || b == picked;
                var card = SoulUi.Framed("Match", board, ours ? new Color(.12f, .11f, .07f, 1f) : SoulKit.CardBg, chosen ? SoulUi.Accent : ours ? SoulTournamentPanel.Gold * new Color(1, 1, 1, .6f) : SoulUi.PanelBorder, chosen ? 3 : 2);
                SoulUi.Place(card, new Vector2(column * .5f, 1 - (row + 1f) / rows), new Vector2((column + 1) * .5f, 1 - (float)row / rows),
                    new Vector2(column == 0 ? 0 : gap / 2, gap / 2), new Vector2(column == 0 ? -gap / 2 : 0, -gap / 2));
                var label = SoulUi.Text(card, $"{m + 1}경기", 16, SoulUi.SubText, TextAlignmentOptions.TopLeft);
                SoulUi.Place(label.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -30), new Vector2(-12, -4));
                var rows2 = SoulUi.Rect("Rows", card);
                SoulUi.Place(rows2, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -30));
                var line = SoulUi.Panel("Divider", rows2, SoulUi.PanelBorder);
                line.raycastTarget = false;
                SoulUi.Place(line.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(6, -1), new Vector2(-6, 1));
                TeamRow(rows2, a, .5f, 1);
                TeamRow(rows2, b, 0, .5f);
            }
        }

        // A team in its match card: five faces, then its name (tags) over its power; a click picks it.
        void TeamRow(RectTransform rows, SoulTournamentTeam team, float yMin, float yMax)
        {
            var row = SoulUi.Rect("Team", rows);
            SoulUi.Place(row, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(2, 3), new Vector2(-2, -3));
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = team == picked ? new Color(1f, .78f, .3f, .16f) : new Color(0, 0, 0, 0);
            var team0 = team;
            SoulUi.Clickable(row.gameObject).onClick.AddListener(() => Pick(team0));
            var faces = SoulUi.Rect("Faces", row);
            SoulUi.Place(faces, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, -Mini / 2), new Vector2(6 + SoulTournament.TeamSize * (Mini + 4), Mini / 2));
            for (int i = 0; i < team.Members.Count; i++)
            {
                var face = SoulUi.Portrait(faces, SoulPortraits.For(team.Members[i]), Mini, SoulIconSet.Ui("race"), 2.4f, .34f);
                SoulUi.Place(face, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(i * (Mini + 4), -Mini / 2), new Vector2(i * (Mini + 4) + Mini, Mini / 2));
                face.GetComponent<Image>().raycastTarget = false;
            }
            float left = 14 + SoulTournament.TeamSize * (Mini + 4);
            var color = team.Player ? SoulUi.Accent : team == Foe ? SoulUi.Bad : Color.white;
            var name = SoulUi.Text(row, $"<b>{team.Name}</b>" + (team.Seeded && !team.Player ? $" <size=70%>{SoulUi.Colored("강호", SoulTournamentPanel.Gold)}</size>" : ""), 22, color, TextAlignmentOptions.BottomLeft);
            SoulUi.FitLine(name, 15);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(left, -2), new Vector2(-8, 0));
            var power = SoulUi.Text(row, $"전투력 {team.Power}", 16, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(power, 13);
            SoulUi.Place(power.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(left, 0), new Vector2(-8, 2));
        }

        // ── the team picked: its standing against the company, then its five mercenaries ──

        void Inspect(SoulTournamentTeam team)
        {
            if (team == null) return;
            var head = SoulUi.Rect("Head", inspector);
            SoulUi.Place(head, new Vector2(0, 1), Vector2.one, new Vector2(0, -120), Vector2.zero);
            var name = SoulUi.Text(head, $"<b>{team.Name}</b>", 34, team.Player ? SoulUi.Accent : team == Foe ? SoulUi.Bad : Color.white, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(name, 22);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(6, -50), new Vector2(-220, 0));
            var tags = SoulUi.Row(head, 44, 8);
            SoulUi.Place(tags, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-300, -48), new Vector2(-4, -4));
            tags.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            if (team.Player) Tag(tags, "우리 팀", SoulUi.Accent);
            else if (team == Foe) Tag(tags, $"{SoulTournament.RoundName(0)} 상대", SoulUi.Bad);
            if (team.Seeded && !team.Player) Tag(tags, "강호", SoulTournamentPanel.Gold);

            float level = 0;
            foreach (var hero in team.Members) level += hero.Level;
            level /= Mathf.Max(1, team.Members.Count);
            var parts = new List<string> { $"전투력 {SoulUi.Colored($"<b>{team.Power}</b>", Color.white)}", $"평균 Lv.{level:0.#}" };
            if (!team.Player)
            {
                int diff = team.Power - draw.PlayerTeam.Power;
                parts.Add(diff > 0 ? SoulUi.Colored($"우리보다 +{diff}", SoulUi.Bad) : diff < 0 ? SoulUi.Colored($"우리보다 {diff}", SoulUi.Good) : "우리와 같음");
                parts.Add($"만나는 라운드 {SoulUi.Colored(SoulTournament.RoundName(MeetRound(team)), SoulTournamentPanel.Gold)}");
            }
            var info = SoulUi.Text(head, string.Join("   ·   ", parts), 20, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(info, 14);
            SoulUi.Place(info.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(6, -104), new Vector2(-6, -60));

            var list = SoulUi.Rect("Members", inspector);
            SoulUi.Place(list, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -132));
            var scroll = SoulKit.Scroll(list);
            var grid = SoulKit.FitGrid(scroll, 230, 300, 10);
            foreach (var hero in team.Members) Member(grid, hero);
        }

        // The round the company meets this team in, if both keep winning: the draw's halves of halves.
        int MeetRound(SoulTournamentTeam team)
        {
            int a = draw.Slots.IndexOf(draw.PlayerTeam), b = draw.Slots.IndexOf(team), apart = a ^ b, round = 0;
            while ((apart >>= 1) > 0) round++;
            return Mathf.Clamp(round, 0, SoulTournament.Rounds - 1);
        }

        static void Tag(Transform row, string text, Color color)
        {
            var tag = SoulUi.Panel("Tag", row, new Color(color.r * .3f, color.g * .3f, color.b * .3f, 1f), true);
            var label = SoulUi.Text(tag.transform, text, 16, color, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform, 4);
            SoulUi.Layout(tag.gameObject, label.GetPreferredValues(text).x + 24, 40);
            tag.raycastTarget = false;
        }

        // A mercenary's card: its face (a click opens its sheet), name and level, race and job, power.
        static void Member(Transform grid, SoulMercenary hero)
        {
            var card = SoulUi.Framed("Member", grid, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => SoulHeroPopup.Open(() => hero));
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"), 2.4f, .34f);
            SoulUi.Place(face, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-Face / 2, -Face - 12), new Vector2(Face / 2, -12));
            face.GetComponent<Image>().raycastTarget = false;
            SoulKit.JobBadge(face, hero, 34, Vector2.one);
            var name = SoulUi.Name(card, $"{hero.Name} <size=75%>{SoulUi.Colored(hero.LevelText, SoulUi.Accent)}</size>", Color.white);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -Face - 12 - 8 - SoulUi.NameHeight), new Vector2(-8, -Face - 12 - 8));
            var job = SoulUi.Text(card, $"{hero.Race.Id} {hero.Job}", 18, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.FitLine(job, 14);
            SoulUi.Place(job.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 46), new Vector2(-8, 84));
            var power = SoulUi.Text(card, $"전투력 {SoulParty.PowerOf(hero)}", 18, SoulTournamentPanel.Gold, TextAlignmentOptions.Center);
            SoulUi.FitLine(power, 14);
            SoulUi.Place(power.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 10), new Vector2(-8, 46));
        }
    }
}
