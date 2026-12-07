# 아이콘 그리기 — 2026-12-04 필살기 · 직업 스킬 보충 · 직업/공통 패시브

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-12-04

새로 생긴 **아이콘 64장**을 그린다. 지금은 모두 생성기가 찍은 IconArt 임시 그림(둥근 판 + 도형 하나)이다.

| 계열 | 장수 | 시트 |
|---|---:|---|
| 필살기 (직업마다 하나, Lv.21에 배움) | 18 | SK40–SK44 |
| 직업 스킬 보충 | 20 | SK45–SK49 |
| 직업 패시브 | 18 | PS17–PS21 |
| 공통 패시브 (누구나 레벨업에서 얻음) | 8 | PS22–PS23 |
| **합계** | **64** | **17 시트** |

- `Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다.
- 제작 방식은 `Docs/Icon_Redo_2026-11-10_KO.md`의 **2장**(1024 시트 → 칸마다 128로 바로 축소, 반투명 픽셀 0, 기준 그림 첨부)을 따른다.
- 진행 기록(`Image_Progress.md`)은 Claude가 적는다.
- 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`. **64장 모두 파일이 이미 있다.** 같은 파일명으로 PNG만 덮어쓴다(`.meta`는 손대지 않음).

---

## 0. 필살기는 한눈에 달라야 한다

필살기는 직업마다 하나뿐인 가장 큰 기술이다. 스킬 목록에서 다른 스킬과 섞여 보이므로 **두 가지로 구분한다.**

1. **테두리를 금색으로 그린다.** 판 색은 일반 스킬과 같지만, 판 둘레의 얇은 테두리를 밝은 금색 `#E8C060` 한 줄로 그린다. 바깥 검은 외곽선은 그대로 둔다. 일반 스킬은 테두리가 판보다 한 단계 밝은 같은 계열 색이다.
2. **효과를 가장 크게 그린다.** 효과가 판의 절반 이상을 덮고, 빛이 가장 세다. 실루엣은 작게 그려도 된다.

필살기가 아닌 SK45–SK49는 기존 스킬과 똑같이 그린다(금 테두리 없음).

---

## 1. 스킬 — 공통 프롬프트

모든 스킬 시트의 앞부분에 그대로 붙이고, 그 아래에 시트별 네 줄을 붙인다. **필살기 시트(SK40–SK44)에는 맨 아래 한 줄을 더 붙인다.**

```
Pixel-art fantasy RPG skill icon sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames between them. Each cell is one finished skill icon that matches the attached reference icons exactly in style:
- a rounded-square plaque that fills the cell, flat dark plaque background (colour given per cell) with a slightly darker vignette at the edges, a thin border one step lighter than the plaque, and a thin dark outline around the border; fully transparent outside the rounded corners
- ONE clear action: bold solid dark silhouette figures (at most three, simple 2-3 head tall shapes, no facial detail) plus ONE bright glowing effect — trail, impact burst, beam or ground circle — with strong light, sparks and rim light on the silhouettes
- allies are small silhouettes with a blue glow, enemies are dark silhouettes
- high contrast and saturated effect colours, clean empty background inside the plaque, readable at 48 px
- detailed pixel art with crisp edges, upper-left light
No text, letters, numbers, UI, watermark or sparkle mark, no grey smudges in the corners, no realistic people, no crowded scenes, no gradient backgrounds outside the plaque.
```

필살기 시트에만 덧붙이는 줄:

```
ULTIMATE SKILLS: on every icon of this sheet the thin border is bright gold #E8C060 instead of a lighter plaque colour (keep the dark outline outside it), and the effect is the biggest and brightest of any skill icon — it covers more than half of the plaque.
```

판 색과 기준 그림 (`Docs/ImageSpecs/02_Skills.md`의 표와 같다)

| 판 | 색 | 기준 그림 (첨부) |
|---|---|---|
| 물리 | dark reddish-brown `#6E2E24` | `skill_execution` · `skill_spear_lunge` · `skill_leap_shockwave` |
| 화염 | dark orange-brown `#7A3A12` | `skill_fire_bolt` · `skill_fire_enchant` · `skill_meteor` |
| 냉기 | dark ice-blue `#1C3E5E` | `skill_frost_shard` · `skill_ice_lance` · `skill_frost_enchant` |
| 비전·저주·제어 | deep purple `#3E2460` | `skill_mana_bolt` · `skill_judgment` · `skill_death_wail` |
| 치유 | dark green `#1E4A2A` | `skill_healing_light` · `skill_holy_touch` · `skill_life_blessing` |
| 보호 | steel blue-grey `#2E3A4A` | `skill_holy_shield` · `skill_iron_wall` · `skill_mana_shield` |
| 강화 | dark golden brown `#5A4418` | `skill_battle_focus` · `skill_consecrate` · `skill_war_cry` |

