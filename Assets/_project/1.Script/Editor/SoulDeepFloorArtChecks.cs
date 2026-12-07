using System;
using System.Collections;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class SoulDeepFloorArtChecks
{
    const string Request = "Temp/DeepFloorArt.request", Output = "Docs/Art/DeepFloors/Validation";
    static string errors;
    static void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); }
    public static void ApplyAndRun() { SoulDeepFloorArtCreator.Apply(); Run(); }

    [MenuItem(ProjectKMenu.SoulDev + "9·10층 맵 아트 검증")]
    public static void Validate()
    {
        var resource = AssetDatabase.LoadAssetAtPath<SoulFloorArt>("Assets/Resources/SoulFloorArt.asset");
        Require(resource.Floors.Length == 10, "Ten authored floor styles.");
        for (int floor = 1; floor <= 10; floor++)
        {
            var art = SoulFloorArt.For(floor);
            Require(art.PalaceAtmosphere == (floor == 10), "Palace ambience belongs only to floor 10.");
            Require(art.Ground != null && art.Walls != null && art.Decorations != null, "Complete floor art " + floor);
            if (floor < 9) continue;
            Require(AssetDatabase.GetAssetPath(art.Ground).EndsWith("floor" + floor + "_ground.png"), "No floor-eight fallback.");
            Require(art.GroundVariants.Length == 4 && SoulSprites.FloorDecorations(floor).Length == 8, "Four materials and eight decorations.");
            var pixels = art.GroundVariants.Select(t => {
                var readable = new Texture2D(2, 2); readable.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(t)));
                Require(readable.width == 32 && readable.height == 32, "32-pixel ground material.");
                var result = readable.GetPixels32(); UnityEngine.Object.DestroyImmediate(readable); return result;
            }).ToArray();
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int p = 0; p < 32; p++)
                Require(pixels[a][p * 32 + 31].Equals(pixels[b][p * 32]) && pixels[a][31 * 32 + p].Equals(pixels[b][p]), "All material edges join.");
            for (int mask = 0; mask < 256; mask++)
            {
                var wall = SoulSprites.FloorWall(floor, mask, 0);
                Require(wall != null && wall.texture == art.Walls && wall.rect.width == 32 && Mathf.Approximately(wall.bounds.size.x, 1), "Connected wall mask " + mask);
            }
            foreach (var texture in art.GroundVariants.Concat(new[] { art.Walls, art.Decorations }))
                Require(texture.filterMode == FilterMode.Point && texture.mipmapCount == 1, "Crisp pixel import.");
        }
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/CoreValidation.txt", "PASSED: ten floor styles; 9/10 dedicated textures; four mutually seamless 32px materials; eight decorations; all 256 wall-mask lookups; palace ambience only on floor 10.\n");
        Debug.Log("DEEP FLOOR ART CORE CHECKS PASSED");
    }

    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Entered; }
    public static void Run()
    {
        Validate(); SoulBossPracticeSceneCreator.Build(9); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Entered; EditorApplication.playModeStateChanged += Entered; EditorApplication.isPlaying = true;
    }
    static void Entered(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>(); practice.StartCoroutine(SafeCheck(practice));
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
    static IEnumerator SafeCheck(SoulBossPractice practice)
    {
        var check = Check(practice);
        while (true)
        {
            bool next;
            try { next = check.MoveNext(); }
            catch (Exception ex) { errors += ex + "\n"; break; }
            if (!next) break;
            yield return check.Current;
        }
        File.WriteAllText(Output + "/PlayValidation.txt", (errors.Length == 0 ? "PASSED" : "FAILED") + "\nFloors 8/9/10 rendered / wall and ground references / palace light animation / fixed 75-renderer pool / unseen effects hidden / combat warnings above ambience.\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("DEEP FLOOR ART PLAY CHECKS " + (errors.Length == 0 ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(errors.Length == 0 ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static string MapRows()
    {
        return string.Join("\n", Enumerable.Range(0, 16).Select(y => new string(Enumerable.Range(0, 24).Select(x => {
            bool room = x >= 2 && x <= 9 && y >= 2 && y <= 12 || x >= 14 && x <= 21 && y >= 4 && y <= 13;
            bool hall = x >= 8 && x <= 15 && y >= 7 && y <= 9;
            bool rock = x == 5 && (y == 6 || y == 7) || x == 6 && y == 6 || x == 8 && y == 10 || x >= 17 && x <= 18 && y >= 7 && y <= 8;
            return (room || hall) && !rock ? '.' : '#';
        }).ToArray())));
    }
    static bool Ambient(SpriteRenderer r) => r.name == "Palace brazier" || r.name == "Violet flame" || r.name == "Brazier light" || r.name == "Palace dust" || r.name == "Low palace mist";
    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        practice.enabled = false; practice.World.gameObject.SetActive(false); practice.Controls.gameObject.SetActive(false);
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>(); shaker.enabled = false;
        practice.Camera.rect = new Rect(0, 0, 1, 1); practice.Camera.transform.rotation = Quaternion.identity;
        Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        foreach (int floor in new[] { 8, 9, 10 })
        {
            var data = ScriptableObject.CreateInstance<SoulDungeonData>(); data.MapRows = MapRows();
            data.PartyStart = new Vector2Int(4, 4); data.Exit = new Vector2Int(20, 12);
            data.Monsters = new[] { new SoulMonsterSpawn { Monster = practice.Dungeon.Roster(floor).Boss, Cell = new Vector2Int(19, 11) } };
            var session = new SoulDungeonSession(data, practice.Rules, practice.Candidates.Take(5).ToArray(), 9010);
            session.AutoExplore = false; session.Unattended = true;
            for (int i = 0; i < session.Seen.Length; i++) { session.Seen[i] = session.Explored[i] = true; session.SeenLog.Add(i); session.ExploreLog.Add(i); }
            foreach (var hero in session.Mercenaries) hero.PreventDeath = true;
            session.Monsters[0].PreventDeath = true;
            practice.Controller.SetPracticeSession(session);
            var world = new GameObject("Floor " + floor + " validation").AddComponent<SoulWorldView>();
            world.Controller = practice.Controller; world.CharacterPrefab = practice.CharacterPrefab;
            world.Camera = practice.Camera; world.AppearanceFloor = floor; world.ReturnToLeader = false;
            yield return null; yield return null;
            world.SetZoom(8.5f); world.FocusOn(new Vector2(12, 8));
            practice.Camera.transform.position = new Vector3(12, -8, -10);
            yield return new WaitForSecondsRealtime(.65f);
            foreach (var map in world.GetComponentsInChildren<Tilemap>())
                foreach (var cell in map.cellBounds.allPositionsWithin)
                    if (map.GetTile(cell) is Tile tile && (map.name == "Rocks" || map.name == "Deep"))
                        Require(tile.sprite.texture == SoulFloorArt.For(floor).Walls, "The rendered map uses its own wall art.");
            var atmosphere = world.GetComponent<SoulPalaceAtmosphere>();
            Require((atmosphere != null) == (floor == 10), "Atmosphere is restricted to the palace.");
            Capture(practice.Camera, "Floor" + floor + ".png");
            if (atmosphere != null)
            {
                var pool = world.GetComponentsInChildren<SpriteRenderer>().Where(Ambient).ToArray();
                Require(pool.Length == 75 && pool.All(r => r.sortingOrder < SoulFx.Ground), "Bounded ambience stays below combat indicators.");
                var flame = pool.First(r => r.name == "Violet flame" && r.enabled); var first = flame.sprite;
                yield return new WaitForSecondsRealtime(.19f);
                Require(flame.sprite != first, "Brazier fire animates.");
                var warning = SoulBossPractice.ActionPatterns(practice.Dungeon.Roster(floor).Boss).First(t => t.Shape == SoulAreaShape.Cone);
                Require(session.PlayPracticePattern(warning, session.Mercenaries[0]), "A boss attack starts on the new map.");
                session.TickPracticePattern(.3f); yield return null; yield return null;
                Capture(practice.Camera, "Floor10_Combat.png");
                Array.Fill(session.Seen, false);
                yield return null; yield return null;
                Require(pool.All(r => !r.enabled), "Unseen palace effects reveal no hidden rooms.");
            }
            world.gameObject.SetActive(false); UnityEngine.Object.Destroy(world.gameObject); UnityEngine.Object.Destroy(data);
            yield return null;
        }
    }
    static void Capture(Camera camera, string name)
    {
        var target = new RenderTexture(1536, 1024, 24); var image = new Texture2D(1536, 1024, TextureFormat.RGB24, false);
        var previous = camera.targetTexture; var active = RenderTexture.active;
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1536, 1024), 0, 0); image.Apply(); File.WriteAllBytes(Output + "/" + name, image.EncodeToPNG());
        }
        finally { camera.targetTexture = previous; RenderTexture.active = active; UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(image); }
    }
}
