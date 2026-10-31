using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    [MenuItem("Tools/Project K/영혼 용병단/스킬 캐릭터 트윈 적용")]
    public static void ApplyCastTweens()
    {
        int added = 0;
        foreach (var skill in All<SoulActiveSkillData>())
        {
            var data = skill.CastTween ?? (skill.CastTween = new SoulCastTween());
            if (data.Style != SoulTweenStyle.Auto || SoulCastTween.ValidKeys(data.Keys)) continue;
            data.Style = SoulCastTween.For(skill);
            data.Strength = skill.Basic ? .3f : Mathf.Clamp(.85f + skill.Grade * .06f, .85f, 1.2f);
            if (skill.name.StartsWith("SkillIssen")) { data.Strength = 1.7f; data.Duration = .5f; }
            else if (skill.name.StartsWith("SkillHeavenBlade")) { data.Strength = 1.65f; data.Duration = .6f; }
            else if (skill.name.StartsWith("SkillGroundSlam")) { data.Strength = 1.45f; data.Duration = .58f; }
            else if (skill.LeapToTarget) { data.Strength = 1.6f; data.Duration = .72f; }
            else if (skill.name == "SkillRecoilShot") { data.Strength = 1.35f; data.Duration = .48f; }
            else if (skill.name.StartsWith("SkillMeteor") || skill.name.StartsWith("SkillMiracle")) { data.Strength = 1.45f; data.Duration = .65f; }
            else if (skill.name.StartsWith("SkillAimedShot") || skill.name == "SkillBlazingArrow") data.Duration = .6f;
            EditorUtility.SetDirty(skill); added++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Cast tweens configured: {added} skills updated; Auto remains available for future skills.");
    }

    [MenuItem("Tools/Project K/영혼 용병단/스킬 캐릭터 트윈 검증")]
    public static void ValidateCastTweens()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        int count = 0;
        var player = new SoulCastTweenPlayer();
        foreach (var skill in All<SoulActiveSkillData>())
        {
            Require(skill.CastTween != null, skill.name + " has tween data");
            if (skill.CastTween.Style == SoulTweenStyle.None) continue;
            Require(SoulCastTween.ValidKeys(skill.CastTween.ResolvedKeys(skill)), skill.name + " has a valid timeline");
            player.Begin(skill.CastTween, skill, Vector2.left, 1);
            for (int i = 0; i < 100; i++)
            {
                player.Tick(.02f);
                Require(player.Pose.Scale.x > 0 && player.Pose.Scale.y > 0, skill.name + " keeps a positive scale");
            }
            Require(!player.Active && player.Pose.Offset == Vector2.zero && player.Pose.Height == 0 && player.Pose.Scale == Vector2.one, skill.name + " returns exactly to neutral");
            count++;
        }
        var leap = Load<SoulActiveSkillData>("SkillLeapShockwave");
        var issen = Load<SoulActiveSkillData>("SkillIssen");
        player.Begin(leap.CastTween, leap, Vector2.right, 1);
        float high = 0;
        for (int i = 0; i < 80; i++) { player.Tick(.01f); high = Mathf.Max(high, player.Pose.Height); }
        Require(high > 1, "leap shockwave has a substantial visual jump");
        player.Begin(issen.CastTween, issen, Vector2.right, 1);
        float forward = 0;
        for (int i = 0; i < 80; i++) { player.Tick(.01f); forward = Mathf.Max(forward, player.Pose.Offset.x); }
        Require(forward > .6f, "issen has a substantial forward flourish");
        player.Begin(issen.CastTween, issen, Vector2.left, 1, true, .2f);
        player.Tick(2);
        Require(player.Waiting && player.Active && player.Facing == -1, "windup holds its prepared pose and mirrors left");
        var held = player.Pose;
        player.Tick(0);
        Require(player.Pose.Offset == held.Offset && player.Pose.Angle == held.Angle, "paused time does not advance the motion");
        player.ReleaseNow(); player.Tick(2);
        Require(!player.Active && player.Pose.Angle == 0, "release finishes and resets");
        var future = ScriptableObject.CreateInstance<SoulActiveSkillData>();
        future.Animation = SoulSkillAnim.Shot;
        Require(future.CastTween.Style == SoulTweenStyle.Auto && SoulCastTween.ValidKeys(future.CastTween.ResolvedKeys(future)), "a newly authored skill has an automatic tween without a rebuild");
        future.CastTween.Style = SoulTweenStyle.None;
        player.Begin(future.CastTween, future, Vector2.right, 1);
        Require(!player.Active, "None explicitly disables the tween");
        UnityEngine.Object.DestroyImmediate(future);
        var authored = issen.CastTween;
        Asset(issen.name, (SoulActiveSkillData s) => s.CastTween = new SoulCastTween());
        Require(ReferenceEquals(issen.CastTween, authored), "content factories preserve a skill's authored tween");

        var rules = Load<SoulStatRules>("StatRules");
        var hero = SoulDungeonSession.RecruitOne(Load<SoulMercenaryData>("MercenaryRia"), rules, "tween_view_check");
        var host = new GameObject("TweenViewCheck");
        try
        {
            var view = SoulUnitView.Create(hero, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            var root = view.transform.Find("CastTween");
            Vector2 position = hero.Position; float hp = hero.Hp;
            view.BeginCastTween(leap, null, null);
            for (int i = 0; i < 100 && root.localPosition.y <= 1; i++) view.TickCastTween(.01f);
            Require(root.localPosition.y > 1 && hero.Position == position && hero.Hp == hp, "view motion lifts the character without moving its combat position or changing HP");
            var pose = root.localPosition;
            view.ApplyLook(true);
            Require(root.localPosition == pose, "body appearance and facing do not overwrite the tween parent");
            view.PlayHit();
            Require(root.localPosition == Vector3.zero && root.localScale == Vector3.one && root.localRotation == Quaternion.identity, "taking a hit cancels and restores the tween");
            view.BeginCastTween(issen, null, null, .2f); view.TickCastTween(.1f);
            view.BeginCastTween(issen, null, null); // duplicate cast-start feed
            Require(view.ReleaseCastTween(issen), "one release completes a prepared cast without a duplicate restart");
            view.SetHidden(true);
            Require(root.localPosition == Vector3.zero && !view.ReleaseCastTween(issen), "fog visibility cancels the pending tween");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
        Debug.Log($"Cast tween checks passed: {count} skills, auto defaults, windup/release, mirroring, reset, interruption and real view composition.");
    }
}
