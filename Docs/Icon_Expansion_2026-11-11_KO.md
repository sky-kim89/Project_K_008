# 아이콘 그리기 — 2026-11-11 용병·스킬 확충분

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-11

용병·스킬 확충(`Docs/Roster_Expansion_KO.md`)으로 생긴 **스킬 25장 + 고유 패시브 54장 = 79장**을 그린다. 지금 들어 있는 것은 IconArt 임시 그림이다.

- `Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다.
- 제작 방식은 `Docs/Icon_Redo_2026-11-10_KO.md`의 **2장**(원본 → 128로 바로 축소, 반투명 픽셀 0, 기준 그림 첨부)을 따른다.
- 시트 번호는 `Docs/ImageSpecs/02_Skills.md`의 SK23–SK30, `06_SignaturePassives.md`의 SG29–SG44와 같다. 진행은 Claude가 `Image_Progress.md`에 적는다.
- 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`. 같은 파일명으로 PNG만 덮어쓴다(`.meta` 손대지 않음).

---

## 1. 용병 스킬 — 공통 프롬프트

모든 스킬 시트의 앞부분에 그대로 붙이고, 그 아래에 시트별 네 줄을 붙인다.

```
Pixel-art fantasy RPG skill icon sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames between them. Each cell is one finished skill icon that matches the attached reference icons exactly in style:
- a rounded-square plaque that fills the cell, flat dark plaque background (colour given per cell) with a slightly darker vignette at the edges, a thin border one step lighter than the plaque, and a thin dark outline around the border; fully transparent outside the rounded corners
- ONE clear action: bold solid dark silhouette figures (at most three, simple 2-3 head tall shapes, no facial detail) plus ONE bright glowing effect — trail, impact burst, beam or ground circle — with strong light, sparks and rim light on the silhouettes
- high contrast and saturated effect colours, clean empty background inside the plaque, readable at 48 px
- detailed pixel art with crisp edges, upper-left light
No text, letters, numbers, UI, watermark or sparkle mark, no grey smudges in the corners, no realistic people, no crowded scenes, no gradient backgrounds outside the plaque.
```

판 색과 기준 그림

| 판 | 색 | 기준 그림 (첨부) |
|---|---|---|
| 물리 | dark reddish-brown `#6E2E24` | `skill_execution` · `skill_piercing_shot` · `skill_rage_charge` |
| 화염 | dark orange-brown `#7A3A12` | `skill_fire_bolt` · `skill_fire_wall` · `skill_meteor` |
| 비전·저주·제어 | deep purple `#3E2460` | `skill_mana_bolt` · `skill_curse_weakness` · `skill_petrify_gaze` |
| 보호 | steel blue-grey `#2E3A4A` | `skill_iron_wall` · `skill_holy_shield` · `skill_mana_shield` |
| 강화 | dark golden brown `#5A4418` | `skill_battle_focus` · `skill_frenzy` · `skill_execution` |
| 소환 | dark teal `#16463E` | `skill_summon_fire` · `skill_summon_wind` · `skill_pack_call` |
| 길잡이 | dark olive `#3A4220` | `skill_shortcut` · `skill_smoke_bomb` · `skill_trap` |

시트마다 적힌 판의 기준 그림 3장을 첨부한다.

---

## 2. 스킬 시트

### SK23 · 검사 검기·반격 — `skill_sword_wave` · `skill_gale_cut` · `skill_counter_stance` · `skill_blade_storm`
기준 그림: 물리
```
Top-left (skill_sword_wave, reddish-brown plaque #6E2E24): a dark swordsman silhouette finishing a wide swing, a bright pale-cyan crescent blade of wind flying off the sword straight across the plaque, cutting through two enemy silhouettes standing in a line
Top-right (skill_gale_cut, reddish-brown plaque #6E2E24): a dark swordsman silhouette that has just dashed past, a long pale-green wind afterimage trail behind it, two enemy silhouettes along the trail split by one long bright slash line
Bottom-left (skill_counter_stance, steel blue-grey plaque #2E3A4A): a crouched dark silhouette holding a sword diagonally in guard, an enemy claw striking the blade and bouncing back in an orange spark burst, one red blood drop flying from the enemy
Bottom-right (skill_blade_storm, reddish-brown plaque #6E2E24): a glowing ground ellipse with a whirling vortex of many pale steel sword-energy crescents spinning over it, small enemy silhouettes caught inside with red blood flecks, the strongest glow of the sheet
```

