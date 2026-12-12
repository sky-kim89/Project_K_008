using System;
using System.Collections;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    public static void BuildAndCheckLakeMaw()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var source = dungeon.Roster(4).Boss;
        string identity = source.Id; var soul = source.DroppedSoul; int gold = source.Gold, xp = source.Experience;
        ApplyLakeMaw();
        Require(source.Id == identity && source.DroppedSoul == soul && source.Gold == gold && source.Experience == xp && source.Guardian,
            "lake boss retains identity, soul and rewards");
        RequirePortalBoss(dungeon, 4);
        var patterns = source.Telegraphs.Concat(source.EnrageTelegraphs).Distinct().ToArray();
        Require(patterns.Length == 7 && source.Telegraphs.Length == 7 && source.EnrageTelegraphs[0].Id == "lake_ultimate", "seven distinct skills in both phases");
        Require(source.BossVisual.Mouths.Length == 112 && source.BossVisual.Run.Length == 8, "full authored body and mouth frames");
        foreach (var pattern in patterns)
        {
            var action = (SoulLakeMawActionData)pattern.Action;
            Require(action.Frames.All(f => f != null) && action.Frames.Length >= 8, "complete body animation " + pattern.Id);
            if (action.Kind == SoulLakeMawMove.Intake || action.Kind == SoulLakeMawMove.Jet)
            {
                var frame = action.Frames[action.Inhales ? 11 : action.PrepareFrames];
                Require(source.BossVisual.TryMouth(frame, out var local), "release has authored mouth " + pattern.Id);
                var pixels = new Texture2D(2, 2);
                try
                {
                    pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(frame.texture)));
                    Vector2 p = local * frame.pixelsPerUnit + frame.pivot + frame.rect.position;
                    Require(pixels.GetPixel(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)).a > .2f, "release mouth is on drawn body " + pattern.Id);
                }
                finally { UnityEngine.Object.DestroyImmediate(pixels); }
            }
            (int pulses, float move, Vector2 target) Run(float delta)
            {
                var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                hero.Position = boss.Position + Vector2.right * (action.Kind == SoulLakeMawMove.Roll ? 1.25f : 3.8f);
                hero.StatusImmunity.Clear(); hero.PreventDeath = true;
                Require(fight.PlayPracticePattern(pattern, hero), "selected lake skill starts " + pattern.Id);
                var cast = boss.BossCast; float hp = hero.Hp, move = 0; var start = boss.Position;
                bool frozen = false; int ticks = 0;
                while (boss.BossCast != null && ticks++ < 1000)
                {
                    DragonCall(fight, "TickBossActions", delta);
                    move = Mathf.Max(move, Vector2.Distance(start, boss.Position)); frozen |= hero.Has(SoulStatus.Freeze);
                    float hitAt = action.ReleaseAt(cast.WindUp);
                    if (cast.Elapsed < hitAt - .0001f) Require(hero.Hp == hp, "no impact before visible release " + pattern.Id);
                    if (action.Inhales && !cast.Areas[1].Struck)
                        Require(Mathf.Abs((cast.Areas[1].WindUp - cast.Areas[1].Elapsed) - (hitAt - cast.Elapsed)) < .001f,
                            "post-inhale warning has its full independent lead");
                    if (action.Kind == SoulLakeMawMove.Ward) Require(fight.Shared.BossWarnings.Count == 0, "armor produces no hostile floor area");
                }
                Require(ticks < 1000 && fight.Shared.BossWarnings.Count == 0, "lake action completes and cleans warnings " + pattern.Id);
                if (action.Inhales) Require(cast.Pulses == (action.Kind == SoulLakeMawMove.Ultimate ? action.UltimateWaves + 1 : 2) && hero.Hp < hp, "inhale then authored impacts " + pattern.Id);
                else if (action.Kind == SoulLakeMawMove.Frost) Require(cast.Pulses == 3 && frozen, "three staggered upwells apply real freeze");
                else if (action.Kind == SoulLakeMawMove.Ward) Require(hero.Hp == hp && boss.TimedBuffs.Exists(b => b.Id == action.Skill.SoulId), "armor buffs the boss without striking observers");
                else Require(hero.Hp < hp, "lake attack actually hits " + pattern.Id);
                if (action.Kind == SoulLakeMawMove.Roll) Require(Mathf.Abs(move - action.Travel) < .1f, "side roll physically travels its authored distance");
                Require(!boss.Invulnerable && fight.Map.Clear(boss.Position, boss.Stats.Radius), "grounded lake body remains reachable");
                return (cast.Pulses, move, hero.Position);
            }
            var fine = Run(.02f); var coarse = Run(.2f);
            Require(fine.pulses == coarse.pulses && Mathf.Abs(fine.move - coarse.move) < .05f && Vector2.Distance(fine.target, coarse.target) < .08f,
                "step-independent lake pulls, strikes and travel " + pattern.Id);
        }
        var ward = patterns.Single(p => p.Id == "lake_ward");
        foreach (bool magic in new[] { false, true })
        {
            var counter = DragonArena(source); var protectedBoss = counter.Monsters[0]; var attacker = counter.Mercenaries[0];
            attacker.StatusImmunity.Clear(); attacker.Stats.Combat.Add(StatType.ChillResist, -10, "test"); attacker.Stats.Combat.Add(StatType.StunResist, -10, "test");
            Require(counter.PlayPracticePattern(ward, attacker), "retaliating armor starts");
            while (protectedBoss.BossCast != null) counter.TickPracticePattern(.05f);
            attacker.Position = protectedBoss.Position + Vector2.left * (magic ? 9 : 2);
            var landed = (SoulHitResult)DragonCall(counter, "LandBlow", attacker, protectedBoss, new SoulHit {
                Raw = 20, School = magic ? SoulDamageSchool.Magic : SoulDamageSchool.Physical, Kind = SoulDamageKind.Impact, Melee = !magic, Source = "ward check" });
            Require(landed.Damage > 0, "real attack connects to armor");
            DragonCall(counter, "ReportHit", attacker, protectedBoss, landed);
            Require(attacker.Has(SoulStatus.Freeze) && counter.CombatEvents.Any(e => e.Kind == SoulEventKind.Status && e.Actor == protectedBoss && e.Target == attacker),
                "armor freezes its actual physical or distant magic attacker");
            Require(protectedBoss.BossCast == null, "retaliation persists after the casting animation");
            attacker.Statuses.Clear(); attacker.StatusImmunity.Clear();
            float bossHp = protectedBoss.Hp; protectedBoss.Hp = 0;
            DragonCall(counter, "ReportHit", attacker, protectedBoss, landed);
            Require(!attacker.Has(SoulStatus.Freeze), "dead armor owner cannot retaliate");
            protectedBoss.Hp = bossHp;
            DragonCall(counter, "ReportHit", attacker, protectedBoss, new SoulHitResult { Dodged = true, Source = "miss" });
            Require(!attacker.Has(SoulStatus.Freeze), "a missed attack does not trigger armor");
            float remaining = protectedBoss.TimedBuffs.Single(b => b.Id == ward.Action.Skill.SoulId).Remaining;
            for (float t = 0; t < remaining + .2f; t += .05f) counter.TickPracticePattern(.05f);
            attacker.StatusImmunity.Clear();
            DragonCall(counter, "ReportHit", attacker, protectedBoss, landed);
            Require(!attacker.Has(SoulStatus.Freeze), "expired armor cannot retaliate");
        }
        var ultimate = patterns.Single(p => p.Id == "lake_ultimate");
        var surgeAction = (SoulLakeMawActionData)ultimate.Action;
        foreach (var direction in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
        {
            var tidal = DragonArena(source); var caster = tidal.Monsters[0]; var target = tidal.Mercenaries[0];
            target.PreventDeath = true; target.Position = caster.Position + direction * 7;
            Require(tidal.PlayPracticePattern(ultimate, target), "radial ultimate starts in every direction");
            var cast = caster.BossCast;
            for (int wave = 0; wave < surgeAction.UltimateWaves; wave++)
            {
                float due = surgeAction.ReleaseAt(cast.WindUp) + wave * surgeAction.WaveInterval;
                while (cast.Elapsed < due - .1f) DragonCall(tidal, "TickBossActions", .05f);
                var area = cast.Areas[wave + 1];
                Require(Mathf.Abs(area.Size - (5 + wave * 3)) < .01f && Mathf.Abs(area.Width - (wave == 0 ? 0 : 2 + wave * 3)) < .01f,
                    "ultimate warnings match the 5/8/11 radial pressure bands");
                target.Position = caster.Position + direction * (wave == 0 ? 3 : area.Width + 1.5f);
                float hp = target.Hp;
                while (cast.Pulses < wave + 2) DragonCall(tidal, "TickBossActions", .05f);
                Require(target.Hp < hp && !tidal.Shared.BossWarnings.Contains(area), "each wave really strikes and clears in all four directions");
            }
        }
        var armored = DragonArena(source); var armoredBoss = armored.Monsters[0];
        float armor = armoredBoss.Stats.Total(StatType.Armor);
        Require(armored.PlayPracticePattern(ward, armored.Mercenaries[0]), "water armor starts");
        for (int i = 0; armoredBoss.BossCast != null && i < 200; i++) armored.TickPracticePattern(.05f);
        Require(armoredBoss.Stats.Total(StatType.Armor) > armor && armoredBoss.BossCast == null, "water armor continues after cast recovery");
        float duration = armoredBoss.TimedBuffs.Single(b => b.Id == ward.Action.Skill.SoulId).Remaining;
        for (float t = 0; t < duration + .2f; t += .05f) armored.TickPracticePattern(.05f);
        Require(!armoredBoss.TimedBuffs.Exists(b => b.Id == ward.Action.Skill.SoulId), "water armor expires in observation mode");
        var frost = patterns.Single(p => p.Id == "lake_frost");
        Require((int)DragonCall(armored, "Catch", armoredBoss, armored.Mercenaries[0], ward) == 1, "self armor is considered a useful pattern");
        Require(!SoulSkillUsePolicy.CanUse(armoredBoss, ward.Action.Skill, armored.Mercenaries[0])
            && (SoulTelegraphData)DragonCall(armored, "ChoosePattern", armoredBoss, new[] { ward, frost }, 1, armored.Mercenaries[0]) == frost,
            "cooling armor cannot stall another available skill");
        var thaw = DragonArena(source); var victim = thaw.Mercenaries[0]; victim.StatusImmunity.Clear();
        Require(thaw.PlayPracticePattern(frost, victim), "freeze expiry test starts");
        thaw.Monsters[0].BossCast.Areas[1].Origin = thaw.Monsters[0].BossCast.Area.Origin;
        for (int i = 0; !victim.Has(SoulStatus.Freeze) && i < 200 && thaw.Monsters[0].BossCast != null; i++) thaw.TickPracticePattern(.05f);
        Require(victim.Has(SoulStatus.Freeze) && victim.Disabled, "ice actually disables the victim");
        var freezeExecution = (SoulLakeMawActionData.Execution)thaw.Monsters[0].BossCast.Context.State;
        Require(freezeExecution.Hit.Count == 1, "first upwell records its victim");
        for (int i = 0; i < 80; i++) thaw.TickPracticePattern(.05f);
        Require(!victim.Has(SoulStatus.Freeze), "ice releases through the normal status clock");
        Require(freezeExecution.Hit.Count == 1, "overlapping upwells do not stack freeze on the same victim");
        var interrupted = DragonArena(source); var owner = interrupted.Monsters[0];
        interrupted.PlayPracticePattern(patterns.Single(p => p.Id == "lake_intake"), interrupted.Mercenaries[0]);
        DragonCall(interrupted, "TickBossActions", .7f);
        var pending = owner.BossCast; float pausedAt = pending.Elapsed; owner.DownTime = 1; DragonCall(interrupted, "TickBossActions", .2f);
        Require(pending.Elapsed == pausedAt, "control holds both inhale and next-impact warning clocks");
        var blockedDestination = pending.Context.Reach(new Vector2(-10, owner.Position.y));
        Require(interrupted.Map.Clear(blockedDestination, owner.Stats.Radius) && blockedDestination.x > 0, "planned movement stops before a wall");
        pending.Context.Pull(interrupted.Mercenaries[0], new Vector2(-10, owner.Position.y), 100);
        Require(interrupted.Map.Clear(interrupted.Mercenaries[0].Position, interrupted.Mercenaries[0].Stats.Radius), "forced movement never pulls through walls");
        float beforeDeath = interrupted.Mercenaries[0].Hp; owner.Hp = 0;
        DragonCall(interrupted, "TickBossActions", 4f);
        Require(owner.BossCast == null && interrupted.Shared.BossWarnings.Count == 0 && interrupted.Mercenaries[0].Hp == beforeDeath,
            "death cancels the pending bite and its warnings");
        Directory.CreateDirectory("Docs/Art/LakeMaw");
        File.WriteAllText("Docs/Art/LakeMaw/Validation.txt", "PASSED\nSeven actions / 112 authored body frames / preserved identity, soul and challenge boss / body mouth anchors / independent warnings / step-independent pulls and travel / three frost upwells / real freeze and thaw / physical and distant magic armor retaliation / no retaliation on miss, expiry or death / 360-degree three-wave ultimate hits in all four directions / control pause and death cleanup.\n");
        Debug.Log("LAKE MAW CORE CHECKS PASSED");
        ValidateAbyssDragon();
        SoulLakeMawPracticeChecks.Run();
    }
}

