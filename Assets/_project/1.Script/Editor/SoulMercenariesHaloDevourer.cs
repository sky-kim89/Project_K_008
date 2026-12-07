using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    const string HaloArt = "Assets/_project/3.Textures/Bosses/HaloDevourer";
    [Serializable] sealed class HaloEyes { public Vector2[] Pixels; }

    static Dictionary<string, Sprite[]> HaloSheet(string name, string[] rows, float initialScale)
    {
        const string folder = "Assets/_project/Editor/BossSprites";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        string path = folder + "/Halo" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Art/HaloDevourer/Sources/" + name + ".png";
            spec.OutputPath = HaloArt + "/" + name + ".png";
            spec.Columns = 4; spec.Rows = rows; spec.CellSize = new Vector2Int(192, 192);
            spec.PixelScale = initialScale; spec.PixelsPerUnit = 32; spec.MinOpaquePixels = 500;
            spec.FitToCell = false;
            AssetDatabase.CreateAsset(spec, path);
        }
        return SoulBossSpriteImporter.Import(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "7층 성환의 포식자 제작·적용")]
    public static void ApplyHaloDevourer()
    {
        var basic = HaloSheet("Base", new[] { "idle", "ready", "run_a", "run_b", "attack", "death" }, .5f);
        var actions = HaloSheet("Actions", new[] { "combo_a", "combo_b", "eye_a", "eye_b" }, .41f);
        var seals = HaloSheet("Seals", new[] { "seal_a", "seal_b", "unbound_a", "unbound_b" }, .41f);
        var melee = HaloSheet("Melee", new[] { "combo_a", "combo_b", "combo_c", "cross_a", "cross_b", "cross_c" }, .5f);
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, string a, string b) => sheet[a].Concat(sheet[b]).ToArray();
        var comboFrames = Join(melee, "combo_a", "combo_b").Concat(melee["combo_c"]).ToArray();
        var crossFrames = Join(melee, "cross_a", "cross_b").Concat(melee["cross_c"]).ToArray();
        var effects = Asset("BossEffectsHaloDevourer", (SoulHaloDevourerFx fx) => { });
        // The eye the judgement beam leaves from: one authored point per eye frame (pixels of the imported cell).
        var eyeFrames = Join(actions, "eye_a", "eye_b");
        var eyePoints = JsonUtility.FromJson<HaloEyes>(File.ReadAllText("Docs/Art/HaloDevourer/EyePoints.json")).Pixels;
        if (eyePoints.Length != eyeFrames.Length) throw new InvalidOperationException("Author one eye anchor per eye animation frame.");
        // The same drawing at two sizes: the boss portal's full grown, the dungeon's a little smaller.
        SoulBossVisualData HaloVisual(string file, float scale) => Asset(file, (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "run_a", "run_b");
            v.Attack = new[] { comboFrames[0], comboFrames[2], comboFrames[3], comboFrames[4] }; v.Death = basic["death"]; v.Effects = effects;
            v.WorldWidth = 10 * scale; v.Fps = 12; v.CollisionRadius = 1.15f * scale;
            v.RepositionDistance = 1.8f; v.RepositionSpeed = 6.5f;
            v.WalkPushRadius = 0; v.Mouth = new Vector2(1.8f, 2.3f) * scale;
            v.Mouths = eyeFrames.Select((f, i) => SoulBossSpriteImporter.Anchor(f, eyePoints[i])).ToArray();
        });
        var visual = HaloVisual("BossVisualHaloDevourer", .85f);
        var greatVisual = HaloVisual("BossVisualHaloDevourerGreat", 1);
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(7).Boss;
        var droneClaw = Pattern("HaloDroneClaw", "군체 발톱", SoulPatternCategory.Attack, .5f, .8f, 1.3f,
            SoulDamageSchool.Physical, SoulDamageKind.Slash, Value(0, Term(StatType.Attack, .65f)));
        var droneVisual = Asset("BossVisualHaloDrone", (SoulBossVisualData v) => {
            v.Idle = visual.Idle; v.Ready = visual.Ready; v.Run = visual.Run; v.Attack = visual.Attack; v.Death = visual.Death;
            v.WorldWidth = 1.6f; v.Fps = 16; v.CollisionRadius = .2f; v.RepositionDistance = 0; v.RepositionSpeed = 5.8f;
            v.Mouths = visual.Mouths; v.Mouth = visual.Mouth * (v.WorldWidth / visual.WorldWidth); v.Effects = effects;
        });
        var drone = Asset("MonsterHaloDrone", (SoulMonsterData m) => {
            m.Id = "halo_drone"; m.DisplayName = "성환 파편기"; m.BossVisual = droneVisual; m.UseMonsterSprite = true;
            m.Height = .9f; m.Weight = 18; m.Tint = Color.white; m.Guardian = m.Elite = false; m.HoverRadius = 5;
            m.Stats = boss.Stats.Select(b => Bonus(b.Stat, b.Value * (b.Stat == StatType.Attack ? .25f : .1f)))
                .Concat(new[] { Bonus(StatType.MoveSpeed, 2) }).ToArray();
            m.Patterns = new[] { droneClaw, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
            m.Telegraphs = m.EnrageTelegraphs = Array.Empty<SoulTelegraphData>(); m.ActiveSkills = Array.Empty<SoulActiveSkillData>();
            m.DroppedSoul = null; m.Experience = m.Gold = 0; m.Portrait = visual.Idle[0];
        });
        SoulTelegraphData Make(string id, string title, Sprite[] frames, SoulAreaShape shape, SoulAreaAnchor anchor,
            float size, float width, float windup, float active, float recovery, float power, float interval = 0, int zones = 1,
            SoulBossAreaStep[] steps = null)
        {
            string actionPath = DataPath + "/BossActionHalo_" + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<SoulBossActionData>(actionPath);
            var oldWarning = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphHalo_" + id + ".asset");
            if (existing != null) { active = existing.ActiveTime; recovery = existing.Recovery; interval = existing.PulseInterval; }
            if (oldWarning != null) { windup = oldWarning.WindUp; size = oldWarning.Size; width = oldWarning.Width; zones = oldWarning.Zones; }
            var skill = Asset("BossSkillHalo_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_halo_" + id; s.SkillName = title; s.Description = "성환의 포식자의 권능";
                s.Trigger = SoulTrigger.InRange; s.Range = 20; s.CastTime = windup + active + recovery;
                s.Costs = Array.Empty<SoulResourceCost>(); s.Cooldown = 0;
                s.DamageSchool = id == "combo" ? SoulDamageSchool.Physical : SoulDamageSchool.Magic;
                s.DamageKind = id == "combo" ? SoulDamageKind.Impact : SoulDamageKind.Arcane;
                s.Damage = Value(0, Term(StatType.Attack, power)); s.Line = id == "eye" || id == "resonance";
                s.Radius = Value(size); s.Burst = !s.Line; s.Status = new SoulStatusApply();
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Sigil;
            });
            SoulBossActionData motion = existing;
            bool created = motion == null;
            if (motion == null)
            {
                motion = id == "deploy" ? ScriptableObject.CreateInstance<SoulBossDropActionData>()
                    : id == "resonance" ? ScriptableObject.CreateInstance<SoulBossResonanceActionData>()
                    : steps != null ? ScriptableObject.CreateInstance<SoulBossSequenceActionData>() : ScriptableObject.CreateInstance<SoulBossActionData>();
                AssetDatabase.CreateAsset(motion, actionPath);
                motion.Skill = skill; motion.Frames = frames; motion.PrepareFrames = 3; motion.RecoveryFrames = 1;
                motion.ActiveTime = active; motion.Recovery = recovery; motion.PulseInterval = interval;
                motion.OriginForward = id == "eye" ? 2.1f : 0;
                if (motion is SoulBossSequenceActionData sequence) sequence.Steps = steps;
            }
            if (motion is SoulBossDropActionData drop && drop.Minion == null) drop.Minion = drone;
            if (motion is SoulBossSequenceActionData sequenceMotion && (created || motion.Frames.Length != frames.Length))
            {
                sequenceMotion.Steps = steps;
                motion.Recovery = id == "combo" ? .9f : .85f;
                motion.ActiveTime = id == "combo" ? 1.2f : .28f;
                motion.PrepareFrames = id == "combo" ? 3 : 5; motion.RecoveryFrames = id == "combo" ? 2 : 4;
                sequenceMotion.HitTimes = id == "combo" ? new[] { 0f, .4f, 1.05f } : new[] { 0f, 0f };
                sequenceMotion.ActiveFrameTimes = id == "combo" ? new[] { 0f, .1f, .25f, .4f, .55f, .8f, 1.05f } : Array.Empty<float>();
                motion.HitEachTargetOnce = id == "cross";
                active = motion.ActiveTime; recovery = motion.Recovery;
                skill.CastTime = windup + active + recovery; EditorUtility.SetDirty(skill);
            }
            motion.Skill = skill; motion.Frames = frames;
            EditorUtility.SetDirty(motion);
            return Asset("TelegraphHalo_" + id, (SoulTelegraphData t) => {
                t.Id = "halo_" + id; t.SkillName = title; t.Action = motion;
                t.Shape = shape; t.Anchor = anchor; t.Size = size; t.Width = width; t.WindUp = windup;
                t.Zones = zones; t.Rest = .3f;
                float authoredRange = oldWarning != null ? oldWarning.TriggerRange : 18;
                t.TriggerRange = authoredRange != 18 ? authoredRange : id == "combo" ? 6 : id == "wave" ? 7 : id == "cross" ? 9 : id == "seal" ? 12 : 16;
                t.Damage = skill.Damage; t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind;
            });
        }
        var combo = Make("combo", "봉인팔 삼연격", comboFrames, SoulAreaShape.Box, SoulAreaAnchor.Forward,
            5, 2.8f, 1.1f, 1.2f, .9f, .75f, .4f, steps: new[] {
                new SoulBossAreaStep { Offset = new Vector2(.8f, 1.5f) },
                new SoulBossAreaStep { Offset = new Vector2(.8f, -1.5f), Power = 1.1f },
                new SoulBossAreaStep { Offset = new Vector2(3.6f, 0), OverrideArea = true, Shape = SoulAreaShape.Circle,
                    Anchor = SoulAreaAnchor.Target, Size = 3.6f, Width = 1, Power = 1.6f } });
        var eye = Make("eye", "심판의 안광", Join(actions, "eye_a", "eye_b"), SoulAreaShape.Box, SoulAreaAnchor.Forward,
            14, 2.4f, 1.35f, 1.05f, 1, .13f, .2f);
        var seal = Make("seal", "영혼 봉인", Join(seals, "seal_a", "seal_b"), SoulAreaShape.Circle, SoulAreaAnchor.Target,
            2.5f, 1, 1.6f, .2f, 1.8f, .8f, zones: 2);
        var wave = Make("wave", "성환의 파동", Join(seals, "seal_a", "seal_b"), SoulAreaShape.Ring, SoulAreaAnchor.Self,
            6, 2.8f, 1.5f, .2f, 1.6f, .75f);
        var cross = Make("cross", "성환 교차절단", crossFrames, SoulAreaShape.Box, SoulAreaAnchor.Forward,
            10, 2.6f, 1.4f, .28f, .85f, 1.2f, .1f, steps: new[] {
                new SoulBossAreaStep { Offset = new Vector2(-.04f, -3.54f), Angle = 45 },
                new SoulBossAreaStep { Offset = new Vector2(-.04f, 3.54f), Angle = -45 } });
        var unbound = Make("unbound", "해방된 성소", Join(seals, "unbound_a", "unbound_b"), SoulAreaShape.Circle, SoulAreaAnchor.Target,
            3, 1, 1.8f, .25f, 2.1f, 1.1f, zones: 3);
        var deploy = Make("deploy", "성환 군체 투하", Join(seals, "unbound_a", "unbound_b"), SoulAreaShape.Circle, SoulAreaAnchor.Target,
            .8f, 1, 1.6f, .8f, .7f, .45f);
        var resonance = Make("resonance", "군체 동조 사격", eyeFrames, SoulAreaShape.Box, SoulAreaAnchor.Forward,
            14, 1.8f, 1.5f, .55f, .8f, .18f, .18f);
        var claw = Pattern("HaloBasicClaw", "봉인 발톱", SoulPatternCategory.Attack, 1, 1.1f, 2.4f,
            SoulDamageSchool.Physical, SoulDamageKind.Slash, Value(0, Term(StatType.Attack, .9f)));
        // 기여도: arms and the cross for whoever hugs it, the eye for those who keep away, seals on a scattered party;
        // the swarm airdrop opens each phase and comes back at the latest every sixth pattern.
        Weigh(deploy, 1, SoulPatternFavor.Spread, 6); Weigh(eye, 1, SoulPatternFavor.Far); Weigh(resonance, 1, SoulPatternFavor.Far);
        Weigh(combo, 1, SoulPatternFavor.Close); Weigh(cross, 1, SoulPatternFavor.Close); Weigh(wave, 1, SoulPatternFavor.Close);
        Weigh(seal, 1, SoulPatternFavor.Spread); Weigh(unbound, 1.2f, SoulPatternFavor.Spread);
        // The boss portal's 심판의 포식자 carries every pattern; the dungeon's 성환의 포식자 is the same creature, smaller,
        // without the swarm's synchronized fire, opening 광폭화 with the unbound sanctum. Each keeps its own asset.
        void Configure(SoulMonsterData target, SoulBossVisualData look, string title, SoulTelegraphData[] normal, SoulTelegraphData[] enraged, float enrageAttack)
        {
            target.BossVisual = look; target.DisplayName = title; target.UseMonsterSprite = true; target.Tint = Color.white;
            target.Telegraphs = normal; target.EnrageTelegraphs = enraged;
            target.EnrageBuff = enrageAttack > 0 ? new[] { Bonus(StatType.Attack, enrageAttack) } : Array.Empty<SoulStatBonus>();
            target.ActiveSkills = Array.Empty<SoulActiveSkillData>();
            target.Patterns = new[] { claw, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") }; target.Portrait = look.Idle[0];
            EditorUtility.SetDirty(target);
        }
        Configure(boss, visual, "성환의 포식자", new[] { deploy, eye, combo, seal, cross, wave }, new[] { unbound, deploy, cross, combo, eye, seal, wave }, 0);
        var portal = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").ChallengeBosses;
        if (portal.Length >= 7 && portal[6] != null)
            Configure(portal[6], greatVisual, "심판의 포식자", new[] { deploy, eye, combo, resonance, seal, cross, wave },
                new[] { deploy, resonance, cross, combo, unbound, eye, seal, wave }, .1f);
        AssetDatabase.SaveAssets();
        Debug.Log("HALO DEVOURER APPLIED: floor 7, swarm airdrop and resonance, authored triple combo and X cut.");
    }
}
