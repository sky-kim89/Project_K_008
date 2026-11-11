using System;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// Ephemeral fixtures: never saved to a monster asset or included in a player build.
sealed class SoulBossActionFixture : SoulBossActionData
{
    public sealed class Execution { public int Ticks, Pulses; public bool Finished, Interrupted; }
    public Execution Last;
    public bool DealDamage;
    public override void OnStart(SoulBossActionContext context) { Last = new Execution(); context.State = Last; }
    public override void OnTick(SoulBossActionContext context, float delta) { ((Execution)context.State).Ticks++; }
    public override bool ApplyPulse(SoulBossActionContext context, float progress)
    {
        ((Execution)context.State).Pulses++;
        if (DealDamage) context.Hit(context.Cast.Area.Target);
        return true;
    }
    public override void OnFinish(SoulBossActionContext context, bool interrupted)
    {
        var state = (Execution)context.State; state.Finished = true; state.Interrupted = interrupted;
    }
}

sealed class SoulBossEffectsFixture : SoulBossEffects
{
    public int Calls;
    public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
    { Calls++; return true; }
}

public static partial class SoulMercenariesContentCreator
{
    static float BossOpaqueArea(Sprite sprite)
    {
        var texture = new Texture2D(2, 2);
        try
        {
            texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
            var pixels = texture.GetPixels32();
            var rect = sprite.rect;
            int opaque = 0;
            for (int y = (int)rect.y; y < rect.yMax; y++)
                for (int x = (int)rect.x; x < rect.xMax; x++)
                    if (pixels[y * texture.width + x].a > 51) opaque++;
            return opaque / (sprite.pixelsPerUnit * sprite.pixelsPerUnit);
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    static void ValidateBossFramework(SoulMonsterData source)
    {
        var sheet = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>("Assets/_project/Editor/BossSprites/AbyssDragonWalk.asset");
        Require(sheet != null && !sheet.FitToCell && sheet.PixelScale > 0,
            "wide walk preserves authored body scale instead of shrinking each pose");
        Require(source.BossVisual.Run.All(s => s.rect.size == new Vector2(256, 160) && s.pixelsPerUnit == 32)
            && source.BossVisual.Run[0].texture.width == 1024 && source.BossVisual.Run[0].texture.height == 640,
            "wide walk has sixteen rectangular frames at the same PPU as idle");
        float idleArea = source.BossVisual.Idle.Average(BossOpaqueArea);
        var walkAreas = source.BossVisual.Run.Select(BossOpaqueArea).ToArray();
        Require(walkAreas.All(a => a / idleArea > .8f && a / idleArea < 1.25f),
            "walk preserves the visible body mass, not just the PPU or padded cell size");
        Debug.Log("DRAGON WALK/IDLE OPAQUE AREA RATIO: " + (walkAreas.Average() / idleArea).ToString("F3"));

        var monster = UnityEngine.Object.Instantiate(source);
        var visual = UnityEngine.Object.Instantiate(source.BossVisual);
        var skill = UnityEngine.Object.Instantiate(source.Telegraphs[0].Action.Skill);
        var area = UnityEngine.Object.Instantiate(source.Telegraphs[0]);
        var action = ScriptableObject.CreateInstance<SoulBossActionFixture>();
        var fallback = ScriptableObject.CreateInstance<SoulBossEffectsFixture>();
        var specific = ScriptableObject.CreateInstance<SoulBossEffectsFixture>();
        var host = new GameObject("IndependentBossFrameworkCheck");
        try
        {
            monster.Id = "framework_fixture"; monster.DisplayName = "독립 보스 검증";
            visual.Effects = fallback; visual.RepositionDistance = 0; monster.BossVisual = visual;
            skill.SoulId = "independent_pattern"; skill.SkillName = "독립 패턴"; skill.Knockback = 0;
            action.Skill = skill; action.Frames = visual.Attack; action.ActiveTime = .2f; action.Recovery = .1f;
            area.Id = "independent_pattern"; area.SkillName = skill.SkillName; area.Action = action;
            area.WindUp = .1f; area.Shape = SoulAreaShape.Circle; area.Anchor = SoulAreaAnchor.Target; area.Size = 2;
            monster.Telegraphs = new[] { area }; monster.EnrageTelegraphs = Array.Empty<SoulTelegraphData>();
            var fight = DragonArena(monster); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
            Require(fight.PlayPracticePattern(area, hero), "a non-dragon pattern starts through the common executor");
            var first = action.Last;
            float hp = hero.Hp;
            for (int i = 0; i < 10; i++) DragonCall(fight, "TickBossActions", .05f);
            Require(first.Ticks > 0 && first.Pulses == 1 && first.Finished && !first.Interrupted && boss.BossCast == null,
                "custom start/tick/pulse/finish lifecycle runs once");
            Require(hero.Hp == hp && fight.Shared.BossWarnings.Count == 0,
                "replacing a pulse suppresses the default hit and cleans up warnings");
            action.DealDamage = true;
            Require(fight.PlayPracticePattern(area, hero), "the same custom asset can cast again");
            var second = action.Last;
            Require(second != first, "mutable state belongs to each cast, not the shared action asset");
            for (int i = 0; i < 10; i++) DragonCall(fight, "TickBossActions", .05f);
            Require(hero.Hp < hp && second.Pulses == 1, "custom context hits use the existing skill damage pipeline");

            Require(fight.PlayPracticePattern(area, hero), "custom action starts before interruption");
            var canceled = action.Last; var heldCast = boss.BossCast; float heldAt = heldCast.Elapsed;
            boss.DownTime = 1; DragonCall(fight, "TickBossActions", .05f); boss.DownTime = 0;
            Require(boss.BossCast == heldCast && heldCast.Elapsed == heldAt && !canceled.Finished, "control holds the custom action instead of ending it");
            DragonCall(fight, "FinishBossAction", boss, true);
            Require(canceled.Finished && canceled.Interrupted && canceled.Pulses == 0 && fight.Shared.BossWarnings.Count == 0,
                "interruption reaches custom cleanup without leaving damage or warnings");

            var view = SoulUnitView.Create(boss, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            var evt = new SoulCombatEvent { Actor = boss, Skill = skill, Phase = SoulFxPhase.Land, BossAction = action };
            SoulSkillFx.Play(host.transform, evt, view, null);
            Require(fallback.Calls == 1, "a boss visual supplies its own effects without special skill IDs");
            action.Effects = specific;
            SoulSkillFx.Play(host.transform, evt, view, null);
            Require(specific.Calls == 1 && fallback.Calls == 1, "an action can override the visual effects profile");

            // Landing timing and footprint are authored values, not dragon constants.
            action.Airborne = true; action.ActiveTime = .4f; action.Recovery = 1;
            action.LandingAt = .5f; action.InvulnerableFrom = .2f; action.LandingRadius = 2.25f;
            action.LandingPower = .5f; action.LandingKnockback = .75f;
            action.TakeoffFrames = visual.Ready.Take(2).ToArray();
            action.FlightFrames = visual.Run.Take(2).ToArray();
            action.LandingFrames = visual.Idle.Take(2).ToArray();
            Require(fight.PlayPracticePattern(area, hero), "a different boss can use the common aerial sequence");
            var cast = boss.BossCast;
            cast.Context.MoveTo(boss.Position + Vector2.up);
            Require(boss.Position != cast.Start && fight.Map.Clear(boss.Position, boss.Stats.Radius),
                "custom movement respects the common wall-aware movement helper");
            for (int i = 0; i < 12; i++) DragonCall(fight, "TickBossActions", .05f);
            Require(boss.Invulnerable && cast.Landing != null && cast.Landing.Size == 2.25f
                && cast.Landing.Hit.Knockback == .75f, "airborne immunity and landing footprint follow action data");
            for (int i = 0; i < 10; i++) DragonCall(fight, "TickBossActions", .05f);
            Require(cast.Landed && !boss.Invulnerable && boss.Position == cast.Landing.Origin,
                "custom landing timing restores the body at its marked location");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            foreach (var asset in new UnityEngine.Object[] { monster, visual, skill, area, action, fallback, specific })
                UnityEngine.Object.DestroyImmediate(asset);
        }
        Directory.CreateDirectory("Docs/Art/AbyssDragon");
        File.WriteAllText("Docs/Art/AbyssDragon/FrameworkValidation.txt",
            "PASSED\nRectangular fixed-scale walk / consistent visible body mass / independent boss identity / custom pattern lifecycle and per-cast state / replacement pulse / existing damage pipeline / interruption cleanup / visual and action effect profiles / wall-aware movement / configurable aerial immunity, footprint and landing timing.\n"
            + "Walk/idle visible area ratio: " + (walkAreas.Average() / idleArea).ToString("F3") + "\n");
        Debug.Log("BOSS FRAMEWORK CHECKS PASSED: independent identity, action hooks, state isolation, hit pipeline, cancellation, effects, movement and configurable flight.");
    }
}
