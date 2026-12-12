using System;
using System.Collections.Generic;
using UnityEngine;
using SoulMercenaries;

namespace SoulMercenaries
{
    public sealed class SoulStatBuild
    {
        public readonly UnitStat Upper = new UnitStat();
        public readonly UnitStat Combat = new UnitStat();
        public UnitAppearanceData Appearance;
        public float Height, Weight, Radius;

        public float Total(StatType id) => Combat.Get(id);
        public float From(string key, StatType id) => Combat.GetLayer(key, id);
    }

    public abstract class SoulCombatant
    {
        public string CombatId;
        public float DownTime; // knocked down (on the ground, cannot act) for this many seconds
        Vector2 position;
        public Vector2 Position
        {
            get => position;
            set
            {
                position = value;
                if (this is SoulMonster monster) monster.SearchFloor?.MoveMonster(monster);
            }
        }
        float hp;
        // Practice preserves hit reactions and damage while keeping the boss and test mercenaries alive.
        public bool PreventDeath;
        public float Hp { get => hp; set => hp = PreventDeath ? Mathf.Max(1, value) : value; }
        public float Mp, Stamina, Cooldown;
        public float MoveTime;
        public string Action;
        // What the UI shows: Action, but held for a moment so a label flipping every tick stays readable.
        public string ShownAction;
        public float ShownFor;
        public SoulCombatant CurrentTarget; // who this unit is fighting right now (flank bonus, escort)
        public Vector2 Facing = Vector2.right; // last direction of movement or attack (forward patterns)
        public SoulStatBuild Stats { get; protected set; }
        public bool Alive => Hp > 0;
        public bool Invulnerable => AirTime > 0 || Untouchable > 0 || this is SoulMonster boss && boss.BossCast != null && boss.BossCast.InFlight;
        // 용기사's leap (SoulActiveSkillData.AirTime): up in the air for AirTime (of AirTotal), nothing reaches it; then it lands
        // on AirTarget (or AirSpot, where that one last stood) with AirSkill. Untouchable: 신의 가호, no harm for that long.
        public float AirTime, AirTotal, Untouchable;
        public SoulActiveSkillData AirSkill;
        public SoulCombatant AirTarget;
        public Vector2 AirSpot;
        public readonly Dictionary<string, float> SkillCooldowns = new Dictionary<string, float>();
        public readonly Dictionary<string, int> PassiveCounters = new Dictionary<string, int>();
        public readonly List<SoulStatusState> Statuses = new List<SoulStatusState>();
        public readonly Dictionary<SoulStatus, float> StatusImmunity = new Dictionary<SoulStatus, float>();
        public float ControlTaken = 1; // share of a stun / freeze / fear / petrify's time that holds (from passives: SoulPassiveSkillData.ControlTaken)
        public bool Has(SoulStatus kind) => Statuses.Exists(status => status.Kind == kind);
        public bool Disabled => DownTime > 0 || Has(SoulStatus.Stun) || Has(SoulStatus.Freeze) || Has(SoulStatus.Petrify);
        public readonly List<SoulTimedBuff> TimedBuffs = new List<SoulTimedBuff>();
        // Current grade of a status (0 = not affected).
        public int Grade(SoulStatus kind)
        {
            var status = Statuses.Find(s => s.Kind == kind);
            return status == null ? 0 : status.Grade;
        }
        // 대신 맞기: while the buff GuardBuff lasts, Guardian takes GuardShare of this unit's damage.
        public SoulCombatant Guardian;
        public string GuardSource; // 전투 통계: what made the guardian stand in (a skill, 성벽의 맹세)
        public float Barrier; // 신성한 방패: damage it takes before HP, while its buff (SoulCombat.BarrierKey) lasts
        public SoulCombatant BarrierBy; // 전투 통계: who laid the barrier, with which skill
        public string BarrierSource;
        // what is left of the barrier now (0 once its buff is gone) — the white part of the HP bar
        public float Shield => Barrier > 0 && TimedBuffs.Exists(b => b.Id == SoulCombat.BarrierKey) ? Barrier : 0;
        public int Focus;             // 주문 집중 stacks, waiting for the next attack spell
        public float FocusPower = 1f; // what the last attack spell took from them (× its power)
        public float GuardShare;
        public string GuardBuff;
        // 독 바르기: attacks carry this status while ImbueRemaining > 0.
        public SoulStatusApply Imbue;
        public float ImbueRemaining;
        public string ImbueName;
        // The imbue's numbers, fixed when it was put on (an enchant: from its caster's magic and spell power).
        public float ImbueChance, ImbueDuration, ImbueDps;
        public int ImbueGrade = 1;
        public string StatusSignature; // what the "status" stat layer was last built from (SoulCombat.RefreshStatusEffects)
        // Share of StaminaRegen that applies right now: low in a fight, high while resting (set by the session).
        public float StaminaRegenScale = 1f;
        // Share of MpRegen that applies right now: 1 in a fight, more once things are quiet (set by the session).
        public float ManaRegenScale = 1f;
        // 회피 반격: after an evasion the next attack is free and stronger while this runs.
        public float FollowupRemaining, FollowupMultiplier = 1f, FollowupArmorIgnore;
        // 몸에 익은 무기: the attack pattern used last and how many times in a row.
        public SoulPatternData LastAttack;
        public int AttackStreak;
        // 연타 마무리: landed hits on one target in a row.
        public SoulCombatant ComboTarget;
        public int ComboCount;
        // 치고 빠지기 강화: movement steps that cost nothing.
        public int FreeSteps;

        // Off the floor (home from a trip, a match over): nothing it keeps may point back into it. A monster still
        // remembered here (its target, its combo, who laid a status or a barrier) held that whole floor — map, nav grid,
        // every party's session on it — in memory until the mercenary's next trip.
        public void ForgetFloor()
        {
            CurrentTarget = ComboTarget = Guardian = BarrierBy = AirTarget = null;
            foreach (var status in Statuses) status.By = null;
            foreach (var buff in TimedBuffs) buff.By = null;
        }

        // Timed buffs live on the combat layer "timed:<id>" and survive stat rebuilds (ReapplyTimedBuffs).
        // by / source: 전투 통계 credit for what the buff heals (HP 재생).
        public void AddTimedBuff(string id, SoulStatBonus[] bonuses, float duration, SoulCombatant by = null, string source = null)
        {
            TimedBuffs.RemoveAll(buff => buff.Id == id);
            Stats.Combat.RemoveKey("timed:" + id);
            if (duration <= 0 || bonuses == null || bonuses.Length == 0) return;
            TimedBuffs.Add(new SoulTimedBuff { Id = id, Bonuses = bonuses, Remaining = duration, By = by, Source = source });
            foreach (var bonus in bonuses) Stats.Combat.Add(bonus.Stat, bonus.Value, "timed:" + id);
        }

        public void TickTimedBuffs(float dt)
        {
            for (int i = TimedBuffs.Count - 1; i >= 0; i--)
            {
                TimedBuffs[i].Remaining -= dt;
                if (TimedBuffs[i].Remaining > 0) continue;
                Stats.Combat.RemoveKey("timed:" + TimedBuffs[i].Id);
                TimedBuffs.RemoveAt(i);
            }
        }

        protected void ReapplyTimedBuffs()
        {
            StatusSignature = null; // status shares are rebuilt from the new totals on the next tick
            foreach (var buff in TimedBuffs)
                foreach (var bonus in buff.Bonuses) Stats.Combat.Add(bonus.Stat, bonus.Value, "timed:" + buff.Id);
        }
        public abstract List<SoulPatternData> Patterns();
        public abstract List<SoulActiveSkillData> ActiveSkills();
        // Its level of a passive (a mercenary's soul passives rise with the soul: SoulSkillLevels).
        public virtual int PassiveLevel(SoulPassiveSkillData passive) => 1;
        public abstract List<SoulPassiveSkillData> Passives();
        // What the user's talents add to a skill, or to the action of a skill (monsters have no talents).
        public virtual SoulTalentBoost Boost(SoulActiveSkillData skill) => SoulTalentBoost.None;
        public virtual SoulTalentBoost Boost(SoulPatternData motion) => SoulTalentBoost.None;
        // SoulDungeonSession.AttackReach, kept (< 0: not worked out): asked dozens of times a tick and it walks every
        // action and skill. It comes of the kit alone — a mercenary forgets it with its boosts (ForgetBoosts: talents,
        // skills, gear, locks), a monster's never changes.
        public float ReachCache = -1, BlowCache = -1; // (BlowReach: the same, a blow's own reach)
    }

