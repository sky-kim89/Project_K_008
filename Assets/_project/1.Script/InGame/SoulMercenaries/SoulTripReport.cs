using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulMeterKind { Damage, Heal, Prevent }

    [Serializable]
    public sealed class SoulMeterEntry
    {
        public string Source; // the pattern, skill, passive or item it came from
        public float Amount;
        public int Count;
    }

    // 전투 통계: one mercenary's damage dealt, healing done and damage kept off (its own or an ally's), by source.
    [Serializable]
    public sealed class SoulMeter
    {
        public List<SoulMeterEntry> Damage = new List<SoulMeterEntry>(), Heal = new List<SoulMeterEntry>(), Prevent = new List<SoulMeterEntry>();
        public float Taken;

        public List<SoulMeterEntry> Of(SoulMeterKind kind) => kind == SoulMeterKind.Damage ? Damage : kind == SoulMeterKind.Heal ? Heal : Prevent;

        public float Total(SoulMeterKind kind)
        {
            float sum = 0;
            foreach (var entry in Of(kind)) sum += entry.Amount;
            return sum;
        }

        public void Add(SoulMeterKind kind, string source, float amount)
        {
            if (amount <= 0) return;
            var list = Of(kind);
            if (string.IsNullOrEmpty(source)) source = "기타";
            var entry = list.Find(e => e.Source == source);
            if (entry == null) list.Add(entry = new SoulMeterEntry { Source = source });
            entry.Amount += amount;
            entry.Count++;
        }

        // Biggest first.
        public List<SoulMeterEntry> Ranked(SoulMeterKind kind)
        {
            var list = new List<SoulMeterEntry>(Of(kind));
            list.Sort((a, b) => b.Amount.CompareTo(a.Amount));
            return list;
        }

        // One combat event into the meters (`of`: a mercenary's meter, null when it is not counted). Damage counts
        // against monsters only (a confused blow on a friend is no share of the fight). A raised skeleton's blows are
        // its master's damage, and the blows it takes in the party's place its master's 탱 (user 2026-12-13), both
        // under the skill that raised it.
        public static void Count(SoulCombatEvent evt, Func<SoulMercenary, SoulMeter> of)
        {
            switch (evt.Kind)
            {
                case SoulEventKind.Hit:
                case SoulEventKind.Damage:
                    if (evt.Target is SoulMonster foe && !foe.Allied)
                    {
                        if (evt.Actor is SoulMercenary dealer) of(dealer)?.Add(SoulMeterKind.Damage, evt.Label, evt.Amount);
                        else if (evt.Actor is SoulMonster raised && raised.Master is SoulMercenary master)
                            of(master)?.Add(SoulMeterKind.Damage, raised.RaisedBy != null ? raised.RaisedBy.SkillName : evt.Label, evt.Amount);
                    }
                    else if (evt.Target is SoulMonster shield && shield.Master is SoulMercenary owner && !(evt.Actor is SoulMercenary))
                        of(owner)?.Add(SoulMeterKind.Prevent, shield.RaisedBy != null ? shield.RaisedBy.SkillName : evt.Label, evt.Amount);
                    if (evt.Target is SoulMercenary hurt) { var meter = of(hurt); if (meter != null) meter.Taken += evt.Amount; }
                    break;
                case SoulEventKind.Heal:
                    if (evt.Actor is SoulMercenary healer && evt.Target is SoulMercenary) of(healer)?.Add(SoulMeterKind.Heal, evt.Label, evt.Amount);
                    break;
                case SoulEventKind.Prevent:
                    if (evt.Actor is SoulMercenary keeper && evt.Target is SoulMercenary) of(keeper)?.Add(SoulMeterKind.Prevent, evt.Label, evt.Amount);
                    break;
            }
        }

        // ── recording (SoulCombat's static rules have no session: the one ticking sets Feed) ──

        public static List<SoulCombatEvent> Feed;

        public static void Record(SoulEventKind kind, SoulCombatant by, SoulCombatant unit, float amount, string source)
        {
            if (Feed != null && amount > 0) Feed.Add(new SoulCombatEvent { Kind = kind, Actor = by, Target = unit, Amount = amount, Label = source });
        }

        // HP back to `unit` (up to its max), credited to `by`; what it actually healed.
        public static float Mend(SoulCombatant by, SoulCombatant unit, float amount, string source)
        {
            float before = unit.Hp;
            unit.Hp = Mathf.Min(unit.Stats.Total(StatType.MaxHp), unit.Hp + Mathf.Max(0, amount));
            float healed = Mathf.Max(0, unit.Hp - before);
            Record(SoulEventKind.Heal, by, unit, healed, source);
            return healed;
        }

        // HP off `unit` with no blow to draw (status ticks, thorns, reflection, counters, passives), credited to `by`.
        public static float Hurt(SoulCombatant by, SoulCombatant unit, float amount, string source)
        {
            if (unit.Invulnerable) return 0;
            float before = unit.Hp;
            unit.Hp = Mathf.Max(0, unit.Hp - Mathf.Max(0, amount));
            float lost = before - unit.Hp;
            Record(SoulEventKind.Damage, by, unit, lost, source);
            return lost;
        }
    }

    // What one expedition did, floor after floor (every floor's session shares it): each mercenary's fighting and
    // what the party found on the way.
    public sealed class SoulTripTally
    {
        public sealed class Line
        {
            public int Kills, Evasions, Guards;
            public readonly SoulMeter Meter = new SoulMeter();
            // the trip's single biggest blow on a monster (명예의 전당 · 최강의 한 방): how much, with what, on whom, where
            public float BestHit;
            public string BestSkill, BestTarget;
            public int BestFloor;
            public float Dealt => Meter.Total(SoulMeterKind.Damage);
            public float Taken => Meter.Taken;
        }
        public readonly Dictionary<SoulMercenary, Line> Heroes = new Dictionary<SoulMercenary, Line>();
        public readonly List<SoulItem> Items = new List<SoulItem>();
        public readonly List<string> Supplies = new List<string>();  // supply ids found in chests
        public readonly List<(SoulMercenary hero, SoulData soul)> Absorbed = new List<(SoulMercenary, SoulData)>();

        public Line For(SoulMercenary hero)
        {
            if (!Heroes.TryGetValue(hero, out var line)) Heroes[hero] = line = new Line();
            return line;
        }

        // One combat event into the tally of the party each mercenary in it belongs to (`owner`: on a shared floor
        // the monsters' blows land in the host party's feed).
        public static void Count(SoulCombatEvent evt, Func<SoulMercenary, SoulTripTally> owner, int floor = 0)
        {
            SoulMeter.Count(evt, hero => owner(hero)?.For(hero).Meter);
            switch (evt.Kind)
            {
                case SoulEventKind.Hit:
                case SoulEventKind.Damage:
                    if (evt.Actor is SoulMercenary dealer && evt.Target is SoulMonster struck)
                    {
                        var tally = owner(dealer);
                        if (tally == null) break;
                        var line = tally.For(dealer);
                        if (evt.Amount <= line.BestHit) break;
                        line.BestHit = evt.Amount;
                        line.BestSkill = string.IsNullOrEmpty(evt.Label) ? "공격" : evt.Label;
                        line.BestTarget = struck.Data != null ? struck.Data.Name : "";
                        line.BestFloor = floor;
                    }
                    break;
                case SoulEventKind.Evade:
                case SoulEventKind.Roll:
                    if (evt.Target is SoulMercenary dodger) { var tally = owner(dodger); if (tally != null) tally.For(dodger).Evasions++; }
                    break;
                case SoulEventKind.Guard:
                    if (evt.Target is SoulMercenary guard) { var tally = owner(guard); if (tally != null) tally.For(guard).Guards++; }
                    break;
            }
        }
    }

    public enum SoulFindKind { Item, Book, Soul, Supply }

    // The report of a party's last expedition (saved): one a party, the newest replacing the one before.
    [Serializable]
    public sealed class SoulTripReport
    {
        public int Party, Day, Floor, Gold;
        public int Wave; // > 0: the village's defence against that wave
        public bool Challenge; // through the boss portal
        public int ChallengeDay = -1;
        public bool ChallengeCompleted;
        public int ChallengeLimit;
        public string Outcome;
        public bool Seen;
        public List<SoulTripHero> Heroes = new List<SoulTripHero>();
        public List<SoulTripFind> Found = new List<SoulTripFind>();
        // The storehouse was over its room when the party came home: this many spare pieces went (sold for SoldGold,
        // or left behind with no shop: Dumped), this trip's finds among them marked Sold.
        public int SoldCount, SoldGold;
        public bool Dumped;

        public string Title => Wave > 0 ? $"{Party}파티 · {Wave}차 웨이브" : $"{Party}파티 · {Day}일차";
    }

    [Serializable]
    public sealed class SoulTripHero
    {
        public string Id, Name;
        public bool Alive;
        public string Revived;  // fell and was brought back down there: "소생" (a skill) or "부활" (the scroll); empty: no
        public int LevelFrom, LevelTo, Trained, Kills, Evasions, Guards;
        public float Dealt, Taken;
        public SoulMeter Meter = new SoulMeter(); // by source (older reports: empty)
    }

    [Serializable]
    public sealed class SoulTripFind
    {
        public SoulFindKind Kind;
        public string Name;
        public int Grade;   // items: the grade colour
        public bool Worn;   // items: put on down there
        public bool Sold;   // items: sold (or left behind) at once — the storehouse was full
        public SoulSave.Item Gear;           // items: the piece as saved (its options for the tooltip)
        [NonSerialized] public SoulItem Item; // items: read back from Gear
        public string Key;                   // books: the skill asset, souls: the soul asset
        public string Hero;                  // souls: who absorbed it (empty: kept in a soul stone)
        [NonSerialized] public SoulActiveSkillData Book; // read back from Key
        [NonSerialized] public SoulData Soul;
    }

    // Who went down, as they were when they left (levels and the stats that grow in the dungeon).
    public sealed class SoulTripStart
    {
        public int Level;
        public readonly Dictionary<StatType, float> Stats = new Dictionary<StatType, float>();

        // every upper stat a level can grow (the main six and the rest: durability, the powers, recovery …)
        public static readonly StatType[] Grown =
        {
            StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck,
            StatType.Regeneration, StatType.Durability, StatType.AntiMagic, StatType.Recovery,
        };

        // Level growth and experience-born 정신력 (the stats a trip can raise; the level's pick waits for home).
        public static float Grew(SoulMercenary hero, StatType stat)
        {
            hero.MentalStats.TryGetValue(stat, out float mental);
            return hero.Grown(stat) + mental;
        }

        public static SoulTripStart Of(SoulMercenary hero)
        {
            var start = new SoulTripStart { Level = hero.ShownLevel };
            foreach (var stat in Grown) start.Stats[stat] = Grew(hero, stat);
            return start;
        }
    }

    public sealed partial class SoulCampaign
    {
        // Newest first, one a party.
        public readonly List<SoulTripReport> Reports = new List<SoulTripReport>();
        public SoulTripReport LastReport(int party) => Reports.Find(r => r.Party == party);
        // The watched party's trip just ended on screen: the village opens its return summary at once (its number; 0 none).
        public int ReturnResultPending;
        // Keep the latest boss run even if a fallen party goes on another expedition before it ends.
        public readonly List<SoulTripReport> ChallengeResults = new List<SoulTripReport>();

        public List<SoulTripReport> ChallengeReports(int day)
        {
            var list = ChallengeResults.FindAll(r => r.ChallengeDay == day);
            if (list.Count == 0) list = Reports.FindAll(r => r.Challenge && r.ChallengeDay == day);
            list.Sort((a, b) => a.Party.CompareTo(b.Party));
            return list;
        }

        SoulTripReport MakeReport(SoulExpedition trip)
        {
            var session = trip.Session;
            var report = new SoulTripReport { Party = trip.Number, Day = SoulClock.Day(Clock), Floor = session.Floor, Wave = trip.Wave, Challenge = trip.Challenge,
                ChallengeDay = trip.ChallengeDay, ChallengeCompleted = trip.Challenge && session.Finished && !session.HasNextFloor, ChallengeLimit = session.ChallengeLimit,
                Gold = session.Gold, Outcome = trip.Status };
            foreach (var hero in trip.Party)
            {
                var line = session.Tally.For(hero);
                var entry = new SoulTripHero
                {
                    Id = hero.Id, Name = hero.Name, Alive = session.Mercenaries.Contains(hero) && hero.Alive, LevelTo = hero.ShownLevel, Trained = hero.Trained,
                    Kills = line.Kills, Evasions = line.Evasions, Guards = line.Guards, Dealt = line.Dealt, Taken = line.Taken, Meter = line.Meter,
                };
                entry.LevelFrom = trip.Start.TryGetValue(hero, out var start) ? start.Level : hero.ShownLevel;
                if (entry.Alive && session.Revived.TryGetValue(hero, out string how)) entry.Revived = how;
                report.Heroes.Add(entry);
            }
            foreach (var item in session.Tally.Items)
                report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Item, Name = item.Name, Grade = item.Grade, Worn = !session.Inventory.Contains(item), Gear = SoulSave.Write(item), Item = item });
            foreach (var book in session.FoundBooks) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Book, Name = book.SkillName, Key = book.name, Book = book });
            foreach (var (hero, soul) in session.Tally.Absorbed) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Soul, Name = soul.OriginMonster, Key = soul.name, Hero = hero.Id, Soul = soul });
            foreach (var soul in session.Vault) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Soul, Name = soul.OriginMonster, Key = soul.name, Soul = soul });
            foreach (var id in session.Tally.Supplies) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Supply, Name = SoulSupplies.Get(id)?.Name ?? id });
            Reports.RemoveAll(r => r.Party == report.Party);
            Reports.Insert(0, report);
            if (trip.Challenge) ChallengeResults.Add(report);
            return report;
        }
    }
}