한 시트 안에서 판 색이 섞이면, 그 시트에서 가장 많이 쓴 판의 기준 그림 3장을 첨부한다. 필살기 시트에는 같은 직업의 기존 고급 스킬 한 장을 더 첨부한다(칸마다 적어 두었다).

직업 소재(무기·색)는 `Docs/Icon_NewJobs_2026-11-23_KO.md` 0장과 같다. 특히 지킬 것은 다음 둘이다.
- **영혼술사**: 연보라·흰 넋만 쓴다. 초록 불, 해골, 뼈, 바닥에서 빛나는 웅덩이나 문양은 그리지 않는다.
- **용기사**: 이번에 생긴 세 장(진룡의 숨결 · 용린 갑주 · 용미 휩쓸기)은 **땅에 발을 디딘 채** 그린다. 하늘로 뛰어오르거나 내리꽂히는 그림은 이미 세 장(도약 찌르기 · 급강하 · 용왕 강림)이나 있다.

---

## 2. 필살기 시트

### SK40 · 필살기 1 (검사 · 수호자 · 궁수 · 성직자) — `skill_ult_sword_cleave` · `skill_ult_iron_fortress` · `skill_ult_sirius` · `skill_ult_archangel`
기준 그림: 물리 + `skill_heaven_blade`
```
Top-left (skill_ult_sword_cleave — 일도양단: dashes forward and cuts everything on one long line, reddish-brown plaque #6E2E24): a swordsman silhouette crouched low at the far right edge with its sword held out behind, having just dashed through; ONE enormous perfectly straight white-steel slash line running across the whole plaque from left to right; three enemy silhouettes along the line split and toppling with red blood sparks
Top-right (skill_ult_iron_fortress — 철옹성: slams the shield down, drags every enemy in and stuns them, steel blue-grey plaque #2E3A4A): a heavily armoured guardian silhouette slamming a big tower shield down at the centre, a wide grey shockwave ring cracking the ground, four enemy silhouettes around it pulled inward along curved drag lines, small yellow stun stars over their heads
Bottom-left (skill_ult_sirius — 천랑성: a fan of star-lit arrows that pins every enemy in front, reddish-brown plaque #6E2E24): a small archer silhouette at the lower left with a drawn bow, a bright white star flaring at the bow, and seven or more star-white glowing arrows fanning out across the plaque toward the upper right like a spread of rays, pale blue star trails behind each, two or three enemy silhouettes at the far edge pinned by arrows with tiny star bursts
Bottom-right (skill_ult_archangel — 대천사의 날개: a great barrier on every ally and fast healing, dark green plaque #1E4A2A): huge spread white-gold wings of light filling the upper half of the plaque, three ally silhouettes with a blue glow beneath them each wrapped in a thin bright gold barrier outline, soft feathers of light drifting down
```
구분: 일도양단은 일섬(`skill_issen`, 한 사람을 베는 짧은 사선)이나 질풍참(`skill_gale_cut`, 연두 바람)과 달리 **판 전체를 가로지르는 곧은 흰 선 하나**다. 철옹성은 불괴의 성채(`skill_bastion`, 동료를 감싸는 방어)와 달리 **땅을 찍고 적을 끌어당기는** 공격 장면이다. 천랑성은 화살비(`skill_arrow_rain`, 위에서 쏟아짐)와 달리 **화살 한 발이 적 사이를 튄다**.