### SK24 · 소환사 원소 부리기 — `skill_spirit_gust` · `skill_spirit_aegis` · `skill_earth_grasp` · `skill_spirit_king_storm`
기준 그림: 소환
```
Top-left (skill_spirit_gust, dark teal plaque #16463E): an open caster hand at the left edge releasing a fan-shaped gust of pale green wind with white curved wind lines, an enemy silhouette blown far back
Top-right (skill_spirit_aegis, steel blue-grey plaque #2E3A4A): three ally silhouettes with a blue glow encircled by a translucent pale-green ring of small swirling wind spirits
Bottom-left (skill_earth_grasp, dark teal plaque #16463E): a large brown rock hand bursting out of cracked ground and gripping an enemy silhouette's ankles, dust and pebbles flying
Bottom-right (skill_spirit_king_storm, dark teal plaque #16463E): a huge pale-green tornado filling the plaque with the faint outline of a crowned spirit face inside it, small enemy silhouettes being sucked in, the strongest glow of the sheet
```

### SK25 · 궁수 특수 화살 — `skill_fire_arrow` · `skill_fork_arrow` · `skill_gale_arrow`
기준 그림: 물리 (`skill_rage_charge` 대신 `skill_fire_bolt`를 넣어도 된다)
```
Top-left (skill_fire_arrow, dark orange-brown plaque #7A3A12): one arrow with a burning head flying across the plaque trailing orange flames and sparks, hitting an enemy silhouette that catches fire
Top-right (skill_fork_arrow, reddish-brown plaque #6E2E24): one arrow striking an enemy silhouette and splitting into three glowing branches that fly on toward two more enemy silhouettes
Bottom-left (skill_gale_arrow, reddish-brown plaque #6E2E24): a long arrow wrapped in spiralling pale-green wind rings shooting across the whole plaque, piercing three enemy silhouettes in a line and pushing them back, the strongest glow of the sheet
Bottom-right: empty, fully transparent
```

### SK26 · 투사 야성·투지 — `skill_savage_bite` · `skill_indomitable` · `skill_earth_shatter`
기준 그림: 물리
```
Top-left (skill_savage_bite, reddish-brown plaque #6E2E24): a beastlike dark silhouette lunging and biting an enemy silhouette's shoulder, a bright jagged bite-mark flash, red blood drops, a thin red stream flowing back into the biter
Top-right (skill_indomitable, dark golden-brown plaque #5A4418): a kneeling dark silhouette pushing itself up from the ground with one fist, a fierce orange-gold aura flaring up around its body
Bottom-left (skill_earth_shatter, reddish-brown plaque #6E2E24): two fists slamming into the ground, brown cracks bursting outward in every direction across a ground ellipse, rock chunks flying, enemy silhouettes knocked off their feet
Bottom-right: empty, fully transparent
```

### SK27 · 길잡이 사냥 도구 — `skill_net_throw` · `skill_flash_bomb` · `skill_ambush_shot`
기준 그림: 길잡이
```
Top-left (skill_net_throw, dark olive plaque #3A4220): a rope net spreading open in mid-air and falling over an enemy silhouette, the enemy tangled and stumbling
Top-right (skill_flash_bomb, dark olive plaque #3A4220): a small bomb bursting into a blinding white-yellow flash at the centre of a ground ellipse, two enemy silhouettes staggering with arms over their eyes, small stars over their heads
Bottom-left (skill_ambush_shot, reddish-brown plaque #6E2E24): a bow with a drawn arrow poking out of dark bushes in the foreground, the arrow's glowing path leading to a distant unaware enemy silhouette with a red impact flash
Bottom-right: empty, fully transparent
```

### SK28 · 수호자 제압 — `skill_shoulder_bash` · `skill_drag_in` · `skill_earth_splitter`
기준 그림: 물리
```
Top-left (skill_shoulder_bash, reddish-brown plaque #6E2E24): an armoured dark silhouette charging shoulder-first into an enemy silhouette, an orange impact burst, little stars circling the enemy's head
Top-right (skill_drag_in, steel blue-grey plaque #2E3A4A): a sturdy guardian silhouette planted in the centre, four enemy silhouettes around it being dragged inward toward it along glowing steel-blue pull trails
Bottom-left (skill_earth_splitter, reddish-brown plaque #6E2E24): an axe slammed into the ground at the left, a glowing brown-orange crack running in a straight line to the far edge of the plaque, enemy silhouettes along it thrown down
Bottom-right: empty, fully transparent
```

