namespace Vessel.Bridge
{
    /// <summary>
    /// 코어의 문자열 키 → 원작 에셋 파일 이름 (순수 C#: UnityEngine 없음 — dotnet 테스트가 같이 컴파일해서
    /// 가리키는 파일이 실제로 있는지 검사함, Tests~/AssetTableTests.cs).
    /// 에디터 메뉴(VesselSetupMenu)가 이 표로 카탈로그를 채우고, 런타임 Bridge는 카탈로그만 봄.
    /// 바꾸고 싶으면 이 파일 한 곳만 고치고 "Tools/Vessel/카탈로그 갱신".
    /// </summary>
    public static class AssetTable
    {
        // ------------------------------------------------------------------ 아이콘
        public const string IconFolder = "Assets/_project/3.Textures/Icons/SoulMercenaries/";

        /// <summary>
        /// 기본 규칙(키의 ':'를 '_'로 + .png — 원작 SoulIconSet과 같은 이름 규칙)으로 파일이 없는 키만 여기서 고름.
        /// 재능·패시브·영혼·각인 키는 원작에 같은 이름이 없어 뜻이 가까운 원작 아이콘(스킬·패시브·스탯·UI)을 골랐음(정함).
        /// </summary>
        static readonly string[,] IconAliases =
        {
            // 그릇 재능 22 (기획서 4.7)
            { "talent:piercing_breath", "ui_pierce" },
            { "talent:thick_soul", "stat_ImpactPower" },
            { "talent:wide_vessel", "ui_range" },
            { "talent:quick_pulse", "ui_cooldown" },
            { "talent:pulling_hand", "skill_drag_in" },
            { "talent:second_look", "guild_free_reroll" },
            { "talent:lasting_ground", "skill_fire_wall" },
            { "talent:mark_hunt", "skill_hex_brand" },
            { "talent:splitting_soul", "skill_fork_arrow" },
            { "talent:rebounding_soul", "skill_recoil_shot" },
            { "talent:echo", "stat_DoubleHit" },
            { "talent:aftershock", "skill_earth_shatter" },
            { "talent:soul_storm", "skill_sbn_soul_storm" },
            { "talent:hungry_vessel", "skill_soul_devour" },
            { "talent:seal", "skill_soul_seal" },
            { "talent:hold", "ui_preserve" },
            { "talent:soul_orbit", "skill_sbn_wandering_wraith" },
            { "talent:overlapping_shadow", "skill_phantom_dance" },
            { "talent:last_flame", "passive_fire_body" },
            { "talent:fourth_card", "guild_refresh" },
            { "talent:overflowing_soul", "passive_soul_harvest" },
            { "talent:big_vessel", "ui_expand" },
            // 직업 재능 6
            { "talent:blade_edge", "stat_SlashPower" },
            { "talent:blade_rhythm", "passive_battle_breath" },
            { "talent:hawk_eye", "stat_Accuracy" },
            { "talent:full_quiver", "skill_flurry" },
            { "talent:spreading_fire", "skill_flame_burst" },
            { "talent:kindling", "stat_FireFocus" },
            // 패시브 8 (원작 공통 패시브 아이콘이 이름까지 맞음)
            { "passive:vampiric", "passive_common_blood_thirst" },
            { "passive:deep_breath", "passive_common_deep_breath" },
            { "passive:sharp_eye", "passive_common_sharp_eye" },
            { "passive:finishing_blow", "passive_common_finisher" },
            { "passive:sturdy_legs", "passive_common_steady_legs" },
            { "passive:tough_body", "passive_common_tough_hide" },
            { "passive:vital_strike", "passive_common_heavy_strike" },
            { "passive:hunter_sense", "passive_common_hunter_sense" },
            // 영혼 6
            { "soul:soul_slime_green", "skill_soul_slime_spit" },
            { "soul:soul_slime_blue", "skill_soul_split" },
            { "soul:soul_wolf", "skill_soul_wolf_howl" },
            { "soul:soul_void_eye", "passive_void_gaze" },
            { "soul:soul_boar", "skill_soul_gore" },
            { "soul:soul_berserker", "skill_soul_war_frenzy" },
            // 각인 13 (기획서 5.5)
            { "imprint:tough_skin", "stat_MaxHp" },
            { "imprint:honed_edge", "stat_Attack" },
            { "imprint:swift_feet", "stat_MoveSpeed" },
            { "imprint:wide_hands", "stat_LootFind" },
            { "imprint:bright_eyes", "guild_experience" },
            { "imprint:long_breath", "stat_ActionSpeed" },
            { "imprint:stubborn_soul", "stat_DeathDefy" },
            { "imprint:choose_again", "guild_free_reroll" },
            { "imprint:deep_vessel_active", "ui_skill" },
            { "imprint:deep_vessel_passive", "ui_passive" },
            { "imprint:ember_scent", "stat_SoulFind" },
            { "imprint:soul_lure", "passive_soul_scent" },
            { "imprint:first_breath", "ui_level" },
            // 직업 이름이 원작 파일과 다른 것
            { "job:cleric", "job_priest" },
            { "job:ice_mage", "job_frost_mage" },
            { "job:hexer", "job_hex_mage" },
        };