### SK41 · 필살기 2 (투사 · 마법사 · 길잡이 · 창기사) — `skill_ult_skyfall_fist` · `skill_ult_arcane_tide` · `skill_ult_hunt_begins` · `skill_ult_breakthrough`
기준 그림: 물리 + `skill_earth_shatter`
```
Top-left (skill_ult_skyfall_fist — 천붕권: a fist that caves in the ground and knocks everyone down, reddish-brown plaque #6E2E24): a brawler silhouette wrapped in an orange-red rage aura driving one giant glowing fist down into the ground, the ground caving into a crater with rock chunks flying, enemy silhouettes thrown off their feet around it
Top-right (skill_ult_arcane_tide — 비전 해일: a huge wave of raw magic that sweeps everything ahead, deep purple plaque #3E2460): a mage silhouette at the left edge thrusting a staff forward, a towering violet-blue wave of magic rolling across the plaque and widening as it goes, enemy silhouettes swept off their feet by the crest
Bottom-left (skill_ult_hunt_begins — 사냥 개시: a horn call that sharpens every ally, dark golden-brown plaque #5A4418): a scout silhouette blowing a curved hunting horn, wide golden-green sound rings spreading out, two ally silhouettes with a blue glow beside it with drawn bows and glinting eyes
Bottom-right (skill_ult_breakthrough — 만군 돌파: charges through the enemy line, piercing and throwing everyone aside, reddish-brown plaque #6E2E24): a lancer silhouette charging from the left with a long lance levelled, a huge white-steel drill cone streaming ahead of the lance tip across the plaque, a line of four enemy silhouettes thrown aside and falling
```
구분: 천붕권은 대지 분쇄(`skill_earth_shatter`, 두 주먹·갈라지는 땅)와 달리 **주먹 하나 + 움푹 꺼지는 구덩이**다. 비전 해일은 검기 비전파(`skill_spb_arcane_wave`, 얇은 냉기 물결)와 달리 **판을 덮는 보라 해일**이다. 사냥 개시는 퇴로의 신호(`skill_rally_signal`)와 달리 **뿔피리 + 활을 든 동료**다. 만군 돌파는 돌격 창(`skill_lance_charge`, 한 명)과 달리 **줄지어 선 적 넷을 뚫는다**.

### SK42 · 필살기 3 (화염마법사 · 빙결마법사 · 암살자 · 성기사) — `skill_ult_sunfall` · `skill_ult_absolute_zero` · `skill_ult_shadow_dance` · `skill_ult_crusade`
기준 그림: 화염 + `skill_meteor`
```
Top-left (skill_ult_sunfall — 태양 붕괴: a small sun bursts among the enemies, dark orange-brown plaque #7A3A12): a small blazing sun orb collapsing and exploding in the middle of a group of enemy silhouettes, a huge white-yellow core with orange fire rings spreading outward, enemies knocked down and burning
Top-right (skill_ult_absolute_zero — 절대 영도: everything around freezes at once, dark ice-blue plaque #1C3E5E): a frost mage silhouette at the centre with arms spread wide, a wide pale blue-white freezing ring bursting outward along the ground, enemy silhouettes around it locked inside blocks of ice
Bottom-left (skill_ult_shadow_dance — 그림자 난무: appears behind the enemy and cuts without stopping, reddish-brown plaque #6E2E24): an assassin silhouette stepping out of black smoke behind an enemy silhouette, a storm of many thin dark violet dagger slash arcs crisscrossing around the enemy, red blood sparks, two faint afterimages of the assassin
Bottom-right (skill_ult_crusade — 성전의 함성: declares a holy war, barriers and courage for every ally, dark golden-brown plaque #5A4418): a paladin silhouette raising a mace high under a tall golden war banner, golden sound rings radiating outward, ally silhouettes with a blue glow raising their weapons, each wrapped in a thin gold barrier outline
```
구분: 태양 붕괴는 운석(`skill_meteor`, 위에서 떨어지는 바위)과 달리 **떨어지지 않고 그 자리에서 터지는 작은 해**다. 절대 영도는 서리 파동(`skill_frost_nova`, 바닥의 얼음 가시)과 달리 **적이 얼음 덩어리에 갇힌다**. 그림자 난무는 그림자 처형(`skill_shadow_execution`, 한 번의 처형)과 달리 **수많은 칼날 궤적**이다. 성전의 함성은 수호의 함성(`skill_guardian_cry`, 강철 음파)과 달리 **금빛 군기 + 메이스**다.