public static class SoulLakeMawPracticeChecks
{
    const string Request = "Temp/LakeMawPractice.request", Output = "Docs/Art/LakeMaw/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(4); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Start; EditorApplication.playModeStateChanged += Start;
        EditorApplication.isPlaying = true;
    }
    static void Start(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>(); practice.StartCoroutine(Check(practice));
    }
    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        if (Application.isBatchMode)
        {
            var shaker = practice.Camera.GetComponent<CameraShaker>();
            if (shaker == null) shaker = practice.Camera.gameObject.AddComponent<CameraShaker>();
            shaker.enabled = false;
        }
        if (practice.Floor != 4 || practice.World.AppearanceFloor != 4 || practice.Patterns.Length != 7) errors += "Incorrect floor or pattern count.\n";
        string renderTrace = "";
        for (int i = 0; i < practice.Patterns.Length; i++)
        {
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            var pattern = practice.Patterns[i]; var action = (SoulLakeMawActionData)pattern.Action;
            var cast = practice.Session.Monsters[0].BossCast;
            if (cast == null) { errors += "Selected pattern did not start: " + pattern.Id + "\n"; continue; }
            float release = action.ReleaseAt(pattern.WindUp);
            float[] captures = action.Kind == SoulLakeMawMove.Ultimate ? new[] { pattern.WindUp + .2f, release + .1f, release + action.WaveInterval + .1f, release + action.WaveInterval * 2 + .1f }
                : action.Inhales ? new[] { pattern.WindUp + .2f, release - .3f, release + .05f }
                : action.Kind == SoulLakeMawMove.Frost ? new[] { pattern.WindUp + .2f, pattern.WindUp + action.FrostInterval + .2f }
                : action.Kind == SoulLakeMawMove.Ward ? new[] { .9f, 2.2f }
                : new[] { release + .05f, release + .2f };
            float elapsed = 0; bool frozen = false;
            for (int frame = 0; frame < captures.Length; frame++)
            {
                while (elapsed < captures[frame] - .001f)
                {
                    practice.AdvanceSimulation(.05f); elapsed += .05f;
                    frozen |= practice.Session.Mercenaries.Any(h => h.Has(SoulStatus.Freeze));
                    yield return new WaitForSeconds(.05f);
                }
                if (action.Kind == SoulLakeMawMove.Ward && frame == 0)
                {
                    var attacker = practice.Session.Mercenaries[0]; var owner = practice.Session.Monsters[0];
                    attacker.StatusImmunity.Clear(); attacker.Stats.Combat.Add(StatType.ChillResist, -10, "counter-capture"); attacker.Stats.Combat.Add(StatType.StunResist, -10, "counter-capture");
                    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    var hit = (SoulHitResult)typeof(SoulDungeonSession).GetMethod("LandBlow", flags).Invoke(practice.Session, new object[] { attacker, owner,
                        new SoulHit { Raw = 20, School = SoulDamageSchool.Physical, Kind = SoulDamageKind.Impact, Melee = true, Source = "counter capture" } });
                    typeof(SoulDungeonSession).GetMethod("ReportHit", flags).Invoke(practice.Session, new object[] { attacker, owner, hit });
                    if (!attacker.Has(SoulStatus.Freeze)) errors += "Armor did not freeze the attacking observer.\n";
                }
                yield return null;
                var view = UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Unit == practice.Session.Monsters[0]);
                if (view == null || !view.BodyRenderer.enabled || !view.BodyRenderer.gameObject.activeInHierarchy || view.BodyRenderer.color.a < .9f)
                    errors += "Boss body is hidden during " + pattern.Id + "/" + frame + ".\n";
                else renderTrace += pattern.Id + "/" + frame + ": " + view.BodyRenderer.sprite.name + ", alpha " + view.BodyRenderer.color.a
                    + ", scale " + view.BodyRenderer.transform.lossyScale + ", bounds " + view.BodyRenderer.bounds + "\n";
                if (action.Kind == SoulLakeMawMove.Frost)
                {
                    var columns = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.gameObject.name == "Lake Ice Upwell").ToArray();
                    if (columns.Length == 0) errors += "No rendered ice column at frost capture " + frame + ".\n";
                    foreach (var column in columns) renderTrace += "Ice column " + column.sprite.name + ", enabled " + column.enabled + ", alpha " + column.color.a
                        + ", scale " + column.transform.lossyScale + ", bounds " + column.bounds + ", order " + column.sortingOrder + "\n";
                }
                SoulBossPracticeChecks.Capture(practice, pattern.Id + "_" + frame + ".png", Output);
                if (action.Kind == SoulLakeMawMove.Frost)
                {
                    var labels = UnityEngine.Object.FindObjectsByType<SoulFloatingText>(FindObjectsSortMode.None);
                    foreach (var label in labels) label.gameObject.SetActive(false);
                    var numbers = UnityEngine.Object.FindObjectsByType<SoulDamageNumbers>(FindObjectsSortMode.None);
                    foreach (var number in numbers) number.gameObject.SetActive(false);
                    SoulBossPracticeChecks.Capture(practice, pattern.Id + "_" + frame + "_clean.png", Output);
                    foreach (var label in labels) if (label != null) label.gameObject.SetActive(true);
                    foreach (var number in numbers) if (number != null) number.gameObject.SetActive(true);
                }
            }
            if (action.Kind == SoulLakeMawMove.Frost && !frozen) errors += "No real freeze appeared in the observation scene.\n";
            if (practice.Session.Mercenaries.Any(h => !h.Alive || !h.PreventDeath)) errors += "An observer lost death protection.\n";
        }
        var seen = new System.Collections.Generic.HashSet<string>(); bool counterSeen = false;
        for (int scenario = 0; scenario < 3; scenario++)
        {
            practice.SetBattleMode(true); practice.Invulnerable = false; practice.Loop = false; practice.SetPaused(true);
            var boss = practice.Session.Monsters[0]; boss.PreventDeath = true;
            if (scenario == 2) practice.Session.SetPracticeEnrage(true);
            for (int i = 0; i < practice.Session.Mercenaries.Count; i++)
                practice.Session.Mercenaries[i].Position = boss.Position + new Vector2(scenario == 1 ? -9 : -3.5f, (i - 2) * 1.2f);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            for (int i = 0; i < 700; i++)
            {
                practice.AdvanceSimulation(.05f);
                foreach (var evt in practice.Session.CombatEvents)
                {
                    if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == boss) seen.Add(evt.Label);
                    if (evt.Kind == SoulEventKind.SkillFx && evt.Skill != null && evt.Skill.RetaliationStatus != null && evt.Skill.RetaliationStatus.Kind == SoulStatus.Freeze
                        && evt.Phase == SoulFxPhase.Victim && evt.Target != null && evt.Target.Has(SoulStatus.Freeze)) counterSeen = true;
                }
                yield return new WaitForSeconds(.015f);
            }
            if (practice.Session.Mercenaries.Any(h => !h.Alive)) errors += "A battle mercenary died.\n";
        }
        if (practice.Patterns.Any(p => !seen.Contains(p.SkillName))) errors += "Live scenarios omitted: " + string.Join(", ", practice.Patterns.Where(p => !seen.Contains(p.SkillName)).Select(p => p.SkillName)) + "\n";
        if (!counterSeen) errors += "Live armor did not freeze an actual attacker.\n";
        var focus = practice.Session.Monsters[0].Position; practice.World.FocusOn(focus);
        practice.Camera.transform.position = SoulWorldView.ToWorld(focus) + Vector3.back * 10;
        yield return null; yield return null; SoulBossPracticeChecks.Capture(practice, "Battle.png", Output);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/RenderTrace.txt", renderTrace);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "Seven selected patterns / expanded ranges / three radial pressure waves / real armor retaliation / five-person near, far and enraged battles / immortal practice mercenaries.\nPatterns seen: " + string.Join(", ", seen) + "\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("LAKE MAW PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