    public sealed class SoulTimedBuff
    {
        public SoulActiveSkillData RetaliationSkill;
        public string Id;
        public SoulStatBonus[] Bonuses;
        public float Remaining;
        public int Stacks = 1; // a stacking pattern buff (자연 교감)
        public SoulCombatant By; // 전투 통계: who gets the credit for its regeneration, under which name
        public string Source;
    }

    public sealed class SoulMercenary : SoulCombatant
    {
        public readonly string Id, Name;
        public int RestPose; // resting in the dungeon: 0 standing, 1 sitting, 2 lying (views)
        public readonly SoulRaceData Race;
        public SoulAppearancePatch Look;
        public string Job;
        public SoulRole Role;
        public readonly List<SoulPassiveSkillData> StartingPassives = new List<SoulPassiveSkillData>();
        public SoulMapTrait MapTraits
        {
            get
            {
                var traits = SoulMapTrait.None;
                foreach (var passive in Passives()) traits |= passive.MapTraits;
                return traits;
            }
        }
        public SoulStatBonus[] GrowthWeights = Array.Empty<SoulStatBonus>();
        // 비성향 (the job's): no level-up point ever goes there — unless the mercenary's own tendency (a style) asks for it.
        public StatType[] WeakGrowth = Array.Empty<StatType>();

        // Every upper stat keeps this weight so growth stays close to random; race and job weights tilt it.
        // 비성향 stats get none (only the mercenary's own tendency counts there).
        public const float BaseGrowthWeight = 1f;

        // Stats rolled by race + job tendency: which ones a level-up offers (SoulCampaign.DrawLevelOffer).
        public Dictionary<StatType, int> RollGrowth(int points, System.Random random)
        {
            var weights = new Dictionary<StatType, float>();
            for (int value = (int)StatType.Strength; value <= (int)StatType.Recovery; value++) weights[(StatType)value] = BaseGrowthWeight;
            foreach (var bonus in Race.GrowthWeights) if (weights.ContainsKey(bonus.Stat)) weights[bonus.Stat] += Mathf.Max(0, bonus.Value);
            foreach (var bonus in GrowthWeights) if (weights.ContainsKey(bonus.Stat)) weights[bonus.Stat] += Mathf.Max(0, bonus.Value);
            foreach (var stat in WeakGrowth)
            {
                if (!weights.ContainsKey(stat)) continue;
                float own = 0;
                foreach (var bonus in GrowthWeights) if (bonus.Stat == stat) own += Mathf.Max(0, bonus.Value);
                weights[stat] = own;
            }
            float total = 0;
            foreach (var weight in weights.Values) total += weight;
            var result = new Dictionary<StatType, int>();
            for (int i = 0; i < points; i++)
            {
                double roll = random.NextDouble() * total;
                foreach (var entry in weights)
                {
                    roll -= entry.Value;
                    if (roll > 0) continue;
                    result[entry.Key] = result.TryGetValue(entry.Key, out int count) ? count + 1 : 1;
                    break;
                }
            }
            return result;
        }
        public readonly List<SoulItem> Equipment = new List<SoulItem>();
        public SoulItem Equipped(SoulEquipSlot slot) => Equipment.Find(item => item.Slot == slot);
        public float GearWeight { get { float total = 0; foreach (var item in Equipment) total += item.Weight; return total; } }
        // 거부의 (special option): once a floor a blow that would fell this mercenary leaves 1 HP.
        public bool DefyUsed;
        // Dungeon time spent tired (피로도 0~100): rises with time in the dungeon, falls when camping.
        public float Fatigue;
        public int FatigueTier;
        public readonly List<SoulData> Souls = new List<SoulData>();
        public readonly List<SoulActiveSkillData> StartingActives = new List<SoulActiveSkillData>();
        // Skills are never learned by levelling: every one comes from somewhere (the training ground, a book, a
        // soul, a talent's tier ...). Whatever the route, it ends here.
        public readonly List<SoulActiveSkillData> LearnedActives = new List<SoulActiveSkillData>();
        public readonly List<SoulPassiveSkillData> LearnedPassives = new List<SoulPassiveSkillData>();
        // Library level of a known skill (1–3, from duplicate books). Set by the campaign; 1 when unknown.
        public readonly Dictionary<string, int> SkillLevels = new Dictionary<string, int>();
        // A skill's level: its own (books, level-up picks), or the level of a soul it came with, whichever is higher -
        // never above the skill's master level.
        public int SkillLevel(SoulActiveSkillData skill)
        {
            if (skill == null) return 1;
            int level = SkillLevels.TryGetValue(SoulSkillUsePolicy.Id(skill), out int own) ? Mathf.Max(1, own) : 1;
            foreach (var soul in Souls)
                if (soul != null && soul.ActiveSkills != null && Array.IndexOf(soul.ActiveSkills, skill) >= 0) level = Mathf.Max(level, SoulLevel(soul));
            return Mathf.Clamp(level, 1, skill.MaxLevel);
        }

        // A passive's level: the level of a soul it came with (other passives stay at Lv.1).
        public override int PassiveLevel(SoulPassiveSkillData passive)
        {
            if (passive == null) return 1;
            int level = 1;
            foreach (var soul in Souls)
                if (soul != null && soul.Passives != null && Array.IndexOf(soul.Passives, passive) >= 0) level = Mathf.Max(level, SoulLevel(soul));
            return Mathf.Clamp(level, 1, passive.MaxLevel);
        }

        // 영혼 레벨: absorbing a soul it already has takes no new slot - that soul goes up a level (to its master level).
        // Each level is one soul absorbed (taken back out at the altar, they all go back to the vault).
        public readonly Dictionary<string, int> SoulLevels = new Dictionary<string, int>();
        public int SoulLevel(SoulData soul)
            => soul == null || !Souls.Contains(soul) ? 0 : SoulLevels.TryGetValue(soul.Id, out int level) ? Mathf.Max(1, level) : 1;
        public bool Holds(SoulData soul) => soul != null && Souls.Contains(soul);
        // Why absorbing this soul again cannot raise it (null: it can, or it is not held yet).
        // cap: how high the company's altar lets a soul climb (SoulCampaign.SoulCap; none outside a company).
        public string SoulLevelBlock(SoulData soul, int cap = int.MaxValue)
        {
            if (!Holds(soul)) return null;
            int level = SoulLevel(soul);
            if (level >= soul.MaxLevel) return $"{soul.OriginMonster}의 영혼은 이미 Lv.{level} (최대)";
            if (level >= cap) return $"영혼 제단 Lv.{SoulCampaign.AltarLevelFor(level + 1)} 필요";
            return null;
        }

        public bool LearnSkill(SoulActiveSkillData skill)
        {
            // (one only lent — by gear, a soul or a talent — can still be made its own)
            if (skill == null || StartingActives.Contains(skill) || LearnedActives.Contains(skill)) return false;
            LearnedActives.Add(skill);
            ForgetBoosts();
            return true;
        }

        public bool LearnPassive(SoulPassiveSkillData passive)
        {
            if (passive == null || OwnedPassives().Contains(passive)) return false;
            LearnedPassives.Add(passive);
            ForgetBoosts();
            return true;
        }

