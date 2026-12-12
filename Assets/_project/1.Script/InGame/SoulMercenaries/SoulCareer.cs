using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // What one party gets from its members' 경력 재능, for one trip (dungeon, boss portal, wave): the best of each
    // aura among them, and the mastery rules of any at Lv.5. Shared by every member (SoulMercenary.CareerParty).
    public sealed class SoulCareerParty
    {
        public float Exp, Fatigue, React, Damage;          // 교관 · 행군 대장 · 정찰병 · 선봉장 (the rest ride on a stat layer)
        public SoulMercenary Mentor;                        // 교관 마스터: whoever has it (the highest level of them)
        public SoulMercenary Medic;                         // 군의관 마스터
        public bool LastStand, FatigueEase, QuickRecast, Avenge, FirstReact, RareFind;
        // what was spent: 백전노장 once a trip, 군의관 once a fight, 정찰병 once a fight each; 선봉장's fury lasts the fight
        public bool LastStandUsed, MedicUsed, Avenging;
        public readonly HashSet<SoulMercenary> Reacted = new HashSet<SoulMercenary>();

        public bool Any => Exp > 0 || Fatigue > 0 || React > 0 || Damage > 0 || Mentor != null || Medic != null
                           || LastStand || FatigueEase || QuickRecast || Avenge || FirstReact || RareFind;

        public void NewFight() { MedicUsed = false; Avenging = false; Reacted.Clear(); }
    }

    // 경력 재능 (2026-12-10): a hire from guild Lv.10 on may come with one (SoulTalentKind.Career) and a few passives on top
    // of its picks, and asks more for them. Each works for the whole party it goes down with (itself included); of the
    // same talent twice in a party only the higher counts. Lv.5 brings its mastery (a rule, PassiveMastery<Id>).
    public static class SoulCareer
    {
        public const string LayerKey = "career:party";
        public const string Mentor = "mentor", Veteran = "veteran", Marcher = "marcher", Medic = "medic",
            Tactician = "tactician", Vanguard = "vanguard", Scout = "lookout", Hunter = "treasure";

        // masteries
        public const float MentorExp = .25f, MedicBelow = .3f, MedicHeal = .25f, QuickRecastChance = .15f, AvengeDamage = .15f,
            FatigueEaseShare = .5f, RareFindChance = .15f;

        // stats that ride on the party layer as they are (the effect stat each aura becomes)
        static readonly (StatType aura, StatType effect)[] Layered =
        {
            (StatType.PartyWound, StatType.WoundResist), (StatType.PartyRegen, StatType.HpRegen),
            (StatType.PartyCooldown, StatType.SkillCooldownReduce), (StatType.PartyLoot, StatType.LootFind),
        };

        // Before `members` leave: each gets what the party's careers give. Rebuilds them.
        public static void Apply(List<SoulMercenary> members, SoulStatRules rules)
        {
            foreach (var hero in members) { Clear(hero); hero.Rebuild(rules); }
            var party = new SoulCareerParty();
            float Best(StatType stat) { float best = 0; foreach (var hero in members) best = Mathf.Max(best, hero.Stats.Total(stat)); return best; }
            party.Exp = Best(StatType.PartyExp);
            party.Fatigue = Mathf.Clamp(Best(StatType.PartyFatigue), 0, .9f);
            party.React = Best(StatType.PartyReact);
            party.Damage = Best(StatType.PartyDamage);
            foreach (var hero in members)
                foreach (var talent in hero.Talents)
                {
                    if (talent.Key == null || talent.Key.Kind != SoulTalentKind.Career || talent.Value < talent.Key.MaxTier) continue;
                    switch (talent.Key.Id)
                    {
                        case Mentor: if (party.Mentor == null || hero.Level > party.Mentor.Level) party.Mentor = hero; break;
                        case Veteran: party.LastStand = true; break;
                        case Marcher: party.FatigueEase = true; break;
                        case Medic: party.Medic = party.Medic ?? hero; break;
                        case Tactician: party.QuickRecast = true; break;
                        case Vanguard: party.Avenge = true; break;
                        case Scout: party.FirstReact = true; break;
                        case Hunter: party.RareFind = true; break;
                    }
                }
            var layer = new List<SoulStatBonus>();
            foreach (var (aura, effect) in Layered)
            {
                float value = Best(aura);
                if (value > 0) layer.Add(new SoulStatBonus { Stat = effect, Value = value });
            }
            if (!party.Any && layer.Count == 0) return;
            foreach (var hero in members)
            {
                hero.CareerParty = party;
                if (layer.Count > 0) hero.Buffs[LayerKey] = layer.ToArray();
                hero.Rebuild(rules);
            }
        }

        // Back home (or out of a party): nothing from it any more. The caller rebuilds.
        public static void Clear(SoulMercenary hero)
        {
            hero.CareerParty = null;
            hero.Buffs.Remove(LayerKey);
        }

        // ── what the effects read ──
        public static float Exp(SoulMercenary hero) => hero?.CareerParty?.Exp ?? 0;
        public static float React(SoulMercenary hero) => hero?.CareerParty?.React ?? 0;
        public static float Fatigue(SoulMercenary hero) => hero?.CareerParty?.Fatigue ?? 0;

        // Kill experience: 교관, and its mastery for anyone below the mentor's level.
        public static float ExpScale(SoulMercenary hero)
        {
            var party = hero?.CareerParty;
            if (party == null) return 1;
            return 1 + party.Exp + (party.Mentor != null && party.Mentor != hero && hero.Level < party.Mentor.Level ? MentorExp : 0);
        }

        // Damage dealt: 선봉장, and its fury once a comrade has fallen this fight.
        public static float DamageScale(SoulCombatant unit)
        {
            var party = (unit as SoulMercenary)?.CareerParty;
            if (party == null) return 1;
            return 1 + party.Damage + (party.Avenging ? AvengeDamage : 0);
        }

        // 행군 대장 마스터: the tired debuffs at half.
        public static float FatigueEase(SoulMercenary hero) => hero?.CareerParty != null && hero.CareerParty.FatigueEase ? FatigueEaseShare : 1;

        // 정찰병 마스터: the first attack each fights meets is always met.
        public static bool FirstReact(SoulMercenary hero)
        {
            var party = hero?.CareerParty;
            return party != null && party.FirstReact && party.Reacted.Add(hero);
        }

        // 전술가 마스터: the skill may be ready again at once.
        public static bool QuickRecast(SoulCombatant unit, System.Random random)
        {
            var party = (unit as SoulMercenary)?.CareerParty;
            return party != null && party.QuickRecast && random.NextDouble() < QuickRecastChance;
        }

        // 보물 사냥꾼 마스터: any of the living has it.
        public static bool RareFind(List<SoulMercenary> party)
        {
            foreach (var hero in party) if (hero.Alive && hero.CareerParty != null && hero.CareerParty.RareFind) return true;
            return false;
        }

        // After a blow (SoulCombat.Defy): 백전노장 마스터 holds a falling comrade at 1 HP once a trip (a 거부의 / 불사 of
        // its own goes first); 군의관 마스터 mends the first one under 30% once a fight.
        public static void AfterBlow(SoulMercenary hero)
        {
            var party = hero.CareerParty;
            if (party == null) return;
            if (!hero.Alive)
            {
                bool ownDefy = !hero.DefyUsed && hero.Stats.Total(StatType.DeathDefy) > 0;
                if (!party.LastStand || party.LastStandUsed || ownDefy) return;
                party.LastStandUsed = true;
                hero.Hp = 1;
                hero.Action = "백전노장 — 버텨냈다";
                return;
            }
            if (party.Medic == null || party.MedicUsed) return;
            float max = hero.Stats.Total(StatType.MaxHp);
            if (hero.Hp >= max * MedicBelow) return;
            party.MedicUsed = true;
            SoulMeter.Mend(party.Medic, hero, max * MedicHeal, "야전 의술");
        }

        // Each tick of a party's session: a new fight clears what was spent; a comrade down in a fight rouses 선봉장.
        public static void Watch(List<SoulMercenary> members, bool fighting, bool wasFighting, int aliveBefore, int aliveNow)
        {
            SoulCareerParty party = null;
            foreach (var hero in members) if (hero.CareerParty != null) { party = hero.CareerParty; break; }
            if (party == null) return;
            if (fighting && !wasFighting) party.NewFight();
            else if (!fighting && wasFighting) party.Avenging = false;
            if (fighting && party.Avenge && aliveNow < aliveBefore) party.Avenging = true;
        }

        // ── hires ──
        public const int GuildLevelFrom = 10;
        public const float Chance = .4f;
        public static readonly int[] TierWeights = { 50, 35, 15 };          // Lv.1 / 2 / 3
        public static readonly int[] ExtraWeights = { 30, 35, 25, 10 };     // 0 / 1 / 2 / 3 passives on top
        public static readonly int[] TierPrice = { 0, 1500, 3000, 5000 };
        public const int ExtraPrice = 1000;

        public static int Price(int tier, int extras) => TierPrice[Mathf.Clamp(tier, 0, TierPrice.Length - 1)] + ExtraPrice * Mathf.Max(0, extras);

        public static int Pick(System.Random random, int[] weights)
        {
            int total = 0;
            foreach (int weight in weights) total += weight;
            int roll = random.Next(total);
            for (int i = 0; i < weights.Length; i++) { roll -= weights[i]; if (roll < 0) return i; }
            return weights.Length - 1;
        }
    }
}
