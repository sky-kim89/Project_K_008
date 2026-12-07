using System;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// The boss portal's floors 1–5 fight the remade floor guardians, full grown: the same drawing a size up (the dungeon's
// is the ×0.85 one, as on floors 6–8), every pattern from the start, and 광폭화 adds attack. Each portal boss keeps its
// own asset (ID, GUID, soul, unique prize) — only its look, name and patterns follow the floor's guardian. It reads the
// guardian as installed, so Inspector tuning of the dungeon boss carries over.
public static partial class SoulMercenariesContentCreator
{
    static readonly string[] PortalBossNames = { "결정 거상", "독늪의 제왕", "유적의 파수왕", "심호의 주인", "대화구의 아귀" };
    const float PortalBossScale = 1 / .85f, PortalBossEnrageAttack = .1f;

    [MenuItem(ProjectKMenu.SoulDev + "보스 포탈 1~5층 새 보스 적용")]
    public static void ApplyPortalBosses()
    {
        for (int floor = 1; floor <= PortalBossNames.Length; floor++) AwakenPortalBoss(floor, false);
        AssetDatabase.SaveAssets();
        Debug.Log("PORTAL BOSSES APPLIED: floors 1–5 fight the remade guardians, full size, every pattern.");
    }

    static void AwakenPortalBoss(int floor, bool save = true)
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var source = dungeon.Roster(floor).Boss;
        var target = dungeon.ChallengeBoss(floor);
        if (source == null || target == null || source.BossVisual == null) return;
        var small = source.BossVisual;
        string file = small.name + "Great";
        var look = Asset(file, (SoulBossVisualData v) => {
            EditorUtility.CopySerialized(small, v); v.name = file;
            v.SharedArtwork = small; v.ArtFrames = Array.Empty<SoulBossArtFrame>();
            v.WorldWidth *= PortalBossScale; v.CollisionRadius *= PortalBossScale; v.Mouth *= PortalBossScale;
            v.ShadowSize *= PortalBossScale; v.WalkPushRadius *= PortalBossScale;
        });
        target.BossVisual = look; target.DisplayName = PortalBossNames[floor - 1];
        target.UseMonsterSprite = true; target.Tint = Color.white;
        target.Patterns = source.Patterns.ToArray(); target.ActiveSkills = Array.Empty<SoulActiveSkillData>();
        // patterns the guardian keeps for 광폭화 come from the start here
        target.Telegraphs = source.Telegraphs.Concat(source.EnrageTelegraphs.Except(source.Telegraphs)).ToArray();
        target.EnrageTelegraphs = source.EnrageTelegraphs.ToArray();
        target.EnrageBuff = new[] { Bonus(StatType.Attack, PortalBossEnrageAttack) };
        target.Portrait = look.Idle.Length > 0 ? look.Artwork(look.Idle[0]) : source.Portrait;
        EditorUtility.SetDirty(target);
        if (save) AssetDatabase.SaveAssets();
    }

    static void RequirePortalBoss(SoulDungeonData dungeon, int floor)
    {
        var source = dungeon.Roster(floor).Boss; var portal = dungeon.ChallengeBoss(floor);
        Require(portal != null && portal != source && portal.Id == source.Id + "_challenge" && portal.Guardian, "portal boss keeps its own asset and ID");
        Require(portal.BossVisual != source.BossVisual && portal.BossVisual.Idle.SequenceEqual(source.BossVisual.Idle)
            && Mathf.Approximately(portal.BossVisual.WorldWidth, source.BossVisual.WorldWidth * PortalBossScale), "portal boss is the same drawing, full grown");
        Require(source.Telegraphs.Concat(source.EnrageTelegraphs).All(portal.Telegraphs.Contains)
            && portal.EnrageTelegraphs.SequenceEqual(source.EnrageTelegraphs) && portal.DisplayName == PortalBossNames[floor - 1],
            "portal boss carries every pattern from the start");
    }
}
