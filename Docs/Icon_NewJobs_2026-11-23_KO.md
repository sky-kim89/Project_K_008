# 아이콘 그리기 — 2026-11-23 새 직업 넷 (성기사 · 마검사 · 용기사 · 영혼술사)

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-23

새 직업 넷(`Docs/New_Jobs_KO.md`)에 필요한 **아이콘 77장**을 그린다. 지금은 모두 생성기가 찍은 IconArt 임시 그림(둥근 판 + 도형 하나)이다.

| 계열 | 장수 | 시트 |
|---|---:|---|
| 직업 배지 | 4 | JB05 |
| 직업 스킬 | 34 | SK31–SK39 |
| 직업 패시브 | 3 | PS12 |
| 고유 패시브 (모집 용병) | 36 | SG45–SG53 |
| **합계** | **77** | **20 시트** |

- `Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다.
- 제작 방식은 `Docs/Icon_Redo_2026-11-10_KO.md`의 **2장**(1024 시트 → 칸마다 128로 바로 축소, 반투명 픽셀 0, 기준 그림 첨부)을 따른다.
- 시트 번호는 `Docs/ImageSpecs/`의 01(JB05) · 02(SK31–SK39) · 05(PS12) · 06(SG45–SG53)과 같다. 진행 기록(`Image_Progress.md`)은 Claude가 적는다.
- 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`. **77장 모두 파일이 이미 있다** — 같은 파일명으로 PNG만 덮어쓴다(`.meta` 손대지 않음).

---

## 0. 네 직업 — 그림의 소재

| 직업 | 무기 · 소재 | 기운의 색 | 닮으면 안 되는 기존 직업 |
|---|---|---|---|
| 성기사 | 메이스 + 둥근 버클러, 판금 기사 | **금백 신성 빛** | 성직자(태양 성표 · 치유), 수호자(대형 방패 · 함성) |
| 마검사 | 곧은 장검, 칼날에 두르는 마력 · 원소 | **보라-백 마력**, 불 · 서리 · 번개 | 검사(맨 강철 검), 마법사(지팡이 · 수정) |
| 용기사 | 긴 창, 용 머리 장식, 용 비늘 갑주, 뿔 투구 | **붉은 용의 피 · 불길**, 하늘 | 창기사(모래색 창 + 깃발, 땅 위에서 싸움) |
| 영혼술사 | 지팡이, 영혼 등불, 사슬 | **연보라 넋 불꽃**(게임 속 영혼 색, `ui_soul`과 같은 빛) | 사령술사(초록 불 · 뼈 · 해골), 저주술사(초록 저주 문양) |

- 용기사의 핵심은 **하늘로 솟구쳤다가 내리꽂히는 것**이다. 공중에 있는 동안은 아무 공격도 닿지 않는다.
- 영혼술사의 영혼은 **뼈 없는 연보라 넋**이다. 초록 불이나 해골을 그리지 않는다. 그것은 사령술사다.
- 성기사의 빛은 **금백**이다. 초록 치유 빛은 `skill_pal_light_vow` 한 장에만 쓴다.

---

## 1. 직업 배지 — 시트 JB05

기준 그림 (반드시 첨부): `job_lancer` · `job_necromancer` · `job_priest`

틀은 기존 배지와 같다. **방패 문장 실루엣**(위가 평평하고 아래가 뾰족하다)을 직업 색으로 채우고, 그 위에 직업 도구 하나를 밝게 얹는다. 직업 색은 고정이다. 다른 화면에서 이 색으로 직업을 가른다.

| 칸 | 키 | 직업 | 직업 색 |
|---|---|---|---|
| 왼쪽 위 | `job_paladin` | 성기사 | 진홍 `#8C2438` |
| 오른쪽 위 | `job_spellblade` | 마검사 | 자홍 `#B0449A` |
| 왼쪽 아래 | `job_dragoon` | 용기사 | 흑철 `#46505E` |
| 오른쪽 아래 | `job_soulbinder` | 영혼술사 | 짙은 남 `#2C3070` |

```
Pixel-art fantasy RPG job badge sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames between them. Each cell is one job badge that matches the attached reference badges exactly in style:
- a heraldic shield silhouette (flat top, pointed bottom) filling the cell, filled with the flat job colour given per cell with soft shading, a thin lighter rim and a dark outline; fully transparent outside the shield
- ONE bright job tool centred on the shield, clearly lit, readable at 24 px
- detailed pixel art with crisp edges, upper-left light
No text, letters, numbers, runes that look like writing, watermark or sparkle mark, no smudges.
Top-left (job_paladin, deep crimson shield #8C2438): an upright steel flanged mace with its head at the top, a small round gold-rimmed buckler behind the lower shaft, a soft golden holy glow around the mace head
Top-right (job_spellblade, magenta shield #B0449A): a straight longsword standing point-up, its blade wrapped in a bright violet-white arcane flame running from hilt to tip, two tiny violet sparks beside the blade
Bottom-left (job_dragoon, dark iron slate shield #46505E): a long lance crossing the shield diagonally with the point aimed DOWN to the lower right, a red dragon-head shaped guard where blade meets shaft, a pair of small red dragon wings spread behind the lance
Bottom-right (job_soulbinder, midnight indigo shield #2C3070): an iron lantern hanging from a short chain at the top, a bright pale violet soul flame with a tiny ghostly face glowing inside the lantern
```

