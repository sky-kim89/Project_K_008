using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    [MenuItem(ProjectKMenu.SoulDev + "층별 보스 영혼석 아이콘 갱신")]
    public static void ApplyBossSoulPortraits()
    {
        BakeMonsterPortraits(AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath));
        AssetDatabase.SaveAssets();
        Debug.Log("BOSS SOUL PORTRAITS UPDATED: eight remade floor bosses and their portal counterparts.");
    }

    static void SyncBossSouls()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var statue = AssetDatabase.LoadAssetAtPath<SoulMonsterData>(DataPath + "/MonsterStone.asset");
        var guardianSoul = AssetDatabase.LoadAssetAtPath<SoulData>(DataPath + "/SoulStone.asset");
        var statueSoul = AssetDatabase.LoadAssetAtPath<SoulData>(DataPath + "/SoulStatue.asset");
        if (statueSoul == null)
            statueSoul = Asset("SoulStatue", (SoulData item) => {
                EditorUtility.CopySerialized(guardianSoul, item);
                item.name = "SoulStatue"; item.Id = "statue";
            });
        statueSoul.Source = statue; statueSoul.OriginMonster = statue.Name;
        statue.DroppedSoul = statueSoul;
        EditorUtility.SetDirty(statueSoul); EditorUtility.SetDirty(statue);
        for (int floor = 1; floor <= dungeon.Floors.Length; floor++)
        {
            var boss = dungeon.Roster(floor).Boss;
            // Keep the guardian's saved soul ID so previously collected souls receive the new boss icon too.
            if (floor == 3)
                boss.DroppedSoul = guardianSoul;
            boss.DroppedSoul.Source = boss;
            boss.DroppedSoul.OriginMonster = boss.Name;
            EditorUtility.SetDirty(boss.DroppedSoul);
            EditorUtility.SetDirty(boss);
            var portal = floor <= dungeon.ChallengeBosses.Length ? dungeon.ChallengeBoss(floor) : null; // 9–10: the portal ends at floor 8
            if (portal != null)
            {
                portal.DroppedSoul = boss.DroppedSoul;
                EditorUtility.SetDirty(portal);
            }
        }
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(DataPath + "/Village.asset");
        if (village != null)
        {
            village.AllSouls = village.AllSouls.Concat(dungeon.Floors.Select(f => f.Boss.DroppedSoul)).Append(statueSoul).Distinct().ToArray();
            EditorUtility.SetDirty(village);
        }
    }
}
