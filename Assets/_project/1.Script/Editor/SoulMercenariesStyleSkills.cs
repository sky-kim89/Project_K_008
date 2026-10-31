using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static readonly string[] RetiredStyleSkills = {
        "PassiveActionKite", "PassiveActionKiteMaster", "PassiveActionFlank",
        "PassiveActionRush", "PassiveActionEscort", "PassiveActionCounter"
    };

    [MenuItem("Tools/Project K/영혼 용병단/전투 스타일 중복 스킬 제거")]
    public static void RemoveStyleSkills()
    {
        var retired = new HashSet<SoulPassiveSkillData>();
        foreach (string file in RetiredStyleSkills)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SoulPassiveSkillData>(DataPath + "/" + file + ".asset");
            if (skill != null) retired.Add(skill);
        }
        void Strip(UnityEngine.Object owner, string path)
        {
            var serialized = new SerializedObject(owner);
            var list = serialized.FindProperty(path);
            if (list == null) return;
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                if (!(list.GetArrayElementAtIndex(i).objectReferenceValue is SoulPassiveSkillData passive) || !retired.Contains(passive)) continue;
                list.GetArrayElementAtIndex(i).objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(i);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (var owner in All<SoulMercenaryData>()) Strip(owner, "Passives");
        foreach (var owner in All<SoulRecruitData>()) Strip(owner, "Passives");
        foreach (var owner in All<SoulData>()) Strip(owner, "Passives");
        foreach (var owner in All<SoulEquipmentData>()) Strip(owner, "Passives");
        foreach (var talent in All<SoulTalentData>())
            for (int i = 0; i < talent.Tiers.Length; i++) Strip(talent, $"Tiers.Array.data[{i}].Effects");
        foreach (var village in All<SoulVillageData>())
        {
            Strip(village, "TrainingPassives"); Strip(village, "AllPassives");
        }
        TrainingPassives.RemoveAll(p => retired.Contains(p));
        AssetDatabase.SaveAssets();
        // Saved names absent from the asset index are already skipped by SoulSave, including pending offers.
        foreach (string file in RetiredStyleSkills) AssetDatabase.DeleteAsset(DataPath + "/" + file + ".asset");
        Debug.Log("Removed six combat-style skill duplicates; four conditional attack passives remain.");
    }

    [MenuItem("Tools/Project K/영혼 용병단/전투 스타일 중복 제거 검증")]
    public static void ValidateStyleSkillRemoval()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        foreach (string file in RetiredStyleSkills)
        {
            Require(Load<SoulPassiveSkillData>(file) == null, file + " is removed");
            Require(!Array.Exists(village.AllPassives, p => p != null && p.name == file)
                && !Array.Exists(village.TrainingPassives, p => p != null && p.name == file), file + " is absent from learning and save indexes");
        }
        foreach (string file in new[] { "PassiveActionEvadeFollowup", "PassiveActionGuardThrust", "PassiveActionRollSlash", "PassiveActionComboFinish" })
            Require(Load<SoulPassiveSkillData>(file) != null && Array.Exists(village.TrainingPassives, p => p != null && p.name == file), file + " still teaches an additional strike");

        var campaign = new SoulCampaign(village, 73);
        var hero = campaign.Roster[0];
        hero.SetStyle(SoulStyleAxis.Engage, (int)SoulEngageStyle.Counter, rules);
        hero.SetStyle(SoulStyleAxis.Position, (int)SoulStance.Escort, rules);
        hero.AddExperience(hero.ExperienceToNext, rules);
        var save = SoulSave.Write(campaign);
        foreach (string retired in RetiredStyleSkills)
        {
            save.Roster[0].StartingPassives.Add(retired); save.Roster[0].LearnedPassives.Add(retired);
        }
        save.Roster[0].LevelOffer.AddRange(new[] { "S:Strength", "S:Agility", "P:PassiveActionKite" });
        var loaded = SoulSave.Read(JsonUtility.FromJson<SoulSave.Game>(JsonUtility.ToJson(save)), village);
        var restored = loaded.Roster.Find(h => h.Id == hero.Id);
        Require(restored != null && !restored.OwnedPassives().Exists(p => Array.IndexOf(RetiredStyleSkills, p.name) >= 0)
            && restored.LevelOffer.Count == 0, "old passive skills and pending level cards are skipped safely");
        Require(SoulTemper.Chosen(restored, SoulStyleAxis.Engage) == (int)SoulEngageStyle.Counter && SoulTemper.Stance(restored) == SoulStance.Escort,
            "removing skills preserves saved engagement and position choices");
        Require(restored.PendingLevels == hero.PendingLevels && loaded.LevelOffer(restored).Count == SoulCampaign.LevelChoices,
            "a partially removed level offer redraws three cards without spending the pending level");

        var flankSession = new SoulDungeonSession(village.Dungeon, rules, new[] { Load<SoulMercenaryData>("MercenaryRia"), Load<SoulMercenaryData>("MercenaryThor") }, 19);
        var flanker = flankSession.Mercenaries[0]; var foe = flankSession.Monsters[0];
        foe.CurrentTarget = flankSession.Mercenaries[1];
        flanker.SetStyle(SoulStyleAxis.Position, (int)SoulStance.Flank, rules);
        var flankBonus = typeof(SoulDungeonSession).GetMethod("FlankBonus", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require(Mathf.Approximately((float)flankBonus.Invoke(flankSession, new object[] { flanker, foe }), 1.25f), "flank bonus comes from the selected style without a learned movement skill");

        bool steady = SoulTemper.Steady;
        try
        {
            SoulTemper.Steady = false;
            var ria = Load<SoulMercenaryData>("MercenaryRia");
            var thor = Load<SoulMercenaryData>("MercenaryThor");
            ValidateTemper(Load<SoulDungeonData>("DungeonRuins"), rules, ria, thor);
        }
        finally { SoulTemper.Steady = steady; }
        Debug.Log("Style skill removal checks passed: assets, learning pools, legacy saves and combat style behavior.");
    }
}
