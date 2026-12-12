# 이미지 작업 진행 기록

> 시트 단위로 적는다 — 시트 = `Docs/ImageSpecs/` 의 `## 시트 XX00` (아이콘 4장).
> **Codex 는 이 파일을 고치지 않는다.** 사용자가 "작업 완료" 를 알리면 Claude 가 `python Docs/tools/verify_images.py --progress` 로 확인한 뒤 적는다.
> 상태: ⬜ 대기 · 🟨 진행(일부만 들어옴·검사 에러) · ✅ 완료(4장 모두 128px · 검사 통과) — 완료일은 확인한 날.

## 요약

| 계열 | 명세 | 시트 | 장수 | 완료 시트 | 완료 장수 |
|---|---|---:|---:|---:|---:|
| 직업 | `01` | 5 | 18 | 0 | 0 |
| 상태 이상 | `01` | 3 | 12 | 0 | 0 |
| 패턴 분류 | `01` | 2 | 6 | 0 | 0 |
| 용병 스킬 | `02` | 49 | 180 | 0 | 0 |
| 영혼 스킬 | `03` | 15 | 58 | 0 | 0 |
| 패턴 | `04` | 13 | 51 | 0 | 0 |
| 패시브 | `05` | 25 | 91 | 0 | 0 |
| 고유 패시브 | `06` | 53 | 197 | 0 | 0 |
| 스탯 | `07` | 24 | 95 | 0 | 0 |
| UI 기호 | `08` | 12 | 45 | 0 | 0 |
| **합계** | | **201** | **753** | **0** | **0** |

## 완료 이력

| 날짜 | 시트 | 장수 | 메모 |
|---|---|---:|---|

## 시트별

### 직업 (`01`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| JB01 | ⬜ | `job_swordsman` · `job_guardian` · `job_fighter` · `job_pathfinder` | |
| JB02 | ⬜ | `job_mage` · `job_priest` · `job_archer` · `job_summoner` | |
| JB03 | ⬜ | `job_fire_mage` · `job_frost_mage` · `job_hex_mage` | |
| JB04 | ⬜ | `job_lancer` · `job_assassin` · `job_necromancer` | |
| JB05 | ⬜ | `job_paladin` · `job_spellblade` · `job_dragoon` · `job_soulbinder` | |

### 상태 이상 (`01`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| SA01 | ⬜ | `status_Bleed` · `status_Poison` · `status_Burn` · `status_Chill` | |
| SA02 | ⬜ | `status_Freeze` · `status_Stun` · `status_Fear` · `status_Petrify` | |
| SA03 | ⬜ | `status_Slow` · `status_Confuse` · `status_Weaken` · `status_Silence` | |

### 패턴 분류 (`01`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| CT01 | ⬜ | `category_Attack` · `category_Defense` · `category_Movement` · `category_Encounter` | |
| CT02 | ⬜ | `category_Support` · `category_Chain` | |

