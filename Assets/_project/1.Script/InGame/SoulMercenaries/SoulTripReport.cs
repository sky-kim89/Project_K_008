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
        // against monsters only (a confused blow on a friend is no share of the fight).
        public static void Count(SoulCombatEvent evt, Func<SoulMercenary, SoulMeter> of)
        {
            switch (evt.Kind)
            {
                case SoulEventKind.Hit:
                case SoulEventKind.Damage:
                    if (evt.Actor is SoulMercenary dealer && evt.Target is SoulMonster) of(dealer)?.Add(SoulMeterKind.Damage, evt.Label, evt.Amount);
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
            public float Dealt => Meter.Total(SoulMeterKind.Damage);
            public float Taken => Meter.Taken;
        }
        public readonly Dictionary<SoulMercenary, Line> Heroes = new Dictionary<SoulMercenary, Line>();
        public readonly List<SoulItem> Items = new List<SoulItem>();
        public readonly List<string> Supplies = new List<string>();  // supply ids found in chests
        public readonly List<string> Absorbed = new List<string>();  // "who: whose soul"

        public Line For(SoulMercenary hero)
        {
            if (!Heroes.TryGetValue(hero, out var line)) Heroes[hero] = line = new Line();
            return line;
        }

        // One combat event into the tally of the party each mercenary in it belongs to (`owner`: on a shared floor
        // the monsters' blows land in the host party's feed).
        public static void Count(SoulCombatEvent evt, Func<SoulMercenary, SoulTripTally> owner)
        {
            SoulMeter.Count(evt, hero => owner(hero)?.For(hero).Meter);
            switch (evt.Kind)
            {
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

    // The report of a finished expedition (saved): kept in the village for the party to be looked at.
    [Serializable]
    public sealed class SoulTripReport
    {
        public int Party, Day, Floor, Gold;
        public int Wave; // > 0: the village's defence against that wave
        public string Outcome;
        public bool Seen;
        public List<SoulTripHero> Heroes = new List<SoulTripHero>();
        public List<SoulTripFind> Found = new List<SoulTripFind>();

        public string Title => Wave > 0 ? $"{Party}파티 · {Wave}차 웨이브" : $"{Party}파티 · {Day}일차";
    }

    [Serializable]
    public sealed class SoulTripHero
    {
        public string Id, Name;
        public bool Alive;
        public int LevelFrom, LevelTo, Trained, Kills, Evasions, Guards;
        public float Dealt, Taken;
        public SoulMeter Meter = new SoulMeter(); // by source (older reports: empty)
        public List<SoulTripGain> Gains = new List<SoulTripGain>();
    }

    [Serializable]
    public sealed class SoulTripGain
    {
        public StatType Stat;
        public int Amount;
    }

    [Serializable]
    public sealed class SoulTripFind
    {
        public SoulFindKind Kind;
        public string Name;
        public int Grade;   // items: the grade colour
        public bool Worn;   // items: put on down there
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
            var start = new SoulTripStart { Level = hero.Level };
            foreach (var stat in Grown) start.Stats[stat] = Grew(hero, stat);
            return start;
        }
    }

    public sealed partial class SoulCampaign
    {
        public const int KeptReports = 30;
        // Newest first.
        public readonly List<SoulTripReport> Reports = new List<SoulTripReport>();
        public SoulTripReport LastReport(int party) => Reports.Find(r => r.Party == party);

        SoulTripReport MakeReport(SoulExpedition trip)
        {
            var session = trip.Session;
            var report = new SoulTripReport { Party = trip.Number, Day = SoulClock.Day(Clock), Floor = session.Floor, Wave = trip.Wave, Gold = session.Gold, Outcome = trip.Status };
            foreach (var hero in trip.Party)
            {
                var line = session.Tally.For(hero);
                var entry = new SoulTripHero
                {
                    Id = hero.Id, Name = hero.Name, Alive = session.Mercenaries.Contains(hero) && hero.Alive, LevelTo = hero.Level, Trained = hero.Trained,
                    Kills = line.Kills, Evasions = line.Evasions, Guards = line.Guards, Dealt = line.Dealt, Taken = line.Taken, Meter = line.Meter,
                };
                if (trip.Start.TryGetValue(hero, out var start))
                {
                    entry.LevelFrom = start.Level;
                    foreach (var stat in SoulTripStart.Grown)
                    {
                        int gain = Mathf.RoundToInt(SoulTripStart.Grew(hero, stat) - start.Stats[stat]);
                        if (gain > 0) entry.Gains.Add(new SoulTripGain { Stat = stat, Amount = gain });
                    }
                }
                else entry.LevelFrom = hero.Level;
                report.Heroes.Add(entry);
            }
            foreach (var item in session.Tally.Items)
                report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Item, Name = item.Name, Grade = item.Grade, Worn = !session.Inventory.Contains(item) });
            foreach (var book in session.FoundBooks) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Book, Name = book.SkillName });
            foreach (var soul in session.Tally.Absorbed) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Soul, Name = soul });
            foreach (var soul in session.Vault) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Soul, Name = soul.OriginMonster + " (영혼석)" });
            foreach (var id in session.Tally.Supplies) report.Found.Add(new SoulTripFind { Kind = SoulFindKind.Supply, Name = SoulSupplies.Get(id)?.Name ?? id });
            Reports.Insert(0, report);
            while (Reports.Count > KeptReports) Reports.RemoveAt(Reports.Count - 1);
            return report;
        }
    }
}
