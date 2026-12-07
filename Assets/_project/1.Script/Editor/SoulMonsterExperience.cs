using System.Collections.Generic;
using UnityEditor;

// A kill's experience, kind by kind. User 2026-12-04: no longer one number for every monster (8 / elite 30 / boss 30)
// but by what it takes to bring one down: fodder below, the sturdy and the dangerous above. The common front line
// stays near 8, so a floor pays about what it did (SoulDungeonSession.FloorExperience still scales it by floor).
// A portal boss (MonsterChallenge…) pays what its dungeon self does.
public static class SoulMonsterExperience
{
    public static readonly Dictionary<string, int> ByFile = new Dictionary<string, int>
    {
        // 1 광산
        { "MonsterBoar", 7 }, { "MonsterSlug", 5 }, { "MonsterGoblinMiner", 6 }, { "MonsterGoblinWarrior", 9 },
        { "MonsterGoblinArcher", 7 }, { "MonsterGoblinShaman", 9 }, { "MonsterGoblinChief", 28 }, { "MonsterCrystalGolem", 28 },
        // 2 이끼 동굴
        { "MonsterFrogSpear", 8 }, { "MonsterFrogShooter", 7 }, { "MonsterBeastfolk", 9 }, { "MonsterMossTroll", 32 }, { "MonsterToadLord", 30 },
        // 3 무너진 갱도
        { "MonsterWolf", 7 }, { "MonsterOrcMiner", 8 }, { "MonsterOrcRaider", 9 }, { "MonsterDarkElf", 10 }, { "MonsterStone", 12 },
        { "MonsterOrcChief", 30 }, { "MonsterGuardian", 30 },
        // 4 지하 호수
        { "MonsterLizard", 8 }, { "MonsterFishSpear", 8 }, { "MonsterFrostSlime", 6 }, { "MonsterFishCaller", 9 },
        { "MonsterFishWarden", 28 }, { "MonsterLakeDrake", 32 },
        // 5 용암 지대
        { "MonsterFireLizard", 8 }, { "MonsterLavaBoar", 9 }, { "MonsterFireSlime", 6 }, { "MonsterFireCaller", 9 },
        { "MonsterLavaTroll", 32 }, { "MonsterFireDrake", 32 },
        // 6 뼈 무덤
        { "MonsterSkeleton", 7 }, { "MonsterSkeletonArcher", 7 }, { "MonsterSkeletonMage", 9 }, { "MonsterZombie", 8 },
        { "MonsterRotten", 7 }, { "MonsterPlagueSlime", 6 }, { "MonsterBoneKnight", 30 }, { "MonsterBoneKing", 34 },
        // 7 영혼 성소
        { "MonsterVampire", 9 }, { "MonsterVampireMage", 9 }, { "MonsterWerewolf", 10 }, { "MonsterSanctumGuard", 30 }, { "MonsterFallenDemigod", 34 },
        // 8 심연의 왕좌
        { "MonsterDemon", 9 }, { "MonsterDemonWarlock", 9 }, { "MonsterBloodSlime", 7 }, { "MonsterDemonGeneral", 32 }, { "MonsterAbyssLord", 36 },
        // 9 망자의 강
        { "MonsterWraith", 7 }, { "MonsterSoulHound", 9 }, { "MonsterAshSlime", 6 }, { "MonsterRiverFerryman", 8 }, { "MonsterOblivionPriest", 9 },
        { "MonsterSoulReaper", 32 }, { "MonsterDeadFerryman", 36 },
        // 10 어둠의 궁전
        { "MonsterShadow", 6 }, { "MonsterNightBeast", 10 }, { "MonsterVoidEye", 8 }, { "MonsterVoidSlime", 6 }, { "MonsterDarkKnight", 11 },
        { "MonsterDarkCaptain", 34 }, { "MonsterDarkKing", 40 },
    };

    // The content creator's last word on every monster's experience (after the deep floors and the portal copies).
    public static void Apply(string dataPath)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:SoulMonsterData", new[] { dataPath }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var monster = AssetDatabase.LoadAssetAtPath<SoulMercenaries.SoulMonsterData>(path);
            string file = System.IO.Path.GetFileNameWithoutExtension(path).Replace("MonsterChallenge", "Monster");
            if (monster == null || monster.Experience <= 0 || !ByFile.TryGetValue(file, out int experience) || monster.Experience == experience) continue;
            monster.Experience = experience;
            EditorUtility.SetDirty(monster);
        }
    }
}
