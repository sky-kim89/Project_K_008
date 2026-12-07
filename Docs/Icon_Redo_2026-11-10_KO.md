# 아이콘 다시 그리기 — 2026-11-10 추가분

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-11

2026-11-10에 만든 추가 아이콘이 기존 아이콘과 따로 논다. **스킬 34장 + 고유 패시브 9장 = 43장**을 다시 그린다.
직업 배지 6장(`job_lancer · job_assassin · job_necromancer · job_fire_mage · job_frost_mage · job_hex_mage`)은 기존 방패 배지와 잘 맞으므로 **그대로 둔다.**

`Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다. **단, 이 문서와 다른 부분은 이 문서를 따른다** (특히 3.2 제작 방식).

---

## 1. 무엇이 틀렸나

| | 기존 아이콘 (기준) | 11/10 추가분 |
|---|---|---|
| 제작 | 큰 원본을 **128로 바로 줄임** → 한 장에 6,000~10,000색, 빛·광채가 살아 있음 | 논리 32×32로 nearest 축소 후 ×4 → 400~600색. 계단이 지고 지저분하며 빛 효과가 사라짐 |
| 스킬 화면 | **단색 실루엣 1~3명 + 밝게 빛나는 효과 하나.** 대비가 강하고 한눈에 읽힘 | 어둡고 탁함. 사실적인 사람을 여럿 그려 48px에서 뭉개짐 |
| 스킬 판 | 효과 색 판 (아래 표) | 판 색이 맞지 않는 것이 섞임 |
| 고유 패시브 틀 | **팔각형 + 굵은 금테 + 짙은 남색 판**, 가운데 사물 하나 | 둥근 사각형 + 보라 판 (틀 자체가 틀림) |
| 결함 | — | 여러 장의 오른쪽 위에 회색 얼룩 |

→ 이번에는 **기존 아이콘을 기준 그림(reference image)으로 반드시 함께 넣고**, 기존과 같은 방식(원본 → 128로 바로 축소)으로 만든다.

---

## 2. 제작 방식 (Brief 3.2 대신 이것)

1. **시트 하나 = 2×2, 1024×1024, 투명 배경.** 칸 하나 512×512. 칸 사이에 선·여백·프레임을 넣지 않는다.
2. 시트마다 3장의 **기준 그림**을 그대로 첨부한다. 기준 그림은 *스타일* 참고용이며, 주제를 베끼지 않는다.
3. 정확히 1/2 지점에서 자른다 → 각 칸을 **128×128로 한 번에 축소한다 (Lanczos 또는 area).**
   - 논리 32×32 축소, nearest 확대, 팔레트 양자화는 **하지 않는다.**
4. 알파: 판 바깥은 완전 투명, 판 안은 완전 불투명. **반투명 픽셀은 0개**여야 한다 (기존과 같음 — 알파 128 기준으로 자른다).
5. 오른쪽 위·아래 모서리를 확대해 얼룩·워터마크가 없는지 본다.
6. 검수: 새 그림을 같은 계열 기존 그림 사이에 끼워 48px로 본다. **어느 것이 새 그림인지 티가 나면 다시 그린다.**
   `python Docs/tools/verify_images.py skill --sheet` / `... passive_sig --sheet`

넷 중 하나만 틀렸으면 그 칸만 다시 그린다.

---

## 3. 용병 스킬 — 공통 프롬프트

모든 스킬 시트의 앞부분에 그대로 붙인다. `{…}` 자리만 시트마다 바꾼다.

```
Pixel-art fantasy RPG skill icon sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames between them. Each cell is one finished skill icon that matches the attached reference icons exactly in style:
- a rounded-square plaque that fills the cell, flat dark {PLAQUE} background with a slightly darker vignette at the edges, a thin border one step lighter than the plaque, and a thin dark outline around the border; fully transparent outside the rounded corners
- ONE clear action: bold solid dark silhouette figures (at most three, simple 2-3 head tall shapes, no facial detail) plus ONE bright glowing effect — trail, impact burst, beam or ground circle — with strong light, sparks and rim light on the silhouettes
- high contrast and saturated effect colours, clean empty background inside the plaque, readable at 48 px
- detailed pixel art with crisp edges, upper-left light
No text, letters, numbers, UI, watermark or sparkle mark, no grey smudges in the corners, no realistic people, no crowded scenes, no gradient backgrounds outside the plaque.
Top-left: {A}
Top-right: {B}
Bottom-left: {C}
Bottom-right: {D}
```

판 색 (`{PLAQUE}` 자리, `Docs/ImageSpecs/02_Skills.md`의 표와 같음)

| 판 | 색 | 기준 그림 (첨부) |
|---|---|---|
| 물리 | dark reddish-brown `#6E2E24` | `skill_execution` · `skill_piercing_shot` · `skill_rage_charge` |
| 화염 | dark orange-brown `#7A3A12` | `skill_fire_bolt` · `skill_fire_wall` · `skill_meteor` |
| 냉기 | dark ice blue `#1C3E5E` | `skill_frost_shard` · `skill_ice_lance` · `skill_frost_prison` |
| 비전·저주·제어 | deep purple `#3E2460` | `skill_mana_bolt` · `skill_curse_weakness` · `skill_petrify_gaze` |
| 보호 | steel blue-grey `#2E3A4A` | `skill_iron_wall` · `skill_holy_shield` · `skill_mana_shield` |
| 강화 | dark golden brown `#5A4418` | `skill_battle_focus` · `skill_frenzy` · `skill_execution` |
| 소환 | dark teal `#16463E` | `skill_summon_fire` · `skill_summon_wind` · `skill_pack_call` |
| 길잡이 | dark olive `#3A4220` | `skill_shortcut` · `skill_smoke_bomb` · `skill_trap` |