### 용병 스킬 (`02`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| SK01 | ⬜ | `skill_fire_bolt` · `skill_fire_wall` · `skill_meteor` · `skill_thunder_strike` | |
| SK02 | ⬜ | `skill_frost_shard` · `skill_ice_lance` · `skill_blizzard` · `skill_frost_prison` | |
| SK03 | ⬜ | `skill_mana_bolt` · `skill_arcane_burst` · `skill_chain_lightning` · `skill_gravity_well` | |
| SK04 | ⬜ | `skill_curse_weakness` · `skill_slow_spell` · `skill_confusion` · `skill_petrify_gaze` | |
| SK05 | ⬜ | `skill_fire_enchant` · `skill_frost_enchant` · `skill_haste` · `skill_mana_shield` | |
| SK06 | ⬜ | `skill_quick_shot` · `skill_aimed_shot` · `skill_alert_shot` · `skill_pin_shot` | |
| SK07 | ⬜ | `skill_arrow_rain` · `skill_piercing_shot` · `skill_trap` · `skill_smoke_bomb` | |
| SK08 | ⬜ | `skill_issen` · `skill_execution` · `skill_heaven_blade` · `skill_battle_focus` | |
| SK09 | ⬜ | `skill_frenzy` · `skill_rage_charge` · `skill_ground_slam` · `skill_leap_shockwave` | |
| SK10 | ⬜ | `skill_war_cry` · `skill_guardian_cry` · `skill_roar` · `skill_taunt` | |
| SK11 | ⬜ | `skill_iron_wall` · `skill_bastion` · `skill_holy_shield` · `skill_ward_prayer` | |
| SK12 | ⬜ | `skill_healing_light` · `skill_holy_touch` · `skill_renewal_vow` · `skill_life_blessing` | |
| SK13 | ⬜ | `skill_prayer` · `skill_blessed_rain` · `skill_sanctuary` · `skill_purify` | |
| SK14 | ⬜ | `skill_resurrection` · `skill_miracle` · `skill_sacrifice` · `skill_consecrate` | |
| SK15 | ⬜ | `skill_summon_fire` · `skill_summon_frost` · `skill_summon_wind` · `skill_summon_light` | |
| SK16 | ⬜ | `skill_judgment` · `skill_pack_call` · `skill_shortcut` | |
| SK17 | ⬜ | `skill_spear_lunge` · `skill_spear_push` · `skill_lance_charge` · `skill_spear_wall` | |
| SK18 | ⬜ | `skill_spear_sweep` · `skill_sky_pierce` · `skill_vital_stab` · `skill_fade_out` | |
| SK19 | ⬜ | `skill_shadow_step` · `skill_flurry` · `skill_weak_spot` · `skill_shadow_execution` | |
| SK20 | ⬜ | `skill_bone_arrow` · `skill_life_drain` · `skill_summon_skeleton_warrior` · `skill_soul_harvest` | |
| SK21 | ⬜ | `skill_bone_armor` · `skill_death_wail` | |
| SK22 | ⬜ | `skill_summon_skeleton_archer` · `skill_skeleton_legion` | |
| SK23 | ⬜ | `skill_sword_wave` · `skill_gale_cut` · `skill_counter_stance` · `skill_blade_storm` | |
| SK24 | ⬜ | `skill_spirit_gust` · `skill_spirit_aegis` · `skill_earth_grasp` · `skill_spirit_king_storm` | |
| SK25 | ⬜ | `skill_fire_arrow` · `skill_fork_arrow` · `skill_gale_arrow` | |
| SK26 | ⬜ | `skill_savage_bite` · `skill_indomitable` · `skill_earth_shatter` | |
| SK27 | ⬜ | `skill_net_throw` · `skill_flash_bomb` · `skill_ambush_shot` | |
| SK28 | ⬜ | `skill_shoulder_bash` · `skill_drag_in` · `skill_earth_splitter` | |
| SK29 | ⬜ | `skill_shaft_sweep` · `skill_javelin` · `skill_throat_cut` · `skill_venom_dance` | |
| SK30 | ⬜ | `skill_corrosion_curse` | |
| SK31 | ⬜ | `skill_pal_holy_strike` · `skill_pal_light_brand` · `skill_pal_justice_hammer` · `skill_pal_guardian_rush` | |
| SK32 | ⬜ | `skill_pal_devotion_aura` · `skill_pal_retribution_aura` · `skill_pal_light_vow` · `skill_pal_divine_aegis` | |
| SK33 | ⬜ | `skill_spb_mana_slash` · `skill_spb_flame_blade` · `skill_spb_frost_blade` · `skill_spb_thunder_blade` | |
| SK34 | ⬜ | `skill_spb_spell_flash` · `skill_spb_element_burst` · `skill_spb_arcane_wave` · `skill_spb_mana_rend` | |
| SK35 | ⬜ | `skill_pal_light_bulwark` · `skill_spb_blade_release` | |
| SK36 | ⬜ | `skill_drg_scale_thrust` · `skill_drg_rising_thrust` · `skill_drg_sky_lance` · `skill_drg_dragon_roar` | |
| SK37 | ⬜ | `skill_drg_jump_thrust` · `skill_drg_dive` · `skill_drg_dragon_fall` · `skill_drg_blood_awaken` | |
| SK38 | ⬜ | `skill_sbn_soul_bolt` · `skill_sbn_soul_bind` · `skill_sbn_soul_siphon` · `skill_sbn_wraith_burst` | |
| SK39 | ⬜ | `skill_sbn_soul_shackle` · `skill_sbn_soul_rip` · `skill_sbn_soul_aegis` · `skill_sbn_soul_storm` | |
| SK40 | ⬜ | `skill_ult_sword_cleave` · `skill_ult_iron_fortress` · `skill_ult_sirius` · `skill_ult_archangel` | 필살기 · Icon_Ultimates_2026-12-04_KO |
| SK41 | ⬜ | `skill_ult_skyfall_fist` · `skill_ult_arcane_tide` · `skill_ult_hunt_begins` · `skill_ult_breakthrough` | 필살기 · Icon_Ultimates_2026-12-04_KO |
| SK42 | ⬜ | `skill_ult_sunfall` · `skill_ult_absolute_zero` · `skill_ult_shadow_dance` · `skill_ult_crusade` | 필살기 · Icon_Ultimates_2026-12-04_KO |
| SK43 | ⬜ | `skill_ult_ruin_curse` · `skill_ult_great_spirit` · `skill_ult_death_lord` · `skill_ult_element_dance` | 필살기 · Icon_Ultimates_2026-12-04_KO |
| SK44 | ⬜ | `skill_ult_true_dragon_breath` · `skill_ult_soul_procession` | 필살기 · Icon_Ultimates_2026-12-04_KO |
| SK45 | ⬜ | `skill_guard_reflect` · `skill_frost_arrow` · `skill_brawl_throw` · `skill_blood_tip` | Icon_Ultimates_2026-12-04_KO |
| SK46 | ⬜ | `skill_arcane_blink` · `skill_powder_trap` · `skill_flame_cloak` · `skill_ice_barrier` | Icon_Ultimates_2026-12-04_KO |
| SK47 | ⬜ | `skill_silent_blade` · `skill_phantom_dance` · `skill_light_chain` · `skill_pain_chain` | Icon_Ultimates_2026-12-04_KO |
| SK48 | ⬜ | `skill_plague_cloud` · `skill_gust_burst` · `skill_bone_spikes` · `skill_spb_mana_ward` | Icon_Ultimates_2026-12-04_KO |
| SK49 | ⬜ | `skill_drg_scale_armor` · `skill_drg_tail_sweep` · `skill_sbn_soul_transfusion` · `skill_sbn_wandering_wraith` | Icon_Ultimates_2026-12-04_KO |

