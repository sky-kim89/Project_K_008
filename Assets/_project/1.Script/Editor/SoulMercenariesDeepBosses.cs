using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    const string DeepArtDocs = "Docs/Art/DeepBosses";

    static Dictionary<string, Sprite[]> DeepSheet(string boss, string sheet, float scale, string[] rows = null)
    {
        string path = "Assets/_project/Editor/BossSprites/" + boss + sheet + ".asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = DeepArtDocs + "/" + boss + "/" + sheet + ".png";
            spec.OutputPath = "Assets/_project/3.Textures/Bosses/" + boss + "/" + sheet + ".png";
            spec.Columns = 4; spec.Rows = rows ?? new[] { "idle", "ready", "walk", "attack", "cast", "ultimate", "enrage", "death" };
            spec.CellSize = new Vector2Int(208, 184); spec.PixelScale = scale;
            spec.PixelsPerUnit = 32; spec.GroundPadding = 10; spec.MinOpaquePixels = 2000;
            spec.FitToCell = false;
            if (sheet == "Combat") spec.SourceRootX = boss == "DeadFerryman" ? .42f : .45f;
            AssetDatabase.CreateAsset(spec, path);
        }
        return SoulBossSpriteImporter.Import(spec);
    }

    static Dictionary<string, Sprite[]> DeepEffectsSheet()
    {
        const string path = "Assets/_project/Editor/BossSprites/DeepBossEffects.asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(path);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = DeepArtDocs + "/Effects.png"; spec.OutputPath = "Assets/_project/3.Textures/Bosses/DeepBosses/Effects.png";
            spec.Columns = 4; spec.Rows = new[] { "sword", "cut", "eruption", "portal" };
            spec.PixelScale = .4f; spec.PixelsPerUnit = 32; spec.CellSize = new Vector2Int(160, 160);
            AssetDatabase.CreateAsset(spec, path);
        }
        return SoulBossSpriteImporter.ImportGrid(spec);
    }

    [MenuItem(ProjectKMenu.SoulDev + "9·10층 보스 외형·패턴 적용")]
    public static void ApplyDeepBossesMenu()
    {
        ApplyDeepBosses(); ApplyBossSoulPortraits(); AssetDatabase.SaveAssets();
        SoulDeepBossChecks.Validate();
    }

    public static void ApplyDeepBosses()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        if (dungeon == null || dungeon.Floors.Length < 10) throw new InvalidOperationException("Apply floors 9 and 10 first.");
        var ferry = DeepSheet("DeadFerryman", "Base", .52f);
        var boat = DeepSheet("DeadFerryman", "Boat", .7f);
        var king = DeepSheet("DarkKing", "Base", .5f);
        var ferryCombat = DeepSheet("DeadFerryman", "Combat", .36f, new[] { "sweep", "reap", "whirlpool", "deluge" });
        var kingCombat = DeepSheet("DarkKing", "Combat", .39f, new[] { "spin", "dance", "execution", "finale" });
        var pieces = DeepEffectsSheet();
        const SoulAreaShape Circle = SoulAreaShape.Circle, Box = SoulAreaShape.Box, Cone = SoulAreaShape.Cone, Ring = SoulAreaShape.Ring;
        const SoulAreaAnchor Self = SoulAreaAnchor.Self, Ahead = SoulAreaAnchor.Forward, On = SoulAreaAnchor.Target;
        SoulMonsterData Monster(string file) => AssetDatabase.LoadAssetAtPath<SoulMonsterData>(DataPath + "/" + file + ".asset");

        SoulBossVisualData Visual(string name, Dictionary<string, Sprite[]> art, bool royal)
        {
            var effects = Asset("BossEffects" + name, (SoulDeepBossFx fx) => {
                fx.Royal = royal;
                fx.Swords = pieces["sword"]; fx.Cuts = pieces["cut"]; fx.Eruptions = pieces["eruption"]; fx.Portals = pieces["portal"];
            });
            return Asset("BossVisual" + name, (SoulBossVisualData v) => {
                v.Idle = art["idle"]; v.Ready = art["ready"]; v.Run = art["walk"];
                v.Attack = art["attack"]; v.Death = art["death"]; v.Effects = effects;
                v.WorldWidth = royal ? 8.8f : 8f; v.Fps = 8; v.CollisionRadius = royal ? 1.1f : .9f;
                v.ShadowSize = new Vector2(royal ? 3.2f : 2.6f, 1.2f);
                v.RepositionDistance = royal ? 2.4f : 2.2f; v.RepositionSpeed = royal ? 5.2f : 4f;
                v.WalkPushRadius = 0; v.Mouth = new Vector2(.7f, 2.5f);
                string socket = royal ? "crown" : "lantern";
                var combat = royal ? kingCombat : ferryCombat;
                v.Sockets = new[] { new SoulBossSocket { Name = socket, Frames = art.Values.Concat(combat.Values).SelectMany(a => a)
                    .Select(s => new SoulBossAnchor { Sprite = s, Point = royal ? new Vector2(0, 3.8f) : new Vector2(.85f, 2f) }).ToArray() } };
            });
        }
        var ferryVisual = Visual("DeadFerryman", ferry, false);
        var kingVisual = Visual("DarkKing", king, true);

        SoulActiveSkillData Skill(string id, string name, float power, SoulDamageKind kind = SoulDamageKind.Arcane,
            SoulStatus status = SoulStatus.None, float chance = 0, float duration = 0)
            => Asset("BossSkillDeep_" + id, (SoulActiveSkillData s) => {
                s.SoulId = "boss_" + id; s.SkillName = name; s.Description = name;
                s.Trigger = SoulTrigger.InRange; s.Range = 18; s.Cooldown = 0; s.BookTier = 0;
                s.Costs = Array.Empty<SoulResourceCost>(); s.Damage = Value(0, Term(StatType.Attack, power));
                s.DamageSchool = kind == SoulDamageKind.Slash || kind == SoulDamageKind.Impact ? SoulDamageSchool.Physical : SoulDamageSchool.Magic;
                s.DamageKind = kind; s.Status = status == SoulStatus.None ? new SoulStatusApply() : Afflict(status, chance, duration);
                s.Extra = new SoulStatusApply(); s.Knockback = 0; s.Pull = 0; s.Sap = 0;
                s.StartFx = SoulStartFx.None; s.ImpactFx = SoulFxLook.Nova;
                s.Field = SoulFieldKind.None; s.Radius = Value(1.5f); s.Duration = Value(0);
            });
        var ferryPool = Skill("ferry_pool", "망각의 잔류", .13f, SoulDamageKind.Arcane, SoulStatus.Slow, .4f, 1.5f);
        ferryPool.Field = SoulFieldKind.Hazard; ferryPool.Duration = Value(5); ferryPool.Radius = Value(1.35f); ferryPool.ImpactFx = SoulFxLook.Field;
        var kingPool = Skill("king_pool", "남는 어둠", .16f, SoulDamageKind.Arcane, SoulStatus.Weaken, .35f, 2);
        kingPool.Field = SoulFieldKind.Hazard; kingPool.Duration = Value(6); kingPool.Radius = Value(1.5f); kingPool.ImpactFx = SoulFxLook.Field;
        EditorUtility.SetDirty(ferryPool); EditorUtility.SetDirty(kingPool);

        Sprite[] Motion(Dictionary<string, Sprite[]> art, string row) => art[row].Concat(art["idle"].Take(2)).ToArray();
        T Action<T>(string id, SoulActiveSkillData skill, Sprite[] frames, float active = .35f, float recovery = .8f) where T : SoulBossActionData
            => Asset("BossActionDeep_" + id, (T a) => {
                a.Skill = skill; a.Frames = frames; a.PrepareFrames = 2; a.RecoveryFrames = 2;
                a.ActiveTime = active; a.Recovery = recovery; a.PulseInterval = 0;
                a.Move = SoulBossMove.None; a.HitAtEnd = false; a.HitEachTargetOnce = false;
                a.RetargetZones = false; a.OriginForward = 0;
            });
        SoulTelegraphData Warning(string id, string title, SoulBossActionData action, SoulAreaShape shape, SoulAreaAnchor anchor,
            float size, float width, float windup, int zones = 1, SoulPatternFavor favor = SoulPatternFavor.None, int maxGap = 0, float rest = .4f)
            => Asset("TelegraphDeep_" + id, (SoulTelegraphData t) => {
                t.Id = id; t.SkillName = title; t.Action = action; t.Shape = shape; t.Anchor = anchor;
                t.Size = size; t.Width = width; t.WindUp = windup; t.Rest = rest; t.TriggerRange = shape == Cone ? Mathf.Max(4.5f, size) : 14; // a long cone (등불의 저편, 11.5) starts from as far as it reaches
                t.Zones = zones; t.Hits = 1; t.Worth = 3; t.Favor = favor; t.MaxGap = maxGap;
                t.Damage = action.Skill.Damage; t.DamageSchool = action.Skill.DamageSchool; t.DamageKind = action.Skill.DamageKind;
                t.SummonCount = 0; t.Summons = Array.Empty<SoulMonsterData>();
                action.Skill.CastTime = windup + action.ActiveTime + action.Recovery; EditorUtility.SetDirty(action.Skill);
            });

        var oar = Action<SoulBossActionData>("ferry_oar", Skill("ferry_oar", "노 휘두르기", .95f, SoulDamageKind.Impact), Motion(ferry, "attack"));
        oar.Skill.Knockback = .8f;
        var fOar = Warning("ferry_oar", "노 휘두르기", oar, Cone, Ahead, 3.8f, 100, 1f, favor: SoulPatternFavor.Close);
        var hook = Action<SoulBossActionData>("ferry_hook", Skill("ferry_hook", "망자의 갈고리", .55f, SoulDamageKind.Pierce, SoulStatus.Slow, .7f, 2), Motion(ferry, "cast"));
        hook.Skill.Pull = 2.4f;
        var fHook = Warning("ferry_hook", "망자의 갈고리", hook, Box, Ahead, 9, 1.5f, 1.15f, favor: SoulPatternFavor.Far);
        var flood = Action<SoulBossActionData>("ferry_flood", Skill("ferry_flood", "강물 덮치기", 1.3f, SoulDamageKind.Impact, SoulStatus.Confuse, .45f, 2.2f), Motion(ferry, "ultimate"), .4f, .7f);
        flood.Skill.Knockback = 1;
        var fFlood = Warning("ferry_flood", "강물 덮치기", flood, Circle, Self, 4.8f, 1, 1.3f, favor: SoulPatternFavor.Close);
        var wisps = Action<SoulBossActionData>("ferry_wisps", Skill("ferry_wisps", "넋 흩뿌리기", .28f, SoulDamageKind.Arcane, SoulStatus.Weaken, .3f, 2), Motion(ferry, "cast"), 2.45f, .7f);
        wisps.Skill.Sap = .025f; wisps.PulseInterval = 1.2f; wisps.RetargetZones = true;
        var fWisps = Warning("ferry_wisps", "넋 흩뿌리기", wisps, Circle, On, 1.5f, 1, 1.2f, 3, SoulPatternFavor.Spread);
        var rain = Action<SoulDeepBossActionData>("ferry_rain", Skill("ferry_rain", "망자의 비", .4f, SoulDamageKind.Arcane, SoulStatus.Confuse, .3f, 2), Motion(ferry, "cast"));
        rain.Pool = ferryPool;
        var fRain = Warning("ferry_rain", "망자의 비", rain, Circle, On, 1.9f, 1, 1.5f, 3, SoulPatternFavor.Spread);
        var surge = Action<SoulBossSequenceActionData>("ferry_surge", Skill("ferry_surge", "강의 범람", .55f, SoulDamageKind.Impact, SoulStatus.Slow, .65f, 2), Motion(ferry, "ultimate"), 1.55f, 1);
        surge.WarnAll = true; surge.PulseInterval = .75f;
        surge.Steps = new[] { -2.8f, 0f, 2.8f }.Select(y => new SoulBossAreaStep { Offset = new Vector2(0, y), Power = 1 }).ToArray();
        surge.Skill.Knockback = 1;
        var fSurge = Warning("ferry_surge", "강의 범람", surge, Box, Ahead, 11, 1.7f, 1.5f);
        // 2026-11-23 rework: the boat crosses the room three times, each crossing aimed at another mercenary, a wake of
        // oblivion left behind it (was one slow 7-unit charge).
        var crossing = Action<SoulBossRushActionData>("ferry_crossing_rush", Skill("ferry_crossing", "망령의 나룻배", .8f, SoulDamageKind.Impact),
            ferry["cast"].Take(2).Concat(boat["ultimate"]).Concat(ferry["idle"].Take(2)).ToArray(), 1, .8f);
        crossing.Dashes = 3; crossing.DashTime = .45f; crossing.Gap = .75f; crossing.Travel = 11; crossing.ContactReach = 1.2f;
        crossing.Pool = ferryPool; crossing.PoolEvery = 3; crossing.PoolLimit = 5; crossing.ActiveTime = crossing.ExpectedActive;
        crossing.Skill.Knockback = 1.1f;
        var fCrossing = Warning("ferry_crossing", "망령의 나룻배", crossing, Box, Ahead, 11, 2.7f, 1.4f, maxGap: 6);
        // 2026-12-04: the lantern's ghosts are small see-through copies of the ferryman that flit about him and dive (as
        // floor 7's drones) — was the floor's tinted slug (망령), the same body the king called up in another colour.
        var wispVisual = Asset("BossVisualLanternWisp", (SoulBossVisualData v) => {
            v.Idle = ferry["idle"]; v.Ready = ferry["ready"]; v.Run = ferry["idle"]; v.Attack = ferry["attack"]; v.Death = ferry["death"];
            v.WorldWidth = 2.6f; v.Fps = 10; v.CollisionRadius = .25f; v.RepositionDistance = 0; v.RepositionSpeed = 5.5f;
            v.WalkPushRadius = 0; v.Mouth = new Vector2(.25f, .8f); v.Effects = ferryVisual.Effects; v.Sockets = Array.Empty<SoulBossSocket>();
        });
        var ferryBoss = dungeon.Roster(9).Boss;
        var wisp = Asset("MonsterLanternWisp", (SoulMonsterData m) => {
            m.Id = "lantern_wisp"; m.DisplayName = "등불의 망령"; m.BossVisual = wispVisual; m.UseMonsterSprite = true;
            m.Height = 1; m.Weight = 15; m.Tint = new Color(.55f, 1f, .95f, .68f); m.Guardian = m.Elite = false; m.HoverRadius = 4.5f;
            m.Undead = true; m.Evasive = false;
            m.Stats = ferryBoss.Stats.Select(b => Bonus(b.Stat, b.Value * (b.Stat == StatType.Attack ? .25f : .1f)))
                .Concat(new[] { Bonus(StatType.MoveSpeed, 2) }).ToArray();
            m.Patterns = new[] { AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/MobWraithTouch.asset"),
                AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/Approach.asset") };
            m.Telegraphs = m.EnrageTelegraphs = Array.Empty<SoulTelegraphData>(); m.ActiveSkills = Array.Empty<SoulActiveSkillData>();
            m.DroppedSoul = null; m.Experience = m.Gold = 0; m.Portrait = ferry["idle"][0];
        });
        var call = Action<SoulDeepBossActionData>("ferry_call", Skill("ferry_call", "등불의 망령", 0), Motion(ferry, "cast"));
        call.Minion = wisp; call.SummonCount = 3; call.MaxAlive = 6;
        var fCall = Warning("ferry_call", "등불의 망령", call, Circle, Self, 2.5f, 1, 1.5f, maxGap: 8);

        var cleave = Action<SoulBossSequenceActionData>("king_cleave", Skill("king_cleave", "왕의 삼연참", .55f, SoulDamageKind.Slash),
            king["ready"].Take(2).Concat(new[] { kingCombat["spin"][1], kingCombat["spin"][2], kingCombat["spin"][1], kingCombat["spin"][2], kingCombat["execution"][2], kingCombat["execution"][3] }).Concat(king["idle"].Take(2)).ToArray(), 1.1f, .7f);
        // 2026-11-23: quick and pressing — each cut turns to the target and steps in (was .85 s apart, fixed in place)
        cleave.PulseInterval = .42f; cleave.HitTimes = new[] { 0f, .42f, .84f }; cleave.Track = true; cleave.Lunge = 1;
        cleave.ActiveFrameTimes = new[] { 0f, .18f, .42f, .6f, .84f, .98f };
        cleave.Steps = new[] { new SoulBossAreaStep { Angle = -28, Power = .85f }, new SoulBossAreaStep { Angle = 28, Power = .85f },
            new SoulBossAreaStep { OverrideArea = true, Shape = Box, Anchor = Ahead, Size = 6, Width = 1.8f, Power = 1.5f } };
        var kCleave = Warning("king_cleave", "왕의 삼연참", cleave, Cone, Ahead, 4.5f, 95, .85f, favor: SoulPatternFavor.Close, rest: .25f);
        var spear = Action<SoulBossFanActionData>("king_spears", Skill("king_spears", "그림자 창 행렬", .7f, SoulDamageKind.Pierce, SoulStatus.Silence, .6f, 2.5f), Motion(king, "cast"));
        spear.Lines = 4; spear.Merge = 18;
        var kSpear = Warning("king_spears", "그림자 창 행렬", spear, Box, Ahead, 11, 1.3f, 1f, favor: SoulPatternFavor.Spread, rest: .25f);
        var slam = Action<SoulDeepBossActionData>("king_slam", Skill("king_slam", "왕의 내려찍기", 1.4f, SoulDamageKind.Impact, SoulStatus.Fear, .4f, 1.8f), kingCombat["execution"].Concat(king["idle"].Take(2)).ToArray(), .5f, .75f);
        slam.Move = SoulBossMove.Leap; slam.Travel = 5; slam.JumpHeight = 1.8f; slam.HitAtEnd = true; slam.Pool = kingPool;
        var kSlam = Warning("king_slam", "왕의 내려찍기", slam, Circle, On, 3.3f, 1, 1.15f, favor: SoulPatternFavor.Far, rest: .25f);
        var darkness = Action<SoulDeepBossActionData>("king_rain", Skill("king_rain", "어둠 낙하", .3f, SoulDamageKind.Arcane, SoulStatus.Weaken, .4f, 2.5f), Motion(king, "cast"), 2.05f, .7f);
        darkness.PulseInterval = 1; darkness.RetargetZones = true; darkness.Pool = kingPool;
        var kRain = Warning("king_rain", "어둠 낙하", darkness, Circle, On, 1.7f, 1, 1.1f, 3, SoulPatternFavor.Spread, rest: .25f);
        // 2026-11-23: two full crosses through the king, an X and then a + (was two short diagonals)
        var blades = Action<SoulBossSequenceActionData>("king_blades", Skill("king_blades", "밤의 십자검", .65f, SoulDamageKind.Slash), Motion(king, "attack"), .65f, .7f);
        blades.PulseInterval = .55f; blades.WarnAll = true; blades.HitTimes = new[] { 0f, 0f, .55f, .55f };
        SoulBossAreaStep Cross(float angle) => new SoulBossAreaStep { OverrideArea = true, Shape = Box, Anchor = Ahead, Size = 22, Width = 1.7f, Angle = angle, Power = 1,
            Offset = new Vector2(-11 * Mathf.Cos(angle * Mathf.Deg2Rad), -11 * Mathf.Sin(angle * Mathf.Deg2Rad)) };
        blades.Steps = new[] { Cross(-45), Cross(45), Cross(0), Cross(90) };
        var kBlades = Warning("king_blades", "밤의 십자검", blades, Box, Ahead, 22, 1.7f, 1f, rest: .25f);
        // 2026-12-04: the king calls up armoured knights of his palace out of a dark gate (was the floor's tinted slug, 그림자)
        // — they walk in and hold the line, where the ferryman's ghosts flit.
        var kingCall = Action<SoulDeepBossActionData>("king_call", Skill("king_call", "왕의 부름", 0), Motion(king, "cast"));
        kingCall.Minion = Monster("MonsterDarkKnight"); kingCall.SummonCount = 2; kingCall.MaxAlive = 4;
        var kCall = Warning("king_call", "왕의 부름", kingCall, Circle, Self, 2.7f, 1, 1.2f, maxGap: 8, rest: .25f);
        var wave = Action<SoulBossSequenceActionData>("king_wave", Skill("king_wave", "밤의 파도", .65f, SoulDamageKind.Arcane, SoulStatus.Fear, .35f, 1.5f), Motion(king, "ultimate"), .85f, .8f);
        wave.WarnAll = true; wave.PulseInterval = .8f;
        wave.Steps = new[] { 4.8f, 7.2f }.Select(r => new SoulBossAreaStep { OverrideArea = true, Shape = Ring, Anchor = Self, Size = r, Width = r - 2.1f, Power = 1 }).ToArray();
        var kWave = Warning("king_wave", "밤의 파도", wave, Ring, Self, 4.8f, 2.7f, 1.3f, rest: .25f);
        // 2026-11-23 rework: three blinding dashes, each at another mercenary, a cut where each one stops (was one slow charge)
        var march = Action<SoulBossRushActionData>("king_march_rush", Skill("king_march", "왕의 진군", .8f, SoulDamageKind.Slash), Motion(king, "attack"), 1, .7f);
        march.Dashes = 3; march.DashTime = .26f; march.Gap = .55f; march.Travel = 7.5f; march.ContactReach = 1.25f;
        march.EndRadius = 2.2f; march.EndPower = 1.1f; march.ActiveTime = march.ExpectedActive;
        var kMarch = Warning("king_march", "왕의 진군", march, Box, Ahead, 7.5f, 2.5f, 1f, favor: SoulPatternFavor.Far, maxGap: 6, rest: .25f);
        var eclipse = Action<SoulBossSequenceActionData>("king_eclipse", Skill("king_eclipse", "검은 왕관 · 일식", .75f, SoulDamageKind.Arcane, SoulStatus.Silence, .4f, 2),
            king["enrage"].Take(2).Concat(king["ultimate"]).Concat(king["idle"].Take(2)).ToArray(), 1.8f, 1f);
        eclipse.WarnAll = true; eclipse.PulseInterval = .85f;
        eclipse.Steps = new[] { 3.6f, 5.8f, 8f }.Select(r => new SoulBossAreaStep { OverrideArea = true, Shape = Ring, Anchor = Self, Size = r, Width = r - 1.8f, Power = 1 }).ToArray();
        var kEclipse = Warning("king_eclipse", "검은 왕관 · 일식", eclipse, Ring, Self, 3.6f, 1.8f, 1.6f, rest: .25f);

        Sprite[] Combat(Dictionary<string, Sprite[]> art, Dictionary<string, Sprite[]> extra, string row)
            => extra[row].Concat(art["idle"].Take(2)).ToArray();
        var lantern = Action<SoulBossActionData>("ferry_lantern", Skill("ferry_lantern", "등불의 저편", .18f, SoulDamageKind.Arcane, SoulStatus.Silence, .2f, 1.5f),
            Combat(ferry, ferryCombat, "sweep"), 2.2f, .7f);
        lantern.PulseInterval = .2f; lantern.SweepAngle = 75;
        var fLantern = Warning("ferry_lantern", "등불의 저편", lantern, Cone, Ahead, 11.5f, 115, 1.3f, favor: SoulPatternFavor.Far);
        var whirlpool = Action<SoulBossActionData>("ferry_whirlpool", Skill("ferry_whirlpool", "혼백의 소용돌이", .25f, SoulDamageKind.Arcane, SoulStatus.Slow, .35f, 1.5f),
            Combat(ferry, ferryCombat, "whirlpool"), 2.3f, .7f);
        whirlpool.PulseInterval = .55f; whirlpool.Skill.Pull = .7f;
        var fWhirlpool = Warning("ferry_whirlpool", "혼백의 소용돌이", whirlpool, Circle, On, 3.8f, 1, 1.2f);
        var reaping = Action<SoulBossSequenceActionData>("ferry_reaping", Skill("ferry_reaping", "혼 거두는 낫", .65f, SoulDamageKind.Impact),
            Combat(ferry, ferryCombat, "reap"), 1.6f, .8f);
        // 2026-12-04: was a left · right · ring cut, the same three-cut shape as the king's 삼연참. Now the ferryman's own:
        // the scythe sweeps a wide ring and drags the souls it catches in, then comes down where they land.
        reaping.PulseInterval = .8f; reaping.Track = false; reaping.Lunge = 0; reaping.WarnAll = true;
        reaping.HitTimes = new[] { 0f, .8f };
        reaping.Skill.Pull = 2.2f;
        reaping.Steps = new[] {
            new SoulBossAreaStep { OverrideArea = true, Shape = Ring, Anchor = Self, Size = 6.5f, Width = 3, Power = .8f },
            new SoulBossAreaStep { OverrideArea = true, Shape = Circle, Anchor = Self, Size = 3.2f, Width = 1, Power = 1.5f } };
        var fReaping = Warning("ferry_reaping", "혼 거두는 낫", reaping, Ring, Self, 6.5f, 3, 1.1f, favor: SoulPatternFavor.Close);
        var gates = Action<SoulDeepBossActionData>("ferry_gates", Skill("ferry_gates", "저승의 문", .55f, SoulDamageKind.Arcane, SoulStatus.Confuse, .35f, 2.5f),
            Combat(ferry, ferryCombat, "whirlpool"), .35f, .9f);
        gates.AftershockDelay = 1.6f; gates.AftershockScale = 1.45f;
        var fGates = Warning("ferry_gates", "저승의 문", gates, Circle, On, 2.1f, 1, 1.3f, 3, SoulPatternFavor.Spread);
        var deluge = Action<SoulBossSequenceActionData>("ferry_deluge", Skill("ferry_deluge", "망각의 대홍수", .8f, SoulDamageKind.Arcane, SoulStatus.Confuse, .45f, 2.5f),
            ferryCombat["deluge"].Take(2).Concat(Enumerable.Range(0, 5).SelectMany(i => ferryCombat["deluge"].Skip(2).Take(2))).Concat(ferry["idle"].Take(2)).ToArray(), 4.8f, 1.6f);
        deluge.PulseInterval = 1; deluge.HitTimes = new[] { 0f, 1.05f, 2.1f, 3.15f, 4.55f };
        deluge.ActiveFrameTimes = new[] { 0f, .3f, 1.05f, 1.35f, 2.1f, 2.4f, 3.15f, 3.45f, 4.55f, 4.7f };
        deluge.Steps = new[] { -4.5f, -1.5f, 1.5f, 4.5f }.Select(y => new SoulBossAreaStep {
            OverrideArea = true, Shape = Box, Anchor = Ahead, Offset = new Vector2(-2, y), Size = 14, Width = 2.1f, Power = .85f })
            .Concat(new[] { new SoulBossAreaStep { OverrideArea = true, Shape = Ring, Anchor = Self, Size = 11, Width = 3.5f, Power = 1.8f } }).ToArray();
        deluge.Skill.Cooldown = 24;
        var fDeluge = Warning("ferry_deluge", "망각의 대홍수", deluge, Box, Ahead, 14, 2.1f, 2.5f, maxGap: 6);

        var dance = Action<SoulBossSwordDanceActionData>("king_dance", Skill("king_dance", "왕의 추격검무", .65f, SoulDamageKind.Slash),
            king["ready"].Take(2).Concat(kingCombat["dance"]).Concat(king["idle"].Take(2)).ToArray(), 3.15f, .7f);
        // 2026-11-23: four cuts .8 s apart, each laid where the prey has run to (was three, 1.45 s apart, on a fixed line)
        dance.PulseInterval = .8f; dance.Travel = 6; dance.Count = 4; dance.Spacing = .8f; dance.Chase = true;
        var kDance = Warning("king_dance", "왕의 추격검무", dance, Circle, On, 2.6f, 1, 1f, favor: SoulPatternFavor.Far, rest: .25f);
        // 2026-11-23 rework: the king spins after the nearest mercenary, six turns of the blade (was a spin backing away —
        // one step out and it was over)
        var spin = Action<SoulBossWhirlActionData>("king_spin_whirl", Skill("king_spin", "흑검 윤무", .45f, SoulDamageKind.Slash), Combat(king, kingCombat, "spin"), 2.55f, .8f);
        spin.PulseInterval = .5f; spin.Speed = 2.7f; spin.StopAt = .6f;
        var kSpin = Warning("king_spin", "흑검 윤무", spin, Circle, Self, 3.2f, 1, .9f, favor: SoulPatternFavor.Close, rest: .25f);
        var execution = Action<SoulDeepBossActionData>("king_execution", Skill("king_execution", "천공 처형", 1.6f, SoulDamageKind.Impact, SoulStatus.Fear, .45f, 2),
            Combat(king, kingCombat, "execution"), .95f, 1f);
        execution.Move = SoulBossMove.Leap; execution.Travel = 8; execution.JumpHeight = 4.2f; execution.HitAtEnd = true;
        // 2026-12-04: no 잔향 폭발 (the delayed second blast is the ferryman's 저승의 문); the landing leaves darkness instead.
        // 왕의 내려찍기 (the same leap, smaller) left the rotation for it.
        execution.AftershockDelay = 0; execution.Pool = kingPool; execution.Skill.Cooldown = 14;
        var kExecution = Warning("king_execution", "천공 처형", execution, Circle, On, 4.2f, 1, 1.5f, favor: SoulPatternFavor.Far, maxGap: 7, rest: .25f);
        var swords = Action<SoulBossActionData>("king_sword_rain", Skill("king_sword_rain", "흑검 강림", .45f, SoulDamageKind.Pierce),
            Combat(king, kingCombat, "finale"), 1.85f, .7f);
        swords.Skill.DamageSchool = SoulDamageSchool.Physical; swords.PulseInterval = .9f; swords.RetargetZones = true; swords.ApproachLead = .8f;
        var kSwords = Warning("king_sword_rain", "흑검 강림", swords, Circle, On, 2.2f, 1, 1.2f, 3, SoulPatternFavor.Spread, rest: .25f);
        var swordWave = Action<SoulBossSequenceActionData>("king_sword_wave", Skill("king_sword_wave", "대검 파열참", .75f, SoulDamageKind.Slash),
            Combat(king, kingCombat, "spin"), .8f, .7f);
        // 2026-11-23: the whole path is shown at once and the shockwave races down it (was three slow 1.15 s steps)
        swordWave.PulseInterval = .22f; swordWave.WarnAll = true; swordWave.HitTimes = new[] { 0f, .22f, .44f, .66f };
        swordWave.Steps = Enumerable.Range(0, 4).Select(i => new SoulBossAreaStep { OverrideArea = true, Shape = Box, Anchor = Ahead,
            Offset = new Vector2(i * 4, 0), Size = 4.5f, Width = 2.4f + i * 1f, Power = .8f + i * .2f }).ToArray();
        var kSwordWave = Warning("king_sword_wave", "대검 파열참", swordWave, Box, Ahead, 4.5f, 2.4f, 1.1f, favor: SoulPatternFavor.Far, rest: .25f);
        var crown = Action<SoulBossFanActionData>("king_crown", Skill("king_crown", "왕관의 처형선", .5f, SoulDamageKind.Arcane, SoulStatus.Silence, .3f, 2), Motion(king, "enrage"), 1.9f, .8f);
        crown.Lines = 4; crown.Volleys = 3; crown.PulseInterval = .9f; crown.VolleyTurn = 28; crown.Merge = 18;
        var kCrown = Warning("king_crown", "왕관의 처형선", crown, Box, Ahead, 13, 1.6f, 1.3f, favor: SoulPatternFavor.Spread, rest: .25f);
        var finale = Action<SoulBossSequenceActionData>("king_finale", Skill("king_finale", "왕좌의 종언", .8f, SoulDamageKind.Slash),
            kingCombat["finale"].Take(2).Concat(new[] { kingCombat["spin"][1], kingCombat["spin"][2], kingCombat["spin"][1], kingCombat["spin"][2],
                kingCombat["dance"][1], kingCombat["dance"][2], kingCombat["execution"][2], kingCombat["execution"][3], kingCombat["finale"][2], kingCombat["finale"][3] })
                .Concat(king["idle"].Take(2)).ToArray(), 4.4f, 1.3f);
        finale.PulseInterval = .9f; finale.HitTimes = new[] { 0f, .9f, 1.8f, 2.9f, 4.1f };
        finale.ActiveFrameTimes = new[] { 0f, .25f, .9f, 1.15f, 1.8f, 2.05f, 2.9f, 3.15f, 4.1f, 4.25f };
        finale.Steps = new[] {
            new SoulBossAreaStep { OverrideArea = true, Shape = Cone, Anchor = Ahead, Size = 11, Width = 145, Angle = -35, Power = .85f },
            new SoulBossAreaStep { OverrideArea = true, Shape = Cone, Anchor = Ahead, Size = 11, Width = 145, Angle = 35, Power = .85f },
            new SoulBossAreaStep { OverrideArea = true, Shape = Box, Anchor = Ahead, Size = 15, Width = 3.5f, Power = 1.15f },
            // 2026-12-04: ends away from the king (a shock ring, then the throne's fall over all the ground round him) — the
            // ferryman's 대홍수 ends with a safe spot at his side, so the two last blows no longer read alike
            new SoulBossAreaStep { OverrideArea = true, Shape = Ring, Anchor = Self, Size = 8.5f, Width = 3.5f, Power = 1.25f },
            new SoulBossAreaStep { OverrideArea = true, Shape = Circle, Anchor = Self, Size = 7.5f, Width = 1, Power = 2 } };
        finale.Skill.Cooldown = 28;
        var kFinale = Warning("king_finale", "왕좌의 종언", finale, Cone, Ahead, 11, 145, 2f, maxGap: 7, rest: .25f);

        // ── 2026-11-23: room-wide patterns and floor 9's own (user: no attack covered the map, floor 9 had no character) ──
        SoulBossLaneVolley Lane(float at, float angle, float width, float spacing, float phase, float power, float drag = 0)
            => new SoulBossLaneVolley { At = at, Shape = Box, Angle = angle, Width = width, Spacing = spacing, Phase = phase, Power = power, Drag = drag };
        // 9 망자의 강: the river of the dead floods across the whole room in bands and carries whoever it catches
        var river = Action<SoulBossLaneActionData>("ferry_river", Skill("ferry_river", "망자의 강", .6f, SoulDamageKind.Arcane, SoulStatus.Slow, .6f, 2), Motion(ferry, "ultimate"), 1.3f, .8f);
        river.Skill.Extra = Afflict(SoulStatus.Confuse, .3f, 2); river.Skill.Cooldown = 14; river.PulseInterval = 1;
        river.Volleys = new[] { Lane(0, 90, 3, 6.5f, 0, .9f, 1.8f), Lane(1.2f, 90, 3, 6.5f, .5f, .9f, 1.8f) };
        var fRiver = Warning("ferry_river", "망자의 강", river, Box, Ahead, 14, 3, 1.5f, maxGap: 6);
        var riverFlood = Action<SoulBossLaneActionData>("ferry_river_flood", Skill("ferry_river_flood", "범람하는 망자의 강", .7f, SoulDamageKind.Arcane, SoulStatus.Slow, .65f, 2.2f),
            ferryCombat["deluge"].Concat(ferry["idle"].Take(2)).ToArray(), 2.4f, 1);
        riverFlood.Skill.Extra = Afflict(SoulStatus.Confuse, .4f, 2.5f); riverFlood.Skill.Cooldown = 20; riverFlood.PulseInterval = 1;
        riverFlood.Volleys = new[] { Lane(0, 90, 3, 6.5f, 0, .9f, 1.8f), Lane(1.15f, 0, 3, 6.5f, .5f, .9f, 1.8f), Lane(2.3f, 45, 3.2f, 6.8f, .25f, 1.1f, 2.2f) };
        var fRiverFlood = Warning("ferry_river_flood", "범람하는 망자의 강", riverFlood, Box, Ahead, 14, 3, 1.6f, maxGap: 6);
        // 9 저승의 손: hands of the drowned break the ground in a line after every mercenary
        var hands = Action<SoulBossTrailActionData>("ferry_hands", Skill("ferry_hands", "저승의 손", .32f, SoulDamageKind.Arcane, SoulStatus.Slow, .45f, 1.5f), Motion(ferry, "cast"), 3.05f, .7f);
        hands.Steps = 7; hands.StepLength = 1.7f; hands.PulseInterval = .5f; hands.MaxTrails = 5; hands.Skill.Sap = .015f;
        var fHands = Warning("ferry_hands", "저승의 손", hands, Circle, On, 1.15f, 1, 1.1f, favor: SoulPatternFavor.Spread, maxGap: 6);
        // 10 흑검의 장막 (2026-12-04, was 어둠의 장막 — bands across the room like the ferryman's river): black swords fall
        // over the whole room on one colour of a checkerboard, then on the other, so the safe squares swap
        SoulBossLaneVolley Grid(float at, float phase, float radius, float spacing, float power)
            => new SoulBossLaneVolley { At = at, Shape = Circle, Grid = true, Size = radius, Spacing = spacing, Phase = phase, Power = power, Width = 1 };
        var curtain = Action<SoulBossLaneActionData>("king_curtain", Skill("king_curtain", "흑검의 장막", .7f, SoulDamageKind.Pierce, SoulStatus.Weaken, .4f, 2.5f), Motion(king, "ultimate"), 1.4f, .8f);
        curtain.Skill.DamageSchool = SoulDamageSchool.Physical; curtain.Skill.Cooldown = 16; curtain.PulseInterval = 1;
        curtain.Volleys = new[] { Grid(0, 0, 1.9f, 3.4f, 1), Grid(1.15f, .5f, 1.9f, 3.4f, 1) };
        var kCurtain = Warning("king_curtain", "흑검의 장막", curtain, Circle, Self, 1.9f, 1, 1.4f, maxGap: 7, rest: .25f);
        // 10 일식의 심판 (광폭화 필살기): the room goes dark; swords on the checkerboard twice, a giant X through him,
        // then the eclipse falls on the king's own ground (2026-12-04: was four lane volleys and a ring with a refuge by the
        // king — the same shape as the ferryman's flood)
        var judgment = Action<SoulBossLaneActionData>("king_judgment", Skill("king_judgment", "일식의 심판", .8f, SoulDamageKind.Arcane, SoulStatus.Fear, .35f, 1.5f),
            king["enrage"].Take(2).Concat(king["ultimate"]).Concat(kingCombat["finale"].Skip(2)).Concat(king["idle"].Take(2)).ToArray(), 4.5f, 1.4f);
        judgment.Skill.Cooldown = 30; judgment.PulseInterval = 1;
        judgment.Volleys = new[] { Grid(0, 0, 1.9f, 3.4f, .9f), Grid(1.05f, .5f, 1.9f, 3.4f, .9f),
            // one blade through the king each (spacing wider than any room): his 십자검 drawn across the whole room
            Lane(2.1f, 45, 3.2f, 40, 0, 1.1f), Lane(3.15f, -45, 3.2f, 40, 0, 1.1f), new SoulBossLaneVolley { At = 4.4f, Shape = Circle, Size = 7.5f, Width = 1, Power = 1.8f } };
        var kJudgment = Warning("king_judgment", "일식의 심판", judgment, Box, Ahead, 14, 2.6f, 1.8f, maxGap: 7, rest: .25f);

        void Configure(SoulMonsterData boss, SoulBossVisualData visual, SoulTelegraphData[] normal, SoulTelegraphData[] enraged)
        {
            boss.BossVisual = visual; boss.Portrait = visual.Idle[0]; boss.Tint = Color.white; boss.UseMonsterSprite = true;
            boss.Telegraphs = normal; boss.EnrageTelegraphs = enraged; boss.ActiveSkills = Array.Empty<SoulActiveSkillData>();
            EditorUtility.SetDirty(boss);
        }
        // 2026-11-23: 넋 흩뿌리기 · 망자의 비 · 강의 범람 left the rotation — the same circles-on-everyone and lanes the floors
        // above already use. Floor 9 now leans on the river (room-wide current), the hands that hunt and the boat.
        // The first entry opens the fight (and 광폭화). MaxGap only on the ultimates and each floor's signature moves; the rest
        // come by 기여도 and the waiting term (a MaxGap on most patterns turned the choice into a fixed cycle).
        // 2026-12-04 (user: the two bosses' patterns overlap): each kind of move now belongs to one boss.
        //   9 사공 — currents across the room, pulls toward him, blasts that come back, the boat's chained crossings; his
        //            big blows end with the safe ground at his side.
        //   10 왕 — swords and blades: checkerboard sword falls, crosses through him, fans, chases, leaps; his big blows end
        //            with the safe ground far from him.
        //   Out: 왕의 진군 (three chained dashes = the boat), 왕의 내려찍기 (= 천공 처형), 어둠 낙하 (= 흑검 강림),
        //   밤의 파도 (= 일식), 강물 덮치기 (= 혼 거두는 낫's crush); 그림자 창 행렬 stays out of 광폭화 (왕관의 처형선 is its form).
        Configure(dungeon.Roster(9).Boss, ferryVisual, new[] { fHook, fCrossing, fRiver, fHands, fLantern, fWhirlpool, fGates, fReaping, fCall, fOar },
            new[] { fDeluge, fRiverFlood, fCrossing, fHands, fRiver, fLantern, fWhirlpool, fGates, fReaping, fCall, fHook, fOar });
        Configure(dungeon.Roster(10).Boss, kingVisual, new[] { kDance, kCurtain, kSwordWave, kSwords, kSpin, kBlades, kExecution, kCall, kSpear, kCleave },
            new[] { kFinale, kJudgment, kSwordWave, kSwords, kSpin, kEclipse, kCrown, kBlades, kExecution, kCall, kDance, kCleave });
        foreach (var action in dungeon.Floors.Skip(8).SelectMany(f => f.Boss.Telegraphs.Concat(f.Boss.EnrageTelegraphs)).Select(t => t.Action).Distinct())
        { EditorUtility.SetDirty(action); EditorUtility.SetDirty(action.Skill); }
        AssetDatabase.SaveAssets();
        Debug.Log("DEEP BOSSES APPLIED: 12 ferry / 14 king actions, room-wide lanes, hunting trails, chained dashes, chasing whirl, multi-stage ultimates, mobile sword combat, bounded pools and summons.");
    }
}
