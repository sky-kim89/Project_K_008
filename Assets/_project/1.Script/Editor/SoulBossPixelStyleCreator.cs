using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static class SoulBossPixelStyleCreator
{
    const string Data = "Assets/_project/Data/SoulMercenaries", Docs = "Docs/Art/BossPixelStyle";
    [Serializable] public sealed class Job
    {
        public string Id, Boss, Sheet, Source, Target, Spec, Output;
        public int Columns, Rows;
        public bool Effects, Complete;
    }
    [Serializable] sealed class Manifest { public Job[] Items; }
    static readonly Dictionary<Sprite, Rect> crops = new Dictionary<Sprite, Rect>();
    static void Check(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    public static Job[] Jobs() => JsonUtility.FromJson<Manifest>("{\"Items\":" + File.ReadAllText(Docs + "/Manifest.json").TrimStart('\uFEFF') + "}").Items;

    [MenuItem(ProjectKMenu.SoulDev + "일반 보스 도트 스타일 적용")]
    public static void ApplyAndCheck()
    {
        var jobs = Jobs(); Check(jobs.All(j => File.Exists(j.Target)), "Finish every restyled source before applying.");
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(Data + "/DungeonRuins.asset");
        var normal = Enumerable.Range(1, 8).Select(f => dungeon.Roster(f).Boss).ToArray();
        var challenges = dungeon.ChallengeBosses;
        var challengeGameplay = challenges.Select(Gameplay).ToArray();
        var originalActions = normal.Concat(challenges).SelectMany(b => b.Telegraphs.Concat(b.EnrageTelegraphs)).Where(p => p != null && p.Action != null)
            .Select(p => p.Action).Distinct().ToDictionary(a => a, a => EditorJsonUtility.ToJson(a));
        var gameplay = normal.Select(Gameplay).ToArray(); string six = EditorJsonUtility.ToJson(normal[5].BossVisual);
        var bodyMaps = new Dictionary<string, Dictionary<Sprite, Sprite>>();
        var allMaps = new Dictionary<string, Dictionary<Sprite, Sprite>>();
        crops.Clear();
        foreach (var job in jobs)
        {
            var old = AssetDatabase.LoadAllAssetsAtPath(job.Output).OfType<Sprite>().ToArray();
            Check(old.Length == job.Rows * job.Columns, "Original frame layout differs: " + job.Id);
            ReadCrops(old);
            var spec = PrepareSpec(job, old);
            var imported = job.Effects ? SoulBossSpriteImporter.ImportGrid(spec) : SoulBossSpriteImporter.Import(spec);
            var art = imported.Values.SelectMany(a => a).ToDictionary(s => s.name);
            ReadCrops(art.Values);
            if (!allMaps.TryGetValue(job.Boss, out var all)) allMaps[job.Boss] = all = new Dictionary<Sprite, Sprite>();
            if (!bodyMaps.TryGetValue(job.Boss, out var body)) bodyMaps[job.Boss] = body = new Dictionary<Sprite, Sprite>();
            foreach (var source in old)
            {
                Check(art.TryGetValue(source.name, out var target), "Missing new frame: " + job.Id + "/" + source.name);
                Check(source.rect.size == target.rect.size && Mathf.Approximately(source.pixelsPerUnit, target.pixelsPerUnit), "Cell size and PPU must stay fixed");
                all[source] = target;
                if (!job.Effects) body[source] = target;
            }
        }
        var names = new[] { "CrystalGolem", "ToadLord", "Burrower", "LakeMaw", "CalderaMaw", "", "HaloDevourer", "AbyssDragon" };
        for (int floor = 0; floor < normal.Length; floor++)
        {
            if (floor == 5) continue;
            var boss = normal[floor]; var look = boss.BossVisual; var map = bodyMaps[names[floor]];
            look.ArtFrames = map.Select(p => new SoulBossArtFrame { Source = p.Key, Artwork = p.Value }).ToArray();
            look.Mouths = RemapAnchors(look.Mouths, map);
            foreach (var socket in look.Sockets) socket.Frames = RemapAnchors(socket.Frames, map);
            var styledEffects = StyleEffects(look.Effects, names[floor], allMaps[names[floor]]);
            if (styledEffects != null) look.Effects = styledEffects;
            if (map.TryGetValue(boss.Portrait, out var portrait)) boss.Portrait = portrait;
            EditorUtility.SetDirty(look); EditorUtility.SetDirty(boss);
            var referenced = look.Idle.Concat(look.Ready).Concat(look.Run).Concat(look.Attack).Concat(look.Death)
                .Concat(boss.Telegraphs.Concat(boss.EnrageTelegraphs).SelectMany(p => p.Action.Frames.Concat(p.Action.FlightFrames).Concat(p.Action.TakeoffFrames).Concat(p.Action.LandingFrames))).Distinct();
            Check(referenced.All(s => s != null && map.ContainsKey(s)), "Every normal boss pose needs replacement art: " + boss.Name);
            var idle = look.Idle[0]; float ratio = crops[map[idle]].width / crops[idle].width;
            Check(ratio > .75f && ratio < 1.3f, "Restyling changed idle body scale: " + boss.Name + " " + ratio);
        }
        LinkPortalArtwork(dungeon);
        Check(normal.Select(Gameplay).SequenceEqual(gameplay), "Art update changed normal boss gameplay");
        Check(challenges.Select(Gameplay).SequenceEqual(challengeGameplay), "Art update changed portal boss gameplay");
        Check(EditorJsonUtility.ToJson(normal[5].BossVisual) == six, "Floor six is the unchanged style reference");
        Check(originalActions.All(p => EditorJsonUtility.ToJson(p.Key) == p.Value), "Shared action data changed");
        SoulMercenariesContentCreator.ApplyBossSoulPortraits();
        AssetDatabase.SaveAssets();
        File.WriteAllText(Docs + "/CoreValidation.txt", "PASSED\n45 restyled sheets; normal and portal bosses share artwork; fixed cell size and PPU; source-relative mouth/socket anchors; normal and portal gameplay and shared actions preserved; floor six retained as reference.\n");
        Debug.Log("BOSS PIXEL STYLE CORE CHECKS PASSED");
        EditorApplication.delayCall += SoulBossPixelStyleChecks.Run;
    }

    [MenuItem(ProjectKMenu.SoulDev + "보스 포탈 도트 아트 연결·검증")]
    public static void ApplyPortalArtworkAndCheck()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(Data + "/DungeonRuins.asset");
        var gameplay = dungeon.ChallengeBosses.Select(Gameplay).ToArray();
        LinkPortalArtwork(dungeon);
        Check(dungeon.ChallengeBosses.Select(Gameplay).SequenceEqual(gameplay), "Art update changed portal boss gameplay");
        SoulMercenariesContentCreator.ApplyBossSoulPortraits();
        AssetDatabase.SaveAssets();
        Debug.Log("PORTAL BOSS ARTWORK LINKED: same artwork as normal bosses; gameplay and size preserved.");
        EditorApplication.delayCall += SoulBossPixelStyleChecks.Run;
    }

    static void LinkPortalArtwork(SoulDungeonData dungeon)
    {
        for (int floor = 1; floor <= 8; floor++)
        {
            var source = dungeon.Roster(floor).Boss.BossVisual;
            var portal = dungeon.ChallengeBoss(floor);
            var visual = portal.BossVisual;
            Check(source != visual && source.SharedArtwork == null && (floor == 6 || source.ArtFrames.Length > 0), "Missing dedicated boss artwork floor " + floor);
            visual.SharedArtwork = source;
            visual.ArtFrames = Array.Empty<SoulBossArtFrame>();
            var portrait = source.Artwork(source.Idle[0]);
            if (portal.Portrait != portrait) { portal.Portrait = portrait; EditorUtility.SetDirty(portal); }
            var referenced = visual.Idle.Concat(visual.Ready).Concat(visual.Run).Concat(visual.Attack).Concat(visual.Death)
                .Concat(portal.Telegraphs.Concat(portal.EnrageTelegraphs).SelectMany(p => p.Action.Frames.Concat(p.Action.FlightFrames).Concat(p.Action.TakeoffFrames).Concat(p.Action.LandingFrames)));
            Check(referenced.All(s => s != null && AssetDatabase.GetAssetPath(visual.Artwork(s)).Contains("/PixelV2/") == (floor != 6)), "Unstyled portal pose floor " + floor);
            EditorUtility.SetDirty(visual);
        }
    }

    static string Gameplay(SoulMonsterData boss)
    {
        var portrait = boss.Portrait;
        try { boss.Portrait = null; return EditorJsonUtility.ToJson(boss); }
        finally { boss.Portrait = portrait; }
    }

    static SoulBossSpriteSheet PrepareSpec(Job job, Sprite[] old)
    {
        string path = "Assets/_project/Editor/BossSprites/PixelV2_" + job.Id + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(job.Spec);
            spec = source != null ? UnityEngine.Object.Instantiate(source) : ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            if (source == null)
            {
                spec.Columns = job.Columns;
                spec.Rows = old.OrderByDescending(s => s.rect.y).Select(s => s.name.Substring(0, s.name.LastIndexOf('_'))).Distinct().ToArray();
                spec.CellSize = Vector2Int.RoundToInt(old[0].rect.size); spec.PixelsPerUnit = old[0].pixelsPerUnit;
                spec.PixelScale = 128 * .75f * 8 / PngWidth(job.Source); spec.MinOpaquePixels = 1000; spec.FitToCell = true;
                spec.CenterPivot = job.Sheet == "Flight" || job.Sheet == "Flyby";
            }
            spec.name = "PixelV2_" + job.Id;
            spec.PixelScale *= PngWidth(job.Source) / (float)PngWidth(job.Target);
            spec.SourcePath = job.Target;
            spec.OutputPath = Path.GetDirectoryName(job.Output).Replace('\\', '/') + "/PixelV2/" + Path.GetFileName(job.Output);
            AssetDatabase.CreateAsset(spec, path);
        }
        return spec;
    }
    static int PngWidth(string path)
    {
        var bytes = File.ReadAllBytes(path); return bytes[16] << 24 | bytes[17] << 16 | bytes[18] << 8 | bytes[19];
    }

    static void ReadCrops(IEnumerable<Sprite> sprites)
    {
        foreach (var group in sprites.Where(s => !crops.ContainsKey(s)).GroupBy(s => s.texture))
        {
            var texture = new Texture2D(2, 2);
            try
            {
                texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(group.Key))); var pixels = texture.GetPixels32();
                foreach (var sprite in group)
                {
                    var r = sprite.rect; int x0 = (int)r.xMax, x1 = (int)r.x - 1, y0 = (int)r.yMax, y1 = (int)r.y - 1;
                    for (int y = (int)r.y; y < r.yMax; y++) for (int x = (int)r.x; x < r.xMax; x++)
                        if (pixels[y * texture.width + x].a > 51) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                    Check(x1 >= x0, "Empty art frame " + sprite.name);
                    crops[sprite] = new Rect((x0 - r.x) / r.width, (y0 - r.y) / r.height, (x1 - x0 + 1) / r.width, (y1 - y0 + 1) / r.height);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }

    static SoulBossAnchor[] RemapAnchors(SoulBossAnchor[] source, Dictionary<Sprite, Sprite> map)
    {
        var original = source.Where(a => a.Sprite != null && !AssetDatabase.GetAssetPath(a.Sprite).Contains("/PixelV2/")).ToArray();
        return original.Concat(original.Where(a => map.ContainsKey(a.Sprite)).Select(a => {
            var target = map[a.Sprite]; var from = crops[a.Sprite]; var to = crops[target];
            Vector2 oldPixel = a.Point * a.Sprite.pixelsPerUnit + a.Sprite.pivot;
            Vector2 uv = new Vector2((oldPixel.x / a.Sprite.rect.width - from.x) / from.width, (oldPixel.y / a.Sprite.rect.height - from.y) / from.height);
            Vector2 pixel = new Vector2((to.x + uv.x * to.width) * target.rect.width, (to.y + uv.y * to.height) * target.rect.height);
            return SoulBossSpriteImporter.Anchor(target, pixel);
        })).ToArray();
    }

    static SoulBossEffects StyleEffects(SoulBossEffects existing, string boss, Dictionary<Sprite, Sprite> map)
    {
        if (existing == null) return null;
        var template = AssetDatabase.FindAssets("t:" + existing.GetType().Name).Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<SoulBossEffects>).FirstOrDefault(e => e != null && e.name.StartsWith("BossEffects"));
        if (template == null) return null;
        var scan = new SerializedObject(template); var property = scan.GetIterator(); bool found = false;
        while (property.Next(true)) if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue is Sprite sprite && map.ContainsKey(sprite)) found = true;
        if (!found) return null;
        string path = Data + "/BossPixelEffects_" + boss + ".asset";
        var clone = AssetDatabase.LoadAssetAtPath<SoulBossEffects>(path);
        if (clone == null) { clone = UnityEngine.Object.Instantiate(template); clone.name = "BossPixelEffects_" + boss; AssetDatabase.CreateAsset(clone, path); }
        else EditorUtility.CopySerialized(template, clone);
        clone.name = "BossPixelEffects_" + boss;
        var serialized = new SerializedObject(clone); var item = serialized.GetIterator();
        while (item.Next(true)) if (item.propertyType == SerializedPropertyType.ObjectReference && item.objectReferenceValue is Sprite sprite && map.TryGetValue(sprite, out var replacement)) item.objectReferenceValue = replacement;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var sprites = new List<Sprite>(); var references = serialized.GetIterator();
        while (references.Next(true)) if (references.propertyType == SerializedPropertyType.ObjectReference && references.objectReferenceValue is Sprite sprite) sprites.Add(sprite);
        ReadCrops(sprites);
        if (clone is SoulCrystalGolemFx crystal) crystal.Crops = crystal.Frames.Select(s => crops[s]).ToArray();
        if (clone is SoulBurrowerFx burrow) burrow.Crops = burrow.Dust.Concat(burrow.Rock).Concat(burrow.Rift).Concat(burrow.Slab).Select(s => crops[s]).ToArray();
        if (clone is SoulToadFx toad)
        {
            for (int i = 0; i < 4; i++) { toad.Crops[i] = crops[toad.Tongue[i]]; toad.Crops[4 + i] = crops[toad.Acid[i]]; toad.Crops[8 + i] = crops[toad.Spore[i]]; toad.Crops[16 + i] = crops[toad.Mud[i]]; }
            toad.BombCrops = toad.SporeBomb.Select(s => crops[s]).ToArray();
        }
        if (clone is SoulLakeMawFx lake) { lake.FlowCrops = lake.Flow.Select(s => crops[s]).ToArray(); lake.RadialWidths = lake.Radial.Select(s => crops[s].width).ToArray(); }
        EditorUtility.SetDirty(clone); return clone;
    }
}