### 영혼 스킬 (`03`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| SS01 | ⬜ | `skill_soul_abyss_gate` · `skill_soul_void` · `skill_soul_gods_wrath` · `skill_soul_death_sentence` | |
| SS02 | ⬜ | `skill_soul_legion_of_dead` · `skill_soul_bog_summon` · `skill_soul_swallow` · `skill_soul_whirlpool` | |
| SS03 | ⬜ | `skill_soul_dragon_breath` · `skill_soul_fire_breath` · `skill_soul_dive_bomb` · `skill_soul_hellfire_smash` | |
| SS04 | ⬜ | `skill_soul_flame_burst` · `skill_soul_split` · `skill_soul_lava_pool` · `skill_soul_acid_pool` | |
| SS05 | ⬜ | `skill_soul_dragon_scale` · `skill_soul_tidal` · `skill_soul_splash` · `skill_soul_ice_floor` | |
| SS06 | ⬜ | `skill_soul_blood_suck` · `skill_soul_blood_pact` · `skill_soul_life_drain` · `skill_soul_bat_form` | |
| SS07 | ⬜ | `skill_soul_agony_curse` · `skill_soul_soul_sap` · `skill_soul_curse_doll` · `skill_soul_seal` | |
| SS08 | ⬜ | `skill_soul_bone_rise` · `skill_soul_bone_shield` · `skill_soul_bone_spear` · `skill_soul_bone_breaker` | |
| SS09 | ⬜ | `skill_soul_beastform` · `skill_soul_gore` · `skill_soul_mud_roll` · `skill_soul_wolf_howl` | |
| SS10 | ⬜ | `skill_soul_shadow_arrow` · `skill_soul_shadow_hide` · `skill_soul_shadow_pounce` · `skill_soul_paralyze_claw` | |
| SS11 | ⬜ | `skill_soul_dynamite` · `skill_soul_pickpocket` · `skill_soul_plunder` · `skill_soul_devour` | |
| SS12 | ⬜ | `skill_soul_boulder_throw` · `skill_soul_troll_regen` · `skill_soul_war_frenzy` · `skill_soul_statue` | |
| SS13 | ⬜ | `skill_soul_crystal_reflect` · `skill_soul_crystal_wall` · `skill_soul_light_barrier` · `skill_soul_demon_pact` | |
| SS14 | ⬜ | `skill_soul_slime_spit` · `skill_soul_tongue_lash` · `skill_soul_plague_cloud` · `skill_soul_molt` | |
| SS15 | ⬜ | `skill_soul_tail_sweep` · `skill_soul_arrow_rain` | |