        /// <summary>
        /// 화면에서 쓰는 UI 아이콘 키(기본 규칙 그대로 ui_*.png 등). M7b: uGUI 화면이 쓰는 것 더함(구르기 ui:leap, 키 ui:height, 종료 ui:exit,
        /// 튜토리얼 손 ui:tut_hand, 다시 뽑기 guild:free_reroll, 봉인 skill:soul_seal, 불 성질 stat:FireAttack …).
        /// 카드·영혼 "지금 → 다음" 줄의 스탯 아이콘은 Core.Growth.CardDiff.AllIconKeys(메뉴가 같이 넣음).
        /// </summary>
        public static readonly string[] UiIcons =
        {
            "ui:lock", "ui:soul", "ui:kills", "ui:trophy", "ui:level", "ui:skill", "ui:passive", "ui:soul_stone", "ui:gear", "ui:map", "ui:info",
            "ui:cooldown", "ui:exit", "ui:height", "ui:leap", "ui:tut_hand", "ui:range", "ui:pierce", "ui:preserve",
            "guild:free_reroll", "skill:soul_seal", "skill:phantom_dance", "stat:Accuracy", "stat:Attack", "stat:DoubleHit", "stat:FireAttack", "stat:MaxHp",
        };

        /// <summary>M7b: 원작 UI 글꼴 = TMP 기본 글꼴(원작 TMP Settings의 m_defaultFontAsset). 한글은 그 폴백표의 TDS_RPG_2 SDF(한글 11,172자).</summary>
        public const string UiFontAsset = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        public const string UiFontHangul = "Assets/PixelFantasy/Common/Fonts/TDS_RPG_2 SDF.asset";

        /// <summary>아이콘 키 → 파일 경로(IconFolder 기준 이름 + .png).</summary>
        public static string IconFile(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < IconAliases.GetLength(0); i++)
                if (IconAliases[i, 0] == key) return IconFolder + IconAliases[i, 1] + ".png";
            return IconFolder + key.Replace(':', '_') + ".png";
        }

        // ------------------------------------------------------------------ 몬스터 시트
        public const string MonsterFolder = "Assets/_project/3.Textures/MonsterSheets/";

        /// <summary>
        /// 적 종류 번호(Content.Enemies 순서) → 원작 몬스터 시트 폴더. 슬라임 초록·파랑과 정예 고블린 광전사는 같은 이름 시트가 없어
        /// 가까운 것을 고름(정함): 초록 → plague_slime, 파랑 → frost_slime, 정예 → night_beast.
        /// 시트의 칸 이름은 Idle_n · Run_n · Attack_n · Death_n (확인: shadow_wolf/SpriteSheet.png.meta).
        /// </summary>
        public static readonly string[] MonsterSheets =
        {
            "plague_slime",   // 0 초록 슬라임
            "shadow_wolf",    // 1 그림자 늑대
            "void_eye",       // 2 공허의 눈
            "lava_troll",     // 3 용암 트롤
            "boar",           // 4 멧돼지
            "frost_slime",    // 5 파랑 슬라임
            "night_beast",    // 6 정예 고블린 광전사
            BossSheet,        // 7 보스 결정 골렘(M6) — 원작 보스 시트, 칸 이름 walk_a_0~3·walk_b_0~3·idle_0~3 (확인: Base.png.meta)
        };