구분
- `job_paladin`: 수호자는 리벳 박힌 **대형 방패**, 성직자는 **태양 성표**다. 성기사는 **메이스가 주인공**이고 버클러는 작게 뒤에 둔다. 십자는 쓰지 않는다(치유 기호와 겹친다).
- `job_spellblade`: 검사(맨 강철 검, 은청 판)와 같은 구도다. **칼날 전체가 마력 불꽃으로 빛나야** 한다.
- `job_dragoon`: 창기사(모래색 판, 창 + 깃발, 창끝이 위)와 반대로 **창끝이 아래를 향하고, 용 머리 장식과 날개**가 있다.
- `job_soulbinder`: 사령술사(해골 지팡이, 초록)와 겹치지 않게 **등불 + 연보라 넋**만 그린다. 뼈와 해골은 넣지 않는다.

---

## 2. 직업 스킬 — 공통 프롬프트

모든 스킬 시트의 앞부분에 그대로 붙이고, 그 아래에 시트별 네 줄을 붙인다.

```
Pixel-art fantasy RPG skill icon sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames between them. Each cell is one finished skill icon that matches the attached reference icons exactly in style:
- a rounded-square plaque that fills the cell, flat dark plaque background (colour given per cell) with a slightly darker vignette at the edges, a thin border one step lighter than the plaque, and a thin dark outline around the border; fully transparent outside the rounded corners
- ONE clear action: bold solid dark silhouette figures (at most three, simple 2-3 head tall shapes, no facial detail) plus ONE bright glowing effect — trail, impact burst, beam or ground circle — with strong light, sparks and rim light on the silhouettes
- allies are small silhouettes with a blue glow, enemies are dark silhouettes
- high contrast and saturated effect colours, clean empty background inside the plaque, readable at 48 px
- detailed pixel art with crisp edges, upper-left light
No text, letters, numbers, UI, watermark or sparkle mark, no grey smudges in the corners, no realistic people, no crowded scenes, no gradient backgrounds outside the plaque.
```

판 색과 기준 그림 (`Docs/ImageSpecs/02_Skills.md`의 표와 같다)

| 판 | 색 | 기준 그림 (첨부) |
|---|---|---|
| 물리 | dark reddish-brown `#6E2E24` | `skill_execution` · `skill_spear_lunge` · `skill_leap_shockwave` |
| 화염 | dark orange-brown `#7A3A12` | `skill_fire_bolt` · `skill_fire_enchant` · `skill_meteor` |
| 냉기 | dark ice-blue `#1C3E5E` | `skill_frost_shard` · `skill_ice_lance` · `skill_frost_enchant` |
| 번개 | dark indigo `#2A2A6A` | `skill_chain_lightning` · `skill_thunder_strike` · `skill_mana_bolt` |
| 비전·저주·제어 | deep purple `#3E2460` | `skill_mana_bolt` · `skill_judgment` · `skill_death_wail` |
| 치유 | dark green `#1E4A2A` | `skill_healing_light` · `skill_holy_touch` · `skill_life_blessing` |
| 보호 | steel blue-grey `#2E3A4A` | `skill_holy_shield` · `skill_iron_wall` · `skill_mana_shield` |
| 강화 | dark golden brown `#5A4418` | `skill_battle_focus` · `skill_consecrate` · `skill_war_cry` |

판 색이 한 시트 안에서 섞이면, 그 시트에서 가장 많이 쓰는 판의 기준 그림 3장을 첨부한다.

---

## 3. 스킬 시트