### SK29 · 창기사·암살자 — `skill_shaft_sweep` · `skill_javelin` · `skill_throat_cut` · `skill_venom_dance`
기준 그림: 물리
```
Top-left (skill_shaft_sweep, reddish-brown plaque #6E2E24): a dark silhouette swinging the SHAFT of a spear low along the ground in a short blunt arc, an enemy silhouette tripped and falling backward, a dust puff
Top-right (skill_javelin, reddish-brown plaque #6E2E24): a short spear flying perfectly straight across the plaque with a bright trail, piercing an enemy silhouette that falls over
Bottom-left (skill_throat_cut, reddish-brown plaque #6E2E24): a thin bright red slash line across an enemy silhouette's throat, a small violet seal mark over its mouth, a few red blood drops
Bottom-right (skill_venom_dance, reddish-brown plaque #6E2E24): a dark silhouette spinning with two daggers, a full circle of bright green slash trail around it, green poison droplets splashing over a ground ellipse, enemy silhouettes at the edge
```
구분: 목 긋기의 침묵 표시는 단순한 도형(가로 띠)으로. 글자처럼 보이는 문양 금지.

### SK30 · 저주술사 부식 — `skill_corrosion_curse`
기준 그림: 비전·저주·제어
```
Top-left (skill_corrosion_curse, deep purple plaque #3E2460): a sickly green curse sigil made of simple geometric lines hovering over an enemy silhouette, its armour pieces melting and dripping green, small purple bubbles rising
Top-right: empty, fully transparent
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

---

## 3. 고유 패시브 — 공통 프롬프트

기준 그림 (반드시 첨부): `passive_sig_aegis` · `passive_sig_ember` · `passive_sig_bran`

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: thick polished gold frame with a dark outline, flat dark navy inner plate; fully transparent outside the octagon
- ONE centred object or small group of objects on the navy plate, bright and clearly lit, like an item emblem — no scene, no ground, no full figures
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, watermark or sparkle mark, no smudges, no square or rounded-square frame, no purple background.
```

전설도 틀은 똑같다(금테 팔각). 등급 색을 따로 쓰지 않는다.

---

## 4. 고유 패시브 시트

### SG29 · 마법사 — `passive_sig_tessia` · `passive_sig_grovan` · `passive_sig_iris` · `passive_sig_maro`
```
Top-left (passive_sig_tessia, 별의 궤적 — chain skills bounce once more, MP skills stronger): a few bright stars joined by constellation lines that turn into a forking yellow-white lightning bolt
Top-right (passive_sig_grovan, 룬 각인 — damage partly paid with MP, magic resistance): a dwarven hammer carved with simple geometric marks, a violet magic bolt shattering against its head
Bottom-left (passive_sig_iris, 뇌운 — lightning on attacks, crits): a corked glass bottle with a crackling yellow-white lightning bolt trapped inside
Bottom-right (passive_sig_maro, 야생의 마력 — more MP, faster MP recovery): a feathered tribal shaman staff with a glowing blue mana orb pooled at its tip
```

### SG30 · 소환사 — `passive_sig_tir` · `passive_sig_sila` · `passive_sig_boro` · `passive_sig_eirin`
```
Top-left (passive_sig_tir, 대지의 목소리 — knockback resistance, stronger statuses): a small earth spirit with glowing eyes peeking out between gnarled tree roots
Top-right (passive_sig_sila, 바람의 아이 — move speed, more MP): a wooden whistle with pale green wind curls flowing out of it, the outline of a running wind wolf in the curls
Bottom-left (passive_sig_boro, 광맥의 정령 — armour, slower wounds): a small rock golem spirit leaning against a miner's pickaxe, a glinting ore vein on its back
Bottom-right (passive_sig_eirin, 정령의 숨결 — HP regen aura, longer buffs): a broken burnt shrine pillar wrapped in a soft swirl of green spirit light with tiny leaves
```

### SG31 · 궁수 — `passive_sig_rena` · `passive_sig_kairn` · `passive_sig_tolga` · `passive_sig_elwin`
```
Top-left (passive_sig_rena, 불씨 주머니 — fire on attacks, fire damage): three flint stones beside an arrowhead catching a bright ember
Top-right (passive_sig_kairn, 갈래 촉 — chain once more, accuracy): a hand-carved arrowhead split into three prongs, a few wood shavings
Bottom-left (passive_sig_tolga, 사냥개의 코 — damage to elites and bosses, move speed): a trail of large beast pawprints with a wavy scent line rising from them
Bottom-right (passive_sig_elwin, 숲 경비대 — crits, action speed): a carved horn with a leaf emblem crossed with an arrow
```