기준 그림 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`

판 색이 한 시트 안에서 섞이면 칸마다 판 색을 적는다 (아래 시트들처럼). 기준 그림은 그 시트에서 가장 많은 판 색의 것을 넣는다.

---

## 4. 스킬 시트

### R1 · 창기사 ① — `skill_spear_lunge` · `skill_spear_push` · `skill_lance_charge` · `skill_spear_wall`
기준 그림: 물리
```
Top-left (skill_spear_lunge, reddish-brown plaque #6E2E24): a dark silhouette thrusting a long spear straight across the plaque, the glowing spear tip skewering two enemy silhouettes in a line, a long bright thrust trail
Top-right (skill_spear_push, reddish-brown plaque #6E2E24): a dark silhouette shoving an enemy away with the SHAFT of a spear held crosswise, the enemy stumbling back, an orange impact burst on the shaft, short dust puffs at the feet
Bottom-left (skill_lance_charge, reddish-brown plaque #6E2E24): a dark silhouette sprinting forward with a lowered spear, bright speed lines streaming behind, an enemy silhouette knocked off its feet in front with an impact flash
Bottom-right (skill_spear_wall, golden-brown plaque #5A4418): three spear tips braced forward side by side like a wall in front of a crouched dark silhouette, a glowing golden guard aura, an enemy bouncing off with small chains at its feet
```

### R2 · 창기사 ②·암살자 ① — `skill_spear_sweep` · `skill_sky_pierce` · `skill_vital_stab` · `skill_fade_out`
기준 그림: 물리
```
Top-left (skill_spear_sweep, reddish-brown plaque #6E2E24): a dark silhouette swinging a spear in a wide glowing half-circle arc, three small enemy silhouettes thrown outward
Top-right (skill_sky_pierce, reddish-brown plaque #6E2E24): a dark silhouette thrusting a spear upward-forward, a huge golden light spear trail piercing a line of enemy silhouettes and rising into the sky, the strongest glow of the sheet
Bottom-left (skill_vital_stab, reddish-brown plaque #6E2E24): a close view of a dagger point driven into the gap of a steel armour plate, one bright red blood drop, a small sharp impact flash at the point
Bottom-right (skill_fade_out, golden-brown plaque #5A4418): a crouching hooded silhouette half dissolving into drifting violet smoke particles, faint ghostly afterimages behind it, silent soft footprints
```

### R3 · 암살자 ② — `skill_shadow_step` · `skill_flurry` · `skill_weak_spot` · `skill_shadow_execution`
기준 그림: 물리
```
Top-left (skill_shadow_step, reddish-brown plaque #6E2E24): a violet shadow silhouette appearing right behind an enemy silhouette, dagger raised, a trail of scattering violet shadow fragments from where it vanished
Top-right (skill_flurry, reddish-brown plaque #6E2E24): many crossing bright dagger slash streaks over one enemy silhouette, several small red blood flecks — clearly MANY slashes, not one point
Bottom-left (skill_weak_spot, golden-brown plaque #5A4418): an enemy silhouette in armour with a glowing golden target ring over a cracked armour plate, small armour shards breaking off
Bottom-right (skill_shadow_execution, reddish-brown plaque #6E2E24): a hooded silhouette with violet shadow wings leaping down behind a collapsing enemy, a dagger plunging with a bright violet-white flash
```

### R4 · 사령술사 ① — `skill_bone_arrow` · `skill_life_drain` · `skill_summon_skeleton_warrior` · `skill_soul_harvest`
기준 그림: 비전·저주·제어
```
Top-left (skill_bone_arrow, deep purple plaque #3E2460): a sharp ivory bone shard flying across the plaque with a glowing green trail, hitting an enemy silhouette with a bone-white impact burst
Top-right (skill_life_drain, deep purple plaque #3E2460): a glowing red life stream flowing FROM an enemy silhouette INTO the open hand of a dark caster silhouette
Bottom-left (skill_summon_skeleton_warrior, dark teal plaque #16463E): an ivory skeleton hand gripping a rusty sword bursting out of the ground from a glowing green summoning circle, green flames
Bottom-right (skill_soul_harvest, deep purple plaque #3E2460): three enemy silhouettes with glowing green souls torn out of them, the soul streams spiralling into one point
```

### R5 · 사령술사 ② — `skill_bone_armor` · `skill_death_wail` · `skill_summon_skeleton_archer` · `skill_skeleton_legion`
기준 그림: 소환 (+ 보호 `skill_iron_wall` 하나를 바꿔 넣어도 된다)
```
Top-left (skill_bone_armor, steel blue-grey plaque #2E3A4A): an ally silhouette with a blue glow wrapped in an ivory ribcage-shaped bone armour, a faint green shield shimmer
Top-right (skill_death_wail, deep purple plaque #3E2460): three pale wailing ghost faces bursting outward in a violet shockwave, small enemy silhouettes cowering in fear
Bottom-left (skill_summon_skeleton_archer, dark teal plaque #16463E): the SAME composition as the skeleton warrior summon — an ivory skeleton hand rising from a glowing green summoning circle with green flames — but gripping a BOW
Bottom-right (skill_skeleton_legion, dark teal plaque #16463E): two skeleton soldiers and one skeleton archer rising in a row from a large glowing green summoning circle, the strongest glow of the sheet
```
※ 시트 SK21·SK22(각 2장)를 한 시트로 합쳤다. 해골 소환 두 장이 같은 붓으로 나오게 하려는 것.

### R6 · 화염마법사 — `skill_ember_arrow` · `skill_blazing_arrow` · `skill_flame_burst` · `skill_inferno`
기준 그림: 화염
```
Top-left (skill_ember_arrow): one small arrow of fire flying across the plaque, glowing ember tip, a short trail of orange sparks
Top-right (skill_blazing_arrow): a thick blazing arrow of fire piercing one enemy silhouette, a long bright orange-yellow fire trail
Bottom-left (skill_flame_burst): a round fire explosion bursting at one point on the ground, enemy silhouettes thrown back, flying embers
Bottom-right (skill_inferno): a huge swirling firestorm filling the plaque around tiny enemy silhouettes, a burning ground ellipse
```
판: 네 칸 모두 `#7A3A12`.

### R7 · 빙결마법사 — `skill_frost_touch` · `skill_frost_nova` · `skill_hail_bolt` · `skill_glacial_crush`
기준 그림: 냉기
```
Top-left (skill_frost_touch): a glowing icy hand touching an enemy silhouette, frost crystals spreading over the enemy
Top-right (skill_frost_nova): a ring of cold light expanding along the ground with small ice spikes, enemy silhouettes frozen at its edge
Bottom-left (skill_hail_bolt): one thick ice spear flying in and smashing into an enemy silhouette, sharp ice shards at the impact
Bottom-right (skill_glacial_crush): a huge block of glacier ice crashing down on small enemy silhouettes, ice chunks flying
```
판: 네 칸 모두 `#1C3E5E`.

### R8 · 저주술사 — `skill_hex_brand` · `skill_silence_curse` · `skill_terror_curse` · `skill_doom_field`
기준 그림: 비전·저주·제어
```
Top-left (skill_hex_brand): a glowing violet curse sigil burned onto an enemy silhouette's chest, the enemy slumping and its weapon drooping
Top-right (skill_silence_curse): glowing violet bands crossing over an enemy silhouette's mouth, small broken spell sparks fizzling out
Bottom-left (skill_terror_curse): a pale ghostly face whispering beside an enemy silhouette, wavy violet fear rings, the enemy recoiling
Bottom-right (skill_doom_field): a large cursed ground circle with violet flames rising from it, enemy silhouettes trapped inside
```
판: 네 칸 모두 `#3E2460`. 저주 그림 안에 글자처럼 보이는 룬을 넣지 않는다 (단순한 도형 문양만).

### R9 · 궁수·길잡이 — `skill_recoil_shot` · `skill_rally_signal` (2칸)
기준 그림: `skill_aimed_shot` · `skill_quick_shot` · `skill_shortcut`
```
Top-left (skill_recoil_shot, reddish-brown plaque #6E2E24): an archer silhouette leaping backward while releasing an arrow, the arrow knocking an enemy silhouette back, a backward dash afterimage behind the archer
Top-right (skill_rally_signal, dark olive plaque #3A4220): a dark silhouette raising a glowing signal flare or pennant, a bright dotted safe path curving away, two ally silhouettes with a blue glow running along it
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

---

## 5. 고유 패시브 — 공통 프롬프트

기준 그림 (반드시 첨부): `passive_sig_aegis` · `passive_sig_ember` · `passive_sig_bran`

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: thick polished gold frame with a dark outline, flat dark navy inner plate; fully transparent outside the octagon
- ONE centred object or small group of objects on the navy plate, bright and clearly lit, like an item emblem — no scene, no ground, no full figures
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, watermark or sparkle mark, no smudges, no square or rounded-square frame, no purple background.
Top-left: {A}
Top-right: {B}
Bottom-left: {C}
Bottom-right: {D}
```

## 6. 고유 패시브 시트

### R10 · 창기사 — `passive_sig_cassia` · `passive_sig_doran` · `passive_sig_valkir`
```
Top-left (passive_sig_cassia, 기병의 발 — move speed and crits): a running leather boot over a hoofprint, a spear tip beside it, pale blue speed lines
Top-right (passive_sig_doran, 방진 — reflects damage, knockback resistant): three spear tips thrust out between two overlapping round shields
Bottom-left (passive_sig_valkir, 용살의 창끝 — ignores armour): a golden spear tip with shattered green dragon scales around it
Bottom-right: empty, fully transparent
```

### R11 · 암살자 — `passive_sig_liss` · `passive_sig_rok` · `passive_sig_nox`
```
Top-left (passive_sig_liss, 독 묻은 칼 — poison attacks): a dagger blade dripping bright green poison drops beside a poison herb leaf
Top-right (passive_sig_rok, 숨통 끊기 — extra damage to weakened foes): a beast claw gripping a dagger above a small fading red heart
Bottom-left (passive_sig_nox, 그림자 군주 — double hits, crits): a dark shadow crown above two thin glowing violet eyes, two crossed daggers below
Bottom-right: empty, fully transparent
```

### R12 · 사령술사 — `passive_sig_vayla` · `passive_sig_kars` · `passive_sig_malakai`
```
Top-left (passive_sig_vayla, 뼈의 노래 — MP skills stronger, more MP): an ivory bone flute with carved grooves, a small green soul flame floating above it
Top-right (passive_sig_kars, 묘지기 — fear and wound resistance): a glowing lantern standing in front of a small gravestone, a bone shield leaning against it
Bottom-left (passive_sig_malakai, 죽음의 군주 — life steal, MP on kill): a skull crown with a green soul flame, a row of small ghostly silhouettes beneath it
Bottom-right: empty, fully transparent
```

---

## 7. 제출 전 확인

- [ ] 43장 모두 같은 경로·같은 파일명으로 덮어썼다 (`.meta` 손대지 않음)
- [ ] 128×128 RGBA, 반투명 픽셀 0, 판 바깥 투명
- [ ] 스킬은 둥근 사각, 고유 패시브는 **팔각 금테 + 남색 판**
- [ ] 모서리 얼룩·워터마크 없음
- [ ] 기존 그림 사이에 끼워 48px로 봤을 때 어색하지 않다 (검수 시트 PNG 경로를 보고에 적는다)
- [ ] 보고: 끝낸 시트 번호(R1~R12), 다시 그린 칸, 프롬프트와 다르게 그린 것과 그 이유
