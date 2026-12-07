using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    const string DragonArt = "Assets/_project/3.Textures/Bosses/AbyssDragon";
    const int DragonCell = 128;
    const float DragonPpu = 32;

    [Serializable] sealed class DragonPivot { public string Sheet, Name; public float X, Y; }
    [Serializable] sealed class DragonPivotList { public DragonPivot[] Items; }

    static Dictionary<string, Sprite[]> DragonSheet(string sheet, params string[] rows)
    {
        var spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
        try
        {
            spec.SourcePath = "Docs/Art/AbyssDragon/Sources/" + sheet + ".png";
            spec.OutputPath = DragonArt + "/" + sheet + ".png";
            spec.Columns = 8; spec.Rows = rows; spec.CellSize = new Vector2Int(DragonCell, DragonCell);
            var header = File.ReadAllBytes(spec.SourcePath);
            int sourceWidth = header[16] << 24 | header[17] << 16 | header[18] << 8 | header[19];
            spec.PixelScale = DragonCell * .75f * 8 / sourceWidth;
            spec.PixelsPerUnit = DragonPpu; spec.MinOpaquePixels = 1000; spec.FitToCell = true;
            spec.CenterPivot = sheet == "Flight" || sheet == "Flyby";
            return SoulBossSpriteImporter.Import(spec);
        }
        finally { UnityEngine.Object.DestroyImmediate(spec); }
    }

    static Sprite[] DragonWideWalk()
    {
        const string path = "Assets/_project/Editor/BossSprites/AbyssDragonWalk.asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null) throw new InvalidOperationException("보행 가져오기 설정이 없습니다: " + path);
        var frames = SoulBossSpriteImporter.Import(spec);
        return spec.Rows.SelectMany(row => frames[row]).ToArray();
    }

    [MenuItem(ProjectKMenu.SoulDev + "8층 드래곤 제작·적용")]
    public static void ApplyAbyssDragon()
    {
        AssetDatabase.Refresh();
        var allFrames = DragonSheet("Base", "idle", "ready", "run", "attack", "death");
        allFrames["run"] = DragonWideWalk();
        foreach (var pair in DragonSheet("Melee", "bite", "claw", "tail", "hammer")) allFrames.Add(pair.Key, pair.Value);
        foreach (var pair in DragonSheet("Breath", "breath", "sweep", "meteors", "pools")) allFrames.Add(pair.Key, pair.Value);
        foreach (var pair in DragonSheet("Travel", "charge", "gust", "leap", "cataclysm")) allFrames.Add(pair.Key, pair.Value);
        foreach (var pair in DragonSheet("Flight", "rise", "roar")) allFrames.Add(pair.Key, pair.Value);
        foreach (var pair in DragonSheet("Flyby", "flyby", "glide")) allFrames.Add(pair.Key, pair.Value);
        Directory.CreateDirectory("Docs/Art/AbyssDragon");
        var pivots = new DragonPivotList { Items = allFrames.Values.SelectMany(f => f).Select(s => new DragonPivot {
            Sheet = s.texture.name, Name = s.name, X = s.pivot.x / s.rect.width, Y = s.pivot.y / s.rect.height }).ToArray() };
        File.WriteAllText("Docs/Art/AbyssDragon/Frames.js", "window.dragonPivots=" + JsonUtility.ToJson(pivots) + ";");
        var effects = Asset("BossEffectsAbyssDragon", (SoulDragonFx fx) => { });
        var mouths = SoulBossSpriteImporter.Anchors("Docs/Art/AbyssDragon/MouthPoints.json", allFrames.Values.SelectMany(f => f));
        // The same drawing at two sizes: the portal's 종말의 고룡 full grown, the dungeon's 심연의 고룡 a little smaller.
        SoulBossVisualData DragonVisual(string file, float scale) => Asset(file, (SoulBossVisualData v) => {
            v.Effects = effects;
            v.Idle = allFrames["idle"]; v.Ready = allFrames["ready"]; v.Run = allFrames["run"];
            v.Attack = allFrames["attack"]; v.Death = allFrames["death"]; v.WorldWidth = 12 * scale;
            v.Mouth = new Vector2(3.6f, 5.4f) * scale; v.Fps = 16; v.Mouths = mouths;
            v.CollisionRadius = 1.25f * scale; v.RepositionDistance = 6.5f; v.RepositionSpeed = 9.5f;
            v.WalkPushRadius = 2.9f * scale; v.WalkPushDistance = 2.2f; v.WalkStagger = .35f;
        });
        var visual = DragonVisual("BossVisualAbyssDragon", .85f);
        var doomVisual = DragonVisual("BossVisualDoomDragon", 1);
        SoulTelegraphData Action(string id, string title, SoulAreaShape shape, SoulAreaAnchor anchor, float size, float width,
            float windup, float active, float recovery, float power, float interval = 0, SoulBossMove move = SoulBossMove.None,
            float travel = 0, bool reverse = false, bool endHit = false, int zones = 1, float sweep = 0)
        {
            bool air = id == "sky_flame" || id == "sky_bomb";
            if (air)
            {
                var configuredWarning = AssetDatabase.LoadAssetAtPath<SoulTelegraphData>(DataPath + "/TelegraphDragon_" + id + ".asset");
                var configuredMotion = AssetDatabase.LoadAssetAtPath<SoulBossActionData>(DataPath + "/BossActionDragon_" + id + ".asset");
                if (configuredWarning != null) windup = configuredWarning.WindUp;
                if (configuredMotion != null) recovery = configuredMotion.Recovery;
            }
            bool fire = air || id == "breath" || id == "sweep" || id == "meteors" || id == "pools" || id == "cataclysm";
            var skill = Asset("BossSkillDragon_" + id, (SoulActiveSkillData s) => {
                s.SkillName = title; s.SoulId = "boss_dragon_" + id;
                s.Description = id == "cataclysm" ? "포효로 지각을 중심부터 외곽까지 세 차례 붕괴시킨 뒤, 중심의 피난 공간을 남기고 광역 화염을 분출합니다." : "심연의 고룡 전용 행동";
                s.Trigger = SoulTrigger.InRange; s.Range = 26; s.CastTime = windup + active + recovery;
                s.Cooldown = id == "cataclysm" ? 24 : 0; s.Costs = Array.Empty<SoulResourceCost>(); s.BookTier = 0;
                s.DamageSchool = fire ? SoulDamageSchool.Magic : SoulDamageSchool.Physical;
                s.DamageKind = fire ? SoulDamageKind.Fire : SoulDamageKind.Impact;
                s.Damage = Value(0, Term(StatType.Attack, power));
                s.Line = id == "breath" || id == "sweep";
                s.Width = id == "sky_flame" ? width : s.Line ? 1.6f : 0;
                s.Burst = !s.Line; s.Radius = Value(size);
                s.Field = id == "pools" ? SoulFieldKind.Hazard : SoulFieldKind.None;
                s.Duration = Value(id == "pools" ? 18 : 0);
                s.ImpactFx = s.Line ? SoulFxLook.Cone : id == "meteors" ? SoulFxLook.Meteor : id == "pools" ? SoulFxLook.Field
                    : id == "claw" || id == "tail" ? SoulFxLook.Slash : SoulFxLook.Nova;
                s.StartFx = SoulStartFx.None;
                s.Status = fire ? Afflict(SoulStatus.Burn, .3f, 2, .015f) : new SoulStatusApply();
                s.Knockback = id == "gust" ? 3.5f : id == "leap" ? 2 : id == "charge" ? 3 : 0;
            });
            void ConfigureMotion(SoulBossActionData a)
            {
                a.Skill = skill; a.Frames = allFrames[air ? "rise" : id == "pools" ? "meteors" : id]; a.PrepareFrames = 3; a.RecoveryFrames = 2;
                a.Airborne = air; a.RetargetZones = air || id == "meteors";
                a.FlightFrames = air ? allFrames["glide"] : Array.Empty<Sprite>();
                a.TakeoffFrames = air ? allFrames["rise"].Take(4).ToArray() : Array.Empty<Sprite>();
                a.LandingFrames = air ? new[] { allFrames["rise"][3], allFrames["rise"][6], allFrames["rise"][7] } : Array.Empty<Sprite>();
                a.FlightLoopStart = 3; a.FlightLoopCount = 3; a.FlightFps = 8;
                a.ApproachLead = id == "meteors" ? .32f : 0;
                a.LandingRadius = 6; a.LandingPower = 3; a.LandingKnockback = 1.2f; a.LandingAt = .8f; a.InvulnerableFrom = .4f;
                a.FlybyTime = 2.4f; a.WarningLead = air ? 1.15f : 0;
                a.ActiveTime = active; a.Recovery = recovery; a.PulseInterval = interval;
                a.Move = move; a.Travel = travel; a.JumpHeight = 2.5f; a.Reverse = reverse;
                a.HitAtEnd = endHit; a.HitEachTargetOnce = move == SoulBossMove.Charge;
                a.ContactReach = 2.2f;
                a.SweepAngle = sweep;
                a.OriginForward = skill.Line ? 3.8f : 0;
            }
            SoulBossActionData motion = id == "cataclysm"
                ? Asset("BossActionDragon_" + id, (SoulDragonCataclysmActionData a) => ConfigureMotion(a))
                : Asset("BossActionDragon_" + id, (SoulBossActionData a) => ConfigureMotion(a));
            return Asset("TelegraphDragon_" + id, (SoulTelegraphData t) => {
                t.Id = "dragon_" + id; t.SkillName = title; t.Action = motion;
                t.Shape = shape; t.Anchor = anchor; t.Size = size; t.Width = width;
                t.WindUp = windup; t.Rest = .15f; t.TriggerRange = 24; t.Zones = zones;
                t.DamageSchool = skill.DamageSchool; t.DamageKind = skill.DamageKind; t.Damage = skill.Damage;
            });
        }
        const SoulAreaShape C = SoulAreaShape.Circle, F = SoulAreaShape.Cone, B = SoulAreaShape.Box;
        const SoulAreaAnchor S = SoulAreaAnchor.Self, A = SoulAreaAnchor.Forward, T = SoulAreaAnchor.Target;
        var bite = Action("bite", "쌍아 물어뜯기", F, A, 5.5f, 70, .5f, .32f, .35f, .10f, .16f);
        var claw = Action("claw", "앞발 갈퀴", F, A, 6.5f, 135, .6f, .22f, .5f, .2f);
        var tail = Action("tail", "꼬리 휩쓸기", F, A, 8.5f, 200, .65f, .3f, .6f, .24f, reverse: true);
        var hammer = Action("hammer", "꼬리 내려찍기", C, A, 3.6f, 1, .7f, .25f, .65f, .27f, reverse: true, endHit: true);
        var breath = Action("breath", "심연 화염 브레스", F, A, 14, 85, .95f, 1.6f, .65f, .045f, .2f);
        var sweep = Action("sweep", "휩쓸어오는 숨결", F, A, 14, 165, 1.05f, 2.1f, .75f, .045f, .175f, sweep: 110);
        var meteors = Action("meteors", "화염 운석 낙하", C, T, 3.4f, 1, .9f, 1.81f, .45f, .23f, .9f, zones: 4);
        var pools = Action("pools", "용암 둥지", C, T, 4.5f, 1, .7f, .18f, .22f, .035f, zones: 3);
        var charge = Action("charge", "뿔 돌진", B, A, 4.4f, 5, .65f, .38f, .65f, .24f, .0125f, SoulBossMove.Charge, 16);
        var gust = Action("gust", "날갯짓 후퇴", F, A, 8, 130, .55f, .45f, .5f, .12f, move: SoulBossMove.Retreat, travel: 5);
        var leap = Action("leap", "비상 강하", C, T, 5.5f, 1, .95f, .7f, .8f, .3f, move: SoulBossMove.Leap, travel: 15, endHit: true);
        var cataclysm = Action("cataclysm", "왕좌의 대재앙", SoulAreaShape.Ring, S, 14, 4.3f, 2.2f, 3.45f, 1.4f, .42f, .1f);
        var skyFlame = Action("sky_flame", "비행 화염 장판", B, S, 34, 11, 2.1f, 4.8f, 2.4f, .18f, 2.4f);
        var skyBomb = Action("sky_bomb", "공중 폭격", C, T, 4.8f, 1, 2.1f, 4.8f, 2.4f, .16f, 2.4f, zones: 5);
        // 기여도: bites and claws for whoever hugs it, charge and leap for those who keep away, fire from the sky on a
        // scattered party (and at the latest every seventh pattern); the list's first still opens each phase.
        Weigh(bite, 1, SoulPatternFavor.Close); Weigh(claw, 1, SoulPatternFavor.Close); Weigh(hammer, 1, SoulPatternFavor.Close);
        Weigh(gust, .8f, SoulPatternFavor.Close); Weigh(tail, 1, SoulPatternFavor.None);
        Weigh(breath, 1.2f, SoulPatternFavor.None); Weigh(sweep, 1.2f, SoulPatternFavor.None);
        Weigh(charge, 1, SoulPatternFavor.Far); Weigh(leap, 1, SoulPatternFavor.Far); Weigh(cataclysm, 1.3f, SoulPatternFavor.Far);
        Weigh(meteors, 1, SoulPatternFavor.Spread); Weigh(pools, .8f, SoulPatternFavor.Spread);
        Weigh(skyFlame, 1, SoulPatternFavor.Spread, 7); Weigh(skyBomb, 1, SoulPatternFavor.Spread, 7);
        var normal = new[] { bite, claw, breath, skyFlame, tail, charge, hammer, gust, meteors, pools, skyBomb, leap };
        var enraged = new[] { cataclysm, skyFlame, bite, sweep, tail, charge, pools, skyBomb, claw, hammer, meteors, gust, breath, leap };
        // The dungeon's dragon leaves out the hardest three: the five-zone bombing run, the lasting lava and the wide sweep.
        var portalOnly = new[] { skyBomb, pools, sweep };
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var boss = dungeon.Roster(8).Boss;
        ConfigureDragon(boss, visual, normal.Except(portalOnly).ToArray(), enraged.Except(portalOnly).ToArray(), "심연의 고룡");
        if (dungeon.ChallengeBosses.Length >= 8 && dungeon.ChallengeBosses[7] != null)
            ConfigureDragon(dungeon.ChallengeBosses[7], doomVisual, new[] { sweep }.Concat(enraged.Where(t => t != cataclysm && t != sweep)).ToArray(), enraged, "종말의 고룡");
        AssetDatabase.SaveAssets();
        Debug.Log("ABYSS DRAGON applied: 14 skills (the dungeon's 11, smaller), an authored 16-frame heavy walk, two offscreen aerial patterns, floor 8 and its challenge.");
    }

    // 기여도 of a boss pattern (SoulBossChoice): its weight, the situation it favours, and the latest it must come.
    static void Weigh(SoulTelegraphData pattern, float worth, SoulPatternFavor favor, int maxGap = 0)
    {
        pattern.Worth = worth; pattern.Favor = favor; pattern.MaxGap = maxGap;
        EditorUtility.SetDirty(pattern);
    }

    static void ConfigureDragon(SoulMonsterData boss, SoulBossVisualData visual, SoulTelegraphData[] normal, SoulTelegraphData[] enraged, string title)
    {
        // Keep Id and asset GUID: existing soul, quest, drop and save references remain valid.
        boss.DisplayName = title; boss.BossVisual = visual; boss.Tint = Color.white; boss.UseMonsterSprite = true;
        boss.Height = 3.5f; boss.Weight = 380;
        boss.Telegraphs = normal; boss.EnrageTelegraphs = enraged;
        boss.EnrageBuff = new[] { Bonus(StatType.Attack, .15f) };
        boss.ActiveSkills = Array.Empty<SoulActiveSkillData>();
        boss.Portrait = visual.Idle[0];
        EditorUtility.SetDirty(boss);
    }
}
