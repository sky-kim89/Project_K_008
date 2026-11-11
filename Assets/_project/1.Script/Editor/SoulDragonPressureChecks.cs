using System;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static void ValidateDragonPressure(SoulMonsterData source, SoulTelegraphData[] actions)
    {
        Require(source.BossVisual.WorldWidth == 12 && source.BossVisual.RepositionSpeed == 9.5f,
            "larger body and faster locomotion are applied to the actual boss data");
        var meteor = actions.Single(a => a.Id == "dragon_meteors");
        var rain = DragonArena(source); var dragon = rain.Monsters[0]; var hero = rain.Mercenaries[0];
        DragonCall(rain, "StartBossAction", dragon, hero, meteor, 0);
        var cast = dragon.BossCast;
        Require(cast.Areas.Count == 4 && cast.Areas.All(a => a.Size == 3.4f), "meteor has four large warnings per wave");
        int total = 0;
        for (int wave = 1; wave <= 3; wave++)
        {
            rain.CombatEvents.Clear();
            Vector2 previousAim = cast.Areas[0].Origin;
            if (wave > 1) hero.Position += Vector2.up;
            while (cast.Pulses < wave) DragonCall(rain, "TickBossActions", .02f);
            int impacts = rain.CombatEvents.Count(e => e.Kind == SoulEventKind.SkillFx && e.Phase == SoulFxPhase.Land && e.Skill == meteor.Action.Skill);
            Require(impacts == 4, "meteor wave " + wave + " executes exactly four impacts");
            if (wave < 3) Require(cast.Areas[0].Origin != previousAim || wave == 1, "next meteor wave chooses a new formation");
            total += impacts;
        }
        DragonCall(rain, "TickBossActions", meteor.Action.ActiveTime + meteor.Action.Recovery);
        Require(cast.Pulses == 3 && total == 12 && cast.CuedWaves == 3, "meteor ends after three waves and twelve actual impacts");

        var pools = actions.Single(a => a.Id == "dragon_pools");
        var lava = DragonArena(source); dragon = lava.Monsters[0]; hero = lava.Mercenaries[0];
        DragonCall(lava, "StartBossAction", dragon, hero, pools, 0);
        DragonCall(lava, "TickBossActions", pools.WindUp + .01f);
        Require(lava.FieldCount == 3 && lava.Fields.All(f => f.Remaining == 18 && f.Radius == 4.5f && f.Warning != null),
            "three independent eighteen-second lava pools use the full collision radius");
        var places = lava.Fields.Select(f => f.Position).ToArray();
        DragonCall(lava, "TickBossActions", pools.Action.ActiveTime + pools.Action.Recovery);
        Require(dragon.BossCast == null, "lava releases the boss instead of channeling for its duration");
        Vector2 before = dragon.Position;
        for (int i = 0; i < 12; i++) lava.TickPracticePattern(.05f);
        Require(Vector2.Distance(before, dragon.Position) > 3 && lava.FieldCount == 3 && lava.Fields.Select(f => f.Position).SequenceEqual(places),
            "boss walks while lava stays at its original three positions");
        Require((bool)DragonCall(lava, "StartBossAction", dragon, hero, actions.Single(a => a.Id == "dragon_breath"), 1),
            "boss can start another attack while lava is still active");
        hero.Position = lava.Fields[0].Position;
        float hp = hero.Hp;
        for (int i = 0; i < 30; i++) DragonCall(lava, "TickFields", .05f);
        Require(hero.Hp < hp && lava.FieldCount == 3 && lava.Fields.All(f => f.Remaining > 15), "lasting lava deals real damage during the next attack");
        Require((bool)DragonCall(lava, "Danger", hero, hero.Position, hero.Stats.Radius, 0f, 0f), "AI still reads persistent lava as danger");
        DragonCall(lava, "TickFields", 20f);
        Require(lava.FieldCount == 0, "lava fields expire without leaving invisible damage");

        var charge = actions.Single(a => a.Id == "dragon_charge");
        var rush = DragonArena(source); dragon = rush.Monsters[0]; hero = rush.Mercenaries[0];
        DragonCall(rush, "StartBossAction", dragon, hero, charge, 0); cast = dragon.BossCast;
        Require(charge.Width == 5 && charge.Action.Travel == 16 && charge.Action.ActiveTime == .38f,
            "charge width, distance and actual travel time are buffed");
        Require(Vector2.Distance(cast.Start, cast.Destination) > 15.9f && cast.Area.Size > 20,
            "charge warning covers its complete swept contact path");
        Vector2 outside = cast.Start + Vector2.up * (charge.Width / 2 + hero.Stats.Radius + .1f);
        Require(!cast.Area.Contains(outside, hero.Stats.Radius), "charge does not hit outside the warned lateral boundary");
        DragonCall(rush, "TickBossActions", charge.WindUp + charge.Action.ActiveTime);
        Require(dragon.Position == cast.Destination && cast.HitTargets.Contains(hero), "fast charge reaches the destination without tunneling through a hero");

        var walk = DragonArena(source); dragon = walk.Monsters[0]; hero = walk.Mercenaries[0];
        hero.StatusImmunity.Remove(SoulStatus.Stun);
        before = dragon.Position; dragon.Position += Vector2.right * .3f; hero.Position = dragon.Position + Vector2.right;
        Vector2 heroBefore = hero.Position;
        DragonCall(walk, "PushBossWalk", dragon, before);
        Require(Vector2.Distance(heroBefore, hero.Position) > 2 && hero.Has(SoulStatus.Stun), "walking pushes nearby heroes and briefly staggers them");
        hero.Position = dragon.Position + Vector2.right;
        heroBefore = hero.Position;
        DragonCall(walk, "PushBossWalk", dragon, before);
        Require(hero.Position == heroBefore, "walking contact cannot stun-lock the same hero every simulation tick");
        var host = new GameObject("BossWalkCheck");
        try
        {
            var view = SoulUnitView.Create(dragon, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            dragon.BossMoveRemaining = 1;
            for (int i = 0; i < 8; i++)
            {
                DragonCall(view, "DrawBoss", i % 2 == 0);
                Require(source.BossVisual.Run.Contains(view.BodySprite), "walk animation stays in its run cycle between movement ticks");
            }
            Require(view.BodyRenderer.bounds.size.x >= 11.9f, "rendered body receives the enlarged scale");
            var root = view.transform.Find("CastTween");
            Require(source.BossVisual.Run.Length == 16 && source.BossVisual.Run.Distinct().Count() == 16
                && source.BossVisual.Run.All(f => AssetDatabase.GetAssetPath(f).EndsWith("/WalkWide.png")),
                "walk uses sixteen newly drawn frames from its own atlas");
            float priorSpeed = SoulExpeditionRunner.GameSpeed;
            try
            {
                SoulExpeditionRunner.GameSpeed = 0;
                for (int i = 0; i < 16; i++)
                {
                    typeof(SoulUnitView).GetField("bossClock", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(view, (i + .01f) / source.BossVisual.Fps);
                    DragonCall(view, "DrawBoss", true);
                    Require(view.BodySprite == source.BossVisual.Run[i], "walk plays each authored frame in order: " + i);
                    Require(root.localPosition == Vector3.zero && root.localScale == Vector3.one && root.localRotation == Quaternion.identity,
                        "weight transfer comes from the drawings without whole-body hopping or stretching");
                }
            }
            finally { SoulExpeditionRunner.GameSpeed = priorSpeed; }
            Require(walk.PlayPracticePattern(actions.Single(a => a.Id == "dragon_bite"), hero), "attack can begin after walking");
            DragonCall(view, "DrawBoss", false);
            Require(root.localPosition == Vector3.zero && root.localScale == Vector3.one && root.localRotation == Quaternion.identity,
                "attack transition keeps the visual root neutral");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
        Directory.CreateDirectory("Docs/Art/AbyssDragon");
        File.WriteAllText("Docs/Art/AbyssDragon/PressureValidation.txt",
            "PASSED\nWidth 12 / walk 9.5 / meteor 4 x 3 = 12 / lava 3 x 18 seconds while moving and attacking / charge 16 units in 0.38 seconds, width 5 / walk push and stagger / newly drawn 16-frame grounded walk / neutral visual root / attack transition.\n");
        Debug.Log("DRAGON PRESSURE CHECKS PASSED: size, speed, twelve meteors, independent lava, fast swept charge, walking push and stable run cycle.");
    }
}