        // ── talents (재능) ───────────────────────────────────────
        // Talent → its tier (1 … MaxTier), its own: race, job and recruit give theirs at the start; after that only
        // a level-up's pick raises one (SoulCampaign.ChooseLevel). Worn items and absorbed souls can carry talents
        // too (EffectiveTalents) — never learned, gone with the item.
        public readonly Dictionary<SoulTalentData, int> Talents = new Dictionary<SoulTalentData, int>();
        // The job's leanings (the race's come from the race).
        public SoulTalentData[] FavoredTalents = Array.Empty<SoulTalentData>();
        public int OwnTalentTier(SoulTalentData talent) => talent != null && Talents.TryGetValue(talent, out int tier) ? tier : 0;
        // What counts in a fight: its own tier, or what an item or a soul gives if that is higher.
        public int TalentTier(SoulTalentData talent) => talent != null && EffectiveTalents().TryGetValue(talent, out int tier) ? tier : 0;

        public Dictionary<SoulTalentData, int> EffectiveTalents()
        {
            var result = new Dictionary<SoulTalentData, int>(Talents);
            void Carry(SoulTalentGrant[] grants)
            {
                if (grants == null) return;
                foreach (var grant in grants)
                {
                    if (grant.Talent == null || grant.Talent.MaxTier == 0 || TalentForbidden(grant.Talent)) continue;
                    int tier = Mathf.Clamp(grant.Tier, 1, grant.Talent.MaxTier);
                    if (!result.TryGetValue(grant.Talent, out int had) || had < tier) result[grant.Talent] = tier;
                }
            }
            foreach (var item in Equipment) Carry(item.Data.Talents);
            foreach (var soul in Souls) Carry(soul.Talents);
            return result;
        }

        // Never for this mercenary: the race forbids it (드워프: 궁술) or it is another race's own.
        public bool RaceForbids(SoulTalentData talent)
            => talent == null || Array.IndexOf(Race.ForbiddenTalents ?? Array.Empty<SoulTalentData>(), talent) >= 0
               || (!string.IsNullOrEmpty(talent.RaceOnly) && talent.RaceOnly != Race.Id);
        public bool TalentForbidden(SoulTalentData talent)
            => RaceForbids(talent) || (!string.IsNullOrEmpty(talent.JobOnly) && talent.JobOnly != Job);

        // Given (hire, a job's or a race's own): at least this tier, no pick spent.
        public void GrantTalent(SoulTalentData talent, int tier)
        {
            if (talent == null || talent.MaxTier == 0 || TalentForbidden(talent)) return;
            Talents[talent] = Mathf.Clamp(Mathf.Max(OwnTalentTier(talent), tier), 1, talent.MaxTier);
            ForgetBoosts();
        }

        // A new talent at tier 1 (race and job talents are given, never found), or one a tier up.
        public bool CanLearnTalent(SoulTalentData talent)
            => talent != null && talent.Kind != SoulTalentKind.Special && !TalentForbidden(talent) && OwnTalentTier(talent) < talent.MaxTier
               && (OwnTalentTier(talent) > 0 || !talent.Innate);

        // A level-up's talent pick: one it has, a tier up.
        public bool CanRaiseTalent(SoulTalentData talent) => OwnTalentTier(talent) > 0 && CanLearnTalent(talent);

        public bool LearnTalent(SoulTalentData talent, SoulStatRules rules)
        {
            if (!CanLearnTalent(talent)) return false;
            Talents[talent] = OwnTalentTier(talent) + 1;
            Rebuild(rules);
            return true;
        }

        // Every modifier of every talent it has that fits the skill (검술 → 검 스킬, a ring's 궁술 → 화살 스킬 사거리 …),
        // and what the special options of its gear do to skills.
        public override SoulTalentBoost Boost(SoulActiveSkillData skill)
        {
            var boost = SoulTalentBoost.None;
            if (skill == null) return boost;
            if (boosts.TryGetValue(skill, out boost)) return boost;
            foreach (var entry in EffectiveTalents()) entry.Key.AddBoost(entry.Value, skill, ref boost);
            foreach (var item in Equipment) foreach (var modifier in item.SkillModifiers()) if (modifier.Applies(null, skill)) boost.Add(modifier.Stat, modifier.Value);
            SoulTemper.AddBoost(this, skill, ref boost);
            boosts[skill] = boost;
            return boost;
        }

        // Asked many times a second (every cost, every swing): kept until talents, skills or gear change (Rebuild).
        readonly Dictionary<UnityEngine.Object, SoulTalentBoost> boosts = new Dictionary<UnityEngine.Object, SoulTalentBoost>();
        void ForgetBoosts() { boosts.Clear(); ReachCache = BlowCache = -1; for (int i = 0; i < StyleCache.Length; i++) StyleCache[i] = RecommendCache[i] = -1; }
        // The style each axis comes to (SoulTemper.Chosen), kept with the boosts: its kit decides the recommendation.
        public readonly int[] StyleCache = { -1, -1, -1, -1, -1 };
        // What the job would choose on each axis (SoulTemper.Recommended), of the kit alone: kept the same way.
        public readonly int[] RecommendCache = { -1, -1, -1, -1, -1 };

        // An action counts as the skill it belongs to (베기's swing gets what 베기 gets); a talent's own action
        // (막기, 거리 유지) gets nothing.
        public override SoulTalentBoost Boost(SoulPatternData motion)
        {
            if (motion == null) return SoulTalentBoost.None;
            if (boosts.TryGetValue(motion, out var cached)) return cached;
            var boost = SoulTalentBoost.None;
            foreach (var skill in AllActiveSkills())
                if (skill.Motion == motion)
                {
                    boost = Boost(skill);
                    int above = SkillLevel(skill) - 1; // its level counts for the action too
                    boost.Damage += SoulSkillUsePolicy.PowerPerLevel * above;
                    boost.Support += SoulSkillUsePolicy.PowerPerLevel * above;
                    boost.Cost += SoulSkillUsePolicy.CostCutPerLevel * above;
                    break;
                }
            boosts[motion] = boost;
            return boost;
        }

        // Every tier the mercenary has of every talent (tier 1 first).
        public IEnumerable<SoulTalentTier> TalentTiers()
        {
            foreach (var entry in EffectiveTalents())
            {
                if (entry.Key == null || entry.Key.Tiers == null) continue;
                for (int i = 0; i < Mathf.Min(entry.Value, entry.Key.MaxTier); i++)
                    if (entry.Key.Tiers[i] != null) yield return entry.Key.Tiers[i];
            }
        }

        string WeaponInHand => Equipped(SoulEquipSlot.MainHand)?.WeaponTag;

        // Why an owned skill cannot be used right now (null: usable).
        public string SkillBlock(SoulActiveSkillData skill)
        {
            if (skill == null) return "없음";
            if (!skill.AllowsJob(Job)) return $"{skill.JobNames} 전용";
            if (skill.RequiredTalent != null && TalentTier(skill.RequiredTalent) < skill.TalentTier)
                return $"재능 필요: {skill.RequiredTalent.Name}" + (skill.TalentTier > 1 ? $" Lv.{skill.TalentTier}" : "");
            if (!skill.NeedsWeapon(WeaponInHand)) return "무기 필요: " + SoulItemRules.WeaponNames(skill.Weapons);
            return null;
        }

        public string SkillBlock(SoulPassiveSkillData passive)
        {
            if (passive == null) return "없음";
            if (!string.IsNullOrEmpty(passive.RequiredJob) && passive.RequiredJob != Job) return $"{passive.RequiredJob} 전용";
            if (passive.RequiredTalent != null && TalentTier(passive.RequiredTalent) < passive.TalentTier)
                return $"재능 필요: {passive.RequiredTalent.Name}" + (passive.TalentTier > 1 ? $" Lv.{passive.TalentTier}" : "");
            return null;
        }
        public readonly Dictionary<string, SoulStatBonus[]> Buffs = new Dictionary<string, SoulStatBonus[]>();
        public readonly Dictionary<StatType, float> BaseStats = new Dictionary<StatType, float>();
        public readonly Dictionary<StatType, float> LevelStats = new Dictionary<StatType, float>();
        // Bought at the training ground (layer "mercenary:training").
        public readonly Dictionary<StatType, float> TrainedStats = new Dictionary<StatType, float>();

