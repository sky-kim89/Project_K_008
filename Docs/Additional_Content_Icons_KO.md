# 추가 콘텐츠 아이콘 제작 및 연결

2026-11-10 · 내장 image_gen 사용.

- 총 78개: 직업 배지 6, 스킬 34, 고유 패시브 9, 토너먼트 등급 6, 길드 업그레이드 23.
- 각 이미지는 128×128 RGBA PNG이며 독립 파일로 저장합니다. 논리 32×32로 정리한 뒤 정수 4배로 확대합니다.
- 기존 61개 이미지의 GUID를 유지하고, 신규 17개에 독립 GUID를 부여합니다.
- 마법사 전문 직업 스킬 12개와 반동 사격·퇴로의 신호는 각 스킬 전용 Icon 참조를 사용합니다.
- 직업 배지는 SoulIconSet.JobKey, 토너먼트 배지는 기존 ui_tier_* 키로 조회합니다.
- 콘텐츠 재생성 시 이미 존재하는 그림을 덮어쓰지 않습니다.

최종 파일: `Assets/_project/3.Textures/Icons/SoulMercenaries/`
검수: `output/content-icons/review.png` (128·48·18px)
4개씩 미리보기: `output/content-icons/four-up/index.md`
생성 프롬프트: `output/content-icons/prompts.json`
생성 결과 매핑: `output/content-icons/generated.json`
원본 백업: `output/content-icons/before/`

- 직업 배지는 기존 job_mage/job_swordsman/job_summoner를 참조해 방패 문장과 직업 도구 형태로 통일했습니다.
- 사용자 요청 이후 직업·길드 이미지는 2×2 시트로 4칸씩 생성한 뒤 각 칸을 독립 PNG로 분리했습니다. 마지막 시트의 남는 칸은 투명하게 비웠습니다.
- 길드 업그레이드의 guild:* 키를 유지해 기존 노드에 연결했습니다.

## 최종 이미지 파일

- `Assets/_project/3.Textures/Icons/SoulMercenaries/job_fire_mage.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/job_frost_mage.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/job_hex_mage.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/job_lancer.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/job_assassin.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/job_necromancer.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_ember_arrow.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_blazing_arrow.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_flame_burst.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_inferno.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_frost_touch.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_frost_nova.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_hail_bolt.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_glacial_crush.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_hex_brand.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_silence_curse.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_terror_curse.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_doom_field.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_recoil_shot.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_rally_signal.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_spear_lunge.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_spear_push.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_lance_charge.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_spear_wall.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_spear_sweep.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_sky_pierce.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_vital_stab.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_fade_out.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_shadow_step.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_flurry.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_weak_spot.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_shadow_execution.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_bone_arrow.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_life_drain.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_summon_skeleton_warrior.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_summon_skeleton_archer.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_skeleton_legion.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_soul_harvest.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_bone_armor.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/skill_death_wail.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_cassia.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_doran.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_valkir.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_liss.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_rok.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_nox.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_vayla.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_kars.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/passive_sig_malakai.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tier_bronze.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tier_silver.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tier_gold.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tier_platinum.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tier_master.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tier_champion.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_carry.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_church.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_condition.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_contacts.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_counsel.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_discount.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_mastery.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_objects.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_point.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_react.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_renown.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_sparring.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_training_cost.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_training_time.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_camp_supply.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_stone_supply.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_experience.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_free_reroll.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_manual.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_shared.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_rest.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_quest.png`
- `Assets/_project/3.Textures/Icons/SoulMercenaries/guild_refresh.png`

## 검증

- 78개 이미지 모두 128×128 RGBA, 투명 모서리, 이미지 중복 없음.
- 기존 61개 이미지의 GUID 유지, 신규 17개 독립 GUID.
- Unity에서 78개 스프라이트 임포트·아틀라스 조회와 34개 스킬 전용 참조 검증 통과.
- 별도 검증 복사본에서 아이콘·직업 스킬 카탈로그를 재생성한 뒤에도 이미지 바이트와 개별 참조 유지 확인.
- 로그: `output/content-icons/unity-validation.log`, 결과: `output/content-icons/asset-checks.json`.
- 실기기 화면은 확인하지 않았습니다.
