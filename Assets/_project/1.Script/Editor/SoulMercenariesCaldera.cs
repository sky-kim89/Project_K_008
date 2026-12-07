using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    const string CalderaArt = "Assets/_project/3.Textures/Bosses/CalderaMaw";
    [Serializable] sealed class CalderaPoints { public CalderaPoint[] Items = Array.Empty<CalderaPoint>(); }
    [Serializable] sealed class CalderaPoint
    {
        public string Sheet, Name;
        public Vector2 Mouth, Near, Far, Back0, Back1, Back2, Back3;
    }

    static Dictionary<string, Sprite[]> CalderaSheet(string name, string[] rows, float scale, bool effects = false)
    {
        const string folder = "Assets/_project/Editor/BossSprites";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        string path = folder + "/Caldera" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Art/CalderaMaw/Sources/" + name + ".png";
            spec.OutputPath = CalderaArt + "/" + name + ".png";
            spec.Columns = 4; spec.Rows = rows; spec.PixelScale = scale;
            spec.CellSize = effects ? new Vector2Int(256, 256) : new Vector2Int(256, 208);
            spec.PixelsPerUnit = 32; spec.MinOpaquePixels = effects ? 1 : 4000; spec.FitToCell = false;
            AssetDatabase.CreateAsset(spec, path);
        }
        return effects ? SoulBossSpriteImporter.ImportGrid(spec) : SoulBossSpriteImporter.Import(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "5층 화구의 아귀 제작·적용")]
    public static void ApplyCalderaMaw()
    {
        var basic = CalderaSheet("Base", new[] { "idle", "ready", "run_a", "run_b", "attack", "bite", "death" }, .62f);
        var vents = CalderaSheet("Vents", new[] { "near_a", "near_b", "near_c", "far_a", "far_b", "far_c" }, .58f);
        var claws = CalderaSheet("Claws", new[] { "clamp_a", "clamp_b", "clamp_c", "spit_a", "spit_b", "spit_c" }, .44f);
        var shell = CalderaSheet("Shell", new[] { "shed_a", "shed_b", "shed_c", "open_a", "open_b", "open_c", "open_d" }, .62f);
        var coreSheet = CalderaSheet("Ultimate", new[] { "core_a", "core_b", "core_c", "core_d" }, .44f);
        var pieces = CalderaSheet("Effects", new[] { "jet", "ball", "plate", "blast" }, .55f, true);
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, params string[] rows) => rows.SelectMany(r => sheet[r]).ToArray();
        var effects = Asset("BossEffectsCaldera", (SoulCalderaFx e) => {
            e.Ball = pieces["ball"]; e.Plate = pieces["plate"]; e.Blast = pieces["blast"];
        });
        var bodyFrames = basic.Values.Concat(vents.Values).Concat(claws.Values).Concat(shell.Values).Concat(coreSheet.Values).SelectMany(f => f).ToArray();
        string pointsPath = "Docs/Art/CalderaMaw/SocketPoints.json";
        var authored = File.Exists(pointsPath) ? JsonUtility.FromJson<CalderaPoints>(File.ReadAllText(pointsPath)).Items : Array.Empty<CalderaPoint>();
        Sprite Frame(CalderaPoint p) => bodyFrames.Single(f => f.texture.name == p.Sheet && f.name == p.Name);
        SoulBossAnchor[] Anchors(Func<CalderaPoint, Vector2> select) => authored.Select(p => SoulBossSpriteImporter.Anchor(Frame(p), select(p))).ToArray();
        var visual = Asset("BossVisualCaldera", (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "run_a", "run_b");
            v.Attack = basic["attack"]; v.Death = basic["death"]; v.WorldWidth = 8.5f; v.Fps = 12;
            v.CollisionRadius = .95f; v.RepositionDistance = 1.8f; v.RepositionSpeed = 4.8f; v.WalkPushRadius = 0;
            v.Effects = effects; v.Mouth = new Vector2(1.5f, 1.3f); v.Mouths = Anchors(p => p.Mouth);
            v.Sockets = new[] {
                new SoulBossSocket { Name = "vent_near", Frames = Anchors(p => p.Near) },
                new SoulBossSocket { Name = "vent_far", Frames = Anchors(p => p.Far) },
                new SoulBossSocket { Name = "back_center", Frames = Anchors(p => (p.Back0 + p.Back1 + p.Back2 + p.Back3) * .25f) },
                new SoulBossSocket { Name = "back_0", Frames = Anchors(p => p.Back0) },
                new SoulBossSocket { Name = "back_1", Frames = Anchors(p => p.Back1) },
                new SoulBossSocket { Name = "back_2", Frames = Anchors(p => p.Back2) },
                new SoulBossSocket { Name = "back_3", Frames = Anchors(p => p.Back3) }
            };
        });

        SoulTelegraphData Make(string id, string title, SoulCalderaMove kind, Sprite[] frames, int prepare, int recover,
            SoulAreaShape shape, SoulAreaAnchor anchor, float size, float width, float wind, float active, float recovery,
            float power, float trigger, SoulPatternFavor favor, int gap = 0, int zones = 1)
        {
            var old = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphCaldera_" + id + ".asset");
            if (old != null) { size = old.Size; width = old.Width; wind = old.WindUp; }
            var skill = Asset("BossSkillCaldera_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_caldera_" + id; s.SkillName = title; s.Description = "화구의 아귀의 열압과 갑각";
                s.Trigger = SoulTrigger.InRange; s.Range = trigger; s.Cooldown = 0; s.BookTier = 0;
                s.Costs = Array.Empty<SoulResourceCost>(); s.Damage = Value(0, Term(StatType.Attack, power));
                s.DamageSchool = kind == SoulCalderaMove.Clamp ? SoulDamageSchool.Physical : SoulDamageSchool.Magic;
                s.DamageKind = kind == SoulCalderaMove.Clamp ? SoulDamageKind.Impact : SoulDamageKind.Fire;
                s.Line = shape == SoulAreaShape.Cone; s.Burst = !s.Line; s.Radius = Value(size); s.Status = new SoulStatusApply();
                s.Knockback = kind == SoulCalderaMove.Clamp ? .6f : kind == SoulCalderaMove.Ultimate ? 1 : 0;
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Nova;
            });
            string path = DataPath + "/BossActionCaldera_" + id + ".asset";
            var motion = AssetDatabase.LoadAssetAtPath<SoulCalderaActionData>(path);
            if (motion == null)
            {
                motion = ScriptableObject.CreateInstance<SoulCalderaActionData>(); AssetDatabase.CreateAsset(motion, path);
                motion.PrepareFrames = prepare; motion.RecoveryFrames = recover; motion.ActiveTime = active; motion.Recovery = recovery;
                motion.PulseInterval = kind == SoulCalderaMove.Open ? .65f : kind == SoulCalderaMove.Overdrive ? .1f : 0;
                motion.RecoilDistance = kind == SoulCalderaMove.Shed ? 2 : kind == SoulCalderaMove.Shot ? 1 : kind == SoulCalderaMove.Ultimate ? 2.8f : 2.8f;
                motion.FlightTime = kind == SoulCalderaMove.Ultimate ? .65f : kind == SoulCalderaMove.Shed ? .35f : .55f;
                motion.OriginForward = shape == SoulAreaShape.Cone ? .3f : 0;
            }
            motion.Kind = kind; motion.Skill = skill; motion.Frames = frames;
            motion.FarFrames = kind == SoulCalderaMove.Vent || kind == SoulCalderaMove.Overdrive ? Join(vents, "far_a", "far_b", "far_c") : Array.Empty<Sprite>();
            EditorUtility.SetDirty(motion);
            skill.CastTime = wind + motion.ActiveTime + motion.Recovery; EditorUtility.SetDirty(skill);
            return Asset("TelegraphCaldera_" + id, (SoulTelegraphData t) => {
                t.Id = "caldera_" + id; t.SkillName = title; t.Action = motion; t.Shape = shape; t.Anchor = anchor;
                t.Size = size; t.Width = width; t.WindUp = wind; t.Rest = .25f; t.Zones = zones;
                t.TriggerRange = old != null ? old.TriggerRange : trigger;
                t.Damage = skill.Damage; t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind;
                t.Worth = kind == SoulCalderaMove.Ultimate ? 1.3f : 1; t.Favor = favor; t.MaxGap = gap;
            });
        }
        var ventFrames = Join(vents, "near_a", "near_b", "near_c");
        var vent = Make("vent", "측면 역분사", SoulCalderaMove.Vent, ventFrames, 5, 2,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 5, 65, 1.1f, .85f, .6f, .28f, 6, SoulPatternFavor.Close, 3);
        var clamp = Make("clamp", "도가니 협착", SoulCalderaMove.Clamp, Join(claws, "clamp_a", "clamp_b", "clamp_c"), 6, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 3.2f, 3, .95f, .25f, .65f, .4f, 4, SoulPatternFavor.Close);
        var shot = Make("shot", "용융탄", SoulCalderaMove.Shot, Join(claws, "spit_a", "spit_b", "spit_c"), 4, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 1.8f, 1, 1.4f, .1f, .65f, .4f, 14, SoulPatternFavor.Far);
        var shed = Make("shed", "잔열 탈피", SoulCalderaMove.Shed, Join(shell, "shed_a", "shed_b", "shed_c"), 6, 2,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 1.1f, 1, 2.35f, .15f, .65f, .24f, 12, SoulPatternFavor.Spread, zones: 3);
        var open = Make("open", "화구 개방", SoulCalderaMove.Open, Join(shell, "open_a", "open_b", "open_c", "open_d"), 8, 4,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 5.5f, 45, 1.5f, 1, .8f, .3f, 6.5f, SoulPatternFavor.Close, 4);
        var ultimate = Make("ultimate", "화구 대폭발", SoulCalderaMove.Ultimate, Join(coreSheet, "core_a", "core_b", "core_c", "core_d"), 8, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 4.8f, 1, 2.2f, .15f, 1.2f, .8f, 16, SoulPatternFavor.Spread, 5);
        var overdrive = Make("overdrive", "폭주 역분사", SoulCalderaMove.Overdrive, ventFrames, 5, 2,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 5, 65, 1.05f, 2.4f, .7f, .28f, 6, SoulPatternFavor.Close);
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(5).Boss;
        var claw = Pattern("CalderaClaw", "갑각 집게", SoulPatternCategory.Attack, 1, 1.05f, 2.1f,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .85f)));
        var spawnClaw = Pattern("CalderaSpawnClaw", "작은 집게", SoulPatternCategory.Attack, .5f, .8f, 1.1f,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .65f)));
        var spawnVisual = Asset("BossVisualCalderaSpawn", (SoulBossVisualData v) => {
            v.Idle = visual.Idle; v.Ready = visual.Ready; v.Run = visual.Run; v.Attack = visual.Attack; v.Death = visual.Death;
            v.WorldWidth = 1.6f; v.Fps = 12; v.CollisionRadius = .2f; v.RepositionDistance = 0;
            v.Mouths = visual.Mouths; v.Mouth = visual.Mouth * (v.WorldWidth / visual.WorldWidth);
        });
        var spawn = Asset("MonsterCalderaSpawn", (SoulMonsterData m) => {
            m.Id = "caldera_spawn"; m.DisplayName = "잔열 새끼"; m.BossVisual = spawnVisual; m.UseMonsterSprite = true;
            m.Height = .7f; m.Weight = 12; m.Tint = Color.white; m.Guardian = m.Elite = false; m.HoverRadius = 4.5f;
            m.Stats = boss.Stats.Select(b => Bonus(b.Stat, b.Value * (b.Stat == StatType.Attack ? .25f : .1f)))
                .Concat(new[] { Bonus(StatType.MoveSpeed, 2) }).ToArray();
            m.Patterns = new[] { spawnClaw, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
            m.Telegraphs = m.EnrageTelegraphs = Array.Empty<SoulTelegraphData>();
            m.ActiveSkills = Array.Empty<SoulActiveSkillData>(); m.DroppedSoul = null; m.Experience = m.Gold = 0;
            m.Portrait = visual.Idle[0];
        });
        ((SoulCalderaActionData)shed.Action).ShedMinion = spawn;
        EditorUtility.SetDirty(shed.Action);
        boss.DisplayName = "화구의 아귀"; boss.BossVisual = visual; boss.UseMonsterSprite = true; boss.Tint = Color.white;
        boss.Patterns = new[] { claw, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
        boss.ActiveSkills = Array.Empty<SoulActiveSkillData>(); boss.EnrageBuff = Array.Empty<SoulStatBonus>();
        boss.Telegraphs = new[] { vent, clamp, shot, shed, open, ultimate };
        boss.EnrageTelegraphs = new[] { ultimate, overdrive, vent, open, clamp, shed, shot }; boss.Portrait = basic["idle"][0];
        if (boss.DroppedSoul != null)
        {
            boss.DroppedSoul.OriginMonster = boss.DisplayName;
            EditorUtility.SetDirty(boss.DroppedSoul);
        }
        EditorUtility.SetDirty(boss); AssetDatabase.SaveAssets();
        AwakenPortalBoss(5); // the boss portal's full-grown one
        Debug.Log("CALDERA MAW APPLIED: floor 5, 120 body frames, seven actions including Caldera Detonation.");
    }
}
