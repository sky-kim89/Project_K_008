using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static Dictionary<string, Sprite[]> CrystalSheet(string name, string[] rows, bool effects = false)
    {
        string path = "Assets/_project/Editor/BossSprites/CrystalGolem" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Art/CrystalGolem/Sources/" + name + ".png";
            spec.OutputPath = "Assets/_project/3.Textures/Bosses/CrystalGolem/" + name + ".png";
            spec.Columns = 4; spec.Rows = rows;
            var source = new Texture2D(2, 2);
            try { source.LoadImage(File.ReadAllBytes(spec.SourcePath)); spec.PixelScale = (effects ? .8f : .9f) * 1024 / source.width; }
            finally { UnityEngine.Object.DestroyImmediate(source); }
            spec.CellSize = effects ? new Vector2Int(256, 256) : new Vector2Int(304, 288);
            spec.PixelsPerUnit = 32; spec.MinOpaquePixels = 4000; spec.FitToCell = false;
            AssetDatabase.CreateAsset(spec, path);
        }
        return effects ? SoulBossSpriteImporter.ImportGrid(spec) : SoulBossSpriteImporter.Import(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "1층 결정 골렘 제작·적용")]
    public static void ApplyCrystalGolem()
    {
        Directory.CreateDirectory("Assets/_project/Editor/BossSprites"); AssetDatabase.Refresh();
        var basic = CrystalSheet("Base", new[] { "idle", "ready", "walk_a", "walk_b", "swipe", "death" });
        var offense = CrystalSheet("Offense", new[] { "hammer_a", "hammer_b", "hammer_c", "lance_a", "lance_b", "lance_c" });
        var fields = CrystalSheet("Fields", new[] { "volley_a", "volley_b", "volley_c", "growth_a", "growth_b", "growth_c" });
        var motion = CrystalSheet("Motion", new[] { "shove_a", "shove_b", "shove_c", "reform_a", "reform_b", "reform_c", "reform_d" });
        var ultimate = CrystalSheet("Ultimate", new[] { "sixfold_a", "sixfold_b", "sixfold_c", "sixfold_d", "sixfold_e" });
        var fx = CrystalSheet("Effects", new[] { "spear", "shard", "impact", "pillar", "debris", "ridge" }, true);
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, params string[] rows) => rows.SelectMany(r => sheet[r]).ToArray();
        var effects = Asset("BossEffectsCrystalGolem", (SoulCrystalGolemFx e) => {
            e.Frames = fx.Values.SelectMany(a => a).ToArray(); e.Crops = e.Frames.Select(SpriteOpaqueRect).ToArray();
        });
        var frames = basic.Values.Concat(offense.Values).Concat(fields.Values).Concat(motion.Values).Concat(ultimate.Values).SelectMany(a => a).ToArray();
        var visual = Asset("BossVisualCrystalGolem", (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "walk_a", "walk_b");
            v.Attack = basic["swipe"]; v.Death = basic["death"]; v.WorldWidth = 6.3f; v.Fps = 10;
            v.ShadowSize = new Vector2(4.6f, 1.6f); v.CollisionRadius = .85f;
            v.RepositionDistance = 1.2f; v.RepositionSpeed = 3.2f; v.WalkPushRadius = 0; v.Effects = effects;
            v.Sockets = new[] { CrystalSocket("core", frames, new Vector2(.56f, .46f)),
                CrystalSocket("shoulder", frames, new Vector2(.70f, .64f)), CrystalSocket("fore", frames, new Vector2(.85f, .15f)) };
        });

        SoulTelegraphData Make(string id, string title, SoulCrystalMove kind, Sprite[] body, int prepare, int recover,
            SoulAreaShape shape, SoulAreaAnchor anchor, float size, float width, float wind, float active, float recovery,
            float power, float range, float cooldown, SoulPatternFavor favor, int gap)
        {
            var old = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphCrystalGolem_" + id + ".asset");
            var skill = Asset("BossSkillCrystalGolem_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_crystal_" + id; s.SkillName = title; s.Description = title + ": 결정 골렘이 자신의 결정 육체를 분리하고 파쇄하며 공격합니다.";
                s.Trigger = SoulTrigger.InRange; s.Range = old != null ? old.TriggerRange : range; s.Cooldown = cooldown;
                s.BookTier = 0; s.Costs = Array.Empty<SoulResourceCost>(); s.Damage = Value(0, Term(StatType.Attack, power));
                s.DamageSchool = SoulDamageSchool.Physical; s.DamageKind = kind == SoulCrystalMove.Hammer || kind == SoulCrystalMove.Shove ? SoulDamageKind.Impact : SoulDamageKind.Stone;
                s.Line = shape != SoulAreaShape.Circle; s.Burst = !s.Line; s.Radius = Value(old != null ? old.Size : size);
                s.Status = new SoulStatusApply(); s.Knockback = kind == SoulCrystalMove.Hammer ? .6f : kind == SoulCrystalMove.Shove ? 1.2f : kind == SoulCrystalMove.Sixfold ? .7f : 0;
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Nova;
                s.Duration = Value(kind == SoulCrystalMove.Reform ? 4 : 0);
                s.SelfBuffs = kind == SoulCrystalMove.Reform ? new[] { new SoulBuffEffect { Stat = StatType.Armor, Amount = Value(0, Term(StatType.Armor, .35f)) } } : Array.Empty<SoulBuffEffect>();
            });
            string path = DataPath + "/BossActionCrystalGolem_" + id + ".asset";
            var action = AssetDatabase.LoadAssetAtPath<SoulCrystalGolemActionData>(path);
            if (action == null)
            {
                action = ScriptableObject.CreateInstance<SoulCrystalGolemActionData>(); AssetDatabase.CreateAsset(action, path);
                action.PrepareFrames = prepare; action.RecoveryFrames = recover; action.ActiveTime = active; action.Recovery = recovery;
                action.OriginForward = kind == SoulCrystalMove.Lance || kind == SoulCrystalMove.Volley ? .65f : 0;
                action.PulseInterval = kind == SoulCrystalMove.Lance || kind == SoulCrystalMove.Volley || kind == SoulCrystalMove.Shove ? .025f : 0;
                action.HitAtEnd = kind == SoulCrystalMove.Hammer; action.HitEachTargetOnce = true;
                action.Move = kind == SoulCrystalMove.Shove ? SoulBossMove.Charge : SoulBossMove.None; action.Travel = 2; action.ContactReach = 1.3f;
                action.ProjectileLength = kind == SoulCrystalMove.Volley ? 1.4f : 2.2f;
            }
            action.Kind = kind; action.Skill = skill; action.Frames = body;
            skill.CastTime = (old != null ? old.WindUp : wind) + action.ActiveTime + action.Recovery;
            EditorUtility.SetDirty(action); EditorUtility.SetDirty(skill);
            return Asset("TelegraphCrystalGolem_" + id, (SoulTelegraphData t) => {
                t.Id = "crystal_" + id; t.SkillName = title; t.Action = action; t.Shape = shape; t.Anchor = anchor;
                if (old == null) { t.Size = size; t.Width = width; t.WindUp = wind; t.TriggerRange = range; t.Rest = .7f; }
                t.Damage = skill.Damage; t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind; t.Status = skill.Status;
                t.Favor = favor; t.MaxGap = gap; t.Worth = kind == SoulCrystalMove.Reform ? .65f : 1;
            });
        }
        var hammer = Make("hammer", "결정 망치", SoulCrystalMove.Hammer, Join(offense, "hammer_a", "hammer_b", "hammer_c"), 6, 4,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 4, 90, 1.15f, .14f, .65f, .85f, 5, 5, SoulPatternFavor.Close, 4);
        var lance = Make("lance", "수정 창", SoulCrystalMove.Lance, Join(offense, "lance_a", "lance_b", "lance_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 8, 1.5f, 1.2f, .2f, .7f, .75f, 9, 6, SoulPatternFavor.Far, 4);
        var volley = Make("volley", "파편 일제사", SoulCrystalMove.Volley, Join(fields, "volley_a", "volley_b", "volley_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 8, 1.1f, 1.3f, .3f, .7f, .65f, 10, 8, SoulPatternFavor.Spread, 5);
        var growth = Make("growth", "광맥 융기", SoulCrystalMove.Growth, Join(fields, "growth_a", "growth_b", "growth_c"), 5, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 1.8f, 1, 1.4f, .25f, .65f, .7f, 10, 9, SoulPatternFavor.Spread, 5);
        var shove = Make("shove", "갑각 밀치기", SoulCrystalMove.Shove, Join(motion, "shove_a", "shove_b", "shove_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 4.6f, 2.8f, 1.1f, .3f, .65f, .6f, 3.2f, 6, SoulPatternFavor.Close, 5);
        var reform = Make("reform", "결정 재결합", SoulCrystalMove.Reform, Join(motion, "reform_a", "reform_b", "reform_c", "reform_d"), 8, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Self, 1, 1, .65f, .15f, .5f, 0, 10, 15, SoulPatternFavor.Close, 6);
        var sixfold = Make("sixfold", "육방 파쇄", SoulCrystalMove.Sixfold, Join(ultimate, "sixfold_a", "sixfold_b", "sixfold_c", "sixfold_d", "sixfold_e"), 8, 8,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 8, 1.6f, 2, .18f, 1.2f, 1, 10, 24, SoulPatternFavor.Spread, 7);
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(1).Boss;
        var swipe = Pattern("CrystalGolemSwipe", "암석 후리기", SoulPatternCategory.Attack, 1, 1, 2.8f,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .7f)));
        boss.BossVisual = visual; boss.DisplayName = "결정 골렘"; boss.UseMonsterSprite = true; boss.Tint = Color.white;
        boss.Patterns = new[] { swipe, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
        boss.ActiveSkills = Array.Empty<SoulActiveSkillData>(); boss.EnrageBuff = Array.Empty<SoulStatBonus>();
        boss.Telegraphs = new[] { hammer, lance, volley, growth, shove, reform, sixfold };
        boss.EnrageTelegraphs = new[] { sixfold, lance, hammer, growth, shove, volley, reform }; boss.Portrait = basic["idle"][0];
        EditorUtility.SetDirty(boss); AssetDatabase.SaveAssets();
        AwakenPortalBoss(1); // the boss portal's full-grown one
        Debug.Log("CRYSTAL GOLEM APPLIED: floor 1, 120 body frames, seven actions.");
    }

    static SoulBossSocket CrystalSocket(string name, Sprite[] frames, Vector2 fraction)
    {
        string path = "Docs/Art/CrystalGolem/" + name + "Points.json";
        if (!File.Exists(path))
        {
            var points = frames.Select(f => {
                Rect crop = SpriteOpaqueRect(f);
                return new CrystalFramePoint { Sheet = f.texture.name, Name = f.name,
                    X = (crop.x + crop.width * fraction.x) * f.rect.width, Y = (crop.y + crop.height * fraction.y) * f.rect.height };
            }).ToArray();
            File.WriteAllText(path, JsonUtility.ToJson(new CrystalFramePoints { Items = points }, true));
        }
        return new SoulBossSocket { Name = name, Frames = SoulBossSpriteImporter.Anchors(path, frames) };
    }
    [Serializable] sealed class CrystalFramePoint { public string Sheet, Name; public float X, Y; }
    [Serializable] sealed class CrystalFramePoints { public CrystalFramePoint[] Items; }
}