### SK43 · 필살기 4 (저주술사 · 소환사 · 사령술사 · 마검사) — `skill_ult_ruin_curse` · `skill_ult_great_spirit` · `skill_ult_death_lord` · `skill_ult_element_dance`
기준 그림: 비전·저주·제어 + `skill_doom_field`
```
Top-left (skill_ult_ruin_curse — 파멸의 저주: a sign of ruin cut into the ground weakens and terrifies everyone on it, deep purple plaque #3E2460): a huge dark violet ruin sigil made of circles and sharp spikes (no letters or runes) glowing in the ground, enemy silhouettes standing on it hunched over and fleeing in fear, dark wisps rising from their bodies
Top-right (skill_ult_great_spirit — 대정령 소환: calls up a great fire spirit that keeps hurling fireballs, dark orange-brown plaque #7A3A12): a small summoner silhouette at the lower left raising a staff, a towering fire elemental with a flame body and glowing white eyes rising beside it and hurling a fireball at an enemy silhouette
Bottom-left (skill_ult_death_lord — 무덤의 기사단: raises two skeleton knights and a skeleton mage from the graves, deep purple plaque #3E2460): two armoured skeleton knights with tall shields and swords and one skeleton mage with a staff climbing out of cracked graves, green-black necromantic mist curling around them, a necromancer silhouette at the back raising one hand
Bottom-right (skill_ult_element_dance — 원소 난무: a whirl of burning and freezing blades that pulls enemies in, deep purple plaque #3E2460): a spellblade silhouette spinning at the centre, a whirlwind of sword arcs half orange flame and half ice-blue frost around it, enemy silhouettes pulled inward, some burning and some frosted
```
구분: 파멸의 저주는 재앙의 결계(`skill_doom_field`, 매초 피해를 주는 땅)와 달리 **땅에 새긴 큰 문양 + 달아나는 적**이다. 대정령 소환은 불의 정령(`skill_summon_fire`, 작은 정령)과 달리 **소환사보다 훨씬 큰 정령**이다. 무덤의 기사단은 망자의 군세(`skill_skeleton_legion`, 병사·궁수)와 달리 **방패를 든 해골 기사**가 주인공이다. 원소 난무는 마검 해방(`skill_spb_blade_release`, 보라 충격파)과 달리 **불과 서리가 반씩 섞인 회오리**다.

### SK44 · 필살기 5 (용기사 · 영혼술사) — `skill_ult_true_dragon_breath` · `skill_ult_soul_procession`
기준 그림: 화염 + `skill_drg_dragon_fall` · `skill_sbn_soul_storm`
```
Top-left (skill_ult_true_dragon_breath — 진룡의 숨결: breathes dragon fire from the spear point, dark orange-brown plaque #7A3A12): a dragoon silhouette with a horned helmet standing firmly on the ground at the left (NOT jumping, NOT in the air), a huge cone of dragon fire roaring out of its lance tip across the plaque, the faint shape of a red dragon head inside the flames, enemy silhouettes engulfed
Top-right (skill_ult_soul_procession — 저승의 행렬: the dead march through in a line, draining and terrifying everyone they pass, deep purple plaque #3E2460): a long procession of pale violet-white hooded ghosts marching in one straight line across the plaque, passing through enemy silhouettes that cower in fear, thin blue and yellow light threads pulled out of the enemies into the ghosts; no green, no bones, nothing glowing on the ground
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```
구분: 진룡의 숨결은 용의 포효(`skill_drg_dragon_roar`, 짧은 열기 부채꼴 + 겁먹은 적)와 달리 **창끝에서 나오는 긴 불길 + 용 머리**다. 용왕 강림처럼 공중에서 내려오는 구도는 절대 쓰지 않는다. 저승의 행렬은 영혼 폭풍(`skill_sbn_soul_storm`, 소용돌이)과 달리 **한 줄로 걷는 행렬**이다.

---

## 3. 직업 스킬 보충 시트 (금 테두리 없음)

### SK45 · 수호자 · 궁수 · 투사 · 창기사 — `skill_guard_reflect` · `skill_frost_arrow` · `skill_brawl_throw` · `skill_blood_tip`
기준 그림: 물리
```
Top-left (skill_guard_reflect — 반격의 방패: returns melee damage and bounces magic back, steel blue-grey plaque #2E3A4A): a guardian silhouette holding a tower shield up, an enemy claw glancing off the shield in sparks, a violet magic bolt bouncing off the shield back toward a distant enemy mage silhouette
Top-right (skill_frost_arrow — 서리 화살: slows and sometimes freezes, dark ice-blue plaque #1C3E5E): an ice-crystal tipped arrow with a frosty trail hitting an enemy silhouette whose legs are encased in ice
Bottom-left (skill_brawl_throw — 메치기: grabs and throws an enemy, reddish-brown plaque #6E2E24): a brawler silhouette heaving an enemy silhouette over its shoulder in a big arc with a motion trail, a dust burst where the enemy will land
Bottom-right (skill_blood_tip — 피의 창끝: a twisting thrust that bleeds and weakens, reddish-brown plaque #6E2E24): a close view of a spear tip twisting into an enemy silhouette, a red blood spiral streaming from the wound, the enemy slumping
```
구분: 반격의 방패는 철벽(`skill_iron_wall`, 버티기만 함)과 달리 **튕겨 나가는 공격**이 보여야 한다. 서리 화살은 발 묶기(`skill_pin_shot`, 맨 화살)와 달리 **얼음 화살촉 + 얼어붙은 다리**다. 피의 창끝은 꿰뚫기(`skill_spear_lunge`)와 달리 **비틀리는 창끝 + 피의 나선**이다.