        // ── wounds ───────────────────────────────────────────────
        // Damage taken piles up; every WoundThreshold of max HP leaves a wound. Rest and regeneration do not close
        // wounds — only a healing skill, a potion, a camp or the church. Each wound makes patterns dearer, from the
        // second one they can fail (SoulCombat.WoundCostScale / WoundFailChance). From the fourth, HP no longer
        // comes back by itself; the fifth bleeds it away (down to 1 HP, SoulCombat.TickResources).
        public const int MaxWounds = 5;
        public const float WoundThreshold = .6f;
        public const int NoRegenWounds = 4, BleedingWounds = 5;
        public const float WoundBleed = .004f; // share of max HP a second at the fifth wound
        public bool Regenerates => Wounds < NoRegenWounds;
        public int Wounds { get; private set; }
        public float WoundDamage { get; private set; }
        // Each wound locks 10% of max HP (shown grey at the end of the HP bar) until the wound is healed.
        public const float WoundHpLock = .1f;
        const string WoundLockKey = "wounds";
        public float LockedHp { get; private set; }
        public float FullMaxHp => Stats.Total(StatType.MaxHp) + LockedHp;

        public void TakeWoundDamage(float damage)
        {
            if (damage <= 0 || Wounds >= MaxWounds) return;
            WoundDamage += damage * (1 - Mathf.Clamp(Stats.Total(StatType.WoundResist), 0, .8f)) * SoulAptitude.WoundScale(this); // 봉합의
            float step = Mathf.Max(1, FullMaxHp * WoundThreshold);
            int before = Wounds;
            while (WoundDamage >= step && Wounds < MaxWounds) { WoundDamage -= step; Wounds++; }
            if (Wounds != before) ApplyWoundLock();
        }

        public void HealWounds(int count)
        {
            Wounds = Mathf.Max(0, Wounds - Mathf.Max(0, count));
            if (Wounds == 0) WoundDamage = 0;
            ApplyWoundLock();
        }

        public void AddWounds(int count) { Wounds = Mathf.Clamp(Wounds + count, 0, MaxWounds); ApplyWoundLock(); }

        void ApplyWoundLock()
        {
            if (Stats == null) return;
            Stats.Combat.RemoveKey(WoundLockKey);
            LockedHp = Stats.Total(StatType.MaxHp) * WoundHpLock * Wounds;
            if (LockedHp > 0) Stats.Combat.Add(StatType.MaxHp, -LockedHp, WoundLockKey);
            Hp = Mathf.Min(Hp, Stats.Total(StatType.MaxHp));
        }
        // Who it is on the guild's roster (SoulRecruitData.Id, saved; null: nobody's — made from a job alone) and that
        // recruit, found again on load.
        public string Style;
        public bool ShowHelmet; // the helmet's look (the guild's eye on the head slot); hidden by default — its stats count either way
        public SoulRecruitData Recruit;
        public SoulStyleRarity Rarity => Recruit != null ? Recruit.Rarity : SoulStyleRarity.Normal;
        // Will gained from experiences (ally deaths, many kills), applied after a battle — design 7.1.
        public readonly Dictionary<StatType, float> MentalStats = new Dictionary<StatType, float>();

        // Hidden resolve (0–1, never shown): how long this mercenary keeps its nerve — when it calls a crisis, whether
        // it stays behind to cover a wounded comrade (SoulSessionPlan). A personal share fixed by the id (two
        // mercenaries with the same stats still differ), plus 정신력 and a little 마력 (a clearer head), its nature's
        // nerve and the party's mood around it (Morale).
        public float Resolve => Mathf.Clamp01(.2f + .35f * Temperament + .03f * Stats.Total(StatType.Will) + .01f * Stats.Total(StatType.Magic)
            + (NatureId >= 0 ? SoulTemper.ResolveShift(Nature) : 0) + Morale);

        // 성향 (SoulTemper): its own for good, drawn once (-1: not yet — drawn on first ask, after its role is known).
        public int NatureId = -1;
        public SoulNature Nature { get { if (NatureId < 0) NatureId = (int)SoulTemper.Roll(this); return (SoulNature)NatureId; } }
        // 전투 스타일, one choice an axis (SoulStyleAxis; -1: the job's recommendation), the combat seconds spent in
        // each style (능숙), how hard each kind of monster has hit it (숙련, with the codex), and the party's share of
        // its nerve (set by the session).
        public readonly int[] StyleChoice = { -1, -1, -1, -1, -1 };
        public readonly Dictionary<string, float> StyleUse = new Dictionary<string, float>();
        public readonly Dictionary<SoulMonsterData, int> HitsTaken = new Dictionary<SoulMonsterData, int>();
        public float Morale;

        public void SetStyle(SoulStyleAxis axis, int value, SoulStatRules rules)
        {
            StyleChoice[(int)axis] = value < 0 || value == SoulTemper.Recommended(this, axis) ? -1 : value;
            Rebuild(rules);
        }
        public float Temperament
        {
            get
            {
                uint hash = 2166136261; // FNV-1a: stable across runs and platforms (string.GetHashCode is not)
                foreach (char c in Id ?? "") hash = (hash ^ c) * 16777619;
                return hash % 1000 / 999f;
            }
        }
        public readonly HashSet<string> Experiences = new HashSet<string>();
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public const int MaxLevel = 20, MilestoneLevels = 5;
        public int ExperienceToNext => Level < MaxLevel ? ExperienceFor(Level) : Beyond < MaxBeyond ? BeyondExperienceFor(Beyond) : 0;

        // Past Lv.20 (user 2026-11-19): a great deal more experience still brings a level, but it grows nothing —
        // no stats, no soul slot, no reaction — it only leaves a level-up pick. Level stays the growth level (20);
        // Beyond counts the levels above it and ShownLevel is what the player reads.
        public const int MaxBeyond = 79; // Lv.99 at most
        public const int BeyondExperienceBase = 300000;
        public const float BeyondExperienceGrowth = 1.15f;
        public int Beyond { get; private set; }
        public int ShownLevel => Level + Beyond;
        public static int BeyondExperienceFor(int beyond) => Mathf.RoundToInt(BeyondExperienceBase * Mathf.Pow(BeyondExperienceGrowth, Mathf.Max(0, beyond)) / 1000f) * 1000;

        // Slower early growth leaves time to farm and train: Lv.5 needs 8,300 XP, Lv.10 needs 49,400.
        // Costs from Lv.10 onward stay unchanged so the final stretch is not lengthened again.
        static readonly int[] ExperienceTable =
        {
            900, 1500, 2400, 3500, 4800, 6300, 8000, 10000, 12000, 13000,
            17000, 22000, 28000, 36000, 46000, 62000, 82000, 108000, 142000,
        };
        public static int ExperienceFor(int level) => ExperienceTable[Mathf.Clamp(level, 1, MaxLevel - 1) - 1];

        // A mercenary starts whole (its job's base stats as the data has them, SoulDungeonSession.RecruitOne): levels
        // only add to what it is. Its own base stats grow with each level, to GrowthAtMax more at the top (twice the
        // start) — layer "mercenary:growth".
        public const float GrowthAtMax = 1f;
        public float GrowthShare => (Level - 1) / (float)(MaxLevel - 1) * GrowthAtMax;
        public float Grown(StatType stat) // whole numbers, as every stat
            => BaseStats.TryGetValue(stat, out float value) && value > 0 ? Mathf.Round(value * GrowthShare * (GrowthRates.TryGetValue(stat, out float rate) ? rate : 1) * JobGrowthRate(Job, stat)) : 0;

