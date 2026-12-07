using System;
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 2026-11-23 9·10층 (Docs/Floor9_10_Design_KO.md): 어려움(9층)·최상(10층)의 마지막 층. Until now they borrowed floor 8.
//   9 망자의 강 — 혼란 · 둔화 · 약화. 망령, 혼 사냥개, 망각 슬라임, 강의 사공, 망각의 사제 / 혼 거두는 자 / 망자의 사공.
//   10 어둠의 궁전 — 공포 · 침묵 · 약화. 그림자, 밤의 짐승, 공허의 눈, 공허 슬라임, 어둠 기사 / 어둠 근위대장 / 어둠의 왕.
// Automatic fights only: no priority targets, nothing to break, no spot to stand on — telegraphed areas the party walks
// or rolls out of, barrages, many zones at once, summons and one 광폭화 at half health (the same kit as floors 1–8).
// Regular monsters still use tinted bodies/parts. Guardians receive authored pixel art and actions in ApplyDeepBosses.
// No portal bosses yet (the portal stops at floor 8).
public static partial class SoulMercenariesContentCreator
{
    public const int DeepFirstFloor = 9;

    [MenuItem(ProjectKMenu.SoulDev + "9·10층 적용 (망자의 강·어둠의 궁전)")]
    public static void ApplyDeepFloorsMenu()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        ApplyDeepFloors();
        GradeSoulsByFloor(dungeon);
        BakeMonsterPortraits(AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath));
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(DataPath + "/Village.asset");
        if (village != null)
        {
            village.AllMonsters = All<SoulMonsterData>(); village.AllSouls = All<SoulData>(); village.AllPassives = All<SoulPassiveSkillData>();
            village.AllPatterns = All<SoulPatternData>();
            EditorUtility.SetDirty(village);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("9·10층 applied: 망자의 강, 어둠의 궁전.");
    }

    public static void ApplyDeepFloors()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        if (dungeon == null || dungeon.Floors == null || dungeon.Floors.Length < SoulDungeonSession.BaseFloors) throw new Exception("floors 1–8 are missing: run the content first");
        MakePlaceholderIcons(DeepFloorIcons);
        T Get<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var swing = Get<SoulPatternData>("Swing"); var guard = Get<SoulPatternData>("Guard"); var approach = Get<SoulPatternData>("Approach");
        var dodge = Get<SoulPatternData>("Dodge"); var flank = Get<SoulPatternData>("Flank"); var keepDistance = Get<SoulPatternData>("KeepDistance");
        var charge = Get<SoulPatternData>("Charge");
        const SoulAreaShape Circle = SoulAreaShape.Circle, Cone = SoulAreaShape.Cone, Box = SoulAreaShape.Box;
        const SoulAreaAnchor Self = SoulAreaAnchor.Self, Ahead = SoulAreaAnchor.Forward, On = SoulAreaAnchor.Target;
        const SoulDamageSchool Phys = SoulDamageSchool.Physical, Magic = SoulDamageSchool.Magic;

        // ── who they are: the same builders as floors 1–8 (FloorRosters) ──
        SoulMonsterData Humanoid(string file, string name, string race, string weapon, SoulPatternData[] patterns, float height, float weight,
            SoulStatBonus[] stats, string armor = "", string helmet = "", string shield = "", string horns = "", Color? tint = null)
        {
            bool ears = Array.IndexOf(new[] { "DarkElf", "Demon", "Elf", "Furry", "Goblin", "Merman", "Orc", "Teddy", "Vampire", "Werewolf" }, race) >= 0;
            return Asset(file, (SoulMonsterData item) =>
            {
                item.Id = name; item.DisplayName = name; item.Patterns = patterns; item.Stats = stats ?? new SoulStatBonus[0];
                item.UseMonsterSprite = false; item.BossVisual = null;
                item.Appearance = new UnitAppearanceData { Body = race, Head = race, Ears = ears ? race : "", Eyes = race, Weapon = weapon, Armor = armor, Helmet = helmet, Shield = shield, Horns = horns };
                item.Height = height; item.Weight = weight; item.Tint = tint ?? Color.white;
                item.Elite = false; item.Guardian = false; item.Telegraphs = new SoulTelegraphData[0]; item.EnrageTelegraphs = new SoulTelegraphData[0];
                item.ActiveSkills = new SoulActiveSkillData[0]; item.Experience = 8; item.Gold = 5;
            });
        }
        SoulMonsterData Beast(string file, string name, EnemyRace race, Color tint, SoulPatternData[] patterns, float height, float weight, SoulStatBonus[] stats)
            => Asset(file, (SoulMonsterData item) =>
            {
                item.Id = name; item.DisplayName = name; item.Patterns = patterns; item.Stats = stats ?? new SoulStatBonus[0];
                item.UseMonsterSprite = true; item.BossVisual = null; item.MonsterRace = race; item.Tint = tint; item.Height = height; item.Weight = weight;
                item.Elite = false; item.Guardian = false; item.Telegraphs = new SoulTelegraphData[0]; item.EnrageTelegraphs = new SoulTelegraphData[0];
                item.ActiveSkills = new SoulActiveSkillData[0]; item.Experience = 8; item.Gold = 5;
            });
        SoulMonsterData Elite(SoulMonsterData monster, SoulTelegraphData pattern)
        {
            monster.Stats = new[] { Bonus(StatType.Vitality, 80), Bonus(StatType.Strength, 16), Bonus(StatType.Durability, 6), Bonus(StatType.Agility, 4), Bonus(StatType.Will, 8), Bonus(StatType.Attack, 3.2f), Bonus(StatType.Threat, 1.5f) };
            monster.Elite = true; monster.Telegraphs = new[] { pattern }; monster.Experience = 30; monster.Gold = 25;
            EditorUtility.SetDirty(monster);
            return monster;
        }
        SoulMonsterData Guardian(SoulMonsterData monster, SoulPatternData blow, SoulTelegraphData[] rotation, SoulTelegraphData[] enraged, SoulStatBonus buff)
        {
            monster.Stats = new[] { Bonus(StatType.Vitality, 140), Bonus(StatType.Strength, 16), Bonus(StatType.Durability, 10), Bonus(StatType.Attack, 6.4f), Bonus(StatType.Will, 12), Bonus(StatType.Threat, 2.5f) };
            monster.Guardian = true; monster.Experience = 30; monster.Gold = 40;
            monster.Patterns = new[] { blow, approach };
            monster.Telegraphs = rotation; monster.EnrageTelegraphs = enraged; monster.EnrageBuff = new[] { buff };
            EditorUtility.SetDirty(monster);
            return monster;
        }
        SoulStatBonus[] Melee(float vitality, float strength, float agility = 2, float durability = 1)
            => new[] { Bonus(StatType.Vitality, vitality), Bonus(StatType.Strength, strength), Bonus(StatType.Agility, agility), Bonus(StatType.Durability, durability) };
        SoulStatBonus[] Caster(float vitality, float magic)
            => new[] { Bonus(StatType.Vitality, vitality), Bonus(StatType.Magic, magic), Bonus(StatType.Will, 3), Bonus(StatType.Agility, 3) };
        SoulPatternData Hit(string file, string name, SoulDamageKind kind, float range, SoulStatusApply status, float time = 1.1f)
        {
            var hit = Pattern(file, name, SoulPatternCategory.Attack, 5, time, range, Phys, kind, Value(1, Term(StatType.Attack, .8f)));
            hit.Status = status; EditorUtility.SetDirty(hit);
            return hit;
        }
        SoulPatternData Bolt(string file, string name, SoulDamageKind kind, SoulStatusApply status)
        {
            var bolt = Pattern(file, name, SoulPatternCategory.Attack, 2, 1.2f, 3.6f, Magic, kind, Value(2, Term(StatType.Magic, .9f)));
            bolt.ManaCost = 3; bolt.Status = status; EditorUtility.SetDirty(bolt);
            return bolt;
        }

        // ── 9 망자의 강: confusion, a slow current, weakness ──
        var wraithTouch = Hit("MobWraithTouch", "넋의 손길", SoulDamageKind.Arcane, 1.3f, Afflict(SoulStatus.Weaken, .3f, 4));
        var houndBite = Hit("MobSoulBite", "혼 물기", SoulDamageKind.Pierce, 1.2f, Afflict(SoulStatus.Confuse, .2f, 2.5f), .9f);
        var ashSpit = Hit("MobAshSpit", "잿빛 침", SoulDamageKind.Arcane, 1.4f, Afflict(SoulStatus.Slow, .5f, 2.5f));
        var hook = Hit("MobHookThrow", "갈고리 던지기", SoulDamageKind.Pierce, 3.4f, Afflict(SoulStatus.Slow, .55f, 2.5f), 1.3f);
        var oblivionBolt = Bolt("MobOblivionBolt", "망각탄", SoulDamageKind.Arcane, Afflict(SoulStatus.Confuse, .35f, 3));
        var wraith = Beast("MonsterWraith", "망령", EnemyRace.Slug, new Color(.78f, .7f, 1f), new[] { wraithTouch, flank, approach }, 1.2f, 40, Melee(7, 6, 5));
        var hound = Beast("MonsterSoulHound", "혼 사냥개", EnemyRace.Wolf, new Color(.72f, .72f, .95f), new[] { houndBite, dodge, flank }, 1.3f, 70, Melee(8, 7, 6));
        var ashSlime = Beast("MonsterAshSlime", "망각 슬라임", EnemyRace.Slug, new Color(.62f, .6f, .7f), new[] { ashSpit, approach }, 1.3f, 80, Melee(10, 4));
        var ferryman = Humanoid("MonsterRiverFerryman", "강의 사공", "Skeleton", "Bident", new[] { hook, keepDistance }, 1.8f, 70, Melee(8, 6, 3),
            armor: "DeathRobe", helmet: "DeathHood", tint: new Color(.85f, .82f, 1f));
        var oblivionPriest = Humanoid("MonsterOblivionPriest", "망각의 사제", "Skeleton", "NecromancerStaff", new[] { oblivionBolt, keepDistance }, 1.75f, 55, Caster(6, 7),
            armor: "NecromancerRobe", tint: new Color(.8f, .78f, .95f));
        var reaper = Elite(Beast("MonsterSoulReaper", "혼 거두는 자", EnemyRace.Troll, new Color(.55f, .5f, .72f), new[] { swing, approach }, 2.2f, 150, null),
            Tg("E9Reap", "혼 거두기", Circle, Self, 3.2f, 1, 1f, 4f, 3f, SoulDamageKind.Slash, 7, 1.1f, 0, Afflict(SoulStatus.Weaken, .8f, 5)));

        var f9Grip = Tg("F9Grip", "망자의 손아귀", Circle, On, 2.6f, 1, .65f, .2f, 9f, SoulDamageKind.Arcane, 3, .4f, 0,
            Afflict(SoulStatus.Slow, .9f, 2.5f, 0, 3), Afflict(SoulStatus.Confuse, .5f, 3), Magic);
        var f9Flood = Tg("F9Flood", "강물 덮치기", Circle, Self, 4.6f, 1, 1.8f, 2f, 4.4f, SoulDamageKind.Impact, 7, 1.4f, 1f, Afflict(SoulStatus.Confuse, .8f, 4, 0, 2), null, Magic);
        var f9Wisps = Chip("F9Wisps", "넋 흩뿌리기", Circle, Self, 4.5f, 1, 4f, SoulDamageKind.Arcane, 4, Afflict(SoulStatus.Weaken, .3f, 4), Magic);
        var f9Rain = Zoned(Tg("F9Rain", "망자의 비", Circle, On, 2f, 1, 1.4f, 1.2f, 10f, SoulDamageKind.Arcane, 3, .6f, 0, Afflict(SoulStatus.Confuse, .5f, 3), null, Magic), 5);
        var f9Surge = Tg("F9Surge", "강의 범람", Box, Ahead, 10f, 3.5f, 1.6f, 2f, 8f, SoulDamageKind.Impact, 6, 1.2f, 1.4f, Afflict(SoulStatus.Slow, .8f, 3));
        var f9GripPlus = Tg("F9GripPlus", "망각의 손아귀", Circle, On, 3.4f, 1, .6f, .2f, 10f, SoulDamageKind.Arcane, 3, .45f, 0,
            Afflict(SoulStatus.Slow, .95f, 3f, 0, 3), Afflict(SoulStatus.Confuse, .7f, 4, 0, 2), Magic);
        var f9Call = Call("F9Call", "망령 부르기", 3, wraith);
        var ferryBoss = Guardian(Humanoid("MonsterDeadFerryman", "망자의 사공", "Skeleton", "DeathScythe", new[] { swing, approach }, 3.3f, 300, null,
                armor: "DeathRobe", helmet: "DeathHood", tint: new Color(.8f, .75f, 1f)),
            Blow("FerryOar", "노 휘두르기", SoulDamageKind.Impact, Cone, 2.4f, 110, 1.4f, .8f, StatType.Strength, null, .6f),
            new[] { f9Grip, f9Flood, f9Wisps, f9Call, f9Rain },
            new[] { f9Surge, f9GripPlus, f9Flood, f9Rain, f9Wisps, f9Call }, Bonus(StatType.ActionSpeed, .25f));

        // ── 10 어둠의 궁전: fear, silence, weakness ──
        var shadowNip = Hit("MobShadowNip", "그림자 물기", SoulDamageKind.Slash, 1.1f, Afflict(SoulStatus.Fear, .15f, 2), .8f);
        var nightClaw = Hit("MobNightClaw", "밤의 발톱", SoulDamageKind.Slash, 1.3f, Afflict(SoulStatus.Fear, .2f, 2.5f), 1f);
        var voidRay = Bolt("MobVoidRay", "공허 광선", SoulDamageKind.Arcane, Afflict(SoulStatus.Silence, .35f, 3));
        var voidSpit = Hit("MobVoidSpit", "공허 침", SoulDamageKind.Arcane, 1.4f, Afflict(SoulStatus.Weaken, .5f, 3));
        var shadow = Beast("MonsterShadow", "그림자", EnemyRace.Slug, new Color(.32f, .28f, .42f), new[] { shadowNip, flank, approach }, 1f, 35, Melee(6, 6, 6));
        var nightBeast = Beast("MonsterNightBeast", "밤의 짐승", EnemyRace.Wolf, new Color(.36f, .32f, .48f), new[] { nightClaw, charge, dodge, flank }, 1.4f, 90, Melee(9, 8, 6));
        var voidEye = Beast("MonsterVoidEye", "공허의 눈", EnemyRace.Slug, new Color(.6f, .42f, .85f), new[] { voidRay, keepDistance }, 1.2f, 50, Caster(6, 8));
        var voidSlime = Beast("MonsterVoidSlime", "공허 슬라임", EnemyRace.Slug, new Color(.22f, .18f, .32f), new[] { voidSpit, approach }, 1.3f, 85, Melee(11, 4));
        var darkKnight = Humanoid("MonsterDarkKnight", "어둠 기사", "Demon", "BlackBroadsword", new[] { swing, guard, approach }, 2f, 120, Melee(11, 8, 2, 3),
            armor: "DarkKnight", helmet: "DarkKnight", shield: "KnightShield", tint: new Color(.62f, .58f, .75f));
        var captain = Elite(Humanoid("MonsterDarkCaptain", "어둠 근위대장", "Demon", "MasterGreataxe", new[] { swing, guard, approach }, 2.3f, 160, null,
                armor: "Executioner", helmet: "HornsKnightHelmet", tint: new Color(.6f, .55f, .72f)),
            Tg("E10Cleave", "처단", Box, Ahead, 5.5f, 1.4f, 1f, 4f, 5f, SoulDamageKind.Slash, 7, 1.1f, 0, Afflict(SoulStatus.Fear, .6f, 3)));

        var f10Spear = Tg("F10Spear", "그림자 창", Box, Ahead, 9f, 1.4f, .7f, .2f, 8f, SoulDamageKind.Pierce, 3, .4f, 0, Afflict(SoulStatus.Silence, .9f, 4), null, Magic);
        var f10Fall = Tg("F10Fall", "왕의 내려찍기", Circle, On, 4.2f, 1, 1.8f, 2f, 10f, SoulDamageKind.Impact, 8, 1.5f, 1.2f, Afflict(SoulStatus.Fear, .8f, 4, 0, 2));
        var f10Dark = Zoned(Tg("F10Dark", "어둠 낙하", Circle, On, 2.2f, 1, 1.4f, 1.2f, 10f, SoulDamageKind.Arcane, 3, .6f, 0, Afflict(SoulStatus.Weaken, .6f, 4), null, Magic), 6);
        var f10Blades = Chip("F10Blades", "밤의 칼날", Circle, Self, 4.5f, 1, 4f, SoulDamageKind.Slash, 4, Afflict(SoulStatus.Fear, .15f, 2));
        var f10Wave = Tg("F10Wave", "밤의 파도", Circle, Self, 7f, 1, 2.2f, 2f, 7f, SoulDamageKind.Arcane, 8, 1.4f, 1.2f, Afflict(SoulStatus.Fear, .9f, 4, 0, 2), Afflict(SoulStatus.Silence, .6f, 3), Magic);
        var f10SpearPlus = Tg("F10SpearPlus", "칠흑의 창", Box, Ahead, 11f, 2f, .6f, .2f, 9f, SoulDamageKind.Pierce, 3, .45f, 0, Afflict(SoulStatus.Silence, .95f, 5), Afflict(SoulStatus.Weaken, .6f, 4), Magic);
        var f10Call = Call("F10Call", "왕의 부름", 4, shadow);
        var king = Guardian(Humanoid("MonsterDarkKing", "어둠의 왕", "Demon", "GiantSword", new[] { swing, approach }, 3.7f, 400, null,
                armor: "King", helmet: "King", horns: "Demon", tint: new Color(.55f, .5f, .7f)),
            Blow("DarkGreatsword", "대검 베기", SoulDamageKind.Slash, Cone, 2.4f, 110, 1.5f, .85f, StatType.Strength, null, .6f),
            new[] { f10Spear, f10Fall, f10Blades, f10Call, f10Dark },
            new[] { f10Wave, f10SpearPlus, f10Fall, f10Dark, f10Blades, f10Call }, Bonus(StatType.Attack, .3f));

        // ── souls: grade = floor (GradeSoulsByFloor); guardians bring the strongest passive of their floor ──
        SoulPassiveSkillData Trait(string file, string id, string name, params SoulStatBonus[] bonuses)
            => Asset(file, (SoulPassiveSkillData item) =>
            {
                item.SoulId = id; item.SkillName = name; item.SoulEvent = SoulTrigger.Always; item.Every = 1;
                item.AlwaysBonuses = bonuses; item.Damage = new SoulValue(); item.Heal = new SoulValue(); item.Stamina = 0;
                item.MapTraits = SoulMapTrait.None; item.Icon = IconSprite("passive:" + id);
            });
        SoulData Soul(string file, string id, string origin, SoulStatBonus[] stats, SoulPassiveSkillData passive, float height = 1, float weight = 1)
            => Asset(file, (SoulData item) =>
            {
                item.Id = id; item.OriginMonster = origin; item.Grade = 1; item.CharacteristicStats = stats;
                Legacy(item, new SoulPatternData[0]); item.ActiveSkills = new SoulActiveSkillData[0];
                item.Passives = new[] { passive }; item.HeightMultiplier = height; item.WeightMultiplier = weight; item.CoreSkill = null;
            });
        void Drops(SoulData soul, params SoulMonsterData[] monsters)
        {
            soul.Source = monsters[0]; EditorUtility.SetDirty(soul);
            foreach (var monster in monsters) { monster.DroppedSoul = soul; EditorUtility.SetDirty(monster); }
        }
        Drops(Soul("SoulWraith", "wraith", "망령", new[] { Bonus(StatType.Will, 2), Bonus(StatType.Magic, 1) },
            Trait("PassiveWraithVeil", "wraith_veil", "넋의 장막", Bonus(StatType.MagicResist, .1f), Bonus(StatType.KillMana, 3))), wraith);
        Drops(Soul("SoulSoulHound", "soul_hound", "혼 사냥개", new[] { Bonus(StatType.Agility, 2), Bonus(StatType.Strength, 1) },
            Trait("PassiveSoulScent", "soul_scent", "혼 냄새", Bonus(StatType.SoulFind, .1f), Bonus(StatType.MoveSpeed, .05f))), hound);
        Drops(Soul("SoulAshSlime", "ash_slime", "망각 슬라임", new[] { Bonus(StatType.Vitality, 3) },
            Trait("PassiveAshBody", "ash_body", "잿빛 체질", Bonus(StatType.FearResist, .25f), Bonus(StatType.StunResist, .1f))), ashSlime);
        Drops(Soul("SoulRiverFerryman", "river_ferryman", "강의 사공", new[] { Bonus(StatType.Will, 2), Bonus(StatType.Agility, 1) },
            Trait("PassiveFerryLantern", "ferry_lantern", "사공의 등불", Bonus(StatType.ManaRegenRate, .15f), Bonus(StatType.MaxMp, 10))), ferryman);
        Drops(Soul("SoulOblivionPriest", "oblivion_priest", "망각의 사제", new[] { Bonus(StatType.Magic, 2), Bonus(StatType.Will, 1) },
            Trait("PassiveOblivionChant", "oblivion_chant", "망각의 주문", Bonus(StatType.SpellPower, .08f), Bonus(StatType.MaxMp, 10))), oblivionPriest);
        Drops(Soul("SoulSoulReaper", "soul_reaper", "혼 거두는 자", new[] { Bonus(StatType.Strength, 3), Bonus(StatType.Will, 1) },
            Trait("PassiveSoulReap", "soul_reap", "혼 거두기", Bonus(StatType.ExecuteBonus, .2f), Bonus(StatType.KillMana, 5))), reaper);
        Drops(Soul("SoulDeadFerryman", "dead_ferryman", "망자의 사공", new[] { Bonus(StatType.Will, 4), Bonus(StatType.Magic, 3) },
            Trait("PassiveRiverOfDead", "river_of_dead", "망자의 강", Bonus(StatType.LifeSteal, .03f), Bonus(StatType.KillMana, 6), Bonus(StatType.SoulFind, .2f), Bonus(StatType.MaxMp, 20)), 1.1f, 1.2f), ferryBoss);
        Drops(Soul("SoulShadow", "shadow", "그림자", new[] { Bonus(StatType.Agility, 3) },
            Trait("PassiveShadowBody", "shadow_body", "그림자 몸", Bonus(StatType.Evasion, .05f), Bonus(StatType.MoveSpeed, .05f))), shadow);
        Drops(Soul("SoulNightBeast", "night_beast", "밤의 짐승", new[] { Bonus(StatType.Strength, 2), Bonus(StatType.Agility, 2) },
            Trait("PassiveNightHunt", "night_hunt", "밤사냥", Bonus(StatType.LowHpDamage, .15f), Bonus(StatType.Accuracy, .05f))), nightBeast);
        Drops(Soul("SoulVoidEye", "void_eye", "공허의 눈", new[] { Bonus(StatType.Magic, 3) },
            Trait("PassiveVoidGaze", "void_gaze", "공허의 시선", Bonus(StatType.SpellPower, .08f), Bonus(StatType.MagicResist, .1f))), voidEye);
        Drops(Soul("SoulVoidSlime", "void_slime", "공허 슬라임", new[] { Bonus(StatType.Vitality, 3), Bonus(StatType.Will, 1) },
            Trait("PassiveVoidBody", "void_body", "공허 체질", Bonus(StatType.ManaShield, .08f), Bonus(StatType.MaxMp, 10))), voidSlime);
        Drops(Soul("SoulDarkKnight", "dark_knight", "어둠 기사", new[] { Bonus(StatType.Vitality, 2), Bonus(StatType.Durability, 2) },
            Trait("PassiveDarkOath", "dark_oath", "어둠의 맹세", Bonus(StatType.Armor, 4), Bonus(StatType.FearResist, .2f))), darkKnight, captain);
        Drops(Soul("SoulDarkKing", "dark_king", "어둠의 왕", new[] { Bonus(StatType.Strength, 5), Bonus(StatType.Will, 4) },
            Trait("PassiveDarkCrown", "dark_crown", "어둠의 왕관", Bonus(StatType.EliteDamage, .15f), Bonus(StatType.LifeSteal, .04f), Bonus(StatType.DoubleHit, .06f), Bonus(StatType.FearResist, .5f)), 1.15f, 1.3f), king);

        // ── the two floors ──
        SoulFloorRoster Floor(string name, SoulMonsterData[] singles, SoulMonsterData elite, SoulMonsterData boss, params SoulPackTemplate[] packs)
            => new SoulFloorRoster { Name = name, Singles = singles, Elites = new[] { elite }, Boss = boss, Packs = packs };
        var floors = dungeon.Floors.Take(SoulDungeonSession.BaseFloors).ToList();
        floors.Add(Floor("9층 망자의 강", new[] { wraith, hound, ashSlime }, reaper, ferryBoss,
            Pack("망령 무리", new[] { wraith }, null, 4, 7, 0, .12f, 1f),
            Pack("사공 무리", new[] { ferryman, hound }, new[] { oblivionPriest }, 4, 6, .35f, .12f, 1f),
            Pack("혼 사냥개 떼", new[] { hound }, null, 3, 5, 0, .12f, .8f),
            Pack("망각 슬라임 무리", new[] { ashSlime }, null, 4, 7, 0, .3f, 1f)));
        floors.Add(Floor("10층 어둠의 궁전", new[] { shadow, nightBeast, voidSlime }, captain, king,
            Pack("어둠 기사단", new[] { darkKnight }, new[] { voidEye }, 4, 6, .4f, .12f, 1f),
            Pack("그림자 떼", new[] { shadow }, null, 5, 8, 0, .12f, 1f),
            Pack("밤의 짐승 무리", new[] { nightBeast }, new[] { voidEye }, 3, 5, .3f, .3f, 1f),
            Pack("공허 슬라임 무리", new[] { voidSlime }, null, 4, 7, 0, .3f, 1f)));
        dungeon.Floors = floors.ToArray();
        EditorUtility.SetDirty(dungeon);
        // 회피 본능 and undead, as for every monster (CreateSoulSkills runs before this in Create)
        foreach (var monster in floors.Skip(SoulDungeonSession.BaseFloors).SelectMany(f => f.All()))
        {
            monster.Evasive = Array.IndexOf(EvasiveMonsters, monster.name) >= 0;
            monster.Undead = Array.IndexOf(UndeadMonsters, monster.name) >= 0;
            EditorUtility.SetDirty(monster);
        }
        ApplyDeepBosses();
        AssetDatabase.SaveAssets();
    }

    // Placeholder passive icons for the new souls (같은 파일 이름으로 덮어쓰면 그림이 바뀐다).
    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] DeepFloorIcons =
    {
        ("passive:wraith_veil", IconArt.Glyph.Aura, "B8A8F0", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:soul_scent", IconArt.Glyph.Eye, "A8A8E8", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:ash_body", IconArt.Glyph.Drop, "9A98A8", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:ferry_lantern", IconArt.Glyph.Star, "C8B0F0", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:oblivion_chant", IconArt.Glyph.Spiral, "B0A0E0", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:soul_reap", IconArt.Glyph.Skull, "A090D0", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:river_of_dead", IconArt.Glyph.Hourglass, "C090FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:shadow_body", IconArt.Glyph.Boot, "6A608A", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:night_hunt", IconArt.Glyph.Eye, "7A6AA0", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:void_gaze", IconArt.Glyph.Eye, "9A6AD8", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:void_body", IconArt.Glyph.Shield, "5A4A80", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:dark_oath", IconArt.Glyph.Shield, "7A70A0", IconArt.Bg.Radial, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("passive:dark_crown", IconArt.Glyph.Crown, "9070D0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
    };

    [MenuItem(ProjectKMenu.SoulDev + "9·10층 검증")]
    public static void ValidateDeepFloors()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(DataPath + "/Village.asset");
        var rules = village.StatRules;
        Require(dungeon.Floors.Length == SoulDungeonSession.MaxFloors, $"floors 1–{SoulDungeonSession.MaxFloors} each have a roster ({dungeon.Floors.Length})");
        var eight = dungeon.Roster(SoulDungeonSession.BaseFloors);
        for (int floor = DeepFirstFloor; floor <= SoulDungeonSession.MaxFloors; floor++)
        {
            var roster = dungeon.Roster(floor);
            Require(roster.Boss != null && roster.Boss.Guardian && roster.Boss != eight.Boss && roster.Elites.Length == 1 && roster.Elites[0].Elite, $"floor {floor}: its own guardian and elite");
            Require(roster.All().TrueForAll(m => !eight.All().Contains(m)), $"floor {floor}: no monster borrowed from floor 8");
            Require(roster.Boss.Telegraphs.Length >= 4 && roster.Boss.EnrageTelegraphs.Length > roster.Boss.Telegraphs.Length && roster.Boss.EnrageBuff.Length == 1, $"floor {floor}: a rotation and 광폭화");
            foreach (var monster in roster.All())
            {
                Require(monster.DroppedSoul != null && monster.DroppedSoul.Grade == floor && monster.DroppedSoul.Source != null, $"{monster.Name}: a soul of grade {floor}");
                Require(monster.Portrait != null, $"{monster.Name}: a baked portrait");
                Require(Array.IndexOf(village.AllMonsters, monster) >= 0 && Array.IndexOf(village.AllSouls, monster.DroppedSoul) >= 0, $"{monster.Name}: known to saves");
                foreach (var passive in monster.DroppedSoul.Passives) Require(passive.Icon != null, $"{passive.SkillName}: an icon");
            }
            Require(SoulFloorTheme.For(floor).Floor == floor, $"floor {floor}: its own look");
            var session = new SoulDungeonSession(dungeon, rules, SoulDungeonSession.Recruit(new[] { Array.Find(village.HireTemplates, t => t.Job == "검사") }, rules), 90 + floor, floor);
            int own = session.Monsters.Count(m => roster.All().Contains(m.Data)), borrowed = session.Monsters.Count(m => eight.All().Contains(m.Data));
            Require(own > 0 && own > borrowed * 4, $"floor {floor}: a trip meets the floor's own monsters ({own} own, {borrowed} of floor 8)");
            Require(session.Monsters.Exists(m => m.Data == roster.Boss), $"floor {floor}: the guardian waits in its hall");
        }
        // the portal still ends at floor 8: its bosses keep their own souls
        for (int floor = 1; floor <= dungeon.ChallengeBosses.Length; floor++)
            Require(dungeon.ChallengeBoss(floor).DroppedSoul == dungeon.Roster(floor).Boss.DroppedSoul, $"portal floor {floor}: the dungeon boss's soul");
        Debug.Log("Deep floor checks passed: 9층 망자의 강, 10층 어둠의 궁전.");
    }
}