        /// <summary>M6: 결정 골렘 본체 시트(원작 Bosses/CrystalGolem/Base.png). 걷기 칸은 소문자 walk_ — 메뉴가 Run_ 대신 씀.</summary>
        public const string BossSheet = "Assets/_project/3.Textures/Bosses/CrystalGolem/Base.png";

        /// <summary>시트 경로. 표의 값이 .png로 끝나면 그 경로 그대로(보스), 아니면 MonsterSheets/이름/SpriteSheet.png.</summary>
        public static string MonsterSheet(int type)
        {
            if (type < 0 || type >= MonsterSheets.Length) return null;
            string n = MonsterSheets[type];
            return n.EndsWith(".png") ? n : MonsterFolder + n + "/SpriteSheet.png";
        }

        /// <summary>시트 칸 이름이 걷기(달리기) 프레임인가: 몬스터 Run_n, 보스 walk_a_n·walk_b_n.</summary>
        public static bool IsRunFrame(string spriteName) { return spriteName.StartsWith("Run_") || spriteName.StartsWith("walk_"); }

        /// <summary>시트 칸 이름이 서 있기 프레임인가: Idle_n · idle_n.</summary>
        public static bool IsIdleFrame(string spriteName) { return spriteName.StartsWith("Idle_") || spriteName.StartsWith("idle_"); }

        // ------------------------------------------------------------------ 캐릭터 (PixelHeroes)
        /// <summary>원작 유닛 프리팹(확인: Editor/SoulBossPracticeSceneCreator.cs 38행), 없으면 PixelHeroes 데모 프리팹.</summary>
        public const string CharacterPrefab = "Assets/_project/2.Prefabs/Unit/SoulUnit.prefab";
        public const string CharacterPrefabFallback = "Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Prefabs/Character.prefab";
        public const string PartFolder = "Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Sprites/";
        public const string PartFolderCommon = "Assets/PixelFantasy/PixelHeroes/Common/Sprites/"; // 머리카락(Hair)은 여기

        /// <summary>
        /// 직업별 겉모습 (UnitAppearanceData 문자열 형식 "이름#색"). 부품 이름은 PixelHeroes Sprites/<층>/<이름>.png가 있는 것만(테스트로 검사).
        /// 순서: Body, Head, Hair, Armor, Helmet, Weapon, Shield.
        /// </summary>
        public static readonly string[,] JobLooks =
        {
            { "swordsman", "Human", "Human", "Hair2#8A4836", "TravelerTunic", "", "Longsword", "" },
            { "archer", "Human", "Human", "Hair5#C64524", "ArcherTunic", "ArcherHood", "CurvedBow", "" },
            { "fire_mage", "Human", "Human", "Hair9#E6E0C8", "FireWizardRobe", "", "MagicWand", "" },
        };

        public static readonly string[] LookLayers = { "Body", "Head", "Hair", "Armor", "Helmet", "Weapon", "Shield" };

        /// <summary>직업의 겉모습 한 층(없으면 "").</summary>
        public static string Look(string job, int layer)
        {
            for (int i = 0; i < JobLooks.GetLength(0); i++)
                if (JobLooks[i, 0] == job) return JobLooks[i, 1 + layer];
            return layer < 2 ? "Human" : "";
        }

        // ------------------------------------------------------------------ 소리 (기획서 12.7)
        public const string SfxFolder = "Assets/_project/5.Audio/SFX/";
        public const string BgmFolder = "Assets/_project/5.Audio/BGM/";
        public static readonly string[] BgmNames = { "Title", "Lobby", "InGame", "Battle", "Boss" };

