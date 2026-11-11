using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;

public static partial class SoulMercenariesContentCreator
{
    // The skills and passives the bulk content left without a word: what each is, short (the numbers are in the
    // tooltip's lines). Applied with the skill catalog, so a content rebuild keeps them.
    static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>
    {
        // ── active skills ──
        { "SkillAlertShot", "적을 처음 발견하면 먼저 화살을 날려 기선을 잡습니다." },
        { "SkillCurseWeakness", "힘을 빼앗는 저주로 대상 주변의 적을 약하게 만듭니다." },
        { "SkillFireEnchant", "주변 동료의 무기에 불을 둘러 공격력을 높이고 화상을 싣습니다." },
        { "SkillFrostShard", "서리 파편을 터뜨려 대상 주변의 적에게 냉기 피해를 주고 얼어붙게 합니다." },
        { "SkillGroundSlam", "대상 곁으로 뛰어올라 땅을 내리찍어 주변 적을 밀쳐 냅니다. 몸이 무거울수록 강합니다." },
        { "SkillHaste", "주변 동료의 행동과 걸음을 빠르게 합니다." },
        { "SkillHealingLight", "가장 다친 동료를 치유하고, 확률로 부상 하나를 아물게 합니다." },
        { "SkillHolyTouch", "가장 다친 동료를 어루만져 HP를 회복시킵니다." },
        { "SkillLeapShockwave", "대상 곁으로 도약해 착지 충격파로 주변 적을 밀쳐 냅니다. 몸이 무거워야 충격파가 일어납니다." },
        { "SkillManaBolt", "마력탄을 쏘아 대상 주변에 비전 피해를 줍니다." },
        { "SkillRageCharge", "분노에 차 적에게 돌진해 들이받고 멀리 밀쳐 냅니다." },
        { "SkillResurrection", "쓰러진 동료를 되살립니다." },
        { "SkillSlow", "대상 주변의 적을 느리게 만듭니다." },
        { "SkillTaunt", "적을 처음 만나면 시선을 끌어모으고 잠시 방어력을 높입니다." },
        // ── passives ──
        { "PassiveAbyss", "약해진 적을 몰아치고, 때린 만큼 생명을 빨아들입니다." },
        { "PassiveAdaptability", "무엇이든 금세 익혀 동작에 드는 힘이 적습니다." },
        { "PassiveAdrenaline", "위기에 몰릴수록 몸이 가벼워집니다." },
        { "PassiveBattleBreath", "적을 쓰러뜨릴 때마다 숨을 골라 스태미나를 되찾습니다." },
        { "PassiveBloodThirst", "준 피해의 일부를 생명으로 빨아들입니다." },
        { "PassiveCartography", "층의 출구와 수호자, 보물 상자를 지도에 표시합니다." },
        { "PassiveCrystalHide", "결정으로 굳은 가죽 덕분에 잘 밀리지 않고 석화에 강합니다." },
        { "PassiveDeathLord", "쓰러질 피해를 한 번 버티고, 공포와 부상에 강합니다." },
        { "PassiveDevour", "적을 쓰러뜨리면 그 살점으로 HP를 회복합니다." },
        { "PassiveEffortless", "가끔 스태미나를 쓰지 않고 동작을 해냅니다." },
        { "PassiveEndurance", "쉽게 지치지 않는 단단한 체력입니다." },
        { "PassiveExecution", "쓰러져 가는 적과 강한 적에게 더 큰 피해를 줍니다." },
        { "PassiveFamiliarWeapon", "같은 공격을 되풀이할수록 손에 익어 덜 지칩니다." },
        { "PassiveFireBody", "몸에 불길이 깃들어 공격에 열기가 실리고 화상에 강합니다." },
        { "PassiveFrenzy", "광기에 사로잡혀 연달아 몰아치고, 다칠수록 덜 지칩니다." },
        { "PassiveFrogLegs", "탄력 있는 다리로 잘 피하고, 지쳐도 걸음이 덜 느려집니다." },
        { "PassiveFrostBody", "몸에 냉기가 깃들어 공격에 냉기가 실리고 냉기에 강합니다." },
        { "PassiveHunterInstinct", "다친 사냥감을 끝까지 몰아붙입니다." },
        { "PassiveMagmaScale", "달아오른 비늘이 때린 적에게 피해를 되돌려주고, 화상에 강합니다." },
        { "PassiveOreSense", "숨은 보물을 찾아내고 금화를 더 챙깁니다." },
        { "PassivePathfinderEye", "벽 너머까지 넓게 살펴 길을 찾습니다." },
        { "PassivePlague", "공격할 때 독기를 퍼뜨립니다." },
        { "PassivePreciseSenses", "예리한 감각으로 좀처럼 빗나가지 않습니다." },
        { "PassiveRotFlesh", "썩은 살은 쉽게 다치지도, 중독되지도 않습니다." },
        { "PassiveScales", "미끄러운 비늘로 공격을 흘려냅니다." },
        { "PassiveScent", "냄새로 숨은 문과 전리품을 찾아냅니다." },
        { "PassiveSecretPaths", "숨겨진 문을 찾아냅니다." },
        { "PassiveSoulHarvest", "쓰러진 적의 영혼을 더 잘 거둡니다." },
        { "PassiveStoneSkin", "돌처럼 단단한 피부입니다." },
        { "PassiveSwampBlood", "늪의 독이 피에 섞여 공격에 독이 묻고 중독에 강합니다." },
        { "PassiveTideGuard", "물결의 가호가 불·냉기·번개를 막아 줍니다." },
        { "PassiveTireless", "지쳐도 걸음이 덜 느려집니다." },
        { "PassiveTracking", "같은 대상을 세 번 맞힐 때마다 약점을 찔러 추가 피해를 줍니다." },
        { "PassiveTrollBlood", "질긴 트롤의 피 덕분에 잘 밀리지도, 다치지도 않습니다." },
        { "PassiveUndying", "쓰러질 일격을 한 번 버티고, 공포에 강합니다." },
        { "PassiveVenomBody", "독에 익숙한 몸이라 상처가 저절로 아뭅니다." },
        { "PassiveVitalSpot", "급소를 찔러 방어를 꿰뚫습니다." },
        { "PassiveWarBreath", "적을 쓰러뜨리면 숨이 트여 스태미나를 되찾습니다." },
    };

    static void ApplyDescriptions()
    {
        foreach (var entry in Descriptions)
        {
            string path = DataPath + "/" + entry.Key + ".asset";
            var active = AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>(path);
            if (active != null) { active.Description = entry.Value; EditorUtility.SetDirty(active); continue; }
            var passive = AssetDatabase.LoadAssetAtPath<SoulPassiveSkillData>(path);
            if (passive != null) { passive.Description = entry.Value; EditorUtility.SetDirty(passive); }
        }
    }
}