### SK46 · 마법사 · 길잡이 · 화염마법사 · 빙결마법사 — `skill_arcane_blink` · `skill_powder_trap` · `skill_flame_cloak` · `skill_ice_barrier`
기준 그림: 화염
```
Top-left (skill_arcane_blink — 비전 섬광: pushes enemies away with a flash and teleports back, deep purple plaque #3E2460): a mage silhouette vanishing in a violet flash at the centre, enemy silhouettes knocked back outward, the same mage reappearing as a faint violet outline further back
Top-right (skill_powder_trap — 화약 덫: a trap that explodes under the first enemy, dark orange-brown plaque #7A3A12): a small iron trap with a powder keg half hidden in the ground exploding under an enemy silhouette's foot, an orange fire burst with smoke and sparks
Bottom-left (skill_flame_cloak — 불꽃 두르기: flames around the body burn whoever comes close, dark orange-brown plaque #7A3A12): a mage silhouette wrapped in a swirling ring of flames around its body, two enemy silhouettes at the edges recoiling with small burns
Bottom-right (skill_ice_barrier — 얼음 보호막: wraps the most hurt ally in thick ice, steel blue-grey plaque #2E3A4A): an ally silhouette with a blue glow on one knee, sealed inside a translucent faceted ice-crystal shell, an enemy blade shattering against the ice
```
구분: 화약 덫은 덫 설치(`skill_trap`, 이빨 덫)와 달리 **폭발**이 주인공이다. 불꽃 두르기는 화염 부여(`skill_fire_enchant`, 검 한 자루)와 달리 **몸 둘레를 도는 불꽃 고리**다. 얼음 보호막은 신성한 방패(`skill_holy_shield`, 금빛)·마나 보호막(`skill_mana_shield`, 청보라 육각)과 달리 **각진 얼음 결정 껍질**이다.

### SK47 · 암살자 · 성기사 · 저주술사 — `skill_silent_blade` · `skill_phantom_dance` · `skill_light_chain` · `skill_pain_chain`
기준 그림: 비전·저주·제어
```
Top-left (skill_silent_blade — 침묵의 칼: a cut to the throat that stops spells, reddish-brown plaque #6E2E24): an assassin silhouette's dagger slicing across an enemy silhouette's throat in a dark violet slash line, the enemy's raised casting hand fizzling out in broken sparks
Top-right (skill_phantom_dance — 환영 칼춤: a spin that cuts everyone around and confuses them, reddish-brown plaque #6E2E24): an assassin silhouette spinning with three dark violet afterimages around it, a ring of thin blade arcs, enemy silhouettes around it dizzy with small swirl marks over their heads
Bottom-left (skill_light_chain — 빛의 사슬: drags a distant enemy closer and weakens it, deep purple plaque #3E2460): a glowing golden chain of light flung from a paladin silhouette at the left, wrapping a distant enemy silhouette and dragging it closer
Bottom-right (skill_pain_chain — 고통의 사슬: a curse chain jumping between enemies, deep purple plaque #3E2460): a dark violet thorny chain jumping in a zig-zag between four enemy silhouettes, each enemy hunched and weakened
```
구분: 빛의 사슬(금빛, 끌어당김)과 고통의 사슬(검보라 가시, 적 사이를 튐)은 **색과 방향**으로 가른다. 영혼 족쇄(`skill_sbn_soul_shackle`, 연보라 넋 사슬)와도 겹치지 않게 한다.

### SK48 · 저주술사 · 소환사 · 사령술사 · 마검사 — `skill_plague_cloud` · `skill_gust_burst` · `skill_bone_spikes` · `skill_spb_mana_ward`
기준 그림: 비전·저주·제어
```
Top-left (skill_plague_cloud — 역병 구름: a poison cloud that hurts and poisons every second, deep purple plaque #3E2460): a sickly yellow-green poison cloud billowing over a group of enemy silhouettes that cough and stagger, small bubbles rising
Top-right (skill_gust_burst — 돌풍 폭발: wind bursts out and blows close enemies far away, dark golden-brown plaque #5A4418): a burst of swirling pale green wind exploding outward from a summoner silhouette, enemy silhouettes blown up and away
Bottom-left (skill_bone_spikes — 뼈 가시: bones burst out of the ground under an enemy, deep purple plaque #3E2460): sharp white bone spikes bursting out of the ground under an enemy silhouette, red blood drops, faint green mist at the base
Bottom-right (skill_spb_mana_ward — 마력 방벽: MP blocks damage and magic bounces back, steel blue-grey plaque #2E3A4A): a spellblade silhouette holding its sword upright, a translucent violet hexagon-patterned mana wall in front of it, a magic bolt rebounding off the wall
```
구분: 역병 구름은 연막탄(`skill_smoke_bomb`, 회색 연기)과 달리 **노란 초록 독구름**이다. 돌풍 폭발은 바람의 손짓(`skill_spirit_gust`, 부채꼴 바람)과 달리 **사방으로 터지는 바람**이다. 뼈 가시는 서리 파동(`skill_frost_nova`, 얼음 가시)과 달리 **흰 뼈**다. 마력 방벽은 마나 보호막(`skill_mana_shield`, 마법사 + 지팡이)과 달리 **검을 세운 마검사**다.

