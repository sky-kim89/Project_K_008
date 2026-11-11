using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static Dictionary<string, Sprite[]> ToadSheet(string name, string[] rows, bool effects = false)
    {
        string path = "Assets/_project/Editor/BossSprites/ToadLord" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Art/ToadLord/Sources/" + name + ".png";
            spec.OutputPath = "Assets/_project/3.Textures/Bosses/ToadLord/" + name + ".png";
            spec.Columns = 4; spec.Rows = rows;
            var source = new Texture2D(2, 2);
            try { source.LoadImage(File.ReadAllBytes(spec.SourcePath)); spec.PixelScale = (effects ? .8f : .9f) * 1024 / source.width; }
            finally { UnityEngine.Object.DestroyImmediate(source); }
            spec.CellSize = effects ? new Vector2Int(256, 256) : new Vector2Int(288, 288);
            spec.PixelsPerUnit = 32; spec.MinOpaquePixels = 4000; spec.FitToCell = false;
            spec.MirrorHorizontal = !effects;
            AssetDatabase.CreateAsset(spec, path);
        }
        return effects ? SoulBossSpriteImporter.ImportGrid(spec) : SoulBossSpriteImporter.Import(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "2층 늪의 군주 제작·적용")]
    public static void ApplyToadLord()
    {
        Directory.CreateDirectory("Assets/_project/Editor/BossSprites"); AssetDatabase.Refresh();
        var basic = ToadSheet("Base", new[] { "idle", "ready", "walk_a", "walk_b", "shove", "death" });
        var tongue = ToadSheet("Tongue", new[] { "harpoon_a", "harpoon_b", "harpoon_c", "sweep_a", "sweep_b", "sweep_c", "sweep_d" });
        var legs = ToadSheet("Legs", new[] { "leap_a", "leap_b", "leap_c", "leap_d", "kick_a", "kick_b", "kick_c" });
        var spore = ToadSheet("Spore", new[] { "spit_a", "spit_b", "spit_c", "spores_a", "spores_b", "spores_c" });
        var bloom = ToadSheet("Bloom", new[] { "bloom_a", "bloom_b", "bloom_c", "bloom_d", "bloom_e" });
        var landing = ToadSheet("Landing", new[] { "land_a", "land_b" });
        var fx = ToadSheet("Effects", new[] { "tongue", "acid", "spore", "bloom", "mud" }, true);
        var impact = ToadSheet("Impact", new[] { "land", "spore" }, true);
        var bomb = ToadSheet("SporeBomb", new[] { "pod", "burst_a", "burst_b" }, true);
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, params string[] rows) => rows.SelectMany(r => sheet[r]).ToArray();
        var effects = Asset("BossEffectsToadLord", (SoulToadFx e) => {
            e.Tongue = fx["tongue"]; e.Acid = fx["acid"]; e.Spore = fx["spore"]; e.Mud = fx["mud"];
            e.Crops = fx.Values.SelectMany(s => s).Select(SpriteOpaqueRect).ToArray();
            SetToadImpact(e, impact);
            SetToadBomb(e, bomb);
        });
        var frames = basic.Values.Concat(tongue.Values).Concat(legs.Values).Concat(spore.Values).Concat(bloom.Values).SelectMany(a => a).ToArray();
        var mouths = ToadMouths(frames);
        var visual = Asset("BossVisualToadLord", (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "walk_a", "walk_b");
            v.Attack = basic["shove"]; v.Death = basic["death"]; v.WorldWidth = 6.6f; v.Fps = 10;
            v.ShadowSize = new Vector2(5.1f, 1.7f);
            v.CollisionRadius = .85f; v.RepositionDistance = 1.4f; v.RepositionSpeed = 3.6f; v.WalkPushRadius = 0;
            v.Effects = effects; v.Mouths = mouths;
            v.Sockets = new[] { new SoulBossSocket { Name = "back", Frames = frames.Select(f => {
                Rect r = SpriteOpaqueRect(f); var p = new Vector2((r.x + r.width * .43f) * f.rect.width, (r.y + r.height * .8f) * f.rect.height);
                return SoulBossSpriteImporter.Anchor(f, p);
            }).ToArray() } };
        });
        var pool = Asset("BossSkillToadLord_pool", (SoulActiveSkillData s) => {
            s.SoulId = "boss_toad_pool"; s.SkillName = "독액 웅덩이"; s.Damage = Value(0, Term(StatType.Attack, .15f));
            s.DamageSchool = SoulDamageSchool.Physical; s.DamageKind = SoulDamageKind.Poison;
            s.Field = SoulFieldKind.Hazard; s.Radius = Value(2); s.Duration = Value(4); s.Costs = Array.Empty<SoulResourceCost>();
            s.Status = new SoulStatusApply(); s.BookTier = 0;
        });

        SoulTelegraphData Make(string id, string title, SoulToadMove kind, Sprite[] body, int prepare, int recover,
            SoulAreaShape shape, SoulAreaAnchor anchor, float size, float width, float wind, float active, float recovery,
            float power, float range, float cooldown, SoulPatternFavor favor, int gap)
        {
            var old = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphToadLord_" + id + ".asset");
            var skill = Asset("BossSkillToadLord_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_toad_" + id; s.SkillName = title; s.Description = title + ": 늪의 군주가 긴 혀와 거체, 등 포자낭으로 공격합니다.";
                s.Trigger = SoulTrigger.InRange; s.Range = old != null ? old.TriggerRange : range;
                s.Cooldown = cooldown; s.BookTier = 0; s.Costs = Array.Empty<SoulResourceCost>();
                s.Damage = Value(0, Term(StatType.Attack, power)); s.DamageSchool = SoulDamageSchool.Physical;
                s.DamageKind = kind == SoulToadMove.Spit || kind == SoulToadMove.Spores || kind == SoulToadMove.Bloom ? SoulDamageKind.Poison : SoulDamageKind.Impact;
                s.Line = shape != SoulAreaShape.Circle; s.Burst = !s.Line; s.Radius = Value(old != null ? old.Size : size);
                s.Status = kind == SoulToadMove.Spores ? Afflict(SoulStatus.Poison, 1, 3) : new SoulStatusApply();
                s.Pull = kind == SoulToadMove.Harpoon ? 1.5f : 0;
                s.Knockback = kind == SoulToadMove.Kick ? 1.5f : kind == SoulToadMove.Leap ? 1 : 0;
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Nova;
            });
            string path = DataPath + "/BossActionToadLord_" + id + ".asset";
            var action = AssetDatabase.LoadAssetAtPath<SoulToadActionData>(path);
            if (action == null)
            {
                action = ScriptableObject.CreateInstance<SoulToadActionData>(); AssetDatabase.CreateAsset(action, path);
                action.PrepareFrames = prepare; action.RecoveryFrames = recover; action.ActiveTime = active; action.Recovery = recovery;
                action.PulseInterval = kind == SoulToadMove.Harpoon || kind == SoulToadMove.Sweep ? .025f : 0;
                action.Move = kind == SoulToadMove.Leap ? SoulBossMove.Leap : SoulBossMove.None;
                action.HitAtEnd = kind == SoulToadMove.Leap || kind == SoulToadMove.Harpoon; action.Travel = 6; action.JumpHeight = 3.2f;
                action.Reverse = kind == SoulToadMove.Kick;
                action.OpenStart = kind == SoulToadMove.Sweep ? 6 : 4; action.OpenEnd = kind == SoulToadMove.Sweep ? 8 : 7;
                if (kind == SoulToadMove.Harpoon) { action.TongueTime = active; action.TongueRetract = .09f; action.PulseInterval = 0; }
            }
            action.Kind = kind; action.Skill = skill; action.Frames = body; action.PoolSkill = pool;
            skill.CastTime = (old != null ? old.WindUp : wind) + action.ActiveTime + action.Recovery;
            EditorUtility.SetDirty(action); EditorUtility.SetDirty(skill);
            return Asset("TelegraphToadLord_" + id, (SoulTelegraphData t) => {
                t.Id = "toad_" + id; t.SkillName = title; t.Action = action; t.Shape = shape; t.Anchor = anchor;
                if (old == null) { t.Size = size; t.Width = width; t.WindUp = wind; t.TriggerRange = range; t.Rest = .65f; }
                t.Damage = skill.Damage; t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind; t.Status = skill.Status;
                t.Favor = favor; t.MaxGap = gap; t.Worth = 1;
            });
        }
        var harpoon = Make("harpoon", "혀 작살", SoulToadMove.Harpoon, Join(tongue, "harpoon_a", "harpoon_b", "harpoon_c"), 4, 4,
            SoulAreaShape.Box, SoulAreaAnchor.Forward, 8, 1.6f, 1.1f, .08f, .35f, .65f, 9, 7, SoulPatternFavor.Far, 4);
        var leap = Make("leap", "이끼 도약", SoulToadMove.Leap, Join(legs, "leap_a", "leap_b", "leap_c", "leap_d").Take(10).Concat(Join(landing, "land_a", "land_b")).ToArray(), 6, 8,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 2.8f, 1, .95f, .45f, .9f, .9f, 10, 9, SoulPatternFavor.Far, 4);
        var kick = Make("kick", "뒷발 걷어차기", SoulToadMove.Kick, Join(legs, "kick_a", "kick_b", "kick_c"), 4, 4,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 4, 100, 1, .2f, .8f, .7f, 5, 5, SoulPatternFavor.Close, 6);
        var spit = Make("spit", "독액 곡사", SoulToadMove.Spit, Join(spore, "spit_a", "spit_b", "spit_c"), 6, 2,
            SoulAreaShape.Circle, SoulAreaAnchor.Target, 2, 1, 1.4f, .15f, .85f, .6f, 11, 6, SoulPatternFavor.Far, 5);
        var spores = Make("spores", "포자 털기", SoulToadMove.Spores, Join(spore, "spores_a", "spores_b", "spores_c"), 4, 4,
            SoulAreaShape.Circle, SoulAreaAnchor.Self, 4, 1, 1.2f, .25f, .8f, .35f, 5, 10, SoulPatternFavor.Close, 5);
        var sweep = Make("sweep", "혀 휩쓸기", SoulToadMove.Sweep, Join(tongue, "sweep_a", "sweep_b", "sweep_c", "sweep_d"), 6, 4,
            SoulAreaShape.Cone, SoulAreaAnchor.Forward, 5.5f, 140, 1.2f, .3f, .85f, .7f, 7, 6, SoulPatternFavor.Close, 5);
        var ultimate = Make("bloom", "늪의 만개", SoulToadMove.Bloom, Join(bloom, "bloom_a", "bloom_b", "bloom_c", "bloom_d", "bloom_e"), 10, 8,
            SoulAreaShape.Circle, SoulAreaAnchor.Self, 6, 1, 2, .15f, 1.2f, 1.15f, 11, 24, SoulPatternFavor.Spread, 7);
        ((SoulToadActionData)ultimate.Action).SpitSkill = spit.Action.Skill;
        EditorUtility.SetDirty(ultimate.Action);
        var shove = Pattern("ToadLordShove", "들이받기", SoulPatternCategory.Attack, 1, 1, 2.7f,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .75f)));
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(2).Boss;
        boss.BossVisual = visual; boss.DisplayName = "늪의 군주"; boss.UseMonsterSprite = true; boss.Tint = Color.white;
        boss.Patterns = new[] { shove, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
        boss.ActiveSkills = Array.Empty<SoulActiveSkillData>(); boss.EnrageBuff = Array.Empty<SoulStatBonus>();
        boss.Telegraphs = new[] { harpoon, leap, kick, spit, spores, sweep, ultimate };
        boss.EnrageTelegraphs = new[] { ultimate, leap, harpoon, sweep, spores, kick, spit }; boss.Portrait = basic["idle"][0];
        EditorUtility.SetDirty(boss); AssetDatabase.SaveAssets();
        AwakenPortalBoss(2); // the boss portal's full-grown one
        Debug.Log("TOAD LORD APPLIED: floor 2, 126 body frames, seven actions.");
    }

    static void SetToadImpact(SoulToadFx effects, Dictionary<string, Sprite[]> impact)
    {
        effects.Mud = impact["land"]; effects.Spore = impact["spore"];
        for (int i = 0; i < 4; i++) { effects.Crops[8 + i] = SpriteOpaqueRect(effects.Spore[i]); effects.Crops[16 + i] = SpriteOpaqueRect(effects.Mud[i]); }
    }

    static void SetToadBomb(SoulToadFx effects, Dictionary<string, Sprite[]> bomb)
    {
        effects.SporeBomb = bomb["pod"].Concat(bomb["burst_a"]).Concat(bomb["burst_b"]).ToArray();
        effects.BombCrops = effects.SporeBomb.Select(SpriteOpaqueRect).ToArray();
    }

    public static void ApplyToadWhipAndBomb()
    {
        var bomb = ToadSheet("SporeBomb", new[] { "pod", "burst_a", "burst_b" }, true);
        var monster = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(2).Boss;
        var art = (SoulToadFx)monster.BossVisual.Effects; SetToadBomb(art, bomb);
        var pattern = monster.Telegraphs.Single(p => ((SoulToadActionData)p.Action).Kind == SoulToadMove.Harpoon);
        var action = (SoulToadActionData)pattern.Action;
        action.ActiveTime = action.TongueTime = .08f; action.TongueRetract = .09f;
        action.TongueReadyLead = .06f;
        action.Recovery = .35f; action.HitAtEnd = true; action.PulseInterval = 0;
        action.Skill.CastTime = pattern.WindUp + action.ActiveTime + action.Recovery;
        EditorUtility.SetDirty(action.Skill); EditorUtility.SetDirty(action); EditorUtility.SetDirty(art); AssetDatabase.SaveAssets();
    }

    // Update presentation only: keep the installed boss's skills, stats and designer-edited combat data.
    public static void ApplyToadPresentation()
    {
        var landing = ToadSheet("Landing", new[] { "land_a", "land_b" });
        var impact = ToadSheet("Impact", new[] { "land", "spore" }, true);
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(2).Boss;
        var art = (SoulToadFx)boss.BossVisual.Effects;
        SetToadImpact(art, impact); boss.BossVisual.ShadowSize = new Vector2(5.1f, 1.7f);
        foreach (var pattern in boss.Telegraphs)
        {
            var action = (SoulToadActionData)pattern.Action;
            if (action.Kind == SoulToadMove.Leap)
            {
                action.Frames = action.Frames.Take(10).Concat(landing["land_a"]).Concat(landing["land_b"]).ToArray();
                action.RecoveryFrames = 8;
            }
            if (action.Kind == SoulToadMove.Harpoon || action.Kind == SoulToadMove.Sweep)
            {
                if (action.Kind == SoulToadMove.Sweep) { action.TongueTime = .12f; action.TongueRetract = .14f; }
                action.OpenStart = action.Kind == SoulToadMove.Sweep ? 6 : 4; action.OpenEnd = action.Kind == SoulToadMove.Sweep ? 8 : 7;
            }
            if (action.Kind == SoulToadMove.Spit) action.SpitFlight = .22f;
            EditorUtility.SetDirty(action);
        }
        EditorUtility.SetDirty(art); EditorUtility.SetDirty(boss.BossVisual); AssetDatabase.SaveAssets();
        ApplyToadWhipAndBomb();
        AwakenPortalBoss(2);
    }

    // Imported-frame coordinates are saved as editable art data; no runtime mouth offsets per skill.
    static SoulBossAnchor[] ToadMouths(Sprite[] frames)
    {
        string path = "Docs/Art/ToadLord/MouthPoints.json";
        if (File.Exists(path)) return SoulBossSpriteImporter.Anchors(path, frames);
        var points = frames.Select(f => {
            Rect crop = SpriteOpaqueRect(f);
            bool open = f.name.StartsWith("harpoon_b") || f.name.StartsWith("sweep_b") || f.name.StartsWith("sweep_c") || f.name.StartsWith("spit_b");
            return new ToadFramePoint { Sheet = f.texture.name, Name = f.name,
                X = (crop.x + crop.width * .86f) * f.rect.width, Y = (crop.y + crop.height * (open ? .43f : .55f)) * f.rect.height };
        }).ToArray();
        File.WriteAllText(path, JsonUtility.ToJson(new ToadFramePoints { Items = points }, true));
        return SoulBossSpriteImporter.Anchors(path, frames);
    }
    [Serializable] sealed class ToadFramePoint { public string Sheet, Name; public float X, Y; }
    [Serializable] sealed class ToadFramePoints { public ToadFramePoint[] Items; }
}