### SK31 · 성기사 타격·제어 — `skill_pal_holy_strike` · `skill_pal_light_brand` · `skill_pal_justice_hammer` · `skill_pal_guardian_rush`
기준 그림: 비전·저주·제어
```
Top-left (skill_pal_holy_strike — 빛의 타격, reddish-brown plaque #6E2E24): an armoured knight silhouette bringing a mace down onto an enemy silhouette, a bright golden-white impact burst at the hit, a thin golden light stream flowing from the burst back into the knight's body
Top-right (skill_pal_light_brand — 빛의 낙인, deep purple plaque #3E2460): a glowing gold seal mark (a simple ring with a dot in the middle) burned onto an enemy silhouette's chest, the enemy slumping weakly, a thin golden tether line running from the enemy to a knight silhouette at the left edge
Bottom-left (skill_pal_justice_hammer — 정의의 망치, deep purple plaque #3E2460): a glowing golden warhammer spinning horizontally across the plaque with a curved light trail, striking a distant enemy silhouette whose head is circled by small yellow stars
Bottom-right (skill_pal_guardian_rush — 수호의 돌진, steel blue-grey plaque #2E3A4A): a knight silhouette with a round buckler landing in front of a kneeling ally silhouette with a blue glow, a short arc leap trail behind the knight, a golden dome of light over both, an enemy claw bouncing off the dome in sparks
```
구분: 빛의 타격은 생명 흡수(`skill_life_drain`, 붉은 줄기, 원거리)와 달리 **근접 내려치기 + 금빛 줄기**다. 정의의 망치는 심판의 빛(`skill_judgment`, 수직 빛기둥)과 달리 **수평으로 날아가는 망치**다. 수호의 돌진은 신성한 방패(`skill_holy_shield`, 떠 있는 방패 한 장)와 달리 **기사 자신이 뛰어든다**.

### SK32 · 성기사 오라·가호 — `skill_pal_devotion_aura` · `skill_pal_retribution_aura` · `skill_pal_light_vow` · `skill_pal_divine_aegis`
기준 그림: 강화
```
Top-left (skill_pal_devotion_aura — 헌신의 오라, dark golden-brown plaque #5A4418): a knight silhouette standing in the centre of a wide soft white-gold ground ring, two ally silhouettes inside the ring glowing blue, each with a faint golden shield shape over its chest
Top-right (skill_pal_retribution_aura — 응징의 오라, reddish-brown plaque #6E2E24): an ally silhouette inside a gold ground ring being struck by an enemy silhouette's claw, sharp golden light spikes bursting back out of the ring into the attacker
Bottom-left (skill_pal_light_vow — 빛의 서약, dark green plaque #1E4A2A): a wounded ally silhouette on one knee, soft green-gold healing light pouring down onto it from above, a gold shield-shaped glow forming over its body
Bottom-right (skill_pal_divine_aegis — 신의 가호, steel blue-grey plaque #2E3A4A): an ally silhouette falling backward, sealed inside a bright white-gold sphere of light, enemy blades shattering into sparks against the sphere, the strongest glow of the sheet
```
구분: 두 오라는 같은 바닥 고리 구도다. 헌신은 **동료를 감싸는 고요한 빛**, 응징은 **공격한 적에게 튀어 나가는 빛 가시**로 가른다. 신의 가호는 마나 보호막(`skill_mana_shield`, 청보라 육각 막)과 달리 **금백 구체 하나가 몸 전체를 봉한다**.

### SK33 · 마검사 검에 두르기 — `skill_spb_mana_slash` · `skill_spb_flame_blade` · `skill_spb_frost_blade` · `skill_spb_thunder_blade`
기준 그림: 냉기 (`skill_frost_enchant` 대신 `skill_fire_enchant`를 넣어도 된다)
```
Top-left (skill_spb_mana_slash — 마력 베기, deep purple plaque #3E2460): a swordsman silhouette finishing one diagonal cut, the sword glowing violet, a single wide violet-blue arcane slash arc across an enemy silhouette with violet sparks at the cut
Top-right (skill_spb_flame_blade — 화염검, dark orange-brown plaque #7A3A12): a swordsman silhouette mid-swing, flames rolling along the whole blade, the swing leaving a fiery orange arc that sets the struck enemy silhouette alight
Bottom-left (skill_spb_frost_blade — 서리검, dark ice-blue plaque #1C3E5E): a swordsman silhouette mid-swing, the blade crusted with sharp ice crystals, a pale ice-blue frost arc hitting an enemy silhouette, a thin frost shimmer clinging to the swordsman's own body
Bottom-right (skill_spb_thunder_blade — 뇌전검, dark indigo plaque #2A2A6A): a swordsman silhouette lunging with two quick faint afterimages behind it, crackling yellow-white lightning running along the blade and jumping into the struck enemy silhouette
```
구분: 기존 화염 부여·냉기 부여(`skill_fire_enchant` · `skill_frost_enchant`)는 **검 한 자루만** 그린다. 이 넷은 **마검사가 휘두르는 순간과 원소 궤적**을 그린다. 넷은 같은 구도의 변형이니 원소 색이 한눈에 갈려야 한다(보라 · 주황 · 빙청 · 노랑).