### SK49 · 용기사 · 영혼술사 — `skill_drg_scale_armor` · `skill_drg_tail_sweep` · `skill_sbn_soul_transfusion` · `skill_sbn_wandering_wraith`
기준 그림: 보호
```
Top-left (skill_drg_scale_armor — 용린 갑주: dragon scales grow over the armour, steel blue-grey plaque #2E3A4A): a dragoon silhouette standing firm on the ground as glowing red dragon scales spread over its armour, a fire burst sliding off it harmlessly
Top-right (skill_drg_tail_sweep — 용미 휩쓸기: a low full-circle sweep of the spear like a dragon's tail, reddish-brown plaque #6E2E24): a dragoon silhouette on the ground swinging its long lance in a low full circle, a wide sweeping arc trail shaped like a dragon tail, enemy silhouettes tripped and falling
Bottom-left (skill_sbn_soul_transfusion — 영혼 수혈: pours held souls into a wounded ally, dark green plaque #1E4A2A): a soulbinder silhouette holding a lantern staff, a stream of pale violet-white soul wisps flowing into a wounded ally silhouette with a blue glow, the ally's body glowing as it heals
Bottom-right (skill_sbn_wandering_wraith — 떠도는 원혼: a lost ghost darts from enemy to enemy, deep purple plaque #3E2460): a pale violet-white ghost wisp with a long trailing tail darting in a zig-zag between three enemy silhouettes, leaving a faint claw scratch on each
```
구분: 용기사 두 장은 **땅 위**다(뛰어오르지 않는다). 용린 갑주는 철벽(`skill_iron_wall`, 방패)과 달리 **몸에 돋는 붉은 비늘**이다. 용미 휩쓸기는 휩쓸기(`skill_spear_sweep`, 창기사 모래색)와 달리 **용 꼬리 모양 궤적**이다. 영혼 수혈은 치유의 빛(`skill_healing_light`, 금빛)과 달리 **연보라 넋이 흘러 들어간다**. 떠도는 원혼은 영혼 화살(`skill_sbn_soul_bolt`, 곧게 날아감)과 달리 **지그재그로 적 사이를 옮겨 다닌다**.

---

## 4. 패시브 — 공통 프롬프트

직업 패시브와 공통 패시브 모두 `05_Passives.md`의 틀을 쓴다(강철 리벳 팔각 + 청회 판). 고유 패시브(금테 팔각 + 남색 판)가 아니다.