### SG32 · 소환사·궁수 전설 — `passive_sig_obern` · `passive_sig_argen`
```
Top-left (passive_sig_obern, 정령왕의 계약 — MP skills stronger, shorter cooldowns, more MP): a scroll made of swirling green wind with a glowing seal stamp shaped like a crowned spirit
Top-right (passive_sig_argen, 폭풍의 눈 — crits, ignores armour, accuracy): an arrow curving into the eye of a dark storm cloud, white wind spirals around it
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

### SG33 · 화염마법사 — `passive_sig_igna` · `passive_sig_braze` · `passive_sig_rubia` · `passive_sig_kardin`
```
Top-left (passive_sig_igna, 불꽃 춤 — action speed, fire damage): a dancer's ankle with small bells wrapped in a ribbon of flame
Top-right (passive_sig_braze, 용광로 — fire resistance, armour): the glowing mouth of a stone furnace with molten metal bubbling inside
Bottom-left (passive_sig_rubia, 홍옥의 저주 — stronger statuses, fire damage): a ruby pendant with a tiny fire spirit glowing trapped inside
Bottom-right (passive_sig_kardin, 불길 사냥꾼 — MP on kill, move speed): a singed bushy tail tip passing through low flames
```

### SG34 · 화염마법사 — `passive_sig_solen` · `passive_sig_agnis` · `passive_sig_vermia`
```
Top-left (passive_sig_solen, 등불 — HP regen aura, fear resistance): a hand lantern with a warm steady flame, lighting a small circle of darkness
Top-right (passive_sig_agnis, 잿빛 현자 — MP skills stronger, fire damage, magic resistance): an old open spellbook with blank pages lying on a pile of grey ash, one ember still glowing on it
Bottom-left (passive_sig_vermia, 불사조 — survives one fatal blow per floor, fire damage, burn resistance): a scarlet phoenix feather rising out of dark volcanic ash wreathed in flame
Bottom-right: empty, fully transparent
```

### SG35 · 빙결마법사 — `passive_sig_glacia` · `passive_sig_boris` · `passive_sig_lint` · `passive_sig_seres`
```
Top-left (passive_sig_glacia, 빙하의 딸 — cold resistance, MP skills stronger): a shrine bell resting on a block of glacier ice, frost crystals around it
Top-right (passive_sig_boris, 북방 병사 — more HP, cold on attacks): a frost-covered soldier's helmet with a snowflake insignia
Bottom-left (passive_sig_lint, 동굴 얼음 — armour, cold resistance): a pickaxe stuck in a wall of blue cave ice
Bottom-right (passive_sig_seres, 서리꽃 — stronger statuses, more MP): a single flower frozen solid inside clear ice
```

### SG36 · 빙결마법사 — `passive_sig_kaya` · `passive_sig_isbel` · `passive_sig_halvar` · `passive_sig_nordin`
```
Top-left (passive_sig_kaya, 설원의 여우 — move speed, crits): fox pawprints in snow beside a sharp ice spike
Top-right (passive_sig_isbel, 겨울 여왕 — MP skills stronger, stronger statuses, cold resistance): a crown shaped like the spires of an ice palace
Bottom-left (passive_sig_halvar, 만년설 — armour, magic resistance, slower wounds): a wooden staff planted in front of a halted wall of avalanche snow
Bottom-right (passive_sig_nordin, 얼어붙은 왕관 — crits, crit damage, cold on attacks): a gauntleted hand holding a frost-covered crown
```

### SG37 · 저주술사 — `passive_sig_ophelia` · `passive_sig_drea` · `passive_sig_morak` · `passive_sig_yana`
```
Top-left (passive_sig_ophelia, 저주 인형 — stronger statuses, faster MP recovery): a cloth doll with a few pins stuck in it
Top-right (passive_sig_drea, 침묵의 서약 — magic resistance, fear resistance): a nun's prayer beads bound with a sealing ribbon
Bottom-left (passive_sig_morak, 녹슨 서약 — reflects melee damage, armour): a cracked blank stone tablet wrapped in rusty chains
Bottom-right (passive_sig_yana, 늪의 주술 — poison on attacks, poison resistance): a bundle of swamp herbs floating on dark water with a small skull charm
```

### SG38 · 저주술사 전설 — `passive_sig_lilith` · `passive_sig_barnak` · `passive_sig_enoch`
```
Top-left (passive_sig_lilith, 밤의 여주인 — MP skills stronger, stronger statuses, life steal): a mansion window on a moonless night with two glowing red eyes behind it
Top-right (passive_sig_barnak, 봉인된 이름 — fear resistance, magic resistance, more MP): a sealed stone door with a blank nameplate and crossed chains
Bottom-left (passive_sig_enoch, 재앙의 예언 — shorter cooldowns, stronger statuses, MP skills stronger): an unrolled blank scroll reflecting a crumbling tower like a mirror
Bottom-right: empty, fully transparent
```

### SG39 · 창기사 — `passive_sig_isabel` · `passive_sig_garon` · `passive_sig_felix` · `passive_sig_magnus`
```
Top-left (passive_sig_isabel, 성문 수비 — knockback resistance, slower wounds): a spear standing upright in front of a closed iron-banded gate
Top-right (passive_sig_garon, 투창수 — accuracy, damage to elites and bosses): a short spear stuck in the ground beside a deer antler
Bottom-left (passive_sig_felix, 회전 창술 — action speed, stronger when surrounded): a ceremonial spear spinning in a circle with a flowing ribbon
Bottom-right (passive_sig_magnus, 창벽의 장인 — armour, reflects melee damage): a glowing hot spearhead on an anvil with sparks
```

### SG40 · 창기사 전설 — `passive_sig_cecilia` · `passive_sig_drakan`
```
Top-left (passive_sig_cecilia, 백은의 창 — ignores armour, crits, knockback resistance): a spear with a banner bearing a simple silver knightly emblem
Top-right (passive_sig_drakan, 용기병 — move speed, crit damage, extra damage to weakened foes): a spear diving downward beneath the shadow of wyvern wings
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

