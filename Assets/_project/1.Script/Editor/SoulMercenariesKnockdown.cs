using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    // 넘어뜨리기: the blows and shockwaves heavy enough to put a body on the ground — chance and seconds. Only what would
    // look real: a slam, a quake, a charge, a falling rock or wave; never a cut, a shot or a spell of light.
    // An upgraded (Plus) and refined copy of a skill takes the same.
    static readonly (string file, float chance, float seconds)[] KnockdownBlows =
    {
        // mercenaries
        ("SkillGroundSlam", .4f, 1.6f),      // 대지 강타
        ("SkillLeapShockwave", .4f, 1.6f),   // 도약 충격파
        ("SkillRageCharge", .3f, 1.4f),      // 분노의 돌격
        ("SkillGlacialCrush", .3f, 1.6f),    // 빙하 붕괴
        ("SkillMeteor", .35f, 1.8f),         // 운석
        // absorbed souls
        ("SoulSkillDiveBomb", .3f, 1.6f),    // 비상 강하
        ("SoulSkillTidal", .3f, 1.6f),       // 해일
        ("SoulSkillDynamite", .35f, 1.6f),   // 폭약 설치
        // 8층 심연의 고룡
        ("BossSkillDragon_hammer", .35f, 1.6f), // 꼬리 내려찍기
        ("BossSkillDragon_charge", .4f, 1.6f),  // 뿔 돌진
        ("BossSkillDragon_leap", .4f, 1.8f),    // 비상 강하
        // bosses and elites still on the old patterns
        ("TelegraphBossSlam", .35f, 1.6f), ("TelegraphF3Slam", .35f, 1.6f),       // 대지 강타
        ("TelegraphChallengeQuake", .4f, 1.6f),                                   // 대지진
        ("TelegraphF5Charge", .35f, 1.6f), ("TelegraphP5Charge", .35f, 1.6f),     // 화염·화산 돌진
        ("TelegraphP5Rampage", .4f, 1.6f),                                        // 광란의 돌진
        ("TelegraphF8Descent", .35f, 1.6f),                                       // 심연 강림
        ("TelegraphP2Crush", .3f, 1.4f),                                          // 압착
        ("TelegraphE3Headbutt", .3f, 1.4f), ("TelegraphE5LavaFist", .3f, 1.4f),   // 돌진 박치기, 용암 주먹
    };

    [MenuItem(ProjectKMenu.SoulDev + "넘어뜨리기 스킬 적용")]
    public static void KnockdownSkills()
    {
        int set = 0;
        foreach (var (file, chance, seconds) in KnockdownBlows)
            foreach (string copy in new[] { "" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DataPath + "/" + file + copy + ".asset");
                if (asset == null)
                {
                    if (copy == "") throw new System.InvalidOperationException("넘어뜨리기 대상이 없습니다: " + file);
                    continue;
                }
                if (asset is SoulActiveSkillData skill) { skill.KnockDown = chance; skill.KnockDownTime = seconds; }
                else if (asset is SoulTelegraphData pattern) { pattern.KnockDown = chance; pattern.KnockDownTime = seconds; }
                else throw new System.InvalidOperationException(file + " is neither a skill nor a pattern.");
                EditorUtility.SetDirty(asset); set++;
            }
        AssetDatabase.SaveAssets();
        Debug.Log("KNOCKDOWN SKILLS APPLIED: " + set);
    }

    [MenuItem(ProjectKMenu.SoulDev + "넘어뜨리기 검증")]
    public static void ValidateKnockdown()
    {
        var rules = AssetDatabase.LoadAssetAtPath<SoulStatRules>(DataPath + "/StatRules.asset");
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var party = SoulDungeonSession.Recruit(new[] {
            AssetDatabase.LoadAssetAtPath<SoulMercenaryData>(DataPath + "/MercenaryRia.asset"),
            AssetDatabase.LoadAssetAtPath<SoulMercenaryData>(DataPath + "/MercenaryThor.asset") }, rules);
        var ria = party[0]; var thor = party[1];
        var boss = new SoulMonster(dungeon.Roster(8).Boss, Vector2.zero, rules, "knockdown-check");
        var random = new System.Random(3);
        Require(!SoulCombat.Unshaken(ria) && SoulCombat.Unshaken(thor) && SoulCombat.Unshaken(boss),
            "a human can fall; a dwarf (강인한 육체) and a boss cannot");
        var blow = new SoulHit { School = SoulDamageSchool.Physical, Kind = SoulDamageKind.Impact, Raw = 1, KnockDown = 1, KnockDownTime = 1.5f };
        ria.Hp = thor.Hp = 100000;
        var result = SoulCombat.Resolve(boss, ria, blow, random);
        for (int tries = 0; tries < 30 && !result.KnockedDown; tries++) result = SoulCombat.Resolve(boss, ria, blow, random); // 다운 저항 may save a few
        float steady = SoulCombat.DownResist(ria);
        Require(result.KnockedDown && ria.Disabled && ria.DownTime <= 1.5f * (1 - steady * .5f) + .001f,
            "a heavy blow puts a human on the ground for its time, shortened by 다운 저항");
        SoulCombat.Resolve(boss, thor, blow, random);
        Require(thor.DownTime <= 0, "a dwarf keeps its feet");
        bool fell = SoulCombat.KnockDown(boss, 1, 2, random);
        Require(!fell && boss.DownTime <= 0, "a boss never falls");
        foreach (var (file, chance, _) in KnockdownBlows)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DataPath + "/" + file + ".asset");
            float set = asset is SoulActiveSkillData skill ? skill.KnockDown : asset is SoulTelegraphData pattern ? pattern.KnockDown : -1;
            Require(Mathf.Approximately(set, chance), "넘어뜨리기 applied to " + file);
        }
        Debug.Log("KNOCKDOWN CHECKS PASSED");
    }
}