기준 그림 (반드시 첨부): `passive_pathfinder_eye` · `passive_staff_bound` · `passive_paladin_oath`

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: steel frame with four small rivets at the corners and a dark outline, flat dark blue-grey inner plate #26303A; fully transparent outside the octagon
- ONE centred object or small group of objects on the plate, bright and clearly lit — an always-on trait, not a moment of action; no scene, no ground, no full figures
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, arrows or badges, watermark or sparkle mark, no smudges, no gold octagon frame.
```

괄호 안은 패시브 이름과 효과다. 그림의 뜻을 잡는 데만 쓴다.

---

## 5. 직업 패시브 시트

### PS17 · 암살자 · 검사 · 수호자 — `passive_job_vital_sense` · `passive_job_blood_scent` · `passive_job_one_on_one` · `passive_job_thorn_shield`
```
Top-left (passive_job_vital_sense — 급소 감각, assassin: higher critical chance and critical damage): a slim dagger point aimed at a glowing red weak-spot mark on a dark armour plate, a sharp red glint running along the blade edge
Top-right (passive_job_blood_scent — 피 냄새, assassin: a critical hit makes the next ones likelier for a while): a curved dagger with one red drop on its tip, thin wavy red scent trails rising from the drop
Bottom-left (passive_job_one_on_one — 일대일, swordsman: stronger when only one enemy is near): two crossed longswords locked edge to edge, one bright white spark at the crossing point
Bottom-right (passive_job_thorn_shield — 가시 방패, guardian: returns part of melee damage): a round steel shield covered in sharp spikes, one spike tip glinting with a small red drop
```
구분: 급소 감각(빨간 약점 표식 + 단검)과 피 냄새(핏방울 + 피어오르는 냄새)는 둘 다 단검이다. **표식 / 냄새**가 먼저 읽혀야 한다. 기존 급소 노리기 계열(`passive_vital_*` 등 눈 모양)과 겹치지 않게 눈은 그리지 않는다.

### PS18 · 투사 · 궁수 · 마법사 — `passive_job_desperate_blow` · `passive_job_unfallen` · `passive_job_weak_shot` · `passive_job_mana_cycle`
```
Top-left (passive_job_desperate_blow — 위기의 일격, brawler: the lower its HP, the harder it hits): a cracked clenched fist glowing with orange-red fire, a few small blood drops
Top-right (passive_job_unfallen — 쓰러지지 않는 자, brawler: once a floor it stands through a killing blow with 1 HP): a battered war axe planted upright in the ground with a torn red cloth tied to its handle, the axe still standing
Bottom-left (passive_job_weak_shot — 약점 사격, archer: more damage to enemies under a status): an arrowhead aimed at a small target ring, around the ring three tiny status symbols: a flame, an ice crystal and a green poison drop
Bottom-right (passive_job_mana_cycle — 마력 순환, mage: MP back on a kill): a blue mana crystal with a circle of small blue light orbs flowing around it
```

### PS19 · 마법사 · 화염마법사 · 빙결마법사 · 저주술사 — `passive_job_chain_surge` · `passive_job_blazing_soul` · `passive_job_shatter` · `passive_job_deep_curse`
```
Top-left (passive_job_chain_surge — 연쇄 증폭, mage: chain attacks jump once more): a yellow-white lightning bolt forking into three branches, a small bright spark at each end
Top-right (passive_job_blazing_soul — 타오르는 혼, fire mage: fire and burn skills deal more): a heart-shaped orange flame burning in a small iron brazier
Bottom-left (passive_job_shatter — 산산조각, frost mage: more damage to enemies under a status): a block of ice bursting into sharp shards from a bright impact point at its centre
Bottom-right (passive_job_deep_curse — 저주 심화, hex mage: its statuses land one level stronger): a dark violet cursed eye pendant with two thin dark chains spiralling into it
```
구분: 산산조각은 서리 계열(`passive_*frost*`)의 눈송이와 달리 **깨지는 얼음 덩어리**다. 저주 심화의 눈은 저주 문양 펜던트로, 사람 눈처럼 그리지 않는다.

### PS20 · 창기사 · 성직자 · 성기사 · 용기사 — `passive_job_firm_stance` · `passive_job_wound_care` · `passive_job_exorcist` · `passive_job_sky_lord`
```
Top-left (passive_job_firm_stance — 굳건한 자세, lancer: hardly pushed back or knocked down): a pair of armoured greaves planted wide on a cracked stone slab, the slab broken but the feet unmoved
Top-right (passive_job_wound_care — 상처 돌봄, priest: heals one more wound): a rolled white bandage with a glowing green healing leaf laid on it
Bottom-left (passive_job_exorcist — 망자 퇴치, paladin: more damage to the undead): a gold-glowing holy mace head pressing down on a cracked skull
Bottom-right (passive_job_sky_lord — 하늘의 지배자, dragoon: leap-down skills deal more): a red dragon-head lance tip pointing straight down out of a cloud, a red speed streak behind it
```

### PS21 · 사령술사 · 소환사 — `passive_job_bone_lord` · `passive_job_spirit_kin`
```
Top-left (passive_job_bone_lord — 뼈의 군주, necromancer: raised skeletons last longer): a crown made of bones resting above a small hourglass full of glowing green sand
Top-right (passive_job_spirit_kin — 정령 친화, summoner: spirits act more often): a staff crystal with four tiny spirit wisps orbiting it — orange flame, pale blue frost, pale green wind and white light
Bottom-left: leave this cell completely empty and transparent
Bottom-right: leave this cell completely empty and transparent
```
구분: 뼈의 군주는 기존 망자의 왕(`passive_death_lord`, 왕관)과 소재가 겹친다. **모래시계(오래 버틴다)**를 꼭 넣는다.

---

## 6. 공통 패시브 시트

누구나 레벨업에서 얻는 작은 패시브다. 특정 직업의 도구를 그리지 않는다(검·활·지팡이 어느 쪽으로도 읽히지 않게).

### PS22 — `passive_common_sharp_eye` · `passive_common_heavy_strike` · `passive_common_hunter_sense` · `passive_common_deep_breath`
```
Top-left (passive_common_sharp_eye — 날카로운 눈: slightly higher critical chance): a single sharp hawk eye with a bright white glint in the pupil
Top-right (passive_common_heavy_strike — 급소 강타: higher critical damage): a heavy round hammerhead striking a cracked armour plate, a bright yellow impact star at the crack
Bottom-left (passive_common_hunter_sense — 사냥꾼의 감: more damage to elites and bosses): a big curved monster horn crossed with a plain hunting knife
Bottom-right (passive_common_deep_breath — 깊은 호흡: more stamina): a pair of lungs drawn as a simple glowing yellow shape, a soft swirl of breath rising above them
```
구분: 날카로운 눈은 매의 눈(`passive_mastery_senses` 계열)과 겹치지 않게 **눈 하나만 크게** 그린다. 깊은 호흡은 전투 호흡(`passive_battle_breath`, 쓰러진 적 곁의 숨)과 달리 **노란 폐 모양**이다.

### PS23 — `passive_common_blood_thirst` · `passive_common_steady_legs` · `passive_common_finisher` · `passive_common_tough_hide`
```
Top-left (passive_common_blood_thirst — 흡혈 본능: heals a little of the damage dealt): a pair of small sharp fangs with a red drop flowing back up into them
Top-right (passive_common_steady_legs — 굳센 다리: pushed back less, falls less often): a sturdy leather boot planted on the ground with short grey push lines bending around it
Bottom-left (passive_common_finisher — 마무리 일격: more melee damage to enemies under 35% HP): a cracked red heart shape with a short plain blade about to strike it
Bottom-right (passive_common_tough_hide — 질긴 몸: wounds build up more slowly): a patch of thick stitched leather hide with a scratch mark that did not cut through
```
구분: 흡혈 본능은 기존 흡혈(`passive_blood_thirst`, 핏방울)과 키가 다르다. **송곳니**로 가른다. 굳센 다리는 굳건한 자세(PS20, 판금 각반 + 돌판)와 달리 **가죽 장화 하나**다.

---

## 7. 검수

1. 정확히 1/2 지점에서 자르고, 칸마다 **128×128로 한 번에 축소**한다(Lanczos 또는 area). 알파는 128 기준으로 잘라 **반투명 픽셀 0**.
2. 오른쪽 위·아래 모서리를 확대해 얼룩·워터마크가 없는지 본다.
3. 같은 계열 기존 그림 사이에 끼워 본다. **어느 것이 새 그림인지 티가 나면 다시 그린다.** 단, 필살기의 금 테두리는 일부러 다르게 한 것이다.
   - 스킬: `python Docs/tools/verify_images.py skill --sheet` (48px)
   - 패시브: `python Docs/tools/verify_images.py passive --sheet` (48px)
4. 임시 그림도 이미 128px라서 `verify_images.py --progress`는 이 64장을 끝난 것으로 센다. 그래서 끝났는지는 **눈으로** 판단한다(임시 그림 = 무늬 판 + 도형 하나).

넷 중 하나만 틀렸으면 그 칸만 다시 그린다.

---

## 8. 제출 전 확인

- [ ] 64장 모두 같은 경로·같은 파일명으로 덮어썼다 (`.meta` 손대지 않음)
- [ ] 128×128 RGBA, 반투명 픽셀 0, 틀 바깥 투명
- [ ] 필살기 18장 = 둥근 사각 + **금 테두리** + 가장 큰 효과 / 보충 스킬 20장 = 기존과 같은 테두리 / 패시브 26장 = **강철 리벳 팔각 + 청회 판**
- [ ] 용기사 새 그림 셋이 모두 땅 위에 있다
- [ ] 영혼술사 그림에 초록 불 · 해골 · 뼈 · 바닥 웅덩이가 없다
- [ ] 글자·숫자처럼 보이는 문양이 없다 (저주 문양은 원과 가시만)
- [ ] 모서리 얼룩·워터마크 없음
- [ ] 보고: 끝낸 시트 번호(SK40–SK49, PS17–PS23), 다시 그린 칸, 프롬프트와 다르게 그린 것과 그 이유

---

## 9. 범위 밖 (Claude가 유니티에서 처리)

- 진행 기록(`Image_Progress.md`), 아틀라스, 임포트 설정.
- 스킬 이펙트는 코드로 그리는 효과라 이미지가 필요 없다.
- 필살기라는 표시(툴팁 등급 칸의 "필살기")는 글자로 나온다. 아이콘에 글자를 넣지 않는다.