### SK34 · 마검사 기술 — `skill_spb_spell_flash` · `skill_spb_element_burst` · `skill_spb_arcane_wave` · `skill_spb_mana_rend`
기준 그림: 비전·저주·제어
```
Top-left (skill_spb_spell_flash — 마검 일섬, deep purple plaque #3E2460): a swordsman silhouette at the right edge having just dashed through, a long straight violet afterimage streak behind it, an enemy silhouette in the middle split by one thin bright white-violet line
Top-right (skill_spb_element_burst — 원소 폭발, dark orange-brown plaque #7A3A12): a sword planted point-down at the centre of a ground ellipse, an explosion bursting outward from it with mixed orange flame, ice-blue shards and yellow sparks, enemy silhouettes at the edge catching fire
Bottom-left (skill_spb_arcane_wave — 검기 비전파, dark ice-blue plaque #1C3E5E): a swordsman silhouette at the left releasing a tall rippling wall-like wave of pale blue cold magic that travels straight across the plaque, frost crystals forming on the ground under it, two enemy silhouettes in a line with ice on their feet
Bottom-right (skill_spb_mana_rend — 마력 갈취, deep purple plaque #3E2460): a sword cut glowing on an enemy silhouette, a blue light stream and a yellow-green light stream pulled out of the wound and flowing back into the swordsman silhouette's open hand
```
구분: 마검 일섬은 질풍 베기(`skill_gale_cut`, 연두 바람)와 달리 **보라 마력 잔상**이다. 검기 비전파는 검기 날리기(`skill_sword_wave`, 얇은 초승달 하나)와 달리 **두툼한 물결 벽 + 바닥 서리**다.

### SK35 · 고급 둘 (성기사 · 마검사) — `skill_pal_light_bulwark` · `skill_spb_blade_release`
기준 그림: 보호
```
Top-left (skill_pal_light_bulwark — 빛의 보루, steel blue-grey plaque #2E3A4A): a row of tall golden light pillars rising like a wall behind three ally silhouettes with a blue glow, each ally wrapped in a thin bright gold barrier outline, the strongest glow of the sheet
Top-right (skill_spb_blade_release — 마검 해방, deep purple plaque #3E2460): a swordsman silhouette in the centre with the sword raised high, a huge violet-white shockwave ring bursting outward across a ground ellipse, enemy silhouettes thrown off their feet at the edge
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```
구분: 빛의 보루는 철벽(`skill_iron_wall`, 방패를 든 한 사람)과 달리 **빛기둥 벽 + 동료 셋**이다.

### SK36 · 용기사 창술 — `skill_drg_scale_thrust` · `skill_drg_rising_thrust` · `skill_drg_sky_lance` · `skill_drg_dragon_roar`
기준 그림: 물리
```
Top-left (skill_drg_scale_thrust — 용린 찌르기, reddish-brown plaque #6E2E24): a close view of a spear tip driven between overlapping armour scales on an enemy silhouette, a sharp white impact flash at the tip, red blood drops
Top-right (skill_drg_rising_thrust — 올려 찌르기, reddish-brown plaque #6E2E24): a dragoon silhouette thrusting a spear upward from a low crouch, an enemy silhouette lifted into the air above the spear tip, a bright upward arc trail
Bottom-left (skill_drg_sky_lance — 천룡창, reddish-brown plaque #6E2E24): a dragoon silhouette at the left driving a long spear straight across the whole plaque, a spiralling pale green-white wind drill cone around the spear, three enemy silhouettes in a line pierced
Bottom-right (skill_drg_dragon_roar — 용의 포효, dark orange-brown plaque #7A3A12): a dragoon silhouette with a horned helmet roaring, a wide cone of orange heat waves rolling out like dragon breath, two enemy silhouettes cowering with their arms up
```
구분: 용린 찌르기는 급소 찌르기(`skill_vital_stab`, 단검)와 달리 **창끝 + 비늘 갑주**다. 천룡창은 꿰뚫기(`skill_spear_lunge`, 맨 창)·천공(`skill_sky_pierce`, 하늘로 치솟는 금빛)·질풍 화살(`skill_gale_arrow`, 화살)과 달리 **창을 쥔 용기사 + 수평 바람 송곳**이다. 용의 포효는 전투 함성(`skill_war_cry`, 금빛 음파, 아군 강화)과 달리 **주황 열기 부채꼴 + 겁먹은 적**이다.

