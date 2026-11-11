using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static Dictionary<string, Sprite[]> BurrowerSheet(string name, string[] rows, bool effects = false)
    {
        string path = "Assets/_project/Editor/BossSprites/Burrower" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Art/Burrower/Sources/" + name + ".png";
            spec.OutputPath = "Assets/_project/3.Textures/Bosses/Burrower/" + name + ".png";
            spec.Columns = 4; spec.Rows = rows;
            var source = new Texture2D(2, 2);
            try { source.LoadImage(File.ReadAllBytes(spec.SourcePath)); spec.PixelScale = (effects ? .8f : .9f) * 1024 / source.width; }
            finally { UnityEngine.Object.DestroyImmediate(source); }
            spec.CellSize = effects ? new Vector2Int(256, 256) : new Vector2Int(288, 256);
            spec.PixelsPerUnit = 32; spec.MinOpaquePixels = name == "BurrowDust" ? 1000 : name == "Earth" ? 8000 : 4000; spec.FitToCell = false;
            AssetDatabase.CreateAsset(spec, path);
        }
        return effects ? SoulBossSpriteImporter.ImportGrid(spec) : SoulBossSpriteImporter.Import(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "3층 유적 수호자 제작·적용")]
    public static void ApplyBurrower()
    {
        Directory.CreateDirectory("Assets/_project/Editor/BossSprites"); AssetDatabase.Refresh();
        var basic = BurrowerSheet("Base", new[] { "idle", "ready", "walk_a", "walk_b", "swipe", "death" });
        var melee = BurrowerSheet("Melee", new[] { "combo_a", "combo_b", "combo_c", "plough_a", "plough_b", "plough_c" });
        var earth = BurrowerSheet("Earth", new[] { "throw_a", "throw_b", "throw_c", "rift_a", "rift_b", "rift_c" });
        var underground = BurrowerSheet("BurrowDust", new[] { "burrow_a", "burrow_b", "burrow_c", "burrow_d", "dust_a", "dust_b", "dust_c" });
        var ultimate = BurrowerSheet("Collapse", new[] { "collapse_a", "collapse_b", "collapse_c", "collapse_d", "collapse_e" });
        var fx = BurrowerSheet("Effects", new[] { "dust", "rock", "rift", "slab" }, true);
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, params string[] rows) => rows.SelectMany(r => sheet[r]).ToArray();
        var effects = Asset("BossEffectsBurrower", (SoulBurrowerFx e) => {
            e.Dust = fx["dust"]; e.Rock = fx["rock"]; e.Rift = fx["rift"]; e.Slab = fx["slab"];
            e.Crops = fx.Values.SelectMany(s => s).Select(SpriteOpaqueRect).ToArray();
        });
        var allFrames = basic.Values.Concat(melee.Values).Concat(earth.Values).Concat(underground.Values).Concat(ultimate.Values).SelectMany(a => a).ToArray();
        var visual = Asset("BossVisualBurrower", (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "walk_a", "walk_b");
            v.Attack = basic["swipe"]; v.Death = basic["death"]; v.WorldWidth = 7.6f; v.Fps = 11;
            v.CollisionRadius = .9f; v.RepositionDistance = 1.4f; v.RepositionSpeed = 3.6f; v.WalkPushRadius = 0;
            v.Effects = effects;
            v.Mouths = SoulBossSpriteImporter.Anchors("Docs/Art/Burrower/MouthPoints.json", allFrames);
            v.Sockets = new[] { new SoulBossSocket { Name = "claw", Frames = SoulBossSpriteImporter.Anchors("Docs/Art/Burrower/ClawPoints.json", allFrames) } };
        });

        SoulTelegraphData Make(string id, string title, SoulBurrowerMove kind, Sprite[] frames, int prepare, int recover,
            SoulAreaShape shape, SoulAreaAnchor anchor, float size, float width, float wind, float active, float recovery,
            float power, float range, SoulPatternFavor favor, int gap = 0)
        {
            var old = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphBurrower_" + id + ".asset");
            var skill = Asset("BossSkillBurrower_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_burrower_" + id; s.SkillName = title; s.Description = title + ": 유적 수호자가 앞발과 거체로 갱도의 암반을 뒤집습니다.";
                s.Trigger = SoulTrigger.InRange; s.Range = old != null ? old.TriggerRange : range;
                s.Cooldown = kind == SoulBurrowerMove.Collapse ? 22 : kind == SoulBurrowerMove.Burrow ? 10 : kind == SoulBurrowerMove.Dust ? 12 : 0;
                s.BookTier = 0; s.Costs = Array.Empty<SoulResourceCost>();
                s.Damage = Value(0, Term(StatType.Attack, power)); s.DamageSchool = SoulDamageSchool.Physical;
                s.DamageKind = kind == SoulBurrowerMove.Combo || kind == SoulBurrowerMove.Plough || kind == SoulBurrowerMove.Burrow ? SoulDamageKind.Impact : SoulDamageKind.Stone;
                s.Line = shape != SoulAreaShape.Circle; s.Burst = !s.Line; s.Radius = Value(old != null ? old.Size : size);
                s.Status = kind == SoulBurrowerMove.Dust ? Afflict(SoulStatus.Petrify, 1, 1) : new SoulStatusApply();
                s.Knockback = kind == SoulBurrowerMove.Plough ? 1.7f : kind == SoulBurrowerMove.Combo ? .5f : kind == SoulBurrowerMove.Collapse ? 1.2f : kind == SoulBurrowerMove.Burrow ? 1 : 0;
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Nova;
            });
            string path = DataPath + "/BossActionBurrower_" + id + ".asset";
            var action = AssetDatabase.LoadAssetAtPath<SoulBurrowerActionData>(path);
            if (action == null)
            {
                action = ScriptableObject.CreateInstance<SoulBurrowerActionData>(); AssetDatabase.CreateAsset(action, path);
                action.PrepareFrames = prepare; action.RecoveryFrames = recover; action.ActiveTime = active; action.Recovery = recovery;
                action.OriginForward = anchor == SoulAreaAnchor.Forward && kind != SoulBurrowerMove.Plough ? 1 : 0;
                action.PulseInterval = kind == SoulBurrowerMove.Plough ? .025f : .1f;
                action.HitEachTargetOnce = true; action.Move = kind == SoulBurrowerMove.Plough ? SoulBossMove.Charge : SoulBossMove.None;
                action.Travel = kind == SoulBurrowerMove.Plough ? 7 : 6; action.ContactReach = 1.2f;
                action.Interval = kind == SoulBurrowerMove.Collapse ? 1.1f : kind == SoulBurrowerMove.Rift ? .4f : .95f;
                action.FollowLead = kind == SoulBurrowerMove.Collapse || kind == SoulBurrowerMove.Rift ? 1.1f : kind == SoulBurrowerMove.Burrow ? 1.2f : .85f;
            }
            action.Kind = kind; action.Skill = skill; action.Frames = frames;
            skill.CastTime = (old != null ? old.WindUp : wind) + action.ActiveTime + action.Recovery;
            EditorUtility.SetDirty(action); EditorUtility.SetDirty(skill);
            return Asset("TelegraphBurrower_" + id, (SoulTelegraphData t) => {
                t.Id = "burrower_" + id; t.SkillName = title; t.Action = action; t.Shape = shape; t.Anchor = anchor;
                if (old == null) { t.Size = size; t.Width = width; t.WindUp = wind; t.TriggerRange = range; t.Rest = .45f; }
                t.Damage = skill.Damage; t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind; t.Status = skill.Status;
                t.Favor = favor; t.MaxGap = gap; t.Worth = kind == SoulBurrowerMove.Collapse ? .9f : 1;
            });
        }
        var combo = Make("combo", "굴착 연타", SoulBurrowerMove.Combo, Join(melee, "combo_a", "combo_b", "combo_c"), 4, 3,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 4.5f, 100, 1, 1.12f, .65f, .6f, 6, SoulPatternFavor.Close, 4);
        var plough = Make("plough", "암반 쟁기", SoulBurrowerMove.Plough, Join(melee, "plough_a", "plough_b", "plough_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 7, 3.6f, 1.2f, .4f, .7f, .85f, 10, SoulPatternFavor.Far, 5);
        var rock = Make("throw", "암괴 투척", SoulBurrowerMove.Throw, Join(earth, "throw_a", "throw_b", "throw_c"), 7, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 2.6f, 1, 1.5f, .2f, .8f, .8f, 12, SoulPatternFavor.Far, 5);
        var rift = Make("rift", "지맥 파열", SoulBurrowerMove.Rift, Join(earth, "rift_a", "rift_b", "rift_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 10, 2.8f, 1.1f, 1, .7f, .8f, 12, SoulPatternFavor.Far, 5);
        var burrow = Make("burrow", "잠행 습격", SoulBurrowerMove.Burrow, Join(underground, "burrow_a", "burrow_b", "burrow_c", "burrow_d"), 4, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 3, 1, .8f, 2.05f, .7f, .8f, 11, SoulPatternFavor.Far, 5);
        var dust = Make("dust", "석화 분진", SoulBurrowerMove.Dust, Join(underground, "dust_a", "dust_b", "dust_c"), 5, 4,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 6.5f, 120, 1.2f, .3f, 1, .35f, 8, SoulPatternFavor.Close, 5);
        var collapse = Make("collapse", "갱도 대붕락", SoulBurrowerMove.Collapse, Join(ultimate, "collapse_a", "collapse_b", "collapse_c", "collapse_d", "collapse_e"), 8, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Target, 9, 3.2f, 2.2f, 2.45f, 1.1f, 1.15f, 12, SoulPatternFavor.Spread, 6);
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(3).Boss;
        var swipe = Pattern("BurrowerSwipe", "앞발 후리기", SoulPatternCategory.Attack, 1, 1, 3,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .8f)));
        boss.BossVisual = visual; boss.DisplayName = "유적 수호자"; boss.UseMonsterSprite = true; boss.Tint = Color.white;
        boss.Patterns = new[] { swipe, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
        boss.ActiveSkills = Array.Empty<SoulActiveSkillData>(); boss.EnrageBuff = Array.Empty<SoulStatBonus>();
        boss.Telegraphs = new[] { combo, plough, rock, rift, burrow, dust, collapse };
        boss.EnrageTelegraphs = new[] { collapse, burrow, combo, rift, plough, dust, rock }; boss.Portrait = basic["idle"][0];
        EditorUtility.SetDirty(boss); AssetDatabase.SaveAssets();
        AwakenPortalBoss(3); // the boss portal's full-grown one
        Debug.Log("BURROWER APPLIED: floor 3, 120 body frames, seven actions.");
    }

    static Rect SpriteOpaqueRect(Sprite frame)
    {
        var pixels = new Texture2D(2, 2);
        try
        {
            pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(frame.texture)));
            var r = frame.rect; int x0 = (int)r.xMax, y0 = (int)r.yMax, x1 = (int)r.x, y1 = (int)r.y;
            for (int y = (int)r.y; y < r.yMax; y++) for (int x = (int)r.x; x < r.xMax; x++)
                if (pixels.GetPixel(x, y).a > .2f) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            return new Rect((x0 - r.x) / r.width, (y0 - r.y) / r.height, (x1 - x0 + 1) / r.width, (y1 - y0 + 1) / r.height);
        }
        finally { UnityEngine.Object.DestroyImmediate(pixels); }
    }
}
