using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 서고: 용병을 고르고, 그 용병의 스킬을 보며 스킬북을 쓴다 ─────────
    // Left: the company. Right: the chosen mercenary's stats and skills (each at its own level), then the books on hand, the usable ones first — a book
    // shows what it would do for this one (learn, a level up, the stronger form); picked (the first one on its own), it is spent or sold with the
    // buttons pinned under the panel's scroll. Under the books, the basics the library teaches without one (for gold, to Lv.1).

    public sealed class SoulLibraryPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Library;
        SoulMercenary reader;          // whose skills are shown
        SoulActiveSkillData book;      // the book picked
        SoulActiveSkillData lesson;    // or the basic skill picked (taught without a book)

        static readonly Color Parchment = new Color(.85f, .75f, .5f);
        static Sprite Icon(SoulActiveSkillData skill) => skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill");

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (reader != null && !Campaign.Roster.Contains(reader)) reader = null;
            if (reader == null && Campaign.Roster.Count > 0) reader = Campaign.Roster[0];
            if (book != null && !Campaign.Books.Contains(book)) book = null;
            if (lesson != null && (reader == null || !Campaign.Lessons(reader).Contains(lesson) || SoulCampaign.KnownSkills(reader).Contains(lesson))) lesson = null;
            var (mainArea, sideArea) = SoulKit.Split(body, 780);
            var main = SoulKit.Scroll(mainArea);

            SoulKit.Section(main, "용병", $"{Campaign.Roster.Count}");
            var cards = SoulKit.FitGrid(main, HeroCardWidth, HeroCardHeight, 10);
            foreach (var hero in Campaign.Roster)
            {
                var one = hero;
                // how many of the books on hand this one could use now
                int usable = 0;
                foreach (var b in DistinctBooks()) if (Campaign.BookBlock(hero, b, out _) == null) usable++;
                HeroCard(cards, hero, hero == reader, () => { reader = one; lesson = null; Refresh(); }, usable > 0 ? $"책 {usable}" : null, SoulUi.Good);
            }

            if (reader == null) { SoulKit.Side(sideArea); return; }

            // the books this one can use now (learn or level up) first, the rest after them
            var books = DistinctBooks();
            var ready = books.FindAll(b => Campaign.BookBlock(reader, b, out _) == null);
            books.RemoveAll(ready.Contains);
            books.InsertRange(0, ready);
            if (book == null && lesson == null && books.Count > 0) book = books[0];

            // 배우기·팔기 sit under the scroll, always in view
            var side = SoulKit.Side(sideArea, book != null || lesson != null ? 52 : 0, out var foot);
            HeroTitleLine(side, reader);

            // skills grow with these: the six main stats and what the skill numbers lean on
            var mainStats = SoulKit.FitGrid(side, 220, 72, 8, 3);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(mainStats, reader, stat, Campaign.Rules);
            var keys = SoulKit.FitGrid(side, 340, 40, 6, 2);
            foreach (var stat in new[] { StatType.Attack, StatType.SpellPower, StatType.ActionSpeed, StatType.MaxMp })
                SoulSheetKit.StatRow(keys, reader, stat, Campaign.Rules);

            var skills = SoulCampaign.KnownSkills(reader);
            SoulKit.Section(side, "보유 스킬", $"{skills.Count}");
            var grid = SoulKit.Grid(side, new Vector2(94, 94), 8);
            foreach (var skill in skills)
            {
                var known = skill;
                int level = SoulCampaign.HeroSkillLevel(reader, skill);
                var tile = SoulKit.Tile(grid, Icon(skill), 94, Color.clear, $"Lv{level}", level >= known.MaxLevel ? SoulUi.Accent : Color.white, false, false,
                    () => { if (Campaign.Books.Contains(known)) { book = known; lesson = null; } Refresh(); }, pad: 4);
                SoulTooltip.Attach(tile, Icon(known), SoulDescribe.SkillTitle(reader, known), () => SoulDescribe.SkillLines(reader, known, Campaign.Rules));
            }

            SoulKit.Section(side, "스킬북", $"{Campaign.Books.Count}");
            var shelf = SoulKit.Grid(side, new Vector2(94, 94), 8);
            foreach (var b in books)
            {
                var one = b;
                int count = Campaign.Books.FindAll(x => x == b).Count;
                string block = Campaign.BookBlock(reader, b, out var use);
                string badge = block != null ? null : use == SoulCampaign.BookUse.Learn ? "배움" : "Lv+1";
                var tile = SoulKit.Tile(shelf, Icon(b), 94, Parchment, badge ?? (count > 1 ? $"×{count}" : null), block == null ? SoulUi.Good : Color.white, lesson == null && book == b, block != null,
                    () => { book = one; lesson = null; Refresh(); }, pad: 4);
                SoulTooltip.Attach(tile, Icon(one), $"스킬북 '{one.SkillName}'" + (count > 1 ? $"  <size=24>×{count}</size>" : ""), () =>
                {
                    var lines = new List<SoulLine>();
                    string why = Campaign.BookBlock(reader, one, out var how);
                    lines.Add(new SoulLine(SoulIconSet.Ui(why == null ? "level" : "lock"), why == null ? UseText(one, how) : SoulUi.Colored(why, SoulUi.Bad)));
                    lines.AddRange(SoulDescribe.SkillLines(reader, one, Campaign.Rules));
                    return lines;
                });
            }

            // the basics taught without a book (those it does not know yet)
            var lessons = Campaign.Lessons(reader).FindAll(l => !SoulCampaign.KnownSkills(reader).Contains(l));
            if (lessons.Count > 0)
            {
                SoulKit.Section(side, "기초 스킬", $"{lessons.Count}");
                var desk = SoulKit.Grid(side, new Vector2(94, 94), 8);
                foreach (var l in lessons)
                {
                    var one = l;
                    string block = Campaign.LessonBlock(reader, l);
                    bool open = Campaign.LibraryLevel >= Campaign.LessonLevel(l);
                    var tile = SoulKit.Tile(desk, Icon(l), 94, Color.clear, open ? $"{SoulCampaign.LessonPrice(l)}" : null, block == null ? SoulUi.Good : SoulUi.Bad, lesson == l, block != null,
                        () => { lesson = one; Refresh(); }, pad: 4);
                    SoulTooltip.Attach(tile, Icon(one), SoulDescribe.SkillTitle(reader, one), () =>
                    {
                        var lines = new List<SoulLine>();
                        string why = Campaign.LessonBlock(reader, one);
                        lines.Add(new SoulLine(SoulIconSet.Ui(why == null ? "gold" : "lock"), why == null ? $"'{one.SkillName}' 배우기 · {SoulCampaign.LessonPrice(one)}" : SoulUi.Colored(why, SoulUi.Bad)));
                        lines.AddRange(SoulDescribe.SkillLines(reader, one, Campaign.Rules));
                        return lines;
                    });
                }
            }

            if (lesson != null)
            {
                // the basic skill picked: learn it for gold (Lv.1)
                string why = Campaign.LessonBlock(reader, lesson);
                var taught = lesson;
                int price = SoulCampaign.LessonPrice(taught);
                var learn = SoulKit.Action(foot, why ?? $"'{taught.SkillName}' 배우기 · {price}", new Color(.2f, .42f, .7f), why == null,
                    () => Confirm("lesson", $"금화 {price}을(를) 내고 배울까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{reader.Name}</color> · '{taught.SkillName}'</size>",
                        () => { Campaign.TakeLesson(reader, taught, out _); }), 52, SoulIconSet.Ui("gold"));
                SoulUi.Layout(learn.gameObject, -1, 52, 1);
                return;
            }

            if (book == null) return;
            // the book picked: what it does for this one, spend it or sell it
            string reason = Campaign.BookBlock(reader, book, out var action);
            var picked = book;
            var row = foot;
            var spend = SoulKit.Action(row, reason ?? UseText(picked, action), new Color(.2f, .42f, .7f), reason == null,
                () => Confirm("usebook", $"스킬북을 사용할까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{reader.Name}</color> · {UseText(picked, action)}</size>",
                    () => { Campaign.UseBook(reader, picked, out _); }), 52, SoulIconSet.Ui("level"));
            SoulUi.Layout(spend.gameObject, -1, 52, 1);
            var sell = SoulKit.Action(row, $"팔기 {SoulCampaign.BookPrice(picked)}", SoulUi.TabInactive, true, () => { Campaign.SellBook(picked); }, 52, SoulIconSet.Ui("gold"));
            SoulUi.Layout(sell.gameObject, 160, 52);
        }

        // Each kind of book once, in the order found.
        List<SoulActiveSkillData> DistinctBooks()
        {
            var list = new List<SoulActiveSkillData>();
            foreach (var b in Campaign.Books) if (b != null && !list.Contains(b)) list.Add(b);
            return list;
        }

        string UseText(SoulActiveSkillData skill, SoulCampaign.BookUse use)
        {
            int level = SoulCampaign.HeroSkillLevel(reader, skill);
            return use == SoulCampaign.BookUse.Learn ? $"'{skill.SkillName}' 배우기" : $"'{skill.SkillName}' Lv.{level} → {level + 1}";
        }
    }
}