### SK37 · 용기사 공중 — `skill_drg_jump_thrust` · `skill_drg_dive` · `skill_drg_dragon_fall` · `skill_drg_blood_awaken`
기준 그림: 물리
```
Top-left (skill_drg_jump_thrust — 도약 찌르기, reddish-brown plaque #6E2E24): a dragoon silhouette high in the upper part of the plaque with the spear pointed straight down, a tall arc leap trail rising from the ground behind it, a small glowing target ring under an enemy silhouette below
Top-right (skill_drg_dive — 급강하, reddish-brown plaque #6E2E24): a dragoon silhouette plunging straight down from a cloud at the top edge inside a vertical white speed streak, a wide dust shockwave ellipse on the ground knocking two enemy silhouettes over
Bottom-left (skill_drg_dragon_fall — 용왕 강림, dark orange-brown plaque #7A3A12): a dragoon silhouette wrapped in a blazing dragon-shaped fire aura diving diagonally from the top, a huge fire explosion ellipse spreading on the ground below, the strongest glow of the sheet
Bottom-right (skill_drg_blood_awaken — 용혈 개방, dark golden-brown plaque #5A4418): a wounded dragoon silhouette on one knee, a red dragon-shaped aura rising from its body, glowing red slit eyes, glowing red veins of blood energy on its arms
```
구분: 셋 다 하늘에서 내려오는 구도다. 도약 찌르기는 **공중에 멈춘 순간 + 표적 고리**, 급강하는 **수직 낙하 + 먼지 충격 고리**, 용왕 강림은 **불의 용 + 불바다**로 가른다. 도약 충격파(`skill_leap_shockwave`)는 맨몸으로 떨어지지만, 이 셋은 **창끝이 아래를 향한다**. 용혈 개방은 불굴의 투지(`skill_indomitable`, 주황 기운)와 달리 **붉은 용 기운 + 세로 동공**이다.

### SK38 · 영혼술사 부리기 — `skill_sbn_soul_bolt` · `skill_sbn_soul_bind` · `skill_sbn_soul_siphon` · `skill_sbn_wraith_burst`
기준 그림: 비전·저주·제어
```
Top-left (skill_sbn_soul_bolt — 영혼 화살, deep purple plaque #3E2460): a pale violet soul wisp with a tiny ghostly face and a long flowing tail streaking across the plaque like an arrow, hitting an enemy silhouette in a burst of lilac light
Top-right (skill_sbn_soul_bind — 영혼 결속, deep purple plaque #3E2460): translucent pale violet ghostly hands rising out of the ground and gripping an enemy silhouette's legs, the enemy straining and stuck
Bottom-left (skill_sbn_soul_siphon — 영혼 착즙, deep purple plaque #3E2460): three enemy silhouettes with thin glowing violet soul threads being pulled out of their chests, the threads converging into the glowing tip of a staff at the left edge, a few red drops flowing along the threads
Bottom-right (skill_sbn_wraith_burst — 원혼 폭발, deep purple plaque #3E2460): a ring of wailing pale violet ghosts exploding outward from one point in the middle of a ground ellipse, enemy silhouettes around it cowering in fear
```
구분: 영혼 화살은 마력탄(`skill_mana_bolt`, 보라 고리 + 구슬)과 달리 **꼬리 달린 넋 하나**다. 영혼 결속은 대지의 손아귀(`skill_earth_grasp`, 바위 손)와 달리 **반투명 넋의 손**이다. 영혼 착즙은 영혼 수확(`skill_soul_harvest`, 초록, 소용돌이)과 달리 **연보라 실 + 지팡이 끝**이다. 원혼 폭발은 죽음의 비명(`skill_death_wail`, 위로 솟는 원혼)과 달리 **한 점에서 사방으로 터지는 고리**다.

### SK39 · 영혼술사 봉인·폭풍 — `skill_sbn_soul_shackle` · `skill_sbn_soul_rip` · `skill_sbn_soul_aegis` · `skill_sbn_soul_storm`
기준 그림: 비전·저주·제어
```
Top-left (skill_sbn_soul_shackle — 영혼 족쇄, deep purple plaque #3E2460): an enemy silhouette with its faint violet soul outline half pulled out of its body, a heavy glowing violet shackle and chain clamped around that soul outline
Top-right (skill_sbn_soul_rip — 혼 찢기, deep purple plaque #3E2460): a large ghostly violet claw raking through an enemy silhouette, tearing away its golden buff aura into scattering gold shards
Bottom-left (skill_sbn_soul_aegis — 영혼의 가호, steel blue-grey plaque #2E3A4A): three ally silhouettes with a blue glow, small pale violet soul wisps orbiting each of them in a protective ring
Bottom-right (skill_sbn_soul_storm — 영혼 폭풍, deep purple plaque #3E2460): a huge swirling vortex of many small pale violet soul wisps filling the plaque, enemy silhouettes being sucked in, red drops flying toward the centre, the strongest glow of the sheet
```
구분: 영혼 폭풍은 정령왕의 폭풍(`skill_spirit_king_storm`, 연두 회오리 + 왕관 얼굴)과 달리 **작은 연보라 넋 수십 개의 소용돌이**다. 족쇄에는 글자처럼 보이는 문양을 넣지 않는다.

---

## 4. 직업 패시브 — 시트 PS12