### SG41 · 암살자 — `passive_sig_veno` · `passive_sig_mir` · `passive_sig_jak` · `passive_sig_runak`
```
Top-left (passive_sig_veno, 독술사 — poison on attacks, stronger statuses): a small bubbling vial of green poison with a funnel
Top-right (passive_sig_mir, 밤 고양이 — accuracy and crits on dark floors, move speed): a pair of glowing cat eyes in darkness
Bottom-left (passive_sig_jak, 이발사의 손 — crits, crit damage): a folded straight razor beside a red-and-white striped barber pole
Bottom-right (passive_sig_runak, 사막 전갈 — poison resistance, extra damage to weakened foes): a scorpion raising its tail over a small sand dune
```

### SG42 · 암살자 전설 — `passive_sig_vipera` · `passive_sig_zero`
```
Top-left (passive_sig_vipera, 독사의 여왕 — poison on attacks, stronger statuses, double hits): a crowned viper coiled around a dagger hilt
Top-right (passive_sig_zero, 이름 없는 칼 — crits, ignores armour, stamina on kill): a plain dagger lying across a closed ledger marked only with a single ink blot
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

### SG43 · 사령술사 — `passive_sig_selene` · `passive_sig_bogdan` · `passive_sig_mara` · `passive_sig_hebel`
```
Top-left (passive_sig_selene, 달빛 영매 — MP skills stronger, accuracy and crits on dark floors): pale green soul flames rising beneath a full moon
Top-right (passive_sig_bogdan, 도굴꾼 — more gear drops, move speed): a skeleton hand holding a shovel and a small treasure chest
Bottom-left (passive_sig_mara, 뼈 주술 — more HP, life steal): a necklace of beast bones with a few scattered divination bones
Bottom-right (passive_sig_hebel, 납골당 기록관 — armour, fear resistance): a thick closed ledger with a small skull resting on top
```

### SG44 · 사령술사 전설 — `passive_sig_azrael` · `passive_sig_belladonna`
```
Top-left (passive_sig_azrael, 영혼 수확자 — MP skills stronger, MP on kill, life steal): a large scythe with strings of green soul flames hanging from its blade
Top-right (passive_sig_belladonna, 검은 정원 — HP regen aura, MP skills stronger, longer buffs): a skeletal hand tending a single black flower
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

---

## 5. 제출 전 확인

- [ ] 79장 모두 같은 경로·같은 파일명으로 덮어썼다 (`.meta` 손대지 않음)
- [ ] 128×128 RGBA, 반투명 픽셀 0, 판 바깥 투명
- [ ] 스킬은 둥근 사각 + 칸마다 적힌 판 색, 고유 패시브는 **팔각 금테 + 남색 판**
- [ ] 글자·숫자처럼 보이는 문양 없음 (장부·두루마리·석판은 빈 면으로)
- [ ] 모서리 얼룩·워터마크 없음
- [ ] 기존 그림 사이에 끼워 48px로 봤을 때 어색하지 않다
      (`python Docs/tools/verify_images.py skill --sheet` / `... passive_sig --sheet`)
- [ ] 보고: 끝낸 시트 번호(SK23–SK30, SG29–SG44), 다시 그린 칸, 프롬프트와 다르게 그린 것과 그 이유
