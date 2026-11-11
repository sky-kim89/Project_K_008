using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    public static void BuildAndCheckConeFx()
    {
        ApplyConeFlowArt();
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var fight = DragonArena(dungeon.Roster(3).Boss);
        var caster = fight.Monsters[0];
        var host = new GameObject("Cone UV and geometry checks");
        var texture = new Texture2D(128, 96, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var sprite = Sprite.Create(texture, new Rect(40, 24, 32, 24), new Vector2(.5f, .5f), 32, 0, SpriteMeshType.FullRect);
        try
        {
            var pixels = Enumerable.Repeat(Color.magenta, 128 * 96).ToArray();
            for (int y = 24; y < 48; y++) for (int x = 40; x < 72; x++) pixels[y * 128 + x] = Color.green;
            texture.SetPixels(pixels); texture.Apply();
            var view = SoulUnitView.Create(caster, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            foreach (var direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                foreach (float degrees in new[] { 45f, 85f, 120f, 140f })
                {
                    var source = SoulFx.Renderer("Atlas cone fixture", host.transform, sprite, Color.white, SoulFx.Air, false);
                    source.transform.localScale = new Vector3(2, .6f, 1); source.transform.rotation = Quaternion.Euler(0, 0, 37);
                    Vector3 origin = SoulWorldView.ToWorld(caster.Position);
                    var projection = source.gameObject.AddComponent<SoulBossBreathCone>();
                    projection.Setup(view, origin, direction, 6, degrees);
                    var filter = projection.GetComponentInChildren<MeshFilter>(); var mesh = filter.sharedMesh;
                    Require(mesh.uv.All(uv => uv.x >= 40.5f / 128 - .00001f && uv.x <= 71.5f / 128 + .00001f
                        && uv.y >= 24.5f / 96 - .00001f && uv.y <= 47.5f / 96 + .00001f), "atlas UVs never touch neighboring cells");
                    Require(mesh.uv.All(uv => texture.GetPixel(Mathf.FloorToInt(uv.x * 128), Mathf.FloorToInt(uv.y * 96)) == Color.green), "no magenta neighbor leaks into the cone");
                    Require(Mathf.Abs(mesh.uv.Max(uv => uv.x) - mesh.uv.Min(uv => uv.x) - 31f / 128) < .00001f,
                        "full source frame is used instead of clipping another sector out of it");
                    Vector3 heading = new Vector3(direction.x, -direction.y);
                    Require(Vector3.Distance(filter.transform.TransformPoint(mesh.vertices[12 * 33 + 16]), origin + heading * 6) < .001f,
                        "far tip matches the actual attack range under scaled and rotated parents");
                    Require(Vector3.Distance(filter.transform.TransformPoint(mesh.vertices[6 * 33 + 16]), Vector3.Lerp(view.MouthPosition, origin, .5f) + heading * 3) < .001f,
                        "distance along the texture is linear");
                    var edge = filter.transform.TransformPoint(mesh.vertices[12 * 33]);
                    Require(Mathf.Abs(Vector3.Angle(edge - origin, heading) - degrees * .5f) < .01f, "mesh follows the actual attack angle");
                    Require(mesh.colors[12 * 33 + 16].a == 0 && mesh.colors[6 * 33].a == 0 && mesh.colors[6 * 33 + 16].a > .9f,
                        "cone edges feather out while the interior remains visible");
                    projection.SetSourceRegion(new Rect(.25f, .25f, .5f, .5f));
                    DragonCall(projection, "LateUpdate");
                    Require(mesh.uv.All(uv => uv.x >= 48.5f / 128 - .00001f && uv.x <= 63.5f / 128 + .00001f
                        && uv.y >= 30.5f / 96 - .00001f && uv.y <= 41.5f / 96 + .00001f), "authored dust crop uses its whole safe frame region");
                    UnityEngine.Object.DestroyImmediate(source.gameObject);
                }
            foreach (SoulFxPalette palette in Enum.GetValues(typeof(SoulFxPalette)))
            {
                var frames = SoulFxArt.ConeFlow(palette);
                Require(frames.Length == 8 && frames.All(ConeFrameVisible),
                    "flow frames retain visible material across the full emission sequence: " + palette);
            }
            var skill = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>(DataPath + "/SoulSkillFireBreath.asset"));
            try
            {
                Require(SoulSkillFx.For(skill).Look == SoulSkillFx.Look.Beam, "a narrow rectangular fire jet is not drawn as a wide fan");
                skill.Width = 2.5f;
                var hero = fight.Mercenaries[0];
                var area = (SoulTelegraph)DragonCall(fight, "SkillTelegraph", hero, caster, skill);
                area.Caster = hero; area.Target = caster; area.Origin = hero.Position; area.Direction = Vector2.left; area.Width = 106;
                DragonCall(fight, "StrikeSkill", area);
                Require(fight.CombatEvents.Any(e => e.Kind == SoulEventKind.SkillFx && e.Phase == SoulFxPhase.Land && e.Skill == skill && e.AreaWidth == 106 && e.Amount == area.Size),
                    "normal skill events carry the exact warning angle and reach");
                fight.CombatEvents.Clear();
                DragonCall(fight, "Fx", hero, caster, skill, SoulFxPhase.Land, null, -1f, null, null, 0f);
                Require(fight.CombatEvents.Single().AreaWidth == SoulDungeonSession.BreathAngle(skill), "instant breaths also carry their attack angle");
            }
            finally { UnityEngine.Object.DestroyImmediate(skill); }
            var mercenary = fight.Mercenaries[0];
            var mercenaryView = SoulUnitView.Create(mercenary, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            int checkedSkills = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:SoulActiveSkillData", new[] { DataPath }))
            {
                var data = AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>(AssetDatabase.GUIDToAssetPath(guid));
                if (SoulSkillFx.For(data).Look != SoulSkillFx.Look.Cone) continue;
                var effect = new GameObject("Normal cone asset check");
                try
                {
                    SoulSkillFx.Play(effect.transform, new SoulCombatEvent { Actor = mercenary, Skill = data, Phase = SoulFxPhase.Land,
                        Point = mercenary.Position, Direction = Vector2.right, Amount = SoulSkillUsePolicy.Range(mercenary, data), AreaWidth = SoulDungeonSession.BreathAngle(data) }, mercenaryView, null);
                    var surface = effect.GetComponentInChildren<MeshFilter>();
                    Require(surface != null && surface.sharedMesh.vertexCount > 0 && surface.sharedMesh.colors.Any(c => c.a > .9f),
                        "normal cone skill creates a complete visible surface: " + data.name);
                    checkedSkills++;
                }
                finally { UnityEngine.Object.DestroyImmediate(effect); }
            }
            Require(checkedSkills > 0, "normal cone skill assets were enumerated");
            Debug.Log("CONE SKILL ASSETS CHECKED: " + checkedSkills);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host); UnityEngine.Object.DestroyImmediate(sprite); UnityEngine.Object.DestroyImmediate(texture);
        }
        Directory.CreateDirectory("Docs/Fx/Cone");
        File.WriteAllText("Docs/Fx/Cone/CoreValidation.txt", "PASSED\n16 direction/angle cases / complete safe atlas frame and authored crop / no adjacent cell bleed / exact range and angle / linear texture distance / feathered edges / all palettes retain visible flow / normal and instant skill angle propagation.\n");
        Debug.Log("CONE FX CORE CHECKS PASSED");
        ValidateAbyssDragon();
        SoulConeFxPlayChecks.Run();
    }

    static bool ConeFrameVisible(Sprite frame)
    {
        string path = AssetDatabase.GetAssetPath(frame.texture);
        Texture2D pixels = frame.texture;
        try
        {
            if (!string.IsNullOrEmpty(path)) { pixels = new Texture2D(2, 2); pixels.LoadImage(File.ReadAllBytes(path)); }
            var rect = frame.rect; int visible = 0;
            for (int y = (int)rect.y; y < rect.yMax; y++) for (int x = (int)rect.x; x < rect.xMax; x++)
                if (pixels.GetPixel(x, y).a > .1f) visible++;
            return visible > rect.width * rect.height * .02f;
        }
        finally { if (pixels != frame.texture) UnityEngine.Object.DestroyImmediate(pixels); }
    }
}

public static class SoulConeFxPlayChecks
{
    const string Request = "Temp/ConeFxCheck.request", Output = "Docs/Fx/Cone/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(3); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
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
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>();
        if (Application.isBatchMode) shaker.enabled = false;
        var cases = new[] { (3, false, "burrower_dust", false), (3, false, "burrower_dust", true),
            (4, false, "lake_intake", false), (4, false, "lake_jet", true),
            (5, false, "caldera_vent", false), (5, false, "caldera_open", true),
            (8, false, "dragon_breath", false), (8, true, "dragon_sweep", true) };
        string trace = "";
        foreach (var item in cases)
        {
            practice.SelectFloor(item.Item1, item.Item2);
            int index = Array.FindIndex(practice.Patterns, p => p.Id == item.Item3);
            if (index < 0) { errors += "Missing pattern " + item.Item3 + "\n"; continue; }
            practice.SelectPattern(index);
            if (item.Item4) practice.MoveObservers();
            practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            var pattern = practice.Patterns[index];
            float capture = pattern.WindUp + .1f;
            for (float t = 0; t < capture - .001f; t += .025f)
            {
                practice.AdvanceSimulation(.025f);
                yield return new WaitForSeconds(.025f);
            }
            yield return null;
            var surfaces = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                .Where(f => f.sharedMesh != null && (f.sharedMesh.name == "Mouth-to-ground breath" || f.sharedMesh.name == "Lake mouth to ground")).ToArray();
            if (surfaces.Length == 0) errors += "No projected surface: " + item.Item3 + "\n";
            foreach (var surface in surfaces)
            {
                var mesh = surface.sharedMesh;
                if (mesh.uv.Any(uv => !float.IsFinite(uv.x) || !float.IsFinite(uv.y) || uv.x < 0 || uv.y < 0 || uv.x > 1 || uv.y > 1)) errors += "Invalid atlas UVs: " + item.Item3 + "\n";
                trace += item.Item3 + (item.Item4 ? "/left" : "/right") + ": " + mesh.vertexCount + " vertices; UV "
                    + mesh.uv.Min(uv => uv.x) + "," + mesh.uv.Min(uv => uv.y) + " to " + mesh.uv.Max(uv => uv.x) + "," + mesh.uv.Max(uv => uv.y) + "\n";
            }
            SoulBossPracticeChecks.Capture(practice, item.Item3 + (item.Item4 ? "_left" : "_right") + ".png", Output);
            // Exercise the complete lifetime, including the dust controller after its projected child is removed.
            float finish = pattern.WindUp + pattern.Action.ActiveTime + pattern.Action.Recovery + .2f;
            for (float t = capture; t < finish; t += .05f) { practice.AdvanceSimulation(.05f); yield return null; }
            yield return null;
        }
        practice.SelectFloor(3); practice.SelectPattern(0); practice.Loop = false; practice.SetPaused(true);
        Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        yield return null; yield return null;
        var hero = practice.Session.Mercenaries[0];
        var heroView = UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).First(v => v.Unit == hero);
        var skill = AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>("Assets/_project/Data/SoulMercenaries/SoulSkillDragonBreath.asset");
        var evt = new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Phase = SoulFxPhase.Land, Actor = hero, Skill = skill,
            Point = hero.Position, Direction = Vector2.left, Amount = 6, AreaWidth = SoulDungeonSession.BreathAngle(skill) };
        var fx = new GameObject("Normal cone skill capture");
        SoulSkillFx.Play(fx.transform, evt, heroView, null);
        yield return new WaitForSeconds(.15f);
        if (!fx.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled)) errors += "Normal mercenary breath did not project.\n";
        SoulBossPracticeChecks.Capture(practice, "mercenary_breath.png", Output);
        UnityEngine.Object.Destroy(fx);
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "/RenderTrace.txt", trace);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "Normal mercenary breath / floor 3 mineral dust in both directions / floor 4 intake and jet / floor 5 vents / floor 8 fixed and sweeping breaths / effect lifetimes and valid atlas UVs.\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("CONE FX PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