기준 그림 (반드시 첨부): `passive_pathfinder_eye` · `passive_staff_bound` · `passive_soul_harvest`

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: steel frame with four small rivets at the corners and a dark outline, flat dark blue-grey inner plate #26303A; fully transparent outside the octagon
- ONE centred object or small group of objects on the plate, bright and clearly lit — an always-on trait, not a moment of action; no scene, no ground, no full figures
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, arrows or badges, watermark or sparkle mark, no smudges, no gold octagon frame.
Top-left (passive_paladin_oath — 기사의 서약: holy magic stays strong while holding a mace and shield): a steel mace crossed over a round buckler, a stream of golden holy light flowing along the mace shaft and glowing at its head
Top-right (passive_growth_soul_feast — 영혼 포식: swallows souls nobody takes and grows stronger for good): many small pale violet soul wisps spiralling inward into one bright, swelling violet orb at the centre
Bottom-left (passive_growth_dragon_blood — 용혈: the blood of slain elites and bosses seeps in for good): a curved red dragon claw with a large glowing ruby-red blood drop running down it, tiny red embers rising
Bottom-right: leave this cell completely empty and transparent
```

구분: 기사의 서약은 지팡이의 마력(`passive_staff_bound`, 지팡이 + 보라 줄기)과 같은 뜻이다. **메이스 + 버클러 + 금빛**으로 가른다. 영혼 포식은 영혼 수확(`passive_soul_harvest`, 낫)과 달리 **넋이 한 점으로 모여 커지는 구슬**이다. 용혈은 흡혈(`passive_blood_thirst`, 핏방울)과 달리 **용 발톱**이 함께 있어야 한다.

---

## 5. 고유 패시브 — 공통 프롬프트

기준 그림 (반드시 첨부): `passive_sig_aegis` · `passive_sig_ember` · `passive_sig_azrael`

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: thick polished gold frame with a dark outline, flat dark navy inner plate; fully transparent outside the octagon
- ONE centred object or small group of objects on the navy plate, bright and clearly lit, like an item emblem — no scene, no ground, no full figures, no large faces
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, watermark or sparkle mark, no smudges, no square or rounded-square frame, no purple background.
```

전설(★)도 틀은 똑같다(금테 팔각). 등급 색을 따로 쓰지 않는다. 괄호 안은 그 용병의 고유 패시브 이름과 효과이고, 그림의 뜻을 잡는 데만 쓴다.

---

## 6. 고유 패시브 시트

### SG45 · 성기사 1 — `passive_sig_gideon` · `passive_sig_odric` · `passive_sig_serana` · `passive_sig_halden`
```
Top-left (passive_sig_gideon, 성벽 — human paladin who held a border fort alone; armour, knockback resistance): a battered round buckler set into a section of grey stone castle wall, cracks in the stones around it but the buckler unbroken
Top-right (passive_sig_odric, 응보 — human knight of retribution; returns melee damage, fear resistance): a spiked steel gauntlet catching a monster claw, sharp golden light spikes flashing back from the point of contact
Bottom-left (passive_sig_serana, 빛의 손 — elf paladin; stronger heals and barriers, more MP): a slender elf hand held palm up with a small glowing golden shield of light floating above it
Bottom-right (passive_sig_halden, 순례자의 망치 — dwarf hammer pilgrim; longer stuns, crits): a heavy dwarven warhammer spinning through the air with a golden trail, three small yellow stun stars circling its head
```

### SG46 · 성기사 2 — `passive_sig_yvette` · `passive_sig_rodel` · `passive_sig_aurelia` · `passive_sig_baldur`
```
Top-left (passive_sig_yvette, 구호 기사 — human knight in white; heals one more wound, longer buffs): a rolled white bandage pinned with a small gold sun brooch, beside a little glowing healing vial
Top-right (passive_sig_rodel, 무리의 맨 앞 — beastkin shield of the pack; takes part of an ally's damage, down resistance): a round buckler with a wolf-paw emblem, three monster claw scratches glancing off its face
Bottom-left (passive_sig_aurelia ★, 새벽의 성녀 — human saint of dawn; much stronger heals, healing aura, longer buffs): a golden dawn sun rising behind a single white lily, soft warm rays spreading across the plate
Bottom-right (passive_sig_baldur ★, 불괴 — unbreakable dwarf paladin; huge armour, survives one killing blow): a massive dwarven steel tower shield split by a crack down its middle, the crack held together by glowing gold light
```

### SG47 · 마검사 1 — `passive_sig_sigrid` · `passive_sig_kaz` · `passive_sig_estelle` · `passive_sig_ludvik`
```
Top-left (passive_sig_sigrid, 번개 손 — human thunder blade; lightning damage on hits, faster actions): a gauntleted hand gripping a sword hilt, crackling yellow-white lightning arcs around the fingers
Top-right (passive_sig_kaz, 불꽃 송곳니 — beastkin flame fang; fire damage on hits, burn resistance): a curved wolf-fang shaped short blade wreathed in orange flame
Bottom-left (passive_sig_estelle, 서리 무희 — elf frost dancer; cold damage on hits, more chilling): a thin elegant rapier with a pale ice-blue frost ribbon spiralling around it like a dancer's sash, tiny snowflake glints
Bottom-right (passive_sig_ludvik, 마력 사냥꾼 — human mana hunter; MP on kill, magic resistance): a sword point piercing a floating purple mana crystal, the crystal cracking, blue mana droplets flowing up the blade
```