        /// <summary>
        /// 소리 이름 → 원작 효과음 파일 이름. 기획서 12.7 "새로 필요" 9종과 원작에 없는 키는 가장 가까운 기존 소리로 임시 연결(정함, 보고 목록).
        /// 음량·간격·동시 상한은 Cues.
        /// </summary>
        static readonly string[,] SfxAliases =
        {
            { "orb", "UI_Click" },               // 구슬 줍기 (새로 필요)
            { "levelup", "SKILL_BattleCry" },    // 레벨업 (새로 필요)
            { "card", "UI_Popup_Close" },        // 카드 선택 (새로 필요)
            { "soul", "SKILL_HealAura" },        // 영혼 흡수 (새로 필요)
            { "fusion", "SKILL_GravityCollapse" }, // 합성 (새로 필요)
            { "hurt", "ATK_Shield" },            // 피격 (새로 필요)
            { "death", "SKILL_DeathSentence" },  // 사망 (새로 필요)
            { "ember", "UI_Click" },             // 혼불 합산 (새로 필요)
            { "imprint", "SKILL_IronShield" },   // 각인 구매 (새로 필요)
            { "heartbeat", "SKILL_Bind" },       // 체력 30% 아래 심장 박동(기획서 12.6, 파일 없음)
            { "kill", "ATK_Shield" },            // 적이 죽음(작게)
            { "elite_kill", "SKILL_Shockwave" }, // 정예·보스 처치(큰 소리)
            { "telegraph", "SKILL_BossCharge" }, // 붉은 장판 예고(정예)
            { "boss_enrage", "SKILL_BossEnrage" }, // 보스 광폭(M6)
            { "victory", "SKILL_BattleCry" },    // 보스 처치·구역 돌파(M6, 새로 필요 — 임시)
            { "SKILL_Flame", "SKILL_PoisonZone" }, // 불꽃 두르기: 원작에 SKILL_Flame 없음
        };

        /// <summary>소리 이름(코어 SfxKey 또는 위 별명) → SFX 파일 이름(확장자 없음).</summary>
        public static string SfxFile(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return null;
            for (int i = 0; i < SfxAliases.GetLength(0); i++)
                if (SfxAliases[i, 0] == cue) return SfxAliases[i, 1];
            return cue;
        }

        /// <summary>쓰는 소리 이름 전부(메뉴가 카탈로그에 넣을 목록 + 테스트).</summary>
        public static string[] AllSfxCues()
        {
            var list = new System.Collections.Generic.List<string>
            {
                "UI_Click", "UI_Click_Back", "UI_Popup_Open", "UI_Popup_Close", "ATK_Knight", "ATK_Archer", "ATK_Mage",
                "SKILL_Meteor", "SKILL_ArrowRain", "SKILL_Shockwave", "SKILL_LeapStrike", "SKILL_SwiftStrike", "SKILL_PiercingDash", "SKILL_Bisect",
                "SKILL_BossSlam", "SKILL_BossCharge", "SKILL_BossEnrage",
            };
            for (int i = 0; i < SfxAliases.GetLength(0); i++) if (!list.Contains(SfxAliases[i, 0])) list.Add(SfxAliases[i, 0]);
            return list.ToArray();
        }

        /// <summary>
        /// 소리별 예산 (기획서 12.6·12.7 "종류별 동시 재생 수 제한"): 음량, 같은 소리 사이 최소 간격(초), 한 프레임 최대 수.
        /// 표에 없으면 기본(1.0, 0.06초, 2).
        /// </summary>
        public static void Budget(string cue, out float volume, out float minGap, out int perFrame)
        {
            volume = 1f; minGap = 0.06f; perFrame = 2;
            switch (cue)
            {
                case "orb": volume = 0.25f; minGap = 0.05f; perFrame = 1; break;
                case "ATK_Knight": case "ATK_Archer": case "ATK_Mage": volume = 0.45f; minGap = 0.04f; perFrame = 3; break; // 타격음 한 틱 3개까지
                case "kill": volume = 0.3f; minGap = 0.03f; perFrame = 4; break;                                               // 죽음 동시 4개까지
                case "hurt": volume = 0.8f; minGap = 0.2f; perFrame = 1; break;
                case "heartbeat": volume = 0.35f; minGap = 0.9f; perFrame = 1; break;
                case "ember": volume = 0.4f; minGap = 0.04f; perFrame = 1; break;
                case "telegraph": volume = 0.6f; minGap = 0.3f; perFrame = 1; break;
            }
        }