### 패턴 (`04`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| PT01 | ⬜ | `pattern_Slash` · `pattern_Swing` · `pattern_Whirl` · `pattern_Thrust` | |
| PT02 | ⬜ | `pattern_DoubleThrust` · `pattern_AnkleStrike` · `pattern_Ambush` · `pattern_Charge` | |
| PT03 | ⬜ | `pattern_Punch` · `pattern_Kick` · `pattern_Claw` · `pattern_Rake` | |
| PT04 | ⬜ | `pattern_Bow` · `pattern_PoisonArrow` · `pattern_AlertShot` · `pattern_ThrowingKnife` | |
| PT05 | ⬜ | `pattern_ManaBolt` · `pattern_MagicCast` · `pattern_DreadBolt` · `pattern_SpellFocus` | |
| PT06 | ⬜ | `pattern_FireSpit` · `pattern_FrostSpit` · `pattern_PoisonSting` · `pattern_ApplyPoison` | |
| PT07 | ⬜ | `pattern_Guard` · `pattern_Counter` · `pattern_Cover` · `pattern_GuardThrust` | |
| PT08 | ⬜ | `pattern_Dodge` · `pattern_Roll` · `pattern_EvadeFollowup` · `pattern_RollSlash` | |
| PT09 | ⬜ | `pattern_Approach` · `pattern_Rush` · `pattern_Flank` · `pattern_Escort` | |
| PT10 | ⬜ | `pattern_KeepDistance` · `pattern_Kite` · `pattern_KiteMaster` · `pattern_Sprint` | |
| PT11 | ⬜ | `pattern_CatchBreath` · `pattern_SecondWind` · `pattern_Kihap` · `pattern_ManaBreath` | |
| PT12 | ⬜ | `pattern_Meditate` · `pattern_Prayer` · `pattern_NatureCommunion` · `pattern_FirstAid` | |
| PT13 | ⬜ | `pattern_Encourage` · `pattern_Taunt` · `pattern_ComboFinish` | |

