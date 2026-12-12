using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulEquipSlot { MainHand, OffHand, Body, Head, Accessory }

    [Flags]
    public enum SoulSlotMask { None = 0, MainHand = 1, OffHand = 2, Body = 4, Head = 8, Accessory = 16, Armor = OffHand | Body | Head, All = 31 }

    public enum SoulMaterial { None, Cloth, Silk, Leather, Wood, Spiritwood, Bronze, Iron, Steel, Mithril, BlackIron }

    public enum SoulDropSource { Monster, Elite, Boss, Chest, HiddenChest, Mimic }

    // One random option on an item: an option from SoulItemRules.Enchants at a value tier (0 lowest … 3 highest).
    [Serializable]
    public sealed class SoulEnchant
    {
        public string Option;
        public int Tier;
    }

    public sealed class SoulEnchantOption
    {
        public string Id, Name;
        public StatType Stat;
        public float[] Values; // by tier
        public SoulSlotMask Slots;
    }

    // A special option is a skill stat (SoulSkillModifier): 피해, 시전 속도, 재사용 대기 … Scope All lets the piece decide
    // (SoulItemRules.SpecialModifier): a weapon gives it to its own skills, stronger; anything else to every skill.
    public sealed class SoulSpecialOption
    {
        public string Id, Prefix;
        public SoulSkillStat Stat;
        public float Value;
        public SoulSkillScope Scope = SoulSkillScope.All;
        public SoulSlotMask Slots = SoulSlotMask.All;
        public int MinFloor = 1;
    }

    public sealed class SoulMaterialInfo
    {
        public SoulMaterial Material;
        public string Name;
        public float Weight = 1f, Base = 1f;
        public SoulStatBonus[] Traits = Array.Empty<SoulStatBonus>();
    }

    // A piece of equipment that exists in the game: the template (SoulEquipmentData) with its own grade and special
    // options, and when found (SoulItemRules.Randomize) its own material, picture, colour, quality and random options.
    // Two items from one template can differ; the template itself never changes.
    public sealed class SoulItem
    {
        public readonly SoulEquipmentData Data;
        public int Grade;                     // 1 조잡한 … 6 전설의
        public readonly List<string> Specials = new List<string>();
        public bool Dropped;                  // came from the dungeon (only those carry special options)
        public SoulMaterial Material;         // the template's unless rolled
        public string Part, Paint;            // its own picture and colour (empty: the template's look, SoulGear)
        public readonly List<SoulEnchant> Rolled = new List<SoulEnchant>(); // the random options it came with
        public int Plus;                      // 강화 (무기고): its base options × PlusScale(Plus)
        public int PlusFails;                 // failed tries since its last success (each lifts the next chance)

        public SoulItem(SoulEquipmentData data, int grade)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Grade = data.Unique ? data.FixedGrade : Mathf.Clamp(grade, 1, SoulItemRules.MaxGrade);
            Material = data.Material;
        }

        public string Id => Data.Id;
        public string WeaponTag => Data.WeaponTag;
        public SoulEquipSlot Slot => Data.Slot;
        public bool TwoHanded => Data.TwoHanded;
        public SoulAppearancePatch Look => SoulGear.Look(this);
        public string BaseName => SoulGear.Name(this);
        public SoulPatternData BasicAttack => Data.BasicAttack;
        public SoulActiveSkillData[] ActiveSkills => Data.ActiveSkills;
        public SoulPassiveSkillData[] Passives => Data.Passives;
        public string GradeName => SoulItemRules.GradeName(Grade);
        public Color GradeColor => SoulItemRules.GradeColor(Grade);

        public string Name
        {
            get
            {
                if (SoulGear.NamesAfter) { SoulGear.NameAfter(this, out string core, out string specials); return PlusPrefix + core + specials; }
                string prefix = "";
                foreach (string id in Specials) { var special = SoulItemRules.Special(id); if (special != null) prefix += special.Prefix + " "; }
                return PlusPrefix + prefix + (Data.Unique ? Data.Name : GradeName + " " + BaseName);
            }
        }

        public float Weight
        {
            get
            {
                return Data.BaseWeight * SoulItemRules.Material(Material).Weight;
            }
        }

        public int Price => Mathf.Max(1, Mathf.RoundToInt(Data.Price * (Data.Unique ? 1f : SoulItemRules.PriceScale(Grade)) * SoulItemRules.Material(Material).Base / SoulItemRules.Material(Data.Material).Base
            * (1 + .25f * Rolled.Count + .6f * Specials.Count)));
        // Half the price, less for high grades (sale ×0.5/1/1.6/2.6/4/6 of grade 2 instead of the price's ×0.5/1/2/4/8/15).
        public int SellPrice => Data.Unique ? Price / 2 : Mathf.Max(1, Mathf.RoundToInt(Price * .5f * SoulItemRules.SellCut(Grade)));

        // Base options scaled by grade and material (unique items keep theirs as written), material traits and
        // random options (special options are skill stats: SkillModifiers).
        public SoulStatBonus[] Bonuses
        {
            get
            {
                var list = new List<SoulStatBonus>();
                var material = SoulItemRules.Material(Material);
                foreach (var bonus in Data.Bonuses) list.Add(new SoulStatBonus { Stat = bonus.Stat, Value = bonus.Value * BaseScale });
                list.AddRange(material.Traits);
                foreach (var enchant in Rolled)
                {
                    var option = SoulItemRules.Enchant(enchant.Option);
                    if (option != null) list.Add(new SoulStatBonus { Stat = option.Stat, Value = option.Values[enchant.Tier] });
                }
                return list.ToArray();
            }
        }

        // What its base options are multiplied by (its 강화 on top).
        public float BaseScale => (Data.Unique ? 1f : SoulItemRules.GradeScale(Grade) * SoulItemRules.Material(Material).Base) * PlusScale(Plus);

        // 강화: the base options grow more the higher it goes (user 2026-12-07; +4% a step read as nothing) — +10, +12, +15,
        // +18, +22, +26, +30, +35, +40, +45%: ×1.37 at +3, ×2.03 at +6, ×3.08 at +9, ×3.53 at +10 (material traits and
        // rolled options stay as they came).
        static readonly float[] PlusTotals = { 0, .10f, .22f, .37f, .55f, .77f, 1.03f, 1.33f, 1.68f, 2.08f, 2.53f };
        public static float PlusScale(int plus) => 1 + PlusTotals[Mathf.Clamp(plus, 0, PlusTotals.Length - 1)];
        public string PlusPrefix => Plus > 0 ? $"+{Plus} " : "";

        // What its special options do to skills (SoulMercenary.Boost).
        public IEnumerable<SoulSkillModifier> SkillModifiers()
        {
            foreach (string id in Specials) { var special = SoulItemRules.Special(id); if (special != null) yield return SoulItemRules.SpecialModifier(this, special); }
        }

        public SoulItem Copy()
        {
            var copy = new SoulItem(Data, Grade) { Dropped = Dropped, Material = Material, Part = Part, Paint = Paint, Plus = Plus, PlusFails = PlusFails };
            foreach (var enchant in Rolled) copy.Rolled.Add(new SoulEnchant { Option = enchant.Option, Tier = enchant.Tier });
            copy.Specials.AddRange(Specials);
            return copy;
        }
    }

    // Everything about items that is a rule rather than content: grades, materials, random and special options,
    // what drops where. Numbers follow DESIGN_EQUIPMENT_MERCENARIES.md (§1, §2, §9).
    public static class SoulItemRules
    {
        public const int MaxGrade = 6;
        static readonly string[] gradeNames = { "조잡한", "평범한", "좋은", "정교한", "명장의", "전설의" };
        static readonly float[] gradeScale = { .7f, 1f, 1.3f, 1.65f, 2.1f, 2.7f };
        static readonly float[] priceScale = { .5f, 1f, 2f, 4f, 8f, 15f };
        static readonly Color[] gradeColors =
        {
            new Color(.62f, .6f, .56f), new Color(.92f, .92f, .92f), new Color(.45f, .85f, .45f),
            new Color(.4f, .66f, 1f), new Color(.78f, .5f, 1f), new Color(1f, .7f, .25f)
        };
        public static readonly Color SpecialColor = new Color(.85f, .55f, 1f);

        static int G(int grade) => Mathf.Clamp(grade, 1, MaxGrade) - 1;
        public static int GradeIndex(int grade) => G(grade); // 0 조잡한 … 5 전설의 (GearAfter.Grade0…5)
        public static string GradeName(int grade) => gradeNames[G(grade)];
        public static float GradeScale(int grade) => gradeScale[G(grade)];
        public static float PriceScale(int grade) => priceScale[G(grade)];
        static readonly float[] sellCut = { 1f, 1f, .8f, .65f, .5f, .4f };
        public static float SellCut(int grade) => sellCut[G(grade)];
        public static Color GradeColor(int grade) => gradeColors[G(grade)];

        // Gear lists (무기고, 가방): the best grade first, then by slot and name.
        public static int ByGrade(SoulItem a, SoulItem b)
            => a.Grade != b.Grade ? b.Grade.CompareTo(a.Grade) : a.Slot != b.Slot ? a.Slot.CompareTo(b.Slot) : string.CompareOrdinal(a.Data.Name, b.Data.Name);

        public static string SlotName(SoulEquipSlot slot)
        {
            switch (slot)
            {
                case SoulEquipSlot.MainHand: return "주무기";
                case SoulEquipSlot.OffHand: return "보조";
                case SoulEquipSlot.Body: return "몸";
                case SoulEquipSlot.Head: return "머리";
                default: return "장신구";
            }
        }

        public static SoulSlotMask Mask(SoulEquipSlot slot) => (SoulSlotMask)(1 << (int)slot);

        // ── materials ────────────────────────────────────────────

        static SoulStatBonus B(StatType stat, float value) => new SoulStatBonus { Stat = stat, Value = value };

        public static readonly SoulMaterialInfo[] Materials =
        {
            new SoulMaterialInfo { Material = SoulMaterial.None, Name = "" },
            new SoulMaterialInfo { Material = SoulMaterial.Cloth, Name = "천" },
            new SoulMaterialInfo { Material = SoulMaterial.Silk, Name = "비단", Weight = .6f, Traits = new[] { B(StatType.MagicResist, .02f) } },
            new SoulMaterialInfo { Material = SoulMaterial.Leather, Name = "가죽", Traits = new[] { B(StatType.Evasion, .01f) } },
            new SoulMaterialInfo { Material = SoulMaterial.Wood, Name = "나무" },
            new SoulMaterialInfo { Material = SoulMaterial.Spiritwood, Name = "영목", Weight = .6f, Traits = new[] { B(StatType.Magic, 1) } },
            new SoulMaterialInfo { Material = SoulMaterial.Bronze, Name = "청동", Weight = 1.1f, Base = .9f },
            new SoulMaterialInfo { Material = SoulMaterial.Iron, Name = "철" },
            new SoulMaterialInfo { Material = SoulMaterial.Steel, Name = "강철", Weight = 1.1f, Base = 1.1f },
            new SoulMaterialInfo { Material = SoulMaterial.Mithril, Name = "미스릴", Weight = .5f, Base = 1.05f, Traits = new[] { B(StatType.MagicResist, .02f) } },
            new SoulMaterialInfo { Material = SoulMaterial.BlackIron, Name = "흑철", Weight = 1.3f, Base = 1.2f },
        };

        public static SoulMaterialInfo Material(SoulMaterial material)
        {
            foreach (var info in Materials) if (info.Material == material) return info;
            return Materials[0];
        }

        // ── load ─────────────────────────────────────────────────

        public static float CarryLimit(float strength) => 10 + Mathf.Max(0, strength) * 4;

        // Stamina cost multiplier by load ratio (light: evasion −10% handled by the caller).
        public static float LoadCostScale(float load)
            => load > 1.6f ? 1.7f : load > 1.3f ? 1.4f : load > 1f ? 1.2f : 1f;

        public static float LoadMoveScale(float load) => load > 1.6f ? .75f : load > 1.3f ? .9f : 1f;

        public static string LoadName(float load)
            => load > 1.6f ? "과적" : load > 1.3f ? "매우 무거움" : load > 1f ? "무거움" : load > .6f ? "보통" : "가벼움";

        public const float LightLoad = .6f, OverLoad = 1.6f;

        // ── weapons ──────────────────────────────────────────────

        // A weapon tag as the UI says it (주력 무기).
        public static string WeaponName(string tag)
        {
            switch (tag)
            {
                case "sword": return "검";
                case "axe": return "도끼";
                case "mace": return "둔기";
                case "spear": return "창";
                case "dagger": return "단검";
                case "bow": return "활";
                case "claw": return "클로";
                case "fist": return "너클";
                case "staff": return "지팡이";
                case "wand": return "완드";
                case "holy": return "성구";
            }
            return tag;
        }

        public static string WeaponNames(string[] tags)
        {
            if (tags == null || tags.Length == 0) return "무관";
            var names = new List<string>();
            foreach (string tag in tags) { string name = WeaponName(tag); if (!names.Contains(name)) names.Add(name); }
            return string.Join("·", names);
        }

        // ── enchant options (§2.3) ───────────────────────────────

        static SoulEnchantOption E(string id, string name, StatType stat, SoulSlotMask slots, params float[] values)
            => new SoulEnchantOption { Id = id, Name = name, Stat = stat, Slots = slots, Values = values };

        const SoulSlotMask W = SoulSlotMask.MainHand, A = SoulSlotMask.Accessory, All = SoulSlotMask.All;
        const SoulSlotMask Armor = SoulSlotMask.Armor;

        public static readonly SoulEnchantOption[] Enchants =
        {
            E("str", "근력", StatType.Strength, All, 1, 2, 3, 5),
            E("vit", "체력", StatType.Vitality, All, 1, 2, 3, 5),
            E("agi", "민첩", StatType.Agility, All, 1, 2, 3, 5),
            E("mag", "마력", StatType.Magic, All, 1, 2, 3, 5),
            E("will", "정신력", StatType.Will, All, 1, 2, 3, 5),
            E("luck", "운", StatType.Luck, All, 1, 2, 3, 5),
            E("dur", "내구도", StatType.Durability, All, 1, 2, 3, 5),
            E("anti", "항마력", StatType.AntiMagic, All, 1, 2, 3, 5),
            E("regen", "재생력", StatType.Regeneration, All, 1, 2, 3, 5),
            E("rec", "회복력", StatType.Recovery, All, 1, 2, 3, 5),
            E("hp", "최대 HP", StatType.MaxHp, All, 8, 15, 25, 40),
            E("sta", "최대 스태미나", StatType.MaxStamina, All, 5, 8, 12, 16),
            E("mp", "최대 MP", StatType.MaxMp, All, 6, 12, 20, 30),
            E("sta_regen", "스태미나 재생", StatType.StaminaRegen, Armor | A, .3f, .6f, 1f, 1.5f),
            E("atk", "공격력", StatType.Attack, W | A, 1, 2, 3, 5),
            E("def", "방어력", StatType.Armor, Armor, 1, 2, 3, 5),
            E("acc", "명중", StatType.Accuracy, W | SoulSlotMask.Head | A, .02f, .04f, .06f, .09f),
            E("eva", "회피", StatType.Evasion, SoulSlotMask.Body | SoulSlotMask.Head | A, .01f, .02f, .03f, .05f),
            E("speed", "행동 속도", StatType.ActionSpeed, W | A, .02f, .04f, .06f, .1f),
            E("move", "이동 속도", StatType.MoveSpeed, SoulSlotMask.Body | A, .1f, .2f, .3f, .5f),
            E("fire", "화염 공격", StatType.FireAttack, W, 2, 4, 7, 12),
            E("cold", "냉기 공격", StatType.ColdAttack, W, 2, 4, 7, 12),
            E("light", "번개 공격", StatType.LightningAttack, W, 2, 4, 7, 12),
            E("earth", "대지 공격", StatType.EarthAttack, W, 2, 4, 7, 12),
            E("wind", "바람 공격", StatType.WindAttack, W, 2, 4, 7, 12),
            E("toxic", "독 공격", StatType.ToxicAttack, W, 2, 4, 7, 12),
            E("r_fire", "화염 저항", StatType.FireResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_cold", "냉기 저항", StatType.ColdResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_light", "번개 저항", StatType.LightningResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_earth", "대지 저항", StatType.EarthResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_wind", "바람 저항", StatType.WindResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_toxic", "독 저항", StatType.ToxicResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_bleed", "출혈 내성", StatType.BleedResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_poison", "중독 내성", StatType.PoisonResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_burn", "화상 내성", StatType.BurnResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_chill", "냉기 내성", StatType.ChillResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_fear", "공포 내성", StatType.FearResist, Armor | A, .05f, .1f, .15f, .25f),
            E("r_stun", "스턴 내성", StatType.StunResist, Armor | A, .05f, .1f, .15f, .25f),
            E("kb", "넉백 저항", StatType.KnockbackResist, SoulSlotMask.Body | SoulSlotMask.OffHand, .05f, .1f, .15f, .25f),
        };

        public static SoulEnchantOption Enchant(string id)
        {
            foreach (var option in Enchants) if (option.Id == id) return option;
            return null;
        }

        public static string EnchantText(SoulEnchant enchant)
        {
            var option = Enchant(enchant.Option);
            if (option == null) return enchant.Option;
            float value = option.Values[Mathf.Clamp(enchant.Tier, 0, 3)];
            return $"{option.Name} {(IsRatio(option.Stat) ? $"+{value * 100:0}%" : $"+{value:0}")}"; // whole numbers: no decimals in the UI
        }

        public static readonly string[] TierNames = { "하급", "중급", "상급", "최상급" };

        public static bool IsRatio(StatType stat)
        {
            switch (stat)
            {
                case StatType.PhysicalResist: case StatType.MagicResist: case StatType.Accuracy: case StatType.Evasion:
                case StatType.BleedResist: case StatType.PoisonResist: case StatType.BurnResist: case StatType.ChillResist:
                case StatType.FearResist: case StatType.StunResist: case StatType.PetrifyResist: case StatType.KnockbackResist:
                case StatType.FreePatternChance: case StatType.ExecuteBonus:
                case StatType.FireResist: case StatType.ColdResist: case StatType.LightningResist: case StatType.EarthResist:
                case StatType.WindResist: case StatType.ToxicResist: case StatType.LoadRatio:
                case StatType.LifeSteal: case StatType.KillStamina: case StatType.EliteDamage: case StatType.DoubleHit:
                case StatType.ArmorShred: case StatType.FreeSkillChance: case StatType.Thorns: case StatType.WoundResist:
                case StatType.GoldFind: case StatType.LootFind: case StatType.SoulFind: case StatType.CursedHp:
                    return true;
                default: return false;
            }
        }

        // The odds of each value tier: 하급 / 중급 / 상급 / 최상급.
        static readonly float[] tierChances = { .5f, .3f, .15f, .05f };
        // Accessories rely on rolled options: higher grades raise both the floor and the odds of stronger values.
        static readonly float[][] accessoryTierChances =
        {
            tierChances,
            new[] { .30f, .40f, .22f, .08f },
            new[] { 0f, .60f, .30f, .10f },
            new[] { 0f, .35f, .45f, .20f },
            new[] { 0f, 0f, .70f, .30f },
            new[] { 0f, 0f, .40f, .60f },
        };

        public static int RollTier(System.Random random, SoulItem item)
        {
            var chances = item.Slot == SoulEquipSlot.Accessory ? accessoryTierChances[G(item.Grade)] : tierChances;
            double roll = random.NextDouble();
            for (int i = 0; i < chances.Length; i++) { roll -= chances[i]; if (roll < 0) return i; }
            return chances.Length - 1;
        }

        // 강화 milestones (SoulCampaign.PlusMilestones): +3 a new random option, +6 every option a tier up, +9 a new 최상급
        // option (with no option left to add, the lowest one goes up instead). The words for the outcome, null when nothing changed.
        public static string PlusMilestone(SoulItem item, int plus, System.Random random)
        {
            string Added(int tier)
            {
                var options = Options(item, item.Rolled);
                if (options.Count == 0) return null;
                var option = options[random.Next(options.Count)];
                item.Rolled.Add(new SoulEnchant { Option = option.Id, Tier = tier });
                return $"새 옵션 — {SoulStatRules.CombatName(option.Stat)} ({TierName(tier)})";
            }
            string Raised(bool all)
            {
                var raise = item.Rolled.FindAll(e => e.Tier < 3);
                if (raise.Count == 0) return null;
                if (!all) { raise.Sort((a, b) => a.Tier.CompareTo(b.Tier)); raise.RemoveRange(1, raise.Count - 1); }
                foreach (var enchant in raise) enchant.Tier++;
                return all ? $"옵션 {raise.Count}개 등급 상승" : "옵션 등급 상승";
            }
            switch (plus)
            {
                case 3: return Added(RollTier(random, item)) ?? Raised(false);
                case 6: return Raised(true) ?? Added(2);
                case 9: return Added(3) ?? Raised(true);
                default: return null;
            }
        }

        static readonly string[] tierNames = { "하급", "중급", "상급", "최상급" };
        public static string TierName(int tier) => tierNames[Mathf.Clamp(tier, 0, tierNames.Length - 1)];

        // What the slot allows and `taken` does not carry yet. The main stats (근력 … 회복력, HP·MP·스태미나) come up
        // three times as often as the rest; accessories lean to their kind too (§1.5): a ring to main stats etc.
        static List<SoulEnchantOption> Options(SoulItem item, List<SoulEnchant> taken)
        {
            var mask = Mask(item.Slot);
            var options = new List<SoulEnchantOption>();
            foreach (var option in Enchants)
            {
                if ((option.Slots & mask) == 0) continue;
                if (taken.Exists(e => e.Option == option.Id)) continue;
                options.Add(option);
                if (Main(option.Stat)) { options.Add(option); options.Add(option); }
                if (item.Slot == SoulEquipSlot.Accessory && Favoured(item.Data.Kind, option)) options.Add(option);
            }
            return options;
        }

        static bool Main(StatType stat) => (stat >= StatType.Strength && stat <= StatType.Recovery) || stat == StatType.MaxHp || stat == StatType.MaxMp || stat == StatType.MaxStamina;

        static bool Favoured(string kind, SoulEnchantOption option)
        {
            switch (kind)
            {
                case "반지": return option.Stat >= StatType.Strength && option.Stat <= StatType.Luck;
                case "목걸이": return option.Stat == StatType.MaxMp || (option.Stat >= StatType.FireResist && option.Stat <= StatType.ToxicResist);
                case "부적": return option.Stat == StatType.MaxStamina || (option.Stat >= StatType.BleedResist && option.Stat <= StatType.StunResist);
                case "팔찌": return option.Stat == StatType.Accuracy || option.Stat == StatType.ActionSpeed;
                default: return false;
            }
        }

        // ── special options (§9.4): dungeon drops only, skill stats ──

        static SoulSpecialOption S(string id, string prefix, SoulSkillStat stat, float value, SoulSkillScope scope = SoulSkillScope.All)
            => new SoulSpecialOption { Id = id, Prefix = prefix, Stat = stat, Value = value, Scope = scope };

        public static readonly SoulSpecialOption[] SpecialOptions =
        {
            S("mastery", "숙련의", SoulSkillStat.Damage, .12f),
            S("swift", "신속의", SoulSkillStat.CastSpeed, .1f),
            S("cycle", "순환의", SoulSkillStat.Cooldown, .1f),
            S("frugal", "절제의", SoulSkillStat.Cost, .12f),
            S("reach", "사수의", SoulSkillStat.Range, 1f),
            S("storm", "폭풍의", SoulSkillStat.Area, .15f),
            S("lasting", "영속의", SoulSkillStat.Duration, .2f),
            S("smash", "강타의", SoulSkillStat.Knockback, .3f),
            S("blight", "침식의", SoulSkillStat.StatusChance, .2f),
            S("blessed", "축복의", SoulSkillStat.Support, .15f),
            S("honed", "연마의", SoulSkillStat.Damage, .25f, SoulSkillScope.Basic),
            S("arcane", "비전의", SoulSkillStat.Damage, .18f, SoulSkillScope.Magic),
        };

        public static SoulSpecialOption Special(string id)
        {
            foreach (var option in SpecialOptions) if (option.Id == id) return option;
            return null;
        }

        // A weapon's own skills (마법 무기: spells) get half as much again; any other piece gives it to every skill.
        public const float WeaponSpecialScale = 1.5f;
        static readonly string[] MagicWeapons = { "staff", "wand", "holy" };

        public static SoulSkillModifier SpecialModifier(SoulItem item, SoulSpecialOption special)
        {
            var modifier = new SoulSkillModifier(special.Stat, special.Value, special.Scope);
            if (special.Scope != SoulSkillScope.All || item.Slot != SoulEquipSlot.MainHand || string.IsNullOrEmpty(item.WeaponTag)) return modifier;
            modifier.Value *= WeaponSpecialScale;
            if (Array.IndexOf(MagicWeapons, item.WeaponTag) >= 0) modifier.Scope = SoulSkillScope.Magic;
            else { modifier.Scope = SoulSkillScope.Weapon; modifier.Weapon = item.WeaponTag; }
            return modifier;
        }

        // ── drops (§9) ───────────────────────────────────────────

        // Grade weights (%) by floor: 조잡한 … 전설의.
        static readonly float[][] floorGrades =
        {
            new[] { 70f, 28.5f, 1.5f, 0, 0, 0 },
            new[] { 55f, 41f, 3.8f, .2f, 0, 0 },
            new[] { 35f, 52f, 11.5f, 1.5f, 0, 0 },
            new[] { 20f, 50f, 24f, 5.8f, .2f, 0 },
            new[] { 10f, 40f, 34f, 14f, 2f, 0 },
            new[] { 5f, 28f, 38f, 23f, 5.8f, .2f },
            new[] { 0, 18f, 37f, 32f, 12f, 1f },
            new[] { 0, 10f, 32f, 36f, 19f, 3f },
            new[] { 0, 4f, 22f, 38f, 28f, 8f },   // 9 (어려움·최상)
            new[] { 0, 0, 15f, 37f, 36f, 12f },   // 10 (최상)
        };

        public static float[] GradeWeights(int floor) => floorGrades[Mathf.Clamp(floor, 1, floorGrades.Length) - 1];

        static readonly float[] specialChance = { 0, .01f, .04f, .12f, .3f, 1f };

        // Chance that an item of this kind drops at all (the chest-like sources always give one).
        public static float DropChance(SoulDropSource source)
        {
            switch (source)
            {
                case SoulDropSource.Monster: return .05f; // the dungeon is the only way to new gear
                case SoulDropSource.Elite: return .35f;
                case SoulDropSource.Mimic: return .6f;
                default: return 1f;
            }
        }

        static bool Upgraded(SoulDropSource source)
            => source == SoulDropSource.Elite || source == SoulDropSource.Boss || source == SoulDropSource.HiddenChest || source == SoulDropSource.Mimic;

        static float SpecialScale(SoulDropSource source)
        {
            switch (source)
            {
                case SoulDropSource.Elite: case SoulDropSource.HiddenChest: case SoulDropSource.Mimic: return 2f;
                case SoulDropSource.Boss: return 3f;
                case SoulDropSource.Chest: return 1.5f;
                default: return 1f;
            }
        }

        // Luck: every point of the party's best luck makes the highest grades a little likelier (×1.02 a point,
        // on the upper half of the table), never turning the table upside down.
        public static int RollGrade(int floor, SoulDropSource source, float luck, System.Random random)
        {
            var odds = GradeOdds(floor, source, luck);
            double roll = random.NextDouble();
            for (int i = 0; i < odds.Length; i++) { roll -= odds[i]; if (roll < 0) return i + 1; }
            return 1;
        }

        // The chance of each grade (index 0 = grade 1), adding up to 1: what RollGrade rolls on.
        public static float[] GradeOdds(int floor, SoulDropSource source, float luck)
        {
            // elites, bosses and hidden treasure roll on the next floor's line
            var weights = (float[])GradeWeights(Upgraded(source) ? floor + 1 : floor).Clone();
            float boost = Mathf.Pow(1.02f, Mathf.Clamp(luck, 0, 30));
            for (int i = 2; i < weights.Length; i++) weights[i] *= boost;
            float total = 0;
            foreach (float w in weights) total += w;
            for (int i = 0; i < weights.Length; i++) weights[i] = total > 0 ? weights[i] / total : i == 0 ? 1 : 0;
            return weights;
        }

        // Deeper floors give fewer pieces, not worse ones: below the floor's useful grade a monster's piece mostly never
        // drops (횞JunkKeep for each grade short), chests and bosses lift it to that grade instead.
        public const float JunkKeep = .25f;
        public static int UsefulGrade(int floor) => Mathf.Clamp((floor + 1) / 2, 1, MaxGrade);
        public static float KeepChance(int floor, int grade) => grade >= UsefulGrade(floor) ? 1 : Mathf.Pow(JunkKeep, UsefulGrade(floor) - grade);

        // minGrade lifts the rolled grade, weight leans the pick of template, cutJunk applies KeepChance (null = nothing dropped).
        public static SoulItem Roll(IList<SoulEquipmentData> pool, int floor, SoulDropSource source, float luck, System.Random random,
            int minGrade = 1, Func<SoulEquipmentData, float> weight = null, bool cutJunk = false)
        {
            var candidates = new List<SoulEquipmentData>();
            foreach (var data in pool) if (data != null && !data.Unique && data.DropFloor <= floor) candidates.Add(data);
            if (candidates.Count == 0) return null;
            int grade = Mathf.Max(minGrade, RollGrade(floor, source, luck, random));
            if (cutJunk && random.NextDouble() >= KeepChance(floor, grade)) return null;
            var picked = candidates[random.Next(candidates.Count)];
            if (weight != null)
            {
                float total = 0;
                foreach (var data in candidates) total += weight(data);
                double roll = random.NextDouble() * total;
                foreach (var data in candidates) { roll -= weight(data); if (roll < 0) { picked = data; break; } }
            }
            var item = new SoulItem(picked, grade) { Dropped = true };
            Randomize(item, floor, GearDice);
            AddSpecials(item, floor, source, random);
            return item;
        }

        // ── what makes a found piece its own ─────────────────────

        // Its own dice: a found piece's look and options must not shift the dungeon's (maps, chests, every roll of a fight).
        static readonly System.Random GearDice = new System.Random();

        // Every found piece comes with at least one random option (the smith adds none).
        static readonly int[] rolledMin = { 1, 1, 1, 2, 2, 3 }, rolledMax = { 1, 2, 2, 3, 3, 4 };
        public static int RolledMin(int grade) => rolledMin[G(grade)];
        public static int RolledMax(int grade) => rolledMax[G(grade)];

        // Its material, picture and colour, the options it comes with. Named pieces stay as written.
        public static void Randomize(SoulItem item, int floor) => Randomize(item, floor, GearDice);

        static void Randomize(SoulItem item, int floor, System.Random random)
        {
            if (item.Data.Unique) return;
            item.Material = RollMaterial(item.Data.Material, floor, random);
            SoulGear.Pick(item, random);
            int count = random.Next(RolledMin(item.Grade), RolledMax(item.Grade) + 1);
            for (int i = 0; i < count; i++)
            {
                var options = Options(item, item.Rolled);
                if (options.Count == 0) break;
                item.Rolled.Add(new SoulEnchant { Option = options[random.Next(options.Count)].Id, Tier = RollTier(random, item) });
            }
        }

        // Metals and woods stay what they are, a little better or worse: the template's own the likeliest, the fine ones
        // from the deeper floors on.
        static SoulMaterial RollMaterial(SoulMaterial own, int floor, System.Random random)
        {
            (SoulMaterial material, float weight)[] table;
            switch (own)
            {
                case SoulMaterial.Bronze: case SoulMaterial.Iron: case SoulMaterial.Steel: case SoulMaterial.Mithril: case SoulMaterial.BlackIron:
                    table = new[] { (SoulMaterial.Bronze, 3f), (SoulMaterial.Iron, 4f), (SoulMaterial.Steel, 1 + floor * .5f), (SoulMaterial.Mithril, Mathf.Max(0, floor - 3f)), (SoulMaterial.BlackIron, Mathf.Max(0, floor - 4f)) };
                    break;
                case SoulMaterial.Wood: case SoulMaterial.Spiritwood:
                    table = new[] { (SoulMaterial.Wood, 4f), (SoulMaterial.Spiritwood, 1 + floor * .5f) };
                    break;
                case SoulMaterial.Cloth: case SoulMaterial.Silk:
                    table = new[] { (SoulMaterial.Cloth, 4f), (SoulMaterial.Silk, 1 + floor * .5f) };
                    break;
                default: return own;
            }
            float total = 3; // the template's own weighs this much more
            foreach (var (_, weight) in table) total += weight;
            double roll = random.NextDouble() * total - 3;
            if (roll < 0) return own;
            foreach (var (material, weight) in table) { roll -= weight; if (roll < 0) return material; }
            return own;
        }

        // A dropped unique (boss loot): fixed grade, but as a drop it may still carry special options.
        public static SoulItem Drop(SoulEquipmentData data, int floor, SoulDropSource source, System.Random random)
        {
            var item = new SoulItem(data, 2) { Dropped = true };
            AddSpecials(item, floor, source, random);
            return item;
        }

        public static void AddSpecials(SoulItem item, int floor, SoulDropSource source, System.Random random)
        {
            float chance = specialChance[G(item.Grade)] * (item.Grade >= MaxGrade ? 1 : SpecialScale(source)) * (floor <= 3 ? .5f : 1f);
            int count = item.Grade >= MaxGrade ? 2 : random.NextDouble() < chance ? 1 : 0;
            var mask = Mask(item.Slot);
            for (int i = 0; i < count; i++)
            {
                var options = new List<SoulSpecialOption>();
                foreach (var option in SpecialOptions)
                    if ((option.Slots & mask) != 0 && option.MinFloor <= floor && !item.Specials.Contains(option.Id)) options.Add(option);
                if (options.Count == 0) return;
                item.Specials.Add(options[random.Next(options.Count)].Id);
            }
        }
    }
}