        // ------------------------------------------------------------------ 스킬 그림 (M7a)
        // 하늘 2026-12-13 "기존 프로젝트에 있는 이펙트 이미지(화살) 이런 거 하나도 사용 안 했네?" → 원작 그림으로.
        // 원작 이펙트는 거의 전부 SoulFxArt가 코드로 칠한 픽셀 그림(처음 부를 때 칠하고 캐시), 진짜 이미지 파일은 화살·마법탄 두 장뿐
        // (3.Textures/FX). 원작이 비슷한 스킬에 쓰는 그림을 SoulSkillFx.cs의 Style 표에서 골랐음(근거 줄은 표 오른쪽).

        public const string ArrowSprite = "Assets/_project/3.Textures/FX/projectile_arrow.png";        // 원작 SoulWorldView.Arrow(원거리 물리 공격)
        public const string MagicBoltSprite = "Assets/_project/3.Textures/FX/projectile_magicbolt.png"; // 원작 SoulWorldView.MagicBolt(마법 공격)

        public enum ArtSlot { Projectile = 1, Ground = 2, Burst = 3 }

        /// <summary>
        /// 모양 id(SkillDef.ShapeId) → 원작 그림 키: 날아가는 것 · 바닥(장판·베기·선·금) · 터짐.
        /// 키: "png:arrow" / "png:magicbolt" (위 파일), "fx:함수:팔레트" (SoulFxArt.함수(SoulFxPalette.팔레트)), "trap" (SoulSprites.Trap),
        /// "" = 원작에 맞는 그림이 없음 → 지금 도형 그대로(README "도형으로 남은 것").
        /// </summary>
        public static readonly string[,] SkillArt =
        {
            // 모양              날아가는 것          바닥                  터짐                 원작 근거(SoulSkillFx.cs)
            { "slash",          "fx:Wave:Steel",     "fx:Slash:Steel",     "" },                // Look.Slash 566~574행(Slash Steel), 검기 Wave 1025행
            { "sword_wave",     "fx:Wave:Steel",     "fx:Slash:Steel",     "" },                // sword_wave 206행 → Wave 1025~1033행
            { "whirl",          "fx:Shard:Steel",    "",                   "fx:Spin:Steel" },   // blade_storm Whirl 1035~1053행(Spin), 칼날은 Shard
            { "issen",          "",                  "fx:Beam:Soul",       "fx:Slash:Soul" },   // issen 99행 Slash + Beam 571행
            { "quick_shot",     "png:arrow",         "",                   "fx:Blast:Fire" },   // 원거리 물리 = Arrow(SoulWorldView 917행), 혼불 연사 폭발
            { "piercing_shot",  "png:arrow",         "fx:Beam:Wind",       "fx:Blast:Wind" },   // piercing_shot 77행 Arrow + Beam 621~626행
            { "arrow_rain",     "",                  "fx:Arrow:Steel",     "fx:Blast:Wind" },   // arrow_rain Rain 1376~1398행(떨어지는 Arrow)
            { "fire_bolt",      "fx:Missile:Fire",   "fx:Pool:Fire",       "fx:Blast:Fire" },   // fire_bolt 108행 Missile 866~876행 + Blast
            { "flame_cloak",    "fx:Flame:Fire",     "fx:Pool:Fire",       "fx:Nova:Fire" },    // flame_cloak 292행 Aura(SoulFieldFx 68~73·128~154행: Nova 고리 + Flame)
            { "meteor",         "fx:Missile:Fire",   "fx:Pool:Fire",       "fx:Blast:Fire" },   // meteor 128행 672~683행(떨어짐 + Blast), 불 장판 Pool
            { "throwing_knife", "fx:Shard:Steel",    "",                   "" },                // act_throwing_knife = Shot/Steel 72행(단검 그림은 원작에 없음 → 칼날 조각 Shard)
            { "powder_trap",    "",                  "fx:Pool:Fire",       "fx:Blast:Fire" },   // powder_trap 290행 Blast 587~598행, 덫은 SoulSprites.Trap
            { "leap_shockwave", "",                  "fx:Crack:Stone",     "fx:Spikes:Stone" }, // Leap 735~742행 · Plunge 1232~1262행(Crack, Spikes 1362행)
            { "sword_storm",    "fx:Wave:Steel",     "",                   "" },
            { "sky_volley",     "png:arrow",         "fx:Arrow:Steel",     "fx:Blast:Wind" },
            { "great_meteor",   "fx:Missile:Fire",   "fx:Pool:Fire",       "fx:Blast:Fire" },
            { "hostile_shot",   "png:magicbolt",     "",                   "" },                // 공허의 눈 탄(적) — 마법 공격 = MagicBolt(SoulWorldView 914행)
            { "spark",          "fx:Flame:Fire",     "",                   "" },                // 불똥(화염탄 A5)
        };