        // A job that leans on a stat it starts low in grows it faster: archers and assassins draw their bow and drive the
        // blade with 근력 (공격력) though they start with little of it (user 2026-11-19: their blows fell behind as they grew).
        public const float AgileJobStrengthGrowth = 1.6f;
        public static float JobGrowthRate(string job, StatType stat)
            => stat == StatType.Strength && (job == "궁수" || job == "암살자") ? AgileJobStrengthGrowth : 1f;

        // Nobody is quite like another: each base stat a little off the job's (StatSpread, at least 1 either way) and
        // growing by its own measure (GrowthSpread either way: a start of 10 ends at 18–22). The same seed, the same
        // mercenary (the one on the hire list is the one hired).
        public const float StatSpread = .15f, GrowthSpread = .2f;
        public readonly Dictionary<StatType, float> GrowthRates = new Dictionary<StatType, float>();
        public static int StatRange(float value) => Mathf.Max(1, Mathf.RoundToInt(value * StatSpread));

        public void Vary(int seed, SoulStatRules rules)
        {
            var roll = new System.Random(seed);
            foreach (var stat in new List<StatType>(BaseStats.Keys))
            {
                float value = BaseStats[stat];
                if (value <= 0) continue;
                int range = StatRange(value);
                BaseStats[stat] = Mathf.Max(1, value + roll.Next(-range, range + 1));
                GrowthRates[stat] = 1 + GrowthSpread * (float)(roll.NextDouble() * 2 - 1);
            }
            SoulAptitude.Roll(this, roll);
            Rebuild(rules);
            Hp = Stats.Total(StatType.MaxHp);
            Mp = Stats.Total(StatType.MaxMp);
            Stamina = Stats.Total(StatType.MaxStamina);
        }

        public static int Hash(string text)
        {
            uint hash = 2166136261; // FNV-1a: stable across runs and platforms (string.GetHashCode is not)
            foreach (char c in text ?? "") hash = (hash ^ c) * 16777619;
            return (int)hash;
        }

        // Each level also leaves a pick (스탯 · 재능 · 스킬), made at home after the trip (SoulCampaign.LevelOffer).
        // The three cards drawn for the next one wait here (saved) with what rerolling them has cost so far.
        public int PendingLevels { get; private set; }
        public readonly List<SoulLevelOption> LevelOffer = new List<SoulLevelOption>();
        public int LevelRerolls;
        public void SpendLevel() { PendingLevels = Mathf.Max(0, PendingLevels - 1); LevelOffer.Clear(); LevelRerolls = 0; }

        // Trainings finished (SoulCampaign.MaxTrainings at most): each left one more pick, as a level does, and shows
        // beside the level. It is not a level: no growth, no soul slot.
        public int Trained;
        public void GainTraining() { Trained++; PendingLevels++; }
        public string LevelText => LevelLabel(ShownLevel, Trained);
        public static string LevelLabel(int level, int trained) => trained > 0 ? $"Lv.{level}(+{trained})" : $"Lv.{level}";

        // 컨디션 (0–100): not the dungeon's 피로 (one trip's length) but trip after trip — every trip takes some, time
        // at home gives it back. Low, it fights sluggishly (SoulCondition).
        public float Condition = SoulCondition.Max;

        // What the guild's 특성 give that are not stats (SoulCampaign.ApplyGuildStats; not saved): 반응 확률 added,
        // share of the dungeon's 피로 taken off, share more 숙련 against monsters.
        public float GuildReact, GuildFatigue, GuildMastery;
        // 경력 재능: what the party it went down with gives (SoulCareer.Apply at departure, cleared at return; not saved).
        public SoulCareerParty CareerParty;

        // 자질 (SoulAptitude): a grade for each SoulAptitudeKind, and the % of its stats they came to.
        public readonly int[] Aptitude = { SoulAptitude.Middle, SoulAptitude.Middle, SoulAptitude.Middle };
        public int AptitudeBonus;

        // Every MilestoneLevels levels: one more soul slot.
        public int SoulSlots => 1 + Level / MilestoneLevels + SoulJobGrowth.ExtraSoulSlots(this);
        // 영구 성장 (SoulJobGrowth): the stacks of each growth passive it carries (영혼 포식, 용혈 …), never lost.
        public readonly Dictionary<SoulGrowthKind, int> GrowthStacks = new Dictionary<SoulGrowthKind, int>();
        public bool HasFreeSoulSlot => Souls.Count < SoulSlots;

        // Dungeon floors cleared: grade 9 at the start, one grade up per floor, grade 1 after the last floor.
        public int HighestFloorCleared;
        public int Grade => Mathf.Clamp(9 - HighestFloorCleared, 1, 9);

        // Bestiary: every monster species this mercenary has fought down.
        public readonly Dictionary<string, SoulCodexEntry> Codex = new Dictionary<string, SoulCodexEntry>();

        public SoulMercenary(string id, string name, SoulRaceData race, IDictionary<StatType, float> initial, SoulStatRules rules)
        {
            if (race == null) throw new ArgumentNullException(nameof(race));
            Id = id; Name = name; Race = race;
            CombatId = id;
            foreach (var entry in initial) BaseStats.Add(entry.Key, entry.Value);
            Rebuild(rules);
            Hp = Stats.Total(StatType.MaxHp);
            Mp = Stats.Total(StatType.MaxMp);
            Stamina = Stats.Total(StatType.MaxStamina);
        }

        public void Rebuild(SoulStatRules rules)
        {
            ForgetBoosts();
            Stats = HeroStatPipeline.Build(this, rules);
            ReapplyTimedBuffs();
            ApplyWoundLock();
            Hp = Mathf.Min(Hp, Stats.Total(StatType.MaxHp));
            Mp = Mathf.Min(Mp, Stats.Total(StatType.MaxMp));
            Stamina = Mathf.Min(Stamina, Stats.Total(StatType.MaxStamina));
        }

        public bool Absorb(SoulData soul, SoulStatRules rules, int cap = int.MaxValue)
        {
            if (Holds(soul))
            {
                // the same soul again: a level up, no slot
                if (SoulLevelBlock(soul, cap) != null) return false;
                SoulLevels[soul.Id] = SoulLevel(soul) + 1;
                Rebuild(rules);
                return true;
            }
            if (soul == null || soul.CharacteristicStats == null || soul.CharacteristicStats.Length == 0 || !HasFreeSoulSlot || CoreBlocked(soul)) return false;
            Souls.Add(soul);
            SoulLevels[soul.Id] = 1;
            Rebuild(rules);
            return true;
        }

        // Soul removal is deliberately restricted to the future church service.
        public bool ReleaseAtChurch(SoulData soul, SoulStatRules rules)
        {
            if (!Souls.Remove(soul)) return false;
            SoulLevels.Remove(soul.Id);
            Rebuild(rules);
            return true;
        }

        // Levels come by themselves: the growth lands at once, the pick waits for home.
        // Returns how many levels were gained.
        public int AddExperience(int amount, SoulStatRules rules)
        {
            if (Level >= MaxLevel) return AddBeyondExperience(amount);
            Experience += Math.Max(0, amount);
            int gained = 0;
            while (Level < MaxLevel && Experience >= ExperienceToNext)
            {
                Experience -= ExperienceToNext;
                Level++;
                gained++;
                PendingLevels++;
            }
            if (Level >= MaxLevel) Experience = 0;
            if (gained > 0)
            {
                float hp = Hp / Mathf.Max(1, Stats.Total(StatType.MaxHp));
                Rebuild(rules);
                Hp = Mathf.Max(Hp, hp * Stats.Total(StatType.MaxHp)); // a level keeps the health ratio
            }
            return gained;
        }

        // Past Lv.20: only a pick a level, nothing rebuilt (nothing grows).
        int AddBeyondExperience(int amount)
        {
            if (Beyond >= MaxBeyond) { Experience = 0; return 0; }
            Experience += Math.Max(0, amount);
            int gained = 0;
            while (Beyond < MaxBeyond && Experience >= ExperienceToNext)
            {
                Experience -= ExperienceToNext;
                Beyond++;
                gained++;
                PendingLevels++;
            }
            if (Beyond >= MaxBeyond) Experience = 0;
            return gained;
        }

