using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    [Serializable] sealed class LakePoints { public LakePoint[] Items = Array.Empty<LakePoint>(); }
    [Serializable] sealed class LakePoint { public string Sheet, Name; public Vector2 Mouth, Gill, Barbel, Center; }

    static Dictionary<string, Sprite[]> LakeSheet(string name, string[] rows, float scale, bool effects = false)
    {
        string path = "Assets/_project/Editor/BossSprites/LakeMaw" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Art/LakeMaw/Sources/" + name + ".png";
            spec.OutputPath = "Assets/_project/3.Textures/Bosses/LakeMaw/" + name + ".png";
            spec.Rows = rows; spec.Columns = 4; spec.PixelScale = scale; spec.FitToCell = false;
            spec.CellSize = effects ? new Vector2Int(256, 256) : new Vector2Int(256, 224);
            spec.PixelsPerUnit = 32; spec.MinOpaquePixels = effects ? 1 : 4000;
            AssetDatabase.CreateAsset(spec, path);
        }
        return effects ? SoulBossSpriteImporter.ImportGrid(spec) : SoulBossSpriteImporter.Import(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "4층 호수의 주인 제작·적용")]
    public static void ApplyLakeMaw()
    {
        Directory.CreateDirectory("Assets/_project/Editor/BossSprites"); AssetDatabase.Refresh();
        var basic = LakeSheet("Base", new[] { "idle", "ready", "run_a", "run_b", "bite", "death" }, .9f);
        var feeding = LakeSheet("Feeding", new[] { "intake_a", "intake_b", "intake_c", "intake_d", "whisker_a", "whisker_b", "whisker_c" }, .98f);
        var pressure = LakeSheet("Pressure", new[] { "jet_a", "jet_b", "jet_c", "ultimate_a", "ultimate_b", "ultimate_c", "ultimate_d" }, .98f);
        var body = LakeSheet("Body", new[] { "roll_a", "roll_b", "roll_c", "frost_a", "frost_b", "frost_c", "ward_a", "ward_b" }, 1.04f);
        var fx = LakeSheet("Effects", new[] { "flow", "ice", "splash", "ward" }, .65f, true);
        var surge = LakeSheet("SurgeEffects", new[] { "surge_a", "surge_b", "frozen_ward" }, .6f, true);
        var ultimateSheet = LakeSheet("Ultimate360", new[] { "surge_a", "surge_b", "surge_c", "surge_d" }, .72f);
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, params string[] rows) => rows.SelectMany(r => sheet[r]).ToArray();
        var effects = Asset("BossEffectsLakeMaw", (SoulLakeMawFx e) => {
            e.Flow = fx["flow"]; e.Ice = fx["ice"]; e.Splash = fx["splash"]; e.Ward = surge["frozen_ward"];
            e.Radial = Join(surge, "surge_a", "surge_b");
            var pixels = new Texture2D(2, 2);
            try
            {
                pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(e.Flow[0].texture)));
                e.FlowCrops = e.Flow.Select(frame => {
                    var r = frame.rect;
                    int x0 = (int)r.xMax, y0 = (int)r.yMax, x1 = (int)r.x, y1 = (int)r.y;
                    for (int y = (int)r.y; y < r.yMax; y++) for (int x = (int)r.x; x < r.xMax; x++)
                        if (pixels.GetPixel(x, y).a > .2f) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
                    return new Rect((x0 - r.x) / r.width, (y0 - r.y) / r.height, (x1 - x0 + 1) / r.width, (y1 - y0 + 1) / r.height);
                }).ToArray();
                pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(e.Radial[0].texture)));
                e.RadialWidths = e.Radial.Select(frame => {
                    var r = frame.rect; int x0 = (int)r.xMax, x1 = (int)r.x;
                    for (int y = (int)r.y; y < r.yMax; y++) for (int x = (int)r.x; x < r.xMax; x++)
                        if (pixels.GetPixel(x, y).a > .2f) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); }
                    return (x1 - x0 + 1) / r.width;
                }).ToArray();
            }
            finally { UnityEngine.Object.DestroyImmediate(pixels); }
        });
        var frames = basic.Values.Concat(feeding.Values).Concat(pressure.Values).Concat(body.Values).Concat(ultimateSheet.Values).SelectMany(f => f).ToArray();
        var authored = JsonUtility.FromJson<LakePoints>(File.ReadAllText("Docs/Art/LakeMaw/SocketPoints.json")).Items;
        SoulBossAnchor[] Anchors(Func<LakePoint, Vector2> select) => authored.Select(p =>
            SoulBossSpriteImporter.Anchor(frames.Single(f => f.texture.name == p.Sheet && f.name == p.Name), select(p))).ToArray();
        var visual = Asset("BossVisualLakeMaw", (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "run_a", "run_b");
            v.Attack = basic["bite"]; v.Death = basic["death"];
            v.WorldWidth = 7; v.Fps = 12; v.CollisionRadius = .9f;
            v.RepositionDistance = 1.6f; v.RepositionSpeed = 4.2f; v.WalkPushRadius = 0;
            v.Effects = effects; v.Mouths = Anchors(p => p.Mouth);
            v.Sockets = new[] { new SoulBossSocket { Name = "gill", Frames = Anchors(p => p.Gill) },
                new SoulBossSocket { Name = "barbel", Frames = Anchors(p => p.Barbel) },
                new SoulBossSocket { Name = "ward", Frames = Anchors(p => p.Center) } };
        });

        SoulTelegraphData Make(string id, string title, SoulLakeMawMove kind, Sprite[] animation, int prepare, int recover,
            SoulAreaShape shape, SoulAreaAnchor anchor, float size, float width, float wind, float active, float recovery,
            float power, float range, SoulPatternFavor favor, int gap = 0, int zones = 1)
        {
            var old = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphLakeMaw_" + id + ".asset");
            if (old != null) { size = old.Size; width = old.Width; wind = old.WindUp; }
            var skill = Asset("BossSkillLakeMaw_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_lake_" + id; s.SkillName = title;
                s.Description = kind == SoulLakeMawMove.Ward ? "얼음 수막으로 몸을 감싸고, 공격을 적중시킨 적에게 빙결로 반격합니다."
                    : kind == SoulLakeMawMove.Ultimate ? "주변을 빨아들인 뒤 세 번의 전방위 수압 파동으로 호수 전체를 뒤집습니다."
                    : title + ": 호수의 주인이 물과 냉기로 전열을 흔듭니다.";
                s.Trigger = SoulTrigger.InRange; s.Range = range; s.Cooldown = kind == SoulLakeMawMove.Ward ? 12 : 0;
                s.BookTier = 0; s.Costs = Array.Empty<SoulResourceCost>();
                s.Damage = Value(0, Term(StatType.Attack, power));
                bool physical = kind == SoulLakeMawMove.Intake || kind == SoulLakeMawMove.Roll || kind == SoulLakeMawMove.Whisker;
                s.DamageSchool = physical ? SoulDamageSchool.Physical : SoulDamageSchool.Magic;
                s.DamageKind = physical ? SoulDamageKind.Impact : SoulDamageKind.Cold;
                s.Line = shape != SoulAreaShape.Circle; s.Burst = !s.Line; s.Radius = Value(size);
                s.Status = kind == SoulLakeMawMove.Frost ? Afflict(SoulStatus.Freeze, 1, 1) : new SoulStatusApply();
                s.RetaliationStatus = kind == SoulLakeMawMove.Ward ? Afflict(SoulStatus.Freeze, 1, 1.5f) : new SoulStatusApply();
                s.Knockback = kind == SoulLakeMawMove.Jet ? 1.3f : kind == SoulLakeMawMove.Ultimate ? 2 : kind == SoulLakeMawMove.Roll ? .8f : 0;
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Nova;
                s.Duration = Value(kind == SoulLakeMawMove.Ward ? 6 : 0);
                s.SelfBuffs = kind == SoulLakeMawMove.Ward ? new[] {
                    new SoulBuffEffect { Stat = StatType.Armor, Amount = Value(0, Term(StatType.Armor, .4f)) },
                    new SoulBuffEffect { Stat = StatType.MagicResist, Amount = Value(.2f) } } : Array.Empty<SoulBuffEffect>();
            });
            string path = DataPath + "/BossActionLakeMaw_" + id + ".asset";
            var action = AssetDatabase.LoadAssetAtPath<SoulLakeMawActionData>(path);
            if (action == null)
            {
                action = ScriptableObject.CreateInstance<SoulLakeMawActionData>(); AssetDatabase.CreateAsset(action, path);
                action.PrepareFrames = prepare; action.RecoveryFrames = recover;
                action.ActiveTime = active; action.Recovery = recovery;
                action.OriginForward = anchor == SoulAreaAnchor.Forward && kind != SoulLakeMawMove.Roll ? 2 : 0;
                action.PulseInterval = kind == SoulLakeMawMove.Roll ? .025f : kind == SoulLakeMawMove.Frost ? .45f
                    : kind == SoulLakeMawMove.Intake || kind == SoulLakeMawMove.Ultimate ? .1f : 0;
                action.PullDistance = kind == SoulLakeMawMove.Whisker ? 2.3f : 2;
                action.SuckTime = kind == SoulLakeMawMove.Ultimate ? .8f : .5f;
                action.FollowLead = kind == SoulLakeMawMove.Ultimate ? 1.2f : 1;
                action.FollowSize = kind == SoulLakeMawMove.Ultimate ? 5 : 4.5f;
                action.FollowWidth = kind == SoulLakeMawMove.Ultimate ? 0 : 120;
                action.Move = kind == SoulLakeMawMove.Roll ? SoulBossMove.Charge : SoulBossMove.None;
                action.Travel = 4; action.ContactReach = 1.8f; action.HitEachTargetOnce = true;
            }
            action.Kind = kind; action.Skill = skill; action.Frames = animation;
            skill.CastTime = wind + action.ActiveTime + action.Recovery;
            EditorUtility.SetDirty(action); EditorUtility.SetDirty(skill);
            return Asset("TelegraphLakeMaw_" + id, (SoulTelegraphData t) => {
                t.Id = "lake_" + id; t.SkillName = title; t.Action = action; t.Shape = shape; t.Anchor = anchor;
                t.Size = size; t.Width = width; t.WindUp = wind; t.Rest = .35f; t.Zones = zones;
                t.TriggerRange = old != null ? old.TriggerRange : range;
                t.Damage = skill.Damage; t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind; t.Status = skill.Status;
                t.Worth = kind == SoulLakeMawMove.Ward ? .55f : 1; t.Favor = favor; t.MaxGap = gap;
            });
        }
        var intake = Make("intake", "흡입 포식", SoulLakeMawMove.Intake, Join(feeding, "intake_a", "intake_b", "intake_c", "intake_d"), 4, 4,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 7.5f, 140, 1, 1.7f, .65f, .45f, 10, SoulPatternFavor.Close, 4);
        var roll = Make("roll", "옆구리 뒤집기", SoulLakeMawMove.Roll, Join(body, "roll_a", "roll_b", "roll_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 4, 4.6f, .9f, .35f, .65f, .4f, 6, SoulPatternFavor.Close);
        var jet = Make("jet", "수압포", SoulLakeMawMove.Jet, Join(pressure, "jet_a", "jet_b", "jet_c"), 5, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 12, 3.4f, 1.1f, .25f, .7f, .5f, 14, SoulPatternFavor.Far, 5);
        var frost = Make("frost", "빙결 역류", SoulLakeMawMove.Frost, Join(body, "frost_a", "frost_b", "frost_c"), 5, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 2.5f, 1, 1.3f, 1.15f, .8f, .3f, 14, SoulPatternFavor.Spread, 5, 3);
        var whisker = Make("whisker", "수염 휘감기", SoulLakeMawMove.Whisker, Join(feeding, "whisker_a", "whisker_b", "whisker_c"), 5, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 9, 1.8f, 1, .25f, .8f, .28f, 11, SoulPatternFavor.Spread, 5);
        var ward = Make("ward", "아가미 수막", SoulLakeMawMove.Ward, Join(body, "ward_a", "ward_b"), 4, 3,
            SoulAreaShape.Circle, SoulAreaAnchor.Self, .1f, 1, .8f, .1f, .2f, 0, 12, SoulPatternFavor.Close, 5);
        var ultimate = Make("ultimate", "대역류", SoulLakeMawMove.Ultimate, Join(ultimateSheet, "surge_a", "surge_b", "surge_c", "surge_d"), 4, 2,
            SoulAreaShape.Circle, SoulAreaAnchor.Self, 10.5f, 1, 1.1f, 3.7f, 1, .8f, 13, SoulPatternFavor.Close, 6);
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(4).Boss;
        var bite = Pattern("LakeMawBite", "짧은 입질", SoulPatternCategory.Attack, 1, 1, 3.2f,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .8f)));
        boss.BossVisual = visual; boss.DisplayName = "호수의 주인"; boss.UseMonsterSprite = true; boss.Tint = Color.white;
        boss.Patterns = new[] { bite, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
        boss.ActiveSkills = Array.Empty<SoulActiveSkillData>(); boss.EnrageBuff = Array.Empty<SoulStatBonus>();
        boss.Telegraphs = new[] { intake, roll, jet, frost, whisker, ward, ultimate };
        boss.EnrageTelegraphs = new[] { ultimate, frost, intake, whisker, roll, jet, ward }; boss.Portrait = basic["idle"][0];
        EditorUtility.SetDirty(boss); AssetDatabase.SaveAssets();
        AwakenPortalBoss(4); // the boss portal's full-grown one
        Debug.Log("LAKE MAW APPLIED: floor 4, 112 body frames, seven actions and freezing upwells.");
    }
}