### 패시브 (`05`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| PS01 | ⬜ | `passive_adaptability` · `passive_endurance` · `passive_precise_senses` · `passive_hunter_instinct` | |
| PS02 | ⬜ | `passive_adrenaline` · `passive_effortless` · `passive_familiar_weapon` · `passive_battle_breath` | |
| PS03 | ⬜ | `passive_cartography` · `passive_pathfinder_eye` · `passive_secret_paths` · `passive_tireless` | |
| PS04 | ⬜ | `passive_meditation` · `passive_staff_bound` · `passive_sturdy_build` · `passive_stone_skin` | |
| PS05 | ⬜ | `passive_blood_thirst` · `passive_devour` · `passive_war_breath` · `passive_abyss` | |
| PS06 | ⬜ | `passive_execution` · `passive_vital_spot` · `passive_tracking` · `passive_frenzy` | |
| PS07 | ⬜ | `passive_fire_body` · `passive_frost_body` · `passive_magma_scale` · `passive_tide_guard` | |
| PS08 | ⬜ | `passive_swamp_blood` · `passive_plague` · `passive_rot_flesh` · `passive_venom_body` | |
| PS09 | ⬜ | `passive_crystal_hide` · `passive_troll_blood` · `passive_scales` · `passive_frog_legs` | |
| PS10 | ⬜ | `passive_ore_sense` · `passive_scent` · `passive_soul_harvest` | |
| PS11 | ⬜ | `passive_death_lord` · `passive_undying` | |
| PS12 | ⬜ | `passive_paladin_oath` · `passive_growth_soul_feast` · `passive_growth_dragon_blood` | |
| PS13 | ⬜ | `passive_wraith_veil` · `passive_soul_scent` · `passive_ash_body` · `passive_ferry_lantern` | |
| PS14 | ⬜ | `passive_oblivion_chant` · `passive_soul_reap` · `passive_river_of_dead` · `passive_shadow_body` | |
| PS15 | ⬜ | `passive_night_hunt` · `passive_void_gaze` · `passive_void_body` · `passive_dark_oath` | |
| PS16 | ⬜ | `passive_dark_crown` | |
| PS17 | ⬜ | `passive_job_vital_sense` · `passive_job_blood_scent` · `passive_job_one_on_one` · `passive_job_thorn_shield` | Icon_Ultimates_2026-12-04_KO |
| PS18 | ⬜ | `passive_job_desperate_blow` · `passive_job_unfallen` · `passive_job_weak_shot` · `passive_job_mana_cycle` | Icon_Ultimates_2026-12-04_KO |
| PS19 | ⬜ | `passive_job_chain_surge` · `passive_job_blazing_soul` · `passive_job_shatter` · `passive_job_deep_curse` | Icon_Ultimates_2026-12-04_KO |
| PS20 | ⬜ | `passive_job_firm_stance` · `passive_job_wound_care` · `passive_job_exorcist` · `passive_job_sky_lord` | Icon_Ultimates_2026-12-04_KO |
| PS21 | ⬜ | `passive_job_bone_lord` · `passive_job_spirit_kin` | Icon_Ultimates_2026-12-04_KO |
| PS22 | ⬜ | `passive_common_sharp_eye` · `passive_common_heavy_strike` · `passive_common_hunter_sense` · `passive_common_deep_breath` | Icon_Ultimates_2026-12-04_KO |
| PS23 | ⬜ | `passive_common_blood_thirst` · `passive_common_steady_legs` · `passive_common_finisher` · `passive_common_tough_hide` | Icon_Ultimates_2026-12-04_KO |
| PS24 | ⬜ | `talent_career_mentor` · `talent_career_veteran` · `talent_career_marcher` · `talent_career_medic` | Icon_Career_2026-12-12_KO |
| PS25 | ⬜ | `talent_career_tactician` · `talent_career_vanguard` · `talent_career_lookout` · `talent_career_treasure` | Icon_Career_2026-12-12_KO |

