using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 도감 (PopupType.SoulCodex), from the title screen: what the game has, to look at — no rewards. 용병: a job, its
    // people as the guild would offer them (each one's look, story, talents, skills), 스킬: every job's skills and
    // passives, then the books and the training ground's (the first opening loads behind SoulLoadingPopup), 몬스터: the 탐험 일지 — each floor's monsters and the portal
    // bosses, a page of notes for the one picked (SoulMonsterJournal). A job a
    // company has not opened yet (회차) is shown dimmed with a lock, still readable.
    public sealed class SoulCodexPopup : SoulBuildingPopup
    {
        public enum Tab { Mercenaries, Skills, Monsters }

        protected override SoulBuildingKind Kind => SoulBuildingKind.Guild; // unused: a window has no building
        protected override bool Windowed => true;

        const float TabHeight = 82, TabWidth = 260, SideWidth = 640;

        // The game's data: the company's, or the title's (no company is played there).
        public static SoulVillageData Source;
        static SoulVillageData VillageOf() => SoulCampaign.Current != null ? SoulCampaign.Current.Data : Source;
        SoulVillageData Village => VillageOf();
        protected override bool NeedsCampaign => false;
        protected override bool BatchPortraits => true;

        // The first opening makes everyone once (the 스킬 tab reads every person) and draws the first job's faces, a little
        // each frame behind the loading popup (SoulLoadingPopup); the window opens when all is ready, whole.
        static bool ready;
        const float FrameBudget = .012f;

        Tab shownTab;
        string job;
        SoulRecruitData picked;

        // each person drawn as a fresh hire (the data's own: no company's luck, Lv.1), made once
        static readonly Dictionary<SoulRecruitData, SoulMercenary> previews = new Dictionary<SoulRecruitData, SoulMercenary>();

        public static void Open(Tab tab = Tab.Mercenaries)
        {
            if (PopupManager.Instance == null || VillageOf() == null || SoulLoadingPopup.Showing) return;
            void Show() { if (PopupManager.Instance != null) PopupManager.Instance.Open<SoulCodexPopup>(PopupType.SoulCodex)?.Pick(tab); }
            if (ready) Show();
            else SoulLoadingPopup.Run(Prepare(), Show);
        }

        void Pick(Tab chosen)
        {
            shownTab = chosen;
            Message = null;
            Restart();
        }

        static System.Collections.IEnumerator Prepare()
        {
            var jobs = Jobs();
            var first = new HashSet<SoulRecruitData>(jobs.Count > 0 ? jobs[0].people : new List<SoulRecruitData>());
            float since = Time.realtimeSinceStartup;
            foreach (var (_, people) in jobs)
                foreach (var recruit in people)
                {
                    var hero = Preview(recruit);
                    if (hero != null && first.Contains(recruit)) SoulPortraits.For(hero);
                    if (Time.realtimeSinceStartup - since < FrameBudget) continue;
                    yield return null;
                    since = Time.realtimeSinceStartup;
                }
            float wait = Time.realtimeSinceStartup;
            while (SoulPortraits.Pending > 0 && Time.realtimeSinceStartup - wait < 6f) yield return null;
            ready = true;
        }

        static SoulMercenary Preview(SoulRecruitData recruit)
        {
            if (recruit == null || recruit.Template == null) return null;
            if (!previews.TryGetValue(recruit, out var hero) || hero == null)
                previews[recruit] = hero = SoulHireOffer.Of(recruit, 0, 2).Make(VillageOf().StatRules, "codex_" + recruit.Id);
            return hero;
        }

        // The jobs in the guild's order, each with its people.
        static List<(string job, List<SoulRecruitData> people)> Jobs()
        {
            var jobs = new List<(string, List<SoulRecruitData>)>();
            foreach (var recruit in VillageOf().Recruits)
            {
                if (recruit == null || recruit.Template == null) continue;
                int at = jobs.FindIndex(j => j.Item1 == recruit.Job);
                if (at < 0) { jobs.Add((recruit.Job, new List<SoulRecruitData>())); at = jobs.Count - 1; }
                jobs[at].Item2.Add(recruit);
            }
            jobs.Sort((a, b) => SoulLegacy.BundleOf(a.Item1) != SoulLegacy.BundleOf(b.Item1) ? SoulLegacy.BundleOf(a.Item1).CompareTo(SoulLegacy.BundleOf(b.Item1))
                : SoulLegacy.JobGrade(a.Item1).CompareTo(SoulLegacy.JobGrade(b.Item1)));
            foreach (var entry in jobs) entry.Item2.Sort((a, b) => a.Rarity.CompareTo(b.Rarity));
            return jobs;
        }

        static bool Locked(string job) => SoulLegacy.BundleOf(job) > SoulLegacy.Bundles;

        protected override void BuildBody(RectTransform body, int _)
        {
            TabRow(body);
            var area = SoulUi.Rect("Area", body);
            SoulUi.Place(area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -TabHeight - 16));
            switch (shownTab)
            {
                case Tab.Mercenaries: Mercenaries(area); break;
                case Tab.Skills: Skills(area); break;
                default: Monsters(area); break;
            }
        }

        void TabRow(RectTransform body)
        {
            var row = SoulUi.Rect("Tabs", body);
            SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -TabHeight), new Vector2(-100, 0));
            var layout = SoulUi.Horizontal(row.gameObject, 10);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            AddTab(row, Tab.Mercenaries, "용병", "party");
            AddTab(row, Tab.Skills, "스킬", "skill");
            AddTab(row, Tab.Monsters, "몬스터", "kills");
        }

        void AddTab(Transform row, Tab which, string name, string icon)
        {
            var button = SoulUi.Button(row, name, which == shownTab ? SoulUi.TabActive : SoulUi.TabInactive, () => Pick(which), 24, SoulIconSet.Ui(icon));
            SoulUi.Layout(button.gameObject, TabWidth, TabHeight);
        }

        // ── 용병 ─────────────────────────────────────────────────

        void Mercenaries(RectTransform area)
        {
            var jobs = Jobs();
            if (jobs.Count == 0) return;
            if (job == null || !jobs.Exists(j => j.job == job)) job = jobs[0].job;
            var people = jobs.Find(j => j.job == job).people;
            if (picked == null || !people.Contains(picked)) picked = people.Count > 0 ? people[0] : null;

            var (main, side) = SoulKit.Split(area, SideWidth);
            var list = SoulKit.Scroll(main, 6);
            list.GetComponent<VerticalLayoutGroup>().spacing = 12;
            // the jobs: badge and name — a tap shows its people (job grade is internal, never shown)
            var jobGrid = SoulKit.FitGrid(list, 200, 72, 8);
            foreach (var (name, _) in jobs) JobButton(jobGrid, name);
            string unlock = SoulLegacy.UnlockText(job);
            SoulKit.Section(list, job, unlock == null ? $"{people.Count}명" : $"{people.Count}명 · {(Locked(job) ? SoulUi.Colored(unlock, SoulUi.Accent) : unlock)}");
            var grid = SoulKit.FitGrid(list, HeroCardWidth + 20, HeroCardHeight + 10, 10);
            bool locked = Locked(job);
            foreach (var recruit in people)
            {
                var hero = Preview(recruit);
                if (hero == null) continue;
                var chosen = recruit;
                HeroCard(grid, hero, recruit == picked, () => { picked = chosen; Refresh(); }, veiled: locked);
            }

            var panel = SoulKit.Side(side);
            var shown = Preview(picked);
            if (shown == null) return;
            HeroHeader(panel, shown);
            HeroStats(panel, shown);
            HeroTalents(panel, shown, true, 4);
            HeroSkills(panel, shown, 4);
            HeroPassives(panel, shown, 4);
        }

        void JobButton(Transform row, string name)
        {
            bool chosen = name == job, locked = Locked(name);
            var button = SoulUi.Button(row, "", chosen ? SoulUi.TabActive : SoulUi.TabInactive, () => { job = name; picked = null; Restart(); });
            var content = button.transform.Find("Content") as RectTransform;
            if (content != null) content.gameObject.SetActive(false);
            var badge = SoulUi.Icon(button.transform, SoulIconSet.Job(name), 48);
            SoulUi.Place(badge.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -24), new Vector2(60, 24));
            if (locked) badge.color = new Color(1, 1, 1, .35f);
            var label = SoulUi.Text(button.transform, $"<b>{name}</b>", 24, locked ? SoulUi.SubText : Color.white, TextAlignmentOptions.MidlineLeft);
            label.fontSize = 24;
            SoulUi.FitLine(label, 18);
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(68, 0), new Vector2(locked ? -40 : -8, 0));
            if (!locked) return;
            var mark = SoulUi.Icon(button.transform, SoulIconSet.Ui("lock"), 26);
            SoulUi.Place(mark.rectTransform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-36, -13), new Vector2(-10, 13));
        }

        // ── 스킬 ─────────────────────────────────────────────────

        void Skills(RectTransform area)
        {
            var list = SoulKit.Scroll(area, 6);
            list.GetComponent<VerticalLayoutGroup>().spacing = 12;
            var rules = StatRules;
            var listed = new HashSet<Object>();
            SoulMercenary anyone = null;
            foreach (var (name, people) in Jobs())
            {
                // what this job's people come with: every active (not the plain swing) and passive, each once, with whoever has it
                var actives = new List<(SoulActiveSkillData, SoulMercenary)>();
                var passives = new List<(SoulPassiveSkillData, SoulMercenary)>();
                foreach (var recruit in people)
                {
                    var hero = Preview(recruit);
                    if (hero == null) continue;
                    anyone = anyone ?? hero;
                    foreach (var skill in hero.AllActiveSkills()) if (skill != null && !skill.Basic && !actives.Exists(a => a.Item1 == skill)) actives.Add((skill, hero));
                    foreach (var passive in hero.ShownPassives()) if (passive != null && !passives.Exists(p => p.Item1 == passive)) passives.Add((passive, hero));
                }
                if (actives.Count + passives.Count == 0) continue;
                var head = SoulKit.Section(list, name, $"스킬 {actives.Count} · 패시브 {passives.Count}");
                var badge = SoulUi.Icon(head, SoulIconSet.Job(name), 40);
                badge.transform.SetAsFirstSibling();
                SoulUi.Layout(badge.gameObject, 40, 40);
                var grid = KitGrid(list, 0);
                foreach (var (skill, hero) in actives) { SkillEntry(grid, skill, hero, rules); listed.Add(skill); }
                foreach (var (passive, hero) in passives) { PassiveEntry(grid, passive, hero, rules); listed.Add(passive); }
            }
            if (anyone == null) return;

            var books = new List<SoulActiveSkillData>();
            if (Village.Dungeon != null)
                foreach (var book in Village.Dungeon.SkillBooks) if (book != null && !listed.Contains(book) && !books.Contains(book)) books.Add(book);
            if (books.Count > 0)
            {
                SoulKit.Section(list, "스킬북", $"{books.Count}");
                var grid = KitGrid(list, 0);
                foreach (var book in books) { SkillEntry(grid, book, Owner(book, anyone), rules); listed.Add(book); }
            }

            var drills = new List<Object>();
            foreach (var skill in Village.TrainingActives) if (skill != null && !listed.Contains(skill)) drills.Add(skill);
            foreach (var passive in Village.TrainingPassives) if (passive != null && !listed.Contains(passive)) drills.Add(passive);
            if (drills.Count == 0) return;
            SoulKit.Section(list, "훈련소", $"{drills.Count}");
            var drillGrid = KitGrid(list, 0);
            foreach (var drill in drills)
            {
                if (drill is SoulActiveSkillData skill) SkillEntry(drillGrid, skill, Owner(skill, anyone), rules);
                else if (drill is SoulPassiveSkillData passive) PassiveEntry(drillGrid, passive, anyone, rules);
            }
        }

        // Who to read a skill with (its numbers come from someone's stats): one of its own job, else anyone.
        SoulMercenary Owner(SoulActiveSkillData skill, SoulMercenary anyone)
        {
            string wanted = !string.IsNullOrEmpty(skill.RequiredJob) ? skill.RequiredJob : skill.OriginJob;
            if (string.IsNullOrEmpty(wanted)) return anyone;
            foreach (var recruit in Village.Recruits) if (recruit != null && recruit.Job == wanted) return Preview(recruit) ?? anyone;
            return anyone;
        }

        static void SkillEntry(Transform grid, SoulActiveSkillData skill, SoulMercenary hero, SoulStatRules rules)
        {
            var icon = skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill");
            var chip = KitEntry(grid, icon, skill.SkillName, false, 0);
            SoulTooltip.Attach(chip, icon, SoulDescribe.SkillTitle(hero, skill), () => SoulDescribe.SkillLines(hero, skill, rules));
        }

        static void PassiveEntry(Transform grid, SoulPassiveSkillData passive, SoulMercenary hero, SoulStatRules rules)
        {
            var icon = passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive");
            var chip = KitEntry(grid, icon, $"{passive.SkillName} <size=70%>{SoulUi.Colored("패시브", SoulUi.SubText)}</size>", false, 0);
            SoulTooltip.Attach(chip, icon, SoulDescribe.PassiveTitle(passive), () => SoulDescribe.PassiveLines(hero, passive, rules));
        }

        // ── 몬스터: 탐험 일지 ────────────────────────────────────

        const float JournalWidth = 780;
        static readonly Color Paper = new Color(.87f, .81f, .68f), PaperDark = new Color(.8f, .73f, .58f), PaperEdge = new Color(.42f, .31f, .2f),
            Ink = new Color(.22f, .15f, .09f), InkFaded = new Color(.45f, .35f, .24f), InkRed = new Color(.6f, .14f, .1f);

        SoulMonsterData seen;
        // what a tap on a tile changes, without rebuilding the tab: the tiles' colours and the page
        RectTransform journal;
        readonly List<(SoulMonsterData monster, Image edge, Image fill)> tiles = new List<(SoulMonsterData, Image, Image)>();
        Dictionary<SoulMonsterData, List<string>> homes, packs;

        // Each floor's kinds as tiles (the portal bosses last); the one picked, as a page of the explorer's journal.
        void Monsters(RectTransform area)
        {
            var dungeon = Village != null ? Village.Dungeon : null;
            if (dungeon == null) return;
            var groups = new List<(string title, List<SoulMonsterData> monsters)>();
            homes = new Dictionary<SoulMonsterData, List<string>>();
            packs = new Dictionary<SoulMonsterData, List<string>>();
            tiles.Clear();
            void Note(Dictionary<SoulMonsterData, List<string>> map, SoulMonsterData monster, string text)
            {
                if (monster == null || string.IsNullOrEmpty(text)) return;
                if (!map.TryGetValue(monster, out var notes)) map[monster] = notes = new List<string>();
                if (!notes.Contains(text)) notes.Add(text);
            }
            for (int i = 0; i < dungeon.Floors.Length; i++)
            {
                var roster = dungeon.Floors[i];
                if (roster == null || roster.IsEmpty) continue;
                string title = string.IsNullOrEmpty(roster.Name) ? $"{i + 1}층" : roster.Name;
                var monsters = roster.All();
                groups.Add((title, monsters));
                foreach (var monster in monsters) Note(homes, monster, title);
                foreach (var pack in roster.Packs)
                {
                    foreach (var monster in pack.Front ?? new SoulMonsterData[0]) Note(packs, monster, pack.Name);
                    foreach (var monster in pack.Back ?? new SoulMonsterData[0]) Note(packs, monster, pack.Name);
                }
            }
            var bosses = new List<SoulMonsterData>();
            foreach (var boss in dungeon.ChallengeBosses)
                if (boss != null && !bosses.Contains(boss)) { bosses.Add(boss); Note(homes, boss, "보스 훈련소"); }
            if (bosses.Count > 0) groups.Add(("보스 훈련소", bosses));
            if (groups.Count == 0) return;
            if (seen == null || !homes.ContainsKey(seen)) seen = groups[0].monsters[0];

            var (main, side) = SoulKit.Split(area, JournalWidth);
            var list = SoulKit.Scroll(main, 6);
            list.GetComponent<VerticalLayoutGroup>().spacing = 12;
            foreach (var (title, monsters) in groups)
            {
                SoulKit.Section(list, title, $"{monsters.Count}종");
                var grid = SoulKit.FitGrid(list, 170, 206, 10);
                foreach (var monster in monsters) BestiaryTile(grid, monster);
            }
            journal = side;
            ShowPage();
        }

        void ShowPage()
        {
            SoulUi.Clear(journal);
            homes.TryGetValue(seen, out var home);
            packs.TryGetValue(seen, out var band);
            JournalPage(journal, seen, home, band);
        }

        // A tile tapped: the old one and the new one recoloured, the page drawn anew (the list stays as it is).
        void See(SoulMonsterData monster)
        {
            if (monster == seen || journal == null) return;
            seen = monster;
            foreach (var (shown, edge, fill) in tiles) TileColours(shown, edge, fill);
            ShowPage();
        }

        void TileColours(SoulMonsterData monster, Image edge, Image fill)
        {
            bool chosen = monster == seen;
            if (edge != null) edge.color = chosen ? Color.white : monster.Guardian ? SoulUi.Bad : monster.Elite ? SoulUi.Accent : SoulUi.PanelBorder;
            if (fill != null) fill.color = chosen ? SoulUi.TabActive : SoulKit.CardBg;
        }

        // The monster drawn over its name; a boss edged red, an elite gold.
        void BestiaryTile(Transform grid, SoulMonsterData monster)
        {
            var card = SoulUi.Framed("Monster", grid, SoulKit.CardBg, SoulUi.PanelBorder, 3);
            var picture = SoulUi.Rect("Picture", card);
            SoulUi.Place(picture, Vector2.zero, Vector2.one, new Vector2(8, 54), new Vector2(-8, -8));
            SoulKit.MonsterFigure(picture, monster, 4, new Vector2(150, 136));
            var name = InkText(card, $"<b>{monster.Name}</b>", 22, Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(name, 16);
            // a long translated name ("Chasseur homme-grenouille") takes two smaller lines instead of running into the next tile
            name.textWrappingMode = TextWrappingModes.Normal;
            name.maxVisibleLines = 2;
            name.lineSpacing = -22;
            name.fontSizeMin = 14;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(6, 6), new Vector2(-6, 54));
            var edge = card.GetComponent<Image>();
            var fill = card.Find("Fill")?.GetComponent<Image>();
            if (edge != null) edge.raycastTarget = true;
            TileColours(monster, edge, fill);
            tiles.Add((monster, edge, fill));
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => See(monster));
        }

        // A page of the journal: where it was met, a sketch, its name and nature, the notes in ink, then what was
        // observed — the packs it runs with, its moves (an enraged-only one in red), the soul it leaves, how many fell.
        void JournalPage(RectTransform side, SoulMonsterData monster, List<string> homes, List<string> packs)
        {
            var paper = SoulUi.Framed("Journal", side, Paper, PaperEdge, 3);
            SoulUi.Stretch(paper);
            var page = SoulKit.Scroll(paper, 30);
            page.GetComponent<VerticalLayoutGroup>().spacing = 16;

            InkText(page, "탐험 일지  ·  " + (homes != null && homes.Count > 0 ? string.Join(", ", homes) : "던전"), 20, InkFaded, TextAlignmentOptions.TopLeft);

            const float sketchSize = 250;
            var top = SoulUi.Rect("Top", page);
            SoulUi.Layout(top.gameObject, -1, sketchSize);
            var sketch = SoulUi.Framed("Sketch", top, PaperDark, InkFaded, 2);
            SoulUi.Place(sketch, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(sketchSize, 0));
            var picture = SoulUi.Rect("Picture", sketch);
            SoulUi.Stretch(picture, 10);
            SoulKit.MonsterFigure(picture, monster, 6, new Vector2(sketchSize - 24, sketchSize - 28));

            var name = InkText(top, $"<b>{monster.Name}</b>", 40, Ink, TextAlignmentOptions.TopLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.FitLine(name, 28);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(sketchSize + 24, -58), new Vector2(0, -4));
            var traits = new List<string>();
            if (homes != null && homes.Contains("보스 훈련소")) traits.Add(SoulUi.Colored("보스 훈련소", InkRed));
            else if (monster.Guardian) traits.Add(SoulUi.Colored("보스", InkRed));
            else if (monster.Elite) traits.Add(SoulUi.Colored("엘리트", InkRed));
            if (monster.Undead) traits.Add("언데드");
            if (monster.Evasive) traits.Add("몸을 피한다");
            if (monster.CanEnrage) traits.Add("궁지에 몰리면 광폭해진다");
            var nature = InkText(top, string.Join("  ·  ", traits), 24, Ink, TextAlignmentOptions.TopLeft);
            SoulUi.Place(nature.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(sketchSize + 24, -150), new Vector2(0, -66));
            long slain = SoulHall.Slain(monster);
            if (slain > 0)
            {
                var count = InkText(top, $"쓰러뜨린 수  <b>{slain:N0}</b>", 22, InkFaded, TextAlignmentOptions.BottomLeft);
                SoulUi.Place(count.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(sketchSize + 24, 4), new Vector2(0, 40));
            }

            InkRule(page);
            string written = SoulMonsterJournal.Of(monster);
            if (!string.IsNullOrEmpty(written)) InkText(page, written, 27, Ink, TextAlignmentOptions.TopLeft).lineSpacing = 18;

            var notes = new List<(string head, string text)>();
            if (packs != null && packs.Count > 0) notes.Add(("무리", string.Join(", ", packs)));
            var moves = new List<string>();
            var enraged = new List<string>();
            foreach (var telegraph in monster.Telegraphs) if (telegraph != null && !moves.Contains(telegraph.SkillName)) moves.Add(telegraph.SkillName);
            if (monster.CanEnrage)
                foreach (var telegraph in monster.EnrageTelegraphs)
                    if (telegraph != null && !moves.Contains(telegraph.SkillName) && !enraged.Contains(telegraph.SkillName)) enraged.Add(telegraph.SkillName);
            if (moves.Count > 0) notes.Add(("기술", string.Join(", ", moves)));
            if (enraged.Count > 0) notes.Add(("광폭", SoulUi.Colored(string.Join(", ", enraged), InkRed)));
            var soul = monster.DroppedSoul;
            if (soul != null)
            {
                var gifts = new List<string>();
                foreach (var skill in soul.ActiveSkills) if (skill != null) gifts.Add(skill.SkillName);
                foreach (var passive in soul.Passives) if (passive != null) gifts.Add(passive.SkillName);
                notes.Add(("영혼", $"{soul.OriginMonster}의 영혼" + (gifts.Count > 0 ? $"  ({string.Join(", ", gifts)})" : "")));
            }
            if (notes.Count == 0) return;
            InkRule(page);
            foreach (var (head, text) in notes)
                InkText(page, $"<b>{SoulUi.Colored(head, InkFaded)}</b>    {text}", 24, Ink, TextAlignmentOptions.TopLeft);
        }

        static void InkRule(Transform page)
        {
            var rule = SoulUi.Panel("Rule", page, new Color(InkFaded.r, InkFaded.g, InkFaded.b, .6f));
            rule.raycastTarget = false;
            SoulUi.Layout(rule.gameObject, -1, 2);
        }

        // Text at exactly this size (SoulUi.Text lifts small text to a phone's reading size).
        static TextMeshProUGUI InkText(Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var label = SoulUi.Text(parent, text, size, color, align);
            label.fontSize = size;
            return label;
        }
    }
}
