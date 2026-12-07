using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 황금광: a pathfinder's talent (some of them only — 올가, 코브, 유나, 에단) for the finds on the floor. One step, had
// at once; the talent itself is the effect (SoulDungeonSession.HasGoldRush), "장비를 더 잘 습득합니다" — no passive, no numbers.
public static partial class SoulMercenariesContentCreator
{
    public static readonly string[] GoldRushRecruits = { "olga", "cob", "yuna", "ethan" };
    // earlier versions' passives (five tiers, then one step with a passive): gone
    static readonly string[] GoldRushRetired = { "PassiveGoldSense", "PassiveGoldThrift", "PassiveGoldHands", "PassiveGoldNose", "PassiveMasteryGoldrush", "PassiveGoldInstinct" };

    [MenuItem(ProjectKMenu.SoulDev + "황금광 적용")]
    public static void ApplyGoldRush()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        const string icons = "Assets/_project/3.Textures/Icons/SoulMercenaries/";
        foreach (string file in GoldRushRetired) AssetDatabase.DeleteAsset(DataPath + "/" + file + ".asset");
        foreach (string key in new[] { "gold_sense", "gold_thrift", "gold_hands", "gold_nose", "gold_instinct" }) AssetDatabase.DeleteAsset(icons + "passive_" + key + ".png");
        MakePlaceholderIcons(GoldRushIcons);

        var goldRush = Talent("TalentGoldrush", SoulDungeonSession.GoldRushTalent, "황금광", SoulTalentKind.Job, "장비를 더 잘 습득합니다.", IconSprite("talent:goldrush"), null, Tier());
        goldRush.JobOnly = "길잡이";
        EditorUtility.SetDirty(goldRush);

        // some pathfinders only: the prospector, the thief, the treasure hunter, the explorer
        foreach (string id in GoldRushRecruits)
        {
            var recruit = Load<SoulRecruitData>("Recruits/Recruit_" + id);
            if (recruit == null) { Debug.LogWarning("[GoldRush] no recruit " + id); continue; }
            var talents = new List<SoulTalentGrant>(recruit.Talents ?? new SoulTalentGrant[0]);
            talents.RemoveAll(g => g.Talent == goldRush);
            talents.Add(new SoulTalentGrant(goldRush, 1));
            recruit.Talents = talents.ToArray();
            EditorUtility.SetDirty(recruit);
        }

        // known and in the level-up pools
        var village = Load<SoulVillageData>("Village");
        if (village != null)
        {
            village.AllTalents = All<SoulTalentData>();
            village.AllPassives = All<SoulPassiveSkillData>();
            EditorUtility.SetDirty(village);
            foreach (var dungeon in new[] { village.Dungeon, Load<SoulDungeonData>("DungeonTest") })
            {
                if (dungeon == null) continue;
                var pool = new List<SoulTalentData>(dungeon.TalentPool ?? new SoulTalentData[0]);
                if (!pool.Contains(goldRush)) pool.Add(goldRush);
                dungeon.TalentPool = pool.ToArray();
                EditorUtility.SetDirty(dungeon);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("GoldRush applied: 황금광 for " + GoldRushRecruits.Length + " pathfinders.");
    }

    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] GoldRushIcons =
    {
        ("talent:goldrush", IconArt.Glyph.Coin, "FFC840", IconArt.Bg.Halo, IconArt.Frame.Round, IconArt.Badge.None),
    };

    [MenuItem(ProjectKMenu.SoulDev + "황금광 검증")]
    public static void ValidateGoldRush()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var goldRush = Load<SoulTalentData>("TalentGoldrush");
        Require(goldRush != null && goldRush.Id == SoulDungeonSession.GoldRushTalent && goldRush.MaxTier == 1 && !goldRush.Tiered && goldRush.Icon != null
            && goldRush.JobOnly == "길잡이" && goldRush.Tiers[0].Effects.Length == 0, "황금광: one step, an icon, pathfinders only, no passive");
        Require(Array.IndexOf(village.AllTalents, goldRush) >= 0 && Array.IndexOf(village.Dungeon.TalentPool, goldRush) >= 0, "황금광 is a known talent");
        foreach (string file in GoldRushRetired) Require(Load<SoulPassiveSkillData>(file) == null, file + " is gone");
        foreach (var recruit in village.Recruits)
        {
            bool has = Array.Exists(recruit.Talents ?? new SoulTalentGrant[0], g => g.Talent == goldRush);
            Require(has == (Array.IndexOf(GoldRushRecruits, recruit.Id) >= 0), $"{recruit.Id}: 황금광 only for some pathfinders ({has})");
        }
        var template = Array.Find(village.HireTemplates, t => t.Job == "길잡이");
        var hero = SoulDungeonSession.RecruitOne(template, village.StatRules);
        Require(!SoulDungeonSession.HasGoldRush(hero), "a plain pathfinder has no 황금광");
        hero.GrantTalent(goldRush, 1);
        hero.Rebuild(village.StatRules);
        Require(SoulDungeonSession.HasGoldRush(hero) && !hero.CanRaiseTalent(goldRush), "황금광 at once, nothing to raise");
    }
}