### 고유 패시브 (`06`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| SG01 | ⬜ | `passive_sig_bran` · `passive_sig_reina` · `passive_sig_sylvaine` · `passive_sig_mina` | |
| SG02 | ⬜ | `passive_sig_dale` · `passive_sig_hawk` · `passive_sig_rin` · `passive_sig_nile` | |
| SG03 | ⬜ | `passive_sig_crow` · `passive_sig_arte` · `passive_sig_jude` · `passive_sig_hargen` | |
| SG04 | ⬜ | `passive_sig_camilla` · `passive_sig_serin` · `passive_sig_kin` · `passive_sig_haku` | |
| SG05 | ⬜ | `passive_sig_leon` · `passive_sig_seira` · `passive_sig_zena` · `passive_sig_volk` | |
| SG06 | ⬜ | `passive_sig_gar` · `passive_sig_mira` · `passive_sig_ragna` · `passive_sig_fenri` | |
| SG07 | ⬜ | `passive_sig_asha` · `passive_sig_belian` · `passive_sig_gail` · `passive_sig_baron` | |
| SG08 | ⬜ | `passive_sig_aegis` · `passive_sig_brunhild` · `passive_sig_doyun` · `passive_sig_sebastian` | |
| SG09 | ⬜ | `passive_sig_gordon` · `passive_sig_gor` · `passive_sig_olaf` · `passive_sig_greta` | |
| SG10 | ⬜ | `passive_sig_marta` · `passive_sig_hanna` · `passive_sig_edgar` · `passive_sig_rohan` | |
| SG11 | ⬜ | `passive_sig_ian` · `passive_sig_pip` · `passive_sig_ruru` · `passive_sig_skip` | |
| SG12 | ⬜ | `passive_sig_sylvia` · `passive_sig_owen` · `passive_sig_lyra` · `passive_sig_aura` | |
| SG13 | ⬜ | `passive_sig_astaro` · `passive_sig_luciel` · `passive_sig_aeris` · `passive_sig_isolde` | |
| SG14 | ⬜ | `passive_sig_nova` · `passive_sig_philip` · `passive_sig_rosa` · `passive_sig_elena` | |
| SG15 | ⬜ | `passive_sig_bella` · `passive_sig_ember` · `passive_sig_pipi` · `passive_sig_batel` | |
| SG16 | ⬜ | `passive_sig_aidan` · `passive_sig_nerea` · `passive_sig_zahara` · `passive_sig_nua` | |
| SG17 | ⬜ | `passive_sig_morgan` · `passive_sig_theron` · `passive_sig_lucy` · `passive_sig_harin` | |
| SG18 | ⬜ | `passive_sig_kael` · `passive_sig_lumi` · `passive_sig_odo` · `passive_sig_oscar` | |
| SG19 | ⬜ | `passive_sig_agnes` · `passive_sig_eve` · `passive_sig_alma` · `passive_sig_magda` | |
| SG20 | ⬜ | `passive_sig_aria` · `passive_sig_sui` · `passive_sig_seraphin` · `passive_sig_noel` | |
| SG21 | ⬜ | `passive_sig_cob` · `passive_sig_ethan` · `passive_sig_mei` · `passive_sig_sian` | |
| SG22 | ⬜ | `passive_sig_jesse` · `passive_sig_finn` · `passive_sig_olga` · `passive_sig_yuna` | |
| SG23 | ⬜ | `passive_sig_nate` · `passive_sig_gareth` · `passive_sig_gabriel` · `passive_sig_lumen` | |
| SG24 | ⬜ | `passive_sig_bor` · `passive_sig_toby` · `passive_sig_grom` · `passive_sig_yak` | |
| SG25 | ⬜ | `passive_sig_bahar` · `passive_sig_sora` | |
| SG26 | ⬜ | `passive_sig_cassia` · `passive_sig_doran` · `passive_sig_valkir` | |
| SG27 | ⬜ | `passive_sig_liss` · `passive_sig_rok` · `passive_sig_nox` | |
| SG28 | ⬜ | `passive_sig_vayla` · `passive_sig_kars` · `passive_sig_malakai` | |
| SG29 | ⬜ | `passive_sig_tessia` · `passive_sig_grovan` · `passive_sig_iris` · `passive_sig_maro` | |
| SG30 | ⬜ | `passive_sig_tir` · `passive_sig_sila` · `passive_sig_boro` · `passive_sig_eirin` | |
| SG31 | ⬜ | `passive_sig_rena` · `passive_sig_kairn` · `passive_sig_tolga` · `passive_sig_elwin` | |
| SG32 | ⬜ | `passive_sig_obern` · `passive_sig_argen` | |
| SG33 | ⬜ | `passive_sig_igna` · `passive_sig_braze` · `passive_sig_rubia` · `passive_sig_kardin` | |
| SG34 | ⬜ | `passive_sig_solen` · `passive_sig_agnis` · `passive_sig_vermia` | |
| SG35 | ⬜ | `passive_sig_glacia` · `passive_sig_boris` · `passive_sig_lint` · `passive_sig_seres` | |
| SG36 | ⬜ | `passive_sig_kaya` · `passive_sig_isbel` · `passive_sig_halvar` · `passive_sig_nordin` | |
| SG37 | ⬜ | `passive_sig_ophelia` · `passive_sig_drea` · `passive_sig_morak` · `passive_sig_yana` | |
| SG38 | ⬜ | `passive_sig_lilith` · `passive_sig_barnak` · `passive_sig_enoch` | |
| SG39 | ⬜ | `passive_sig_isabel` · `passive_sig_garon` · `passive_sig_felix` · `passive_sig_magnus` | |
| SG40 | ⬜ | `passive_sig_cecilia` · `passive_sig_drakan` | |
| SG41 | ⬜ | `passive_sig_veno` · `passive_sig_mir` · `passive_sig_jak` · `passive_sig_runak` | |
| SG42 | ⬜ | `passive_sig_vipera` · `passive_sig_zero` | |
| SG43 | ⬜ | `passive_sig_selene` · `passive_sig_bogdan` · `passive_sig_mara` · `passive_sig_hebel` | |
| SG44 | ⬜ | `passive_sig_azrael` · `passive_sig_belladonna` | |
| SG45 | ⬜ | `passive_sig_gideon` · `passive_sig_odric` · `passive_sig_serana` · `passive_sig_halden` | |
| SG46 | ⬜ | `passive_sig_yvette` · `passive_sig_rodel` · `passive_sig_aurelia` · `passive_sig_baldur` | |
| SG47 | ⬜ | `passive_sig_sigrid` · `passive_sig_kaz` · `passive_sig_estelle` · `passive_sig_ludvik` | |
| SG48 | ⬜ | `passive_sig_mireille` · `passive_sig_tarik` · `passive_sig_igraine` · `passive_sig_kairos` | |
| SG49 | ⬜ | `passive_sig_silva` · `passive_sig_drake` · `passive_sig_rainer` · `passive_sig_kira` | |
| SG50 | ⬜ | `passive_sig_eivind` · `passive_sig_sven` · `passive_sig_sieg` · `passive_sig_astrid` | |
| SG51 | ⬜ | `passive_sig_sonya` · `passive_sig_irena` · `passive_sig_mora` · `passive_sig_kes` | |
| SG52 | ⬜ | `passive_sig_ella` · `passive_sig_nir` · `passive_sig_amelia` · `passive_sig_erebos` | |
| SG53 | ⬜ | `passive_sig_michaela` · `passive_sig_askaron` · `passive_sig_regina` · `passive_sig_bellona` | |