        // Loading a saved game puts the progress back as it was (no level-up rolls).
        public void RestoreProgress(int level, int experience, int pending, int wounds, float woundDamage, int beyond = 0)
        {
            Level = Mathf.Clamp(level, 1, MaxLevel);
            Beyond = Level >= MaxLevel ? Mathf.Clamp(beyond, 0, MaxBeyond) : 0;
            Experience = Mathf.Max(0, experience);
            PendingLevels = Mathf.Clamp(pending, 0, Level - 1 + Beyond + Trained);
            Wounds = Mathf.Clamp(wounds, 0, MaxWounds);
            WoundDamage = Mathf.Max(0, woundDamage);
            ApplyWoundLock();
        }

        // Records a defeated monster; true when it is the first of its kind for this mercenary.
        public bool RecordDefeat(SoulMonsterData monster, bool ownKill, int floor)
        {
            bool first = !Codex.TryGetValue(monster.Id, out var entry);
            if (first) Codex[monster.Id] = entry = new SoulCodexEntry { Monster = monster, FirstFloor = floor };
            entry.Defeated++;
            if (ownKill) entry.Kills++;
            return first;
        }

        // A soul whose core skill needs a talent this race can never have cannot be absorbed at all.
        public bool CoreBlocked(SoulData soul) => soul.CoreSkill != null && soul.CoreSkill.RequiredTalent != null && RaceForbids(soul.CoreSkill.RequiredTalent);

        // Locked patterns and skills stay owned but the mercenary never uses them (set in the detail popup).
        public readonly HashSet<UnityEngine.Object> Locked = new HashSet<UnityEngine.Object>();
        public int LockVersion { get; private set; }
        public bool IsLocked(UnityEngine.Object item) => item != null && Locked.Contains(LockKey(item));
        public void ToggleLock(UnityEngine.Object item)
        {
            item = LockKey(item);
            if (item == null) return;
            if (!Locked.Remove(item)) Locked.Add(item);
            ForgetBoosts();
            LockVersion++;
        }

        // An action stands for the skill that carries it (locking 위협 locks the 위협 skill); a talent's own action
        // (막기, 거리 유지) is no skill and cannot be locked.
        UnityEngine.Object LockKey(UnityEngine.Object item)
        {
            if (!(item is SoulPatternData motion)) return item;
            foreach (var skill in AllActiveSkills()) if (skill.Motion == motion) return skill;
            foreach (var passive in OwnedPassives()) if (passive.Motions != null && Array.IndexOf(passive.Motions, motion) >= 0) return passive;
            return null;
        }

        // What the mercenary fights with: the actions of its talents (the weapon they master in hand), of the skills
        // it can use and of its passives — minus what is locked (a locked skill takes its action with it).
        public override List<SoulPatternData> Patterns() => Motions(true);
        // The same, locks ignored (the UI, a soul's fit).
        public List<SoulPatternData> AllPatterns() => Motions(false);

        List<SoulPatternData> Motions(bool skipLocked)
        {
            var result = new List<SoulPatternData>();
            string weapon = WeaponInHand;
            foreach (var entry in EffectiveTalents())
            {
                if (entry.Key == null || entry.Key.Tiers == null || !entry.Key.Allows(weapon)) continue;
                for (int i = 0; i < Mathf.Min(entry.Value, entry.Key.MaxTier); i++)
                    if (entry.Key.Tiers[i] != null) AddUnique(result, entry.Key.Tiers[i].Motions);
            }
            foreach (var skill in AllActiveSkills())
                if (skill.Motion != null && SkillBlock(skill) == null && !(skipLocked && Locked.Contains(skill)) && !result.Contains(skill.Motion)) result.Add(skill.Motion);
            foreach (var passive in OwnedPassives())
                if (SkillBlock(passive) == null && !(skipLocked && Locked.Contains(passive))) AddUnique(result, passive.Motions);
            return result;
        }

        // The skills it casts (an action skill runs through Patterns instead; a weapon's untrained swing is the session's fallback).
        public override List<SoulActiveSkillData> ActiveSkills()
        {
            var result = new List<SoulActiveSkillData>();
            foreach (var skill in AllActiveSkills())
                if (skill.Motion == null && !skill.Basic && SkillBlock(skill) == null && !Locked.Contains(skill)) result.Add(skill);
            return result;
        }

        // Every active skill it carries, usable or not (a bow skill without a bow, a sword skill without 검술): the UI.
        public List<SoulActiveSkillData> AllActiveSkills()
        {
            var result = new List<SoulActiveSkillData>();
            AddUnique(result, StartingActives);
            AddUnique(result, LearnedActives);
            foreach (var equipment in Equipment) AddUnique(result, equipment.ActiveSkills);
            foreach (var soul in Souls) AddUnique(result, soul.ActiveSkills);
            foreach (var tier in TalentTiers()) AddUnique(result, tier.Skills);
            // a weapon's untrained swing goes once the mercenary has the skill of that motion (베기 with 검술)
            foreach (var equipment in Equipment)
                if (equipment.BasicAttack != null && result.Exists(s => s.Motion == equipment.BasicAttack))
                    result.RemoveAll(s => s.Basic && s.Motion == null && System.Array.IndexOf(equipment.ActiveSkills, s) >= 0);
            return result;
        }

        // 고유 특성 stays a passive underneath but reads as a talent: the lists show it there, never among the passives.
        public SoulPassiveSkillData Trait => Recruit != null ? Recruit.Signature : null;
        public List<SoulPassiveSkillData> ShownPassives()
        {
            var shown = OwnedPassives();
            shown.Remove(Trait);
            return shown;
        }

        // Every passive skill it carries (talent effects are not skills: they are part of the talent).
        public List<SoulPassiveSkillData> OwnedPassives()
        {
            var result = new List<SoulPassiveSkillData>();
            AddUnique(result, StartingPassives);
            AddUnique(result, LearnedPassives);
            foreach (var equipment in Equipment) AddUnique(result, equipment.Passives);
            foreach (var soul in Souls) AddUnique(result, soul.Passives);
            return result;
        }

        public override List<SoulPassiveSkillData> Passives()
        {
            var result = new List<SoulPassiveSkillData>();
            foreach (var tier in TalentTiers()) AddUnique(result, tier.Effects);
            foreach (var passive in OwnedPassives())
                if (SkillBlock(passive) == null && !Locked.Contains(passive) && !result.Contains(passive)) result.Add(passive);
            return result;
        }

        static void AddUnique<T>(List<T> result, IEnumerable<T> values) where T : UnityEngine.Object
        {
            if (values == null) return;
            foreach (var value in values) if (value != null && !result.Contains(value)) result.Add(value);
        }
    }

    public sealed class SoulCodexEntry
    {
        public SoulMonsterData Monster;
        public int Defeated;   // with this mercenary in the party
        public int Kills;      // its own finishing blows
        public int FirstFloor;
    }

