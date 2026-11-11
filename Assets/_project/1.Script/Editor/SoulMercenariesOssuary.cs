using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 6층 납골 거신: a slow tomb giant that knocks the party down (지축 울림, 조종, 뼈 가시 행렬, 해골 투척) and brings its
// heavy blows down on whoever is on the ground (뼈 망치 내려찍기, 무너지는 거체). Bosses never fall (수호자의 의지).
public static partial class SoulMercenariesContentCreator
{
    const string OssuaryArt = "Assets/_project/3.Textures/Bosses/OssuaryColossus";

    // One editable import setting per sheet (Editor/BossSprites). The sheets were drawn at different sizes: each scale
    // brings the standing body to about 104 pixels, so every pose keeps one body size. Created once; edits are kept.
    static SoulBossSpriteSheet OssuarySpec(string name, string[] rows, float scale, Vector2Int cell, int minPixels)
    {
        const string folder = "Assets/_project/Editor/BossSprites";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        string path = folder + "/Ossuary" + name + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec != null) return spec;
        spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
        spec.SourcePath = "Docs/Art/OssuaryColossus/Sources/" + name + ".png";
        spec.OutputPath = OssuaryArt + "/" + name + ".png";
        spec.Columns = 4; spec.Rows = rows; spec.CellSize = cell;
        spec.PixelScale = scale; spec.PixelsPerUnit = 32; spec.MinOpaquePixels = minPixels; spec.FitToCell = false;
        AssetDatabase.CreateAsset(spec, path);
        return spec;
    }

    [MenuItem(ProjectKMenu.SoulDev + "6층 납골 거신 제작·적용")]
    public static void ApplyOssuaryColossus()
    {
        var cell = new Vector2Int(208, 184);
        // a body is tens of thousands of pixels; loose bone chips and the boulder already thrown are not frames
        var basic = SoulBossSpriteImporter.Import(OssuarySpec("Base", new[] { "idle", "ready", "run_a", "run_b", "attack", "death" }, .63f, cell, 10000));
        var arms = SoulBossSpriteImporter.Import(OssuarySpec("Arms", new[] { "slam_a", "slam_b", "sweep_a", "sweep_b" }, .535f, cell, 10000));
        var ground = SoulBossSpriteImporter.Import(OssuarySpec("Ground", new[] { "stomp_a", "stomp_b", "drive_a", "drive_b" }, .52f, cell, 10000));
        var thrown = SoulBossSpriteImporter.Import(OssuarySpec("Throw", new[] { "hurl_a", "hurl_b", "toll_a", "toll_b" }, .535f, cell, 10000));
        var collapse = SoulBossSpriteImporter.Import(OssuarySpec("Collapse", new[] { "teeter", "fall", "down", "rise" }, .5f, cell, 10000));
        var pieces = SoulBossSpriteImporter.ImportGrid(OssuarySpec("Effects", new[] { "boulder", "spikes", "strip", "debris" }, .5f, new Vector2Int(176, 176), 0));
        Sprite[] Join(Dictionary<string, Sprite[]> sheet, params string[] rows) => rows.SelectMany(r => sheet[r]).ToArray();

        var effects = Asset("BossEffectsOssuary", (SoulOssuaryFx fx) => {
            fx.Boulder = pieces["boulder"]; fx.Spikes = pieces["spikes"]; fx.Strip = pieces["strip"];
            fx.Shards = pieces["debris"].Take(2).ToArray(); fx.Crack = pieces["debris"].Skip(2).ToArray();
        });
        // The same drawing at two sizes: the boss portal's 납골 군주 full grown, the dungeon's 납골 거신 a little smaller.
        SoulBossVisualData OssuaryVisual(string file, float scale) => Asset(file, (SoulBossVisualData v) => {
            v.Idle = basic["idle"]; v.Ready = basic["ready"]; v.Run = Join(basic, "run_a", "run_b");
            v.Attack = basic["attack"]; v.Death = basic["death"]; v.Effects = effects;
            v.WorldWidth = 10 * scale; v.Fps = 9; v.CollisionRadius = 1.15f * scale;
            // it lumbers to a new side after a pattern — unless someone it could finish lies within reach
            v.RepositionDistance = 3.5f; v.RepositionSpeed = 4.5f;
            v.WalkPushRadius = 0; v.Mouth = new Vector2(2.8f, 4.7f) * scale; // the fist the boulder leaves
            v.Mouths = Array.Empty<SoulBossAnchor>();
        });
        var visual = OssuaryVisual("BossVisualOssuary", .85f);
        var greatVisual = OssuaryVisual("BossVisualOssuaryGreat", 1);

        SoulActiveSkillData Skill(string id, string title, SoulDamageKind kind, float power, float size, float knockDown = 0, float knockTime = 0, float knockback = 0)
            => Asset("BossSkillOssuary_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_ossuary_" + id; s.SkillName = title; s.Description = "납골 거신의 기술";
                s.Trigger = SoulTrigger.InRange; s.Range = 20; s.Cooldown = 0; s.Costs = Array.Empty<SoulResourceCost>(); s.BookTier = 0;
                s.DamageSchool = SoulDamageSchool.Physical; s.DamageKind = kind;
                s.Damage = Value(0, Term(StatType.Attack, power)); s.Line = false; s.Burst = true; s.Radius = Value(size);
                s.Status = new SoulStatusApply(); s.StartFx = SoulStartFx.None;
                s.ImpactFx = kind == SoulDamageKind.Slash ? SoulFxLook.Slash : SoulFxLook.Nova;
                s.KnockDown = knockDown; s.KnockDownTime = knockTime; s.Knockback = knockback;
            });
        T Motion<T>(string id, SoulActiveSkillData skill, Sprite[] frames, int prepare, int recover, float active, float recovery, Action<T> more = null)
            where T : SoulBossActionData
            => Asset("BossActionOssuary_" + id, (T a) => {
                a.Skill = skill; a.Frames = frames; a.PrepareFrames = prepare; a.RecoveryFrames = recover;
                a.ActiveTime = active; a.Recovery = recovery; a.PulseInterval = 0; a.OriginForward = 0;
                a.Move = SoulBossMove.None; a.HitAtEnd = false; a.HitEachTargetOnce = false; a.RetargetZones = false;
                more?.Invoke(a);
                skill.CastTime = active + recovery; EditorUtility.SetDirty(skill);
            });
        SoulTelegraphData Warning(string id, string title, SoulBossActionData action, SoulAreaShape shape, SoulAreaAnchor anchor,
            float size, float width, float windUp, float trigger, float worth, SoulPatternFavor favor, int maxGap = 0, int zones = 1)
            => Asset("TelegraphOssuary_" + id, (SoulTelegraphData t) => {
                t.Id = "ossuary_" + id; t.SkillName = title; t.Action = action;
                t.Shape = shape; t.Anchor = anchor; t.Size = size; t.Width = width; t.WindUp = windUp;
                t.Zones = zones; t.Rest = .3f; t.TriggerRange = trigger;
                t.Damage = action.Skill.Damage; t.DamageSchool = action.Skill.DamageSchool; t.DamageKind = action.Skill.DamageKind;
                t.Worth = worth; t.Favor = favor; t.MaxGap = maxGap;
                action.Skill.CastTime = action.ActiveTime + action.Recovery + windUp; EditorUtility.SetDirty(action.Skill);
            });

        const SoulAreaShape Circle = SoulAreaShape.Circle, Box = SoulAreaShape.Box, Cone = SoulAreaShape.Cone, Ring = SoulAreaShape.Ring;
        const SoulAreaAnchor Self = SoulAreaAnchor.Self, Ahead = SoulAreaAnchor.Forward, On = SoulAreaAnchor.Target;
        var stompFrames = Join(ground, "stomp_a", "stomp_b");
        var driveFrames = Join(ground, "drive_a", "drive_b");

        // Setups: they put the party on the ground (2.2 s at most, less with 다운 저항) and hurt little.
        var stomp = Warning("stomp", "지축 울림",
            Motion<SoulBossActionData>("stomp", Skill("stomp", "지축 울림", SoulDamageKind.Impact, .12f, 5, .55f, 2.2f, .8f), stompFrames, 3, 3, .2f, .5f),
            Circle, Self, 5, 1, 1, 6, 1, SoulPatternFavor.Close);
        // the bell rings three times: a disc at its feet, then a band outward, then the next — fresh warnings each
        var tollFrames = thrown["toll_a"].Take(2)
            .Concat(Enumerable.Repeat(thrown["toll_a"].Skip(2).Concat(thrown["toll_b"].Take(2)), 3).SelectMany(f => f))
            .Concat(thrown["toll_b"].Skip(2)).ToArray();
        SoulBossAreaStep Band(float outer, float inner) => new SoulBossAreaStep { OverrideArea = true, Shape = Ring, Anchor = Self, Size = outer, Width = inner };
        var tollSkill = Skill("toll", "조종", SoulDamageKind.Impact, .1f, 12.5f, .45f, 2f, .6f);
        SoulTelegraphData Toll(string id, string title, SoulBossAreaStep[] bands) => Warning(id, title,
            Motion<SoulBossSequenceActionData>(id, tollSkill, tollFrames, 2, 2, 2.3f, .6f,
                a => { a.Steps = bands; a.HitTimes = new[] { 0, 1.1f, 2.2f }; a.ActiveFrameTimes = Array.Empty<float>();
                       a.PulseInterval = 1.1f; }), // a sequence strikes again only with an interval set; HitTimes place the strikes
            Ring, Self, bands[0].Size, bands[0].Width, 1.4f, 12, 1, SoulPatternFavor.Close);
        var toll = Toll("toll", "조종", new[] { Band(4.5f, .1f), Band(8.5f, 4.5f), Band(12.5f, 8.5f) });
        // (portal) the same bell, the waves rolling in from the outside: the safe ground moves the other way
        var tollInward = Toll("toll_inward", "역순 조종", new[] { Band(12.5f, 8.5f), Band(8.5f, 4.5f), Band(4.5f, .1f) });
        var spikeSkill = Skill("spikes", "뼈 가시 행렬", SoulDamageKind.Pierce, .18f, 12, .4f, 2f, .5f);
        var spikes = Warning("spikes", "뼈 가시 행렬",
            Motion<SoulBossFanActionData>("spikes", spikeSkill, driveFrames, 3, 2, .4f, .8f, a => { a.Lines = 3; a.Merge = 12; a.Volleys = 1; a.OriginForward = 1; }),
            Box, Ahead, 12, 2.2f, 1.3f, 12, 1, SoulPatternFavor.Spread);
        // (portal) the lines strike, turn between where they were, and strike again
        var spikesTwice = Warning("spikes_twice", "이중 가시 행렬",
            Motion<SoulBossFanActionData>("spikes_twice", spikeSkill, driveFrames, 3, 2, 1.1f, .8f,
                a => { a.Lines = 3; a.Merge = 12; a.Volleys = 2; a.VolleyTurn = 22; a.PulseInterval = 1; a.OriginForward = 1; }),
            Box, Ahead, 12, 2.2f, 1.3f, 12, 1.1f, SoulPatternFavor.Spread);
        // (portal) bone bursts up under each mercenary, twice
        var eruption = Warning("eruption", "무덤 분출",
            Motion<SoulBossActionData>("eruption", Skill("eruption", "무덤 분출", SoulDamageKind.Pierce, .15f, 2.2f, .4f, 2f, .4f), driveFrames, 3, 2, 1, .8f,
                a => { a.PulseInterval = .9f; a.RetargetZones = true; }),
            Circle, On, 2.2f, 1, 1.2f, 14, 1, SoulPatternFavor.Spread, 0, 3);
        // the boulder lands and rolls straight on: landing spot and rolling path warned together from the start
        var hurl = Warning("hurl", "해골 투척",
            Motion<SoulBossSequenceActionData>("hurl", Skill("hurl", "해골 투척", SoulDamageKind.Impact, .25f, 3, .4f, 2f, 1.2f), Join(thrown, "hurl_a", "hurl_b"), 5, 1, 1.35f, .7f,
                a => {
                    a.Steps = new[] {
                        new SoulBossAreaStep { Offset = new Vector2(5.5f, 0), OverrideArea = true, Shape = Box, Anchor = Ahead, Size = 3, Width = 3 },
                        new SoulBossAreaStep { Offset = new Vector2(8.5f, 0), OverrideArea = true, Shape = Box, Anchor = Ahead, Size = 10, Width = 2.6f, Power = .8f } };
                    a.WarnAll = true; // the landing and the path it rolls on are warned together; it rolls the moment it lands
                    a.HitTimes = new[] { .55f, .8f }; a.ActiveFrameTimes = new[] { 0, .3f };
                    a.PulseInterval = 5; a.ApproachLead = .01f; // one approach cue, at the throw: the flight lasts until the first hit
                }),
            Box, Ahead, 3, 3, .9f, 18, 1.1f, SoulPatternFavor.Far);
        // the giant crouches, leaps onto whoever keeps away and lands with a quake
        var leapFrames = new[] { stompFrames[0], stompFrames[1], stompFrames[2], stompFrames[2], stompFrames[3], stompFrames[4], stompFrames[6], stompFrames[7] };
        var leap = Warning("leap", "거신 도약",
            Motion<SoulBossActionData>("leap", Skill("leap", "거신 도약", SoulDamageKind.Impact, .3f, 4.5f, .5f, 2.2f, 1.2f), leapFrames, 2, 4, .6f, .8f,
                a => { a.Move = SoulBossMove.Leap; a.Travel = 12; a.JumpHeight = 3; a.HitAtEnd = true; }),
            Circle, On, 4.5f, 1, 1.2f, 16, 1, SoulPatternFavor.Far);
        // Finishers: heavy, and first for whoever lies on the ground.
        var slam = Warning("slam", "뼈 망치 내려찍기",
            Motion<SoulBossActionData>("slam", Skill("slam", "뼈 망치 내려찍기", SoulDamageKind.Impact, .35f, 3, 0, 0, 1.5f), Join(arms, "slam_a", "slam_b"), 4, 2, .2f, .8f),
            Circle, Ahead, 3, 1, .9f, 5, 1.2f, SoulPatternFavor.Downed);
        // it topples forward and slides along the ground on its belly: the warning is the whole path
        var collapsed = Warning("collapse", "무너지는 거체",
            Motion<SoulBossActionData>("collapse", Skill("collapse", "무너지는 거체", SoulDamageKind.Impact, .4f, 5, 0, 0, 2f),
                Join(collapse, "teeter", "fall", "down", "rise"), 6, 8, .3f, 2.4f,
                a => { a.Move = SoulBossMove.Charge; a.Travel = 4.5f; a.ContactReach = 2.5f; a.PulseInterval = .15f; a.HitEachTargetOnce = true; }),
            Box, Ahead, 9.5f, 4.5f, 1.6f, 9, 1.1f, SoulPatternFavor.Downed, 5);
        var sweep = Warning("sweep", "늑골 휩쓸기",
            Motion<SoulBossActionData>("sweep", Skill("sweep", "늑골 휩쓸기", SoulDamageKind.Slash, .2f, 6, 0, 0, 1f), Join(arms, "sweep_a", "sweep_b"), 3, 2, .3f, .7f),
            Cone, Ahead, 6, 150, 1, 6, 1, SoulPatternFavor.Close);
        var backhand = Pattern("OssuaryBackhand", "뼈 손등치기", SoulPatternCategory.Attack, 1, 1.3f, 2.6f,
            SoulDamageSchool.Physical, SoulDamageKind.Impact, Value(0, Term(StatType.Attack, .8f)));

        // The boss portal's 납골 군주 carries every pattern; the dungeon's 납골 거신 is the same giant, smaller, without
        // the inward toll, the double spike lines and the grave eruption. Each keeps its own asset (ID, GUID, soul, rewards).
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        // struck hard enough, chunks of bone break off and get up as skeletons
        var shedFx = Skill("shed", "떨어져 나온 뼈", SoulDamageKind.Impact, 0, 1);
        SoulMonsterData Bones(string file) => AssetDatabase.LoadAssetAtPath<SoulMonsterData>(DataPath + "/" + file + ".asset");
        void Configure(SoulMonsterData boss, SoulBossVisualData look, string title, SoulTelegraphData[] normal, SoulTelegraphData[] enraged, float enrageAttack,
            float shedEvery, params string[] shed)
        {
            boss.ShedMinions = shed.Select(Bones).Where(m => m != null).ToArray(); boss.ShedEvery = shedEvery; boss.ShedFx = shedFx;
            boss.BossVisual = look; boss.DisplayName = title; boss.UseMonsterSprite = true; boss.Tint = Color.white;
            boss.Telegraphs = normal; boss.EnrageTelegraphs = enraged;
            boss.EnrageBuff = enrageAttack > 0 ? new[] { Bonus(StatType.Attack, enrageAttack) } : Array.Empty<SoulStatBonus>();
            boss.ActiveSkills = Array.Empty<SoulActiveSkillData>();
            boss.Patterns = new[] { backhand, AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
            boss.Portrait = look.Idle[0];
            EditorUtility.SetDirty(boss);
        }
        Configure(dungeon.Roster(6).Boss, visual, "납골 거신",
            new[] { stomp, slam, spikes, sweep, toll, leap, collapsed },
            new[] { hurl, stomp, slam, spikes, toll, sweep, leap, collapsed }, 0, .12f, "MonsterSkeleton");
        if (dungeon.ChallengeBosses.Length >= 6 && dungeon.ChallengeBosses[5] != null)
            Configure(dungeon.ChallengeBosses[5], greatVisual, "납골 군주",
                new[] { stomp, slam, spikes, sweep, toll, leap, eruption, collapsed },
                new[] { tollInward, hurl, spikesTwice, stomp, slam, eruption, leap, toll, sweep, collapsed, spikes }, .1f, .1f, "MonsterSkeleton", "MonsterSkeletonArcher");
        AssetDatabase.SaveAssets();
        Debug.Log("OSSUARY COLOSSUS APPLIED: floor 6 dungeon (8 patterns, smaller) and boss portal (11), knockdown setups, finishers on the downed.");
    }
}