### 스탯 (`07`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| ST01 | ⬜ | `stat_Strength` · `stat_Vitality` · `stat_Agility` · `stat_Magic` | |
| ST02 | ⬜ | `stat_Will` · `stat_Luck` · `stat_Regeneration` · `stat_Durability` | |
| ST03 | ⬜ | `stat_AntiMagic` · `stat_Recovery` · `stat_SlashPower` · `stat_ImpactPower` | |
| ST04 | ⬜ | `stat_PiercePower` · `stat_Attack` · `stat_Armor` · `stat_SpellPower` | |
| ST05 | ⬜ | `stat_MaxHp` · `stat_MaxStamina` · `stat_MaxMp` · `stat_CursedHp` | |
| ST06 | ⬜ | `stat_HpRegen` · `stat_StaminaRegen` · `stat_MpRegen` · `stat_ManaRegenRate` | |
| ST07 | ⬜ | `stat_ActionSpeed` · `stat_MoveSpeed` · `stat_Accuracy` · `stat_Evasion` | |
| ST08 | ⬜ | `stat_CritChance` · `stat_CritDamage` · `stat_DoubleHit` · `stat_ArmorShred` | |
| ST09 | ⬜ | `stat_PhysicalResist` · `stat_MagicResist` · `stat_ManaShield` · `stat_SpellReflect` | |
| ST10 | ⬜ | `stat_FireAttack` · `stat_ColdAttack` · `stat_LightningAttack` · `stat_EarthAttack` | |
| ST11 | ⬜ | `stat_WindAttack` · `stat_ToxicAttack` · `stat_WindResist` · `stat_ToxicResist` | |
| ST12 | ⬜ | `stat_FireResist` · `stat_ColdResist` · `stat_LightningResist` · `stat_EarthResist` | |
| ST13 | ⬜ | `stat_BleedResist` · `stat_PoisonResist` · `stat_BurnResist` · `stat_ChillResist` | |
| ST14 | ⬜ | `stat_FearResist` · `stat_StunResist` · `stat_PetrifyResist` · `stat_WoundResist` | |
| ST15 | ⬜ | `stat_KnockbackResist` · `stat_DownResist` · `stat_BodyWeight` · `stat_Threat` | |
| ST16 | ⬜ | `stat_PatternCostReduce` · `stat_RepeatCostReduce` · `stat_LowHpCostReduce` · `stat_LoadRatio` | |
| ST17 | ⬜ | `stat_FreePatternChance` · `stat_FreeSkillChance` · `stat_TirelessWalk` · `stat_BuffDuration` | |
| ST18 | ⬜ | `stat_LifeSteal` · `stat_KillStamina` · `stat_KillMana` · `stat_ExecuteBonus` | |
| ST19 | ⬜ | `stat_EliteDamage` · `stat_LowHpDamage` · `stat_DuelFocus` · `stat_CrowdFury` | |
| ST20 | ⬜ | `stat_DeathDefy` · `stat_DefyRage` · `stat_Thorns` · `stat_HolyBane` | |
| ST21 | ⬜ | `stat_GoldFind` · `stat_LootFind` · `stat_SoulFind` · `stat_BookDiscount` | |
| ST22 | ⬜ | `stat_FearAura` · `stat_RegenAura` · `stat_GuardAura` · `stat_DarkSight` | |
| ST23 | ⬜ | `stat_FireFocus` · `stat_ChainBonus` · `stat_BattleCaster` · `stat_StaffBound` | |
| ST24 | ⬜ | `stat_PotionPower` · `stat_StatusGrade` · `stat_WoundMend` | |