### SG48 · 마검사 2 — `passive_sig_mireille` · `passive_sig_tarik` · `passive_sig_igraine` · `passive_sig_kairos`
```
Top-left (passive_sig_mireille, 검의 논문 — human academy heretic; stronger MP skills, more MP): an open book with completely blank pages, a sword laid across the pages, a soft violet magic glow rising from the book
Top-right (passive_sig_tarik, 룬 갑주 — dwarf rune swordsman; blocks damage with MP, armour): a dwarven steel breastplate carved with glowing blue geometric grooves (plain lines and circles, nothing like letters), a sword crossed behind it
Bottom-left (passive_sig_igraine ★, 원소의 검희 — elf blade of the elements; fire, cold and lightning on hits, stronger MP skills): a single upright sword whose blade glows in three bands — orange flame at the base, ice blue in the middle, yellow lightning at the tip
Bottom-right (passive_sig_kairos ★, 일섬 — human one-cut blade; double hits, big crits): a sword half drawn from its scabbard, one long thin bright white slash line cutting across the whole plate behind it
```

### SG49 · 용기사 1 — `passive_sig_silva` · `passive_sig_drake` · `passive_sig_rainer` · `passive_sig_kira`
```
Top-left (passive_sig_silva, 바람 타기 — elf wind rider; move speed, evasion): a slim spear with a pale green wind ribbon curling around it and a single white feather drifting beside it
Top-right (passive_sig_drake, 용 비늘 — human in scale armour; armour, fire resistance): a shield-shaped plate of overlapping red dragon scales, a small flame splashing harmlessly off it
Bottom-left (passive_sig_rainer, 창날 폭풍 — human spear storm; ignores armour, crits): three spearheads spinning in a circle, cutting through a cracked steel armour plate at the centre
Bottom-right (passive_sig_kira, 사냥매 — beastkin hawk; more damage to weakened foes, accuracy): a hawk diving with talons out, a spear tip below pointing the same way
```

### SG50 · 용기사 2 — `passive_sig_eivind` · `passive_sig_sven` · `passive_sig_sieg` · `passive_sig_astrid`
```
Top-left (passive_sig_eivind, 용의 목청 — human roaring spear; fear resistance, nearby foes scare easily): a curved war horn shaped like a dragon's head with orange sound waves coming out of its mouth
Top-right (passive_sig_sven, 비룡의 피 — dwarf blood drinker; more damage when hurt, life steal): a dwarven drinking horn full of glowing red wyvern blood, a small wing emblem on its band
Bottom-left (passive_sig_sieg ★, 용살자 — human dragon slayer; more damage to elites and bosses, fire and fear resistance): a spear driven down through a large horned dragon skull
Bottom-right (passive_sig_astrid ★, 하늘의 창 — elf spear of the sky; move speed, big crits): a spear diving point-down through a ring of white clouds, a bright golden light trail behind it
```

### SG51 · 영혼술사 1 — `passive_sig_sonya` · `passive_sig_irena` · `passive_sig_mora` · `passive_sig_kes`
```
Top-left (passive_sig_sonya, 영혼 사냥꾼 — human soul hunter; more soul drops, life steal): a small net woven from thin chain holding a captured pale violet soul wisp
Top-right (passive_sig_irena, 영혼의 방패 — elf soul shield; stronger and longer buffs): a translucent round shield formed by pale violet soul wisps circling in a ring
Bottom-left (passive_sig_mora, 원혼의 목소리 — human voice of the vengeful dead; stronger statuses, fear resistance): a small iron hand bell with a wailing pale violet ghost rising out of it
Bottom-right (passive_sig_kes, 사슬 주술 — beastkin chain binder; more HP, magic resistance): a dark chain wrapped around a beast-clawed wrist, locked with a padlock that glows violet
```

### SG52 · 영혼술사 2 — `passive_sig_ella` · `passive_sig_nir` · `passive_sig_amelia` · `passive_sig_erebos`
```
Top-left (passive_sig_ella, 해주사 — elf curse breaker; stronger MP skills, more MP): two halves of a snapped dark chain, a freed pale violet soul wisp rising from the break
Top-right (passive_sig_nir, 조상의 잔소리 — dwarf ossuary keeper; slower wounds, faster MP regen): a squat stone funerary urn with a small bearded ghostly wisp curling up out of its mouth
Bottom-left (passive_sig_amelia ★, 천 개의 영혼 — human of a thousand souls; much stronger MP skills, more soul drops, MP on kill): a glass lantern crammed with dozens of tiny glowing pale violet souls
Bottom-right (passive_sig_erebos ★, 저승 문지기 — elf gatekeeper of the dead; fear and magic resistance, survives one killing blow): a heavy iron key with a violet soul flame in its bow, in front of a closed dark stone gate arch
```