    public sealed class SoulMonster : SoulCombatant
    {
        internal SoulDungeonSession.SharedFloor SearchFloor;
        internal Vector2Int SearchCell;
        internal int SearchOrder;
        public readonly SoulMonsterData Data;
        public int Group; // pack / horde: one engaged, all engage (0 = alone)
        public bool Summoned; // called up by a boss: no soul, no loot
        public SoulMonster Summoner;
        // Raised on the mercenaries' side (사령술사의 해골): fights their foes, follows its master, crumbles at 0.
        public SoulCombatant Master;
        public SoulActiveSkillData RaisedBy;
        public float Lifetime;
        public bool Allied => Master != null;
        public SoulBossCast CommandedBy;
        public float Hover; // flits about its Summoner within this radius (Data.HoverRadius, or set when it is called up)
        public bool Enraged;  // 광폭화: below half health, for good
        public SoulBossCast BossCast;
        public Vector2 BossMoveGoal;
        public float BossMoveRemaining;
        public int BossMoveTurn;
        public float BossMotionTime;
        public readonly Dictionary<SoulCombatant, float> Hate = new Dictionary<SoulCombatant, float>(); // 위협도 earned against it: damage dealt, fading
        public float ShedDamage; // damage taken since it last shed a piece (SoulMonsterData.ShedMinions)
        public readonly List<SoulTelegraphData> PatternHistory = new List<SoulTelegraphData>(); // the latest patterns started, oldest first (기여도)
        public readonly Dictionary<SoulTelegraphData, int> PatternLastUsed = new Dictionary<SoulTelegraphData, int>(); // at which count
        public int PatternsUsed;
        public Vector2 Home; // where it came into the world (a guardian keeps to its lair around it)
        // The telegraphed patterns it goes through now: the enraged rotation once enraged.
        public SoulTelegraphData[] Rotation => Enraged && Data.CanEnrage ? Data.EnrageTelegraphs : Data.Telegraphs;
        public SoulMonster(SoulMonsterData data, Vector2 position, SoulStatRules rules, string id, float power = 1)
        {
            Data = data; CombatId = id; Position = position; Home = position; Hover = data.HoverRadius;
            Stats = HeroStatPipeline.Build(data, rules);
            // Deeper floors: health and attack multiply, armor grows with the square root (a boss's minion: below 1).
            // Each kind leans its own way as it deepens (Tilt): heavy bodies more health and armor, quick and spell-casting
            // ones more attack, slimes health without armor.
            if (power != 1)
            {
                var tilt = Tilt(data);
                Stats.Combat.Add(StatType.MaxHp, Stats.Total(StatType.MaxHp) * (Mathf.Pow(power, 1 + tilt.hp) - 1), "floor");
                Stats.Combat.Add(StatType.Attack, Stats.Total(StatType.Attack) * (Mathf.Pow(power, 1 + tilt.atk) - 1), "floor");
                Stats.Combat.Add(StatType.Armor, Stats.Total(StatType.Armor) * (Mathf.Pow(Mathf.Sqrt(power), 1 + tilt.armor) - 1), "floor");
            }
            Stats.Combat.Add(StatType.Attack, Stats.Total(StatType.Attack) * (MonsterAttackScale - 1), "floor"); // user 2026-12-05: −10%
            // Monsters keep the old body-driven pool (35 + 체력×9): the fixed 100 is the mercenaries' rule, and the
            // bosses were tuned on the old numbers.
            Stats.Combat.Add(StatType.MaxStamina, 35 + Stats.Total(StatType.Vitality) * 9 - SoulStatRules.BaseStamina, "monster:body");
            // Monsters fight on a deeper breath than mercenaries: one whole encounter without running dry.
            Stats.Combat.Add(StatType.MaxStamina, Stats.Total(StatType.MaxStamina) * (MonsterStaminaScale - 1), "monster:stamina");
            Stats.Combat.Add(StatType.StaminaRegen, Stats.Total(StatType.StaminaRegen) * (MonsterStaminaScale - 1), "monster:stamina");
            Hp = Stats.Total(StatType.MaxHp);
            Mp = Stats.Total(StatType.MaxMp);
            Stamina = Stats.Total(StatType.MaxStamina);
            foreach (var passive in Data.Passives) HoldControl(passive);
        }
        public const float MonsterStaminaScale = 1.6f;
        public const float MonsterAttackScale = .9f;

        // How a kind grows with the floor, from its body and its own stats: −1…1 for health, attack and armor, times
        // TiltStrength in the floor power's exponent (floor 8, power ×44: ±1 ≈ ±25%; floor 1 none). Guardians keep the
        // plain curve: the bosses are tuned by hand.
        public const float TiltStrength = .06f;
        public static (float hp, float atk, float armor) Tilt(SoulMonsterData data)
        {
            if (data == null || data.Guardian) return (0, 0, 0);
            float s = 0, v = 0, a = 0, m = 0;
            foreach (var stat in data.Stats)
                switch (stat.Stat)
                {
                    case StatType.Strength: s += stat.Value; break;
                    case StatType.Vitality: v += stat.Value; break;
                    case StatType.Agility: a += stat.Value; break;
                    case StatType.Magic: m += stat.Value; break;
                }
            float hp = 0, atk = 0, armor = 0;
            string id = ((data.Id ?? "") + " " + data.name).ToLowerInvariant();
            if (id.Contains("slime") || id.Contains("슬라임")) { hp += .8f; atk -= .4f; armor -= 1f; }        // soft, but slow to finish
            else if (data.Weight >= 120) { hp += .8f; atk -= .4f; armor += .8f; } // heavy bodies: trolls, golems, stone
            if (m > s && m >= a) { hp -= .7f; atk += .8f; armor -= .5f; }          // casters
            else if (data.Evasive || a > s) { hp -= .5f; atk += .6f; armor -= .3f; } // quick ones: archers, wolves, elves
            if (data.Undead) { hp += .2f; armor += .3f; }
            if (v > 0 && s > 0) { float lean = (v - s) / (v + s) * .3f; hp += lean; atk -= lean; } // its own build
            return (Mathf.Clamp(hp, -1, 1) * TiltStrength, Mathf.Clamp(atk, -1, 1) * TiltStrength, Mathf.Clamp(armor, -1, 1) * TiltStrength);
        }
        readonly List<SoulPassiveSkillData> granted = new List<SoulPassiveSkillData>();
        // A passive the dungeon gives it on top of its own: a guardian's floor (SoulDungeonData.GuardianPassives).
        public void Grant(SoulPassiveSkillData passive)
        {
            if (passive == null || granted.Contains(passive)) return;
            granted.Add(passive);
            HoldControl(passive);
        }
        void HoldControl(SoulPassiveSkillData passive)
        {
            if (passive == null) return;
            ControlTaken *= passive.ControlTaken;
            foreach (var kind in passive.Immune) StatusImmunity[kind] = float.PositiveInfinity; // never runs out
        }
        public override List<SoulPatternData> Patterns() => new List<SoulPatternData>(Data.Patterns);
        public override List<SoulActiveSkillData> ActiveSkills() => new List<SoulActiveSkillData>(Data.ActiveSkills);
        public override List<SoulPassiveSkillData> Passives()
        {
            var all = new List<SoulPassiveSkillData>(Data.Passives);
            all.AddRange(granted);
            return all;
        }
    }
}

public static partial class HeroStatPipeline
{
    public static bool IsUpper(StatType id) => id >= StatType.Strength && id <= StatType.Recovery;