### UI 기호 (`08`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| UI01 | ⬜ | `ui_potion` · `ui_potion_mana` · `ui_potion_stamina` · `ui_antidote` | |
| UI02 | ⬜ | `ui_scroll_heal` · `ui_scroll_fury` · `ui_scroll_guard` · `ui_scroll_gale` | |
| UI03 | ⬜ | `ui_scroll_breath` · `ui_scroll_purify` · `ui_scroll_return` · `ui_camp` | |
| UI04 | ⬜ | `ui_gold` · `ui_soul` · `ui_preserve` · `ui_vault` | |
| UI05 | ⬜ | `ui_close` · `ui_expand` · `ui_fold` · `ui_unfold` | |
| UI06 | ⬜ | `ui_map` · `ui_exit` · `ui_follow` · `ui_look` | |
| UI07 | ⬜ | `ui_leader` · `ui_party` · `ui_gear` · `ui_lock` | |
| UI08 | ⬜ | `ui_kills` · `ui_level` · `ui_equipment` · `ui_race` | |
| UI09 | ⬜ | `ui_skill` · `ui_passive` · `ui_buff` · `ui_trigger` | |
| UI10 | ⬜ | `ui_range` · `ui_pierce` · `ui_knockback` · `ui_leap` | |
| UI11 | ⬜ | `ui_cooldown` · `ui_height` · `ui_dot_hero` · `ui_dot_monster` | |
| UI12 | ⬜ | `ui_base` | |

### 토너먼트 등급 뱃지 (`09`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| TR01 | ⬜ | `ui_tier_bronze` · `ui_tier_silver` · `ui_tier_gold` · `ui_tier_platinum` | |
| TR02 | ⬜ | `ui_tier_master` · `ui_tier_champion` | |

### 토너먼트 연출 · 토큰 상점 (`10`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| TS01 | ⬜ | `ui_trophy` · `ui_token` · `ui_gear_box` · `ui_spell_box` | |
| TS02 | ⬜ | `ui_soul_stone` | |

### 연금술 영약 병 (`Docs/Alchemy_Art_Brief_KO.md`)

| 시트 | 상태 | 파일 | 완료일 |
|---|---|---|---|
| AL01 | ✅ | `elixir_bottle_1`~`6` · `elixir_liquid_1`~`6` (→ `Assets/Resources/SoulAlchemy/`, Read/Write 켬) | 2026-12-07 |