### SG53 · 전설 넷 — `passive_sig_michaela` · `passive_sig_askaron` · `passive_sig_regina` · `passive_sig_bellona`
```
Top-left (passive_sig_michaela ★, 심판의 날개 — elf paladin of judgment; stronger statuses, more damage to undead, crits): a pair of white-gold wings framing a mace pointing down at a small cracked skull
Top-right (passive_sig_askaron ★, 마검 장인 — dwarf spellblade smith; ignores armour, blocks damage with MP, more damage to elites and bosses): a glowing violet sword blade lying on an anvil with a smith's hammer resting beside it
Bottom-left (passive_sig_regina ★, 화룡의 불씨 — beastkin fire-dragon shrine maiden; fire damage on hits, stronger statuses, burn resistance): a small dragon egg with ember-glowing cracks, resting on a coiled red shrine ribbon
Bottom-right (passive_sig_bellona ★, 굶주림 — beastkin soul devourer; life steal, MP on kill, more damage to weakened foes): open beast jaws closing on a pale violet soul wisp
```

구분 (06 전체가 서로 달라야 한다)
- 사령술사 고유(`azrael` 낫 · `belladonna` 검은 꽃 · `hebel` 장부 + 해골)는 **초록 넋 · 뼈**다. 영혼술사 아홉은 **연보라 넋 + 사슬 · 등불 · 종 · 항아리 · 열쇠**로 가른다.
- 영혼 포식(PS12, 강철 팔각)과 벨로나(SG53, 금 팔각)는 뜻이 비슷하다. 포식은 **넋이 모여 커지는 구슬**, 벨로나는 **짐승 턱**이다.
- 실바(바람 + 깃털)와 아스트리드(구름 + 금빛 낙하)는 둘 다 창 + 하늘이다. **방향(가로 바람 / 아래로 내리꽂힘)**으로 가른다.

---

## 7. 검수

1. 정확히 1/2 지점에서 자르고, 칸마다 **128×128로 한 번에 축소**한다(Lanczos 또는 area). 알파는 128 기준으로 잘라 **반투명 픽셀 0**.
2. 오른쪽 위·아래 모서리를 확대해 얼룩·워터마크가 없는지 본다.
3. 같은 계열 기존 그림 사이에 끼워 본다. **어느 것이 새 그림인지 티가 나면 다시 그린다.**
   - 배지: `job_lancer` · `job_necromancer` · `job_swordsman` · `job_guardian` 옆에서 **24px**
   - 스킬: `python Docs/tools/verify_images.py skill --sheet` (48px)
   - 패시브: `python Docs/tools/verify_images.py passive --sheet` (48px)
4. 임시 그림도 이미 128px라서 `verify_images.py --progress`는 이 77장을 끝난 것으로 센다. 그래서 끝났는지는 **눈으로** 판단한다(임시 그림 = 방사선 무늬 판 + 도형 하나).

넷 중 하나만 틀렸으면 그 칸만 다시 그린다.

---

## 8. 제출 전 확인

- [ ] 77장 모두 같은 경로·같은 파일명으로 덮어썼다 (`.meta` 손대지 않음)
- [ ] 128×128 RGBA, 반투명 픽셀 0, 틀 바깥 투명
- [ ] 배지 = 방패 문장 + 표의 직업 색 / 스킬 = 둥근 사각 + 칸마다 적힌 판 색 / 직업 패시브 = **강철 리벳 팔각 + 청회 판** / 고유 패시브 = **금테 팔각 + 남색 판**
- [ ] 영혼술사 그림에 초록 불 · 해골 · 뼈가 없다
- [ ] 글자·숫자처럼 보이는 문양이 없다 (책은 빈 면, 룬 갑주는 선과 원만)
- [ ] 모서리 얼룩·워터마크 없음
- [ ] 보고: 끝낸 시트 번호(JB05, SK31–SK39, PS12, SG45–SG53), 다시 그린 칸, 프롬프트와 다르게 그린 것과 그 이유

---

## 9. 범위 밖 (Claude가 유니티에서 처리)

- 진행 기록(`Image_Progress.md`), 아틀라스, 임포트 설정.
- 직업 배지 키(`paladin` · `spellblade` · `dragoon` · `soulbinder`)는 `SoulIconSet.JobKey`에 이미 연결되어 있다. 마검술 · 영혼술 재능도 같은 배지 그림을 쓰므로 따로 그리지 않는다.
- 스킬 이펙트(용기사가 솟구쳤다 내리꽂히는 연출 포함)는 **코드로 그리는 효과**라 이미지가 필요 없다.
- 캐릭터 외형과 초상화는 기존 파츠를 조합하므로 그리지 않는다.