        /// <summary>표에 없거나 빈 칸이면 "" (= 도형).</summary>
        public static string Art(string shape, ArtSlot slot)
        {
            if (string.IsNullOrEmpty(shape)) return "";
            for (int i = 0; i < SkillArt.GetLength(0); i++)
                if (SkillArt[i, 0] == shape) return SkillArt[i, (int)slot];
            return "";
        }

        /// <summary>쓰는 그림 키 전부(중복 없이) — 판을 열기 전에 미리 칠해 두는 목록(FxArt.Prewarm)·테스트.</summary>
        public static string[] AllArtKeys()
        {
            var list = new System.Collections.Generic.List<string>();
            for (int i = 0; i < SkillArt.GetLength(0); i++)
                for (int k = 1; k < SkillArt.GetLength(1); k++)
                    if (SkillArt[i, k] != "" && !list.Contains(SkillArt[i, k])) list.Add(SkillArt[i, k]);
            // 표 밖에서 쓰는 것: 착지 금·퍼지는 고리(FxBridge), 메테오 그림자, 덫
            foreach (var extra in ExtraArtKeys) if (!list.Contains(extra)) list.Add(extra);
            return list.ToArray();
        }

        public static readonly string[] ExtraArtKeys =
        {
            "fx:Crack:Stone", "fx:Nova:Steel", "fx:Nova:Wind", "fx:Nova:Soul", "fx:Nova:Arcane", "fx:Nova:Stone",
            "fx:Blast:Steel", "fx:Blast:Soul", "fx:Blast:Arcane", "fx:Glow:Smoke", "trap",
        };

        /// <summary>원작 그림이 없어 도형으로 남은 것(README에 같은 목록).</summary>
        public static readonly string[] KeptShapes =
        {
            "분신(일섬·도약 충격파의 혼 분신) — 반투명 원 + 꼬리 (원작은 캐릭터 그림을 복제, 우리 분신 규칙과 안 맞음)",
            "검기 B·화살비 등이 남기는 선(Line) 중 일섬·관통 사격 외 — 늘인 네모",
            "장판·고리의 범위 원과 테두리 — 원작 그림 아래에 옅게 남김(판정 반경을 그대로 보이려고)",
            "메테오 그림자(예고) — 어두운 원(원작도 검은 Glow 원)",
            "적의 붉은 장판(예고) — 원작도 코드 도형",
            "단계 색(Lv.3~4 밝은 핵, Lv.5 윤곽 반짝, 합성 색 띠) — 우리 \"보이는 강화\" 표시라 원작 그림 위에 얹음",
        };
    }
}