    public static SoulStatBuild Build(SoulMercenary hero, SoulStatRules rules)
    {
        var build = new SoulStatBuild();
        foreach (var entry in hero.BaseStats) build.Upper.Add(entry.Key, entry.Value, "mercenary:base");
        if (hero.Level > 1) foreach (var entry in hero.BaseStats) build.Upper.Add(entry.Key, hero.Grown(entry.Key), "mercenary:growth");
        if (hero.AptitudeBonus != 0) foreach (var entry in SoulAptitude.Stats(hero)) build.Upper.Add(entry.Key, entry.Value, "mercenary:aptitude");
        foreach (var entry in hero.LevelStats) build.Upper.Add(entry.Key, entry.Value, "mercenary:level");
        foreach (var entry in hero.MentalStats) build.Upper.Add(entry.Key, entry.Value, "mercenary:mental");
        foreach (var entry in hero.TrainedStats) build.Upper.Add(entry.Key, entry.Value, "mercenary:training");
        Add(build.Upper, hero.Race.Bonuses, "race:" + hero.Race.Id);
        for (int i = 0; i < hero.Equipment.Count; i++) Add(build.Upper, hero.Equipment[i].Bonuses, "equipment:" + i);
        // A soul is meant to be felt the moment it goes in, so what it carries lands at full weight — the
        // characteristic stats of the monster it came from, multiplied, not sprinkled on. Rarity pays for it.
        // A higher grade carries more, and each level (the same soul absorbed again) adds to it (SoulScale).
        for (int i = 0; i < hero.Souls.Count; i++) Add(build.Upper, hero.Souls[i].CharacteristicStats, "soul:" + i, SoulScaleFor(hero, hero.Souls[i], hero.SoulLevel(hero.Souls[i])));
        foreach (var entry in hero.EffectiveTalents())
            if (entry.Key != null && entry.Key.Tiers != null)
                for (int i = 0; i < Mathf.Min(entry.Value, entry.Key.MaxTier); i++)
                    if (entry.Key.Tiers[i] != null) Add(build.Upper, entry.Key.Tiers[i].Bonuses, "talent:" + entry.Key.Id);
        foreach (var passive in hero.Passives())
        {
            Add(build.Upper, passive.AlwaysBonuses, "passive:" + passive.SoulId, SoulSkillLevels.PassiveScale(hero, passive));
            if (passive.Growth != SoulGrowthKind.None) Add(build.Upper, SoulJobGrowth.Stats(hero, passive.Growth), "passive:" + passive.SoulId); // what its stacks have built
        }
        foreach (var entry in hero.Buffs) Add(build.Upper, entry.Value, "buff:" + entry.Key);

        var keys = new List<string>(build.Upper.GetKeys());
        foreach (string key in keys)
            foreach (StatType id in AllStatTypes)
            {
                float value = build.Upper.GetLayer(key, id);
                if (value != 0) build.Combat.Add(id, value, key);
            }

        Convert(build, rules, keys);
        // Its own walking pace: job, race and a little from the 민첩 it was hired with (growth and gear 민첩 never speed it up).
        hero.BaseStats.TryGetValue(StatType.Agility, out float hiredAgility);
        build.Combat.Add(StatType.MoveSpeed, SoulStatRules.MercenaryPace(hero.Job, hero.Race != null ? hero.Race.Id : null, hiredAgility), "mercenary:base");
        // Mercenaries are hardier than the formula (+25%) and gain a little more with every level (+1.5% a level to Lv.20),
        // folded into the base line so no entry of its own shows (user 2026-12-05).
        float hpScale = HeroHpScale * (1 + HeroHpPerLevel * (Mathf.Min(hero.Level, SoulMercenary.MaxLevel) - 1));
        build.Combat.Add(StatType.MaxHp, build.Combat.Get(StatType.MaxHp) * (hpScale - 1), "conversion:base");
        build.Height = hero.Race.Height;
        build.Weight = hero.Race.Weight;
        build.Appearance = JsonUtility.FromJson<UnitAppearanceData>(JsonUtility.ToJson(hero.Race.Appearance ?? new UnitAppearanceData()));
        SoulLooks.Dress(hero, build.Appearance); // own features and a little variation, the plain outfit
        foreach (var equipment in hero.Equipment)
        {
            var look = equipment.Look;
            if (!hero.ShowHelmet) look.Helmet = null; // a helmet's stats, not its look, unless shown: the face and hair stay its own
            look.Apply(build.Appearance);
        }
        foreach (var soul in hero.Souls)
        {
            build.Height *= soul.HeightMultiplier;
            build.Weight *= soul.WeightMultiplier;
            soul.Appearance.Apply(build.Appearance);
        }
        // Gear adds to the body weight but not to its size (the radius is taken before it).
        build.Radius = BodyRadius(build.Height, build.Weight);
        float gear = hero.GearWeight;
        build.Weight += gear;
        build.Combat.Set(StatType.BodyWeight, build.Weight, "body");
        float load = gear / SoulItemRules.CarryLimit(build.Upper.Get(StatType.Strength));
        build.Combat.Set(StatType.LoadRatio, load, "load");
        float moveScale = SoulItemRules.LoadMoveScale(load);
        if (moveScale < 1) build.Combat.Add(StatType.MoveSpeed, build.Combat.Get(StatType.MoveSpeed) * (moveScale - 1), "load");
        float cursed = build.Combat.Get(StatType.CursedHp);
        if (cursed > 0) build.Combat.Add(StatType.MaxHp, -build.Combat.Get(StatType.MaxHp) * Mathf.Clamp01(cursed), "cursed");
        SoulTemper.AddStats(hero, build.Combat);
        return build;
    }

    static readonly StatType[] AllStatTypes = (StatType[])Enum.GetValues(typeof(StatType)); // (made once: the same order every time)
    public const float HeroHpScale = 1.25f, HeroHpPerLevel = .015f;


    public static SoulStatBuild Build(SoulMonsterData monster, SoulStatRules rules)
    {
        var build = new SoulStatBuild();
        Add(build.Upper, monster.Stats, "monster:" + monster.Id);
        var keys = new List<string>(build.Upper.GetKeys());
        foreach (string key in keys)
            foreach (StatType id in AllStatTypes)
            {
                float value = build.Upper.GetLayer(key, id);
                if (value != 0) build.Combat.Add(id, value, key);
            }
        Convert(build, rules, keys);
        float agility = 0;
        foreach (var stat in monster.Stats) if (stat.Stat == StatType.Agility) agility += stat.Value;
        build.Combat.Add(StatType.MoveSpeed, SoulStatRules.MonsterMoveShift(agility), "conversion:monster-move");
        build.Height = monster.Height; build.Weight = monster.Weight;
        build.Radius = monster.BossVisual != null ? monster.BossVisual.CollisionRadius : BodyRadius(build.Height, build.Weight);
        build.Combat.Set(StatType.BodyWeight, build.Weight, "body");
        return build;
    }

    // Body half-width in map cells. Cross-section grows with sqrt(weight / height), so a stocky dwarf is wider
    // than a human without scaling linearly with weight. Capped below half a cell so every unit fits one open
    // cell; giant-size rules (narrow passages, wall overlap) will lift this cap explicitly later.
    public static float BodyRadius(float height, float weight)
        => Mathf.Clamp(.045f * Mathf.Sqrt(Mathf.Max(weight, 1f) / Mathf.Max(height, .5f)), .15f, .45f);

    static void Convert(SoulStatBuild build, SoulStatRules rules, List<string> keys)
    {
        foreach (var conversion in SoulStatRules.Effective(rules))
        {
            if (conversion.Formula == null) continue;
            build.Combat.Add(conversion.Output, conversion.Formula.Flat, "conversion:base");
            foreach (string key in keys)
                foreach (var term in conversion.Formula.Terms)
                {
                    float value = build.Upper.GetLayer(key, term.Stat) * term.Factor;
                    if (value != 0) build.Combat.Add(conversion.Output, value, key);
                }
        }
    }

    // How hard an absorbed soul hits the stat sheet. Souls are rare and permanent (only the church can take
    // one back out), so each one is a build-defining jump rather than a small increment.
    public const float SoulPower = 2.5f;

    // Grade and level on top of it: each grade above the first +12% (grade 8 = x1.84: deeper souls are clearly
    // better, not a different game), each soul level above the first +20% (the same rate as skill and passive levels).
    public const float SoulGradeStep = .12f, SoulLevelStep = .2f;
    public static float SoulScale(SoulData soul, int level)
        => SoulPower * (1 + SoulGradeStep * (Mathf.Max(1, soul != null ? soul.Grade : 1) - 1)) * (1 + SoulLevelStep * (Mathf.Max(1, level) - 1));
    // The same for one mercenary: 영혼 포식 makes every soul it holds weigh more (SoulJobGrowth.SoulBoost).
    public static float SoulScaleFor(SoulMercenary hero, SoulData soul, int level) => SoulScale(soul, level) * SoulJobGrowth.SoulBoost(hero);

    static void Add(UnitStat stats, SoulStatBonus[] values, string key, float scale = 1f)
    {
        if (values == null) return;
        foreach (var value in values) stats.Add(value.Stat, value.Value * scale, key);
    }
}

public static partial class HeroStatResolver
{
    public static SoulStatBuild Resolve(SoulMercenary hero, SoulStatRules rules)
        => HeroStatPipeline.Build(hero, rules);
}
