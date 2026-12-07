# 마을 아트 2단계 제출

2026-11-14 · 내장 image_gen 사용

## 변경 파일

모든 PNG는 `Assets/_project/3.Textures/Village/`에 저장했다.

- `shop_1.png` · 128×96
- `shop_2.png` · 128×96
- `shop_3.png` · 128×96
- `storage_1.png` · 128×96
- `storage_2.png` · 128×96
- `storage_3.png` · 128×96
- `church_1.png` · 128×160
- `church_2.png` · 128×160
- `church_3.png` · 128×160
- `library_1.png` · 128×128
- `library_2.png` · 128×128
- `library_3.png` · 128×128
- `training_1.png` · 160×128
- `training_2.png` · 160×128
- `training_3.png` · 160×128
- `board_1.png` · 64×64
- `board_2.png` · 64×64
- `board_3.png` · 64×64
- `altar_1.png` · 96×96
- `altar_2.png` · 96×96
- `altar_3.png` · 96×96
- `memorial_1.png` · 96×96
- `merchant_1.png` · 96×64
- `gate_boss.png` · 64×64
- `gate_wave.png` · 64×64
- `gate_tournament.png` · 64×64
- `plot_3x3.png` · 96×96
- `plot_4x3.png` · 128×96
- `plot_4x4.png` · 128×128
- `plot_4x5.png` · 128×160

## 제작 판단

- 승인된 길드와 던전 포탈 이미지를 기준으로 3/4 탑다운 시점과 재질을 맞췄다.
- 사용자의 서고 재제작 요청을 반영해 단층 본관 → 2층 본관과 큰 관측 돔 → 2층 서가 별채·발코니·외부 계단으로 차이를 키웠다.
- 한 건물의 세 레벨은 한 장에서 함께 생성했다. 건물별 공통 팔레트와 같은 축소율을 사용하고 왼쪽 기단과 접지선을 맞췄다.
- 빈 터 네 크기는 승인된 plot_5x4를 nearest로 변형했다.
- 생성 크기는 도구가 결정했다. 최종 크기는 지시서 규격을 적용했다.
- 영혼 결정의 보라·청록, 과녁의 적백 등 식별 색을 보존하도록 팔레트를 정리한 뒤 nearest 축소와 이진 알파 정리를 적용했다. 최종 파일은 투명색 포함 32색 이하다.
- 토너먼트 포탈은 배지 공간 확보를 위해 왼쪽에 치우친 구도를 사용했다. 여백을 침범한 경계 1px을 정리하고 오른쪽 위 28×28px의 완전 투명을 검사했다.
- Unity 실행 화면 검수는 미실시 상태이며 합성 미리보기로 검수했다.

## 미리보기

- [Lv1 마을](village_preview_lv1.png)
- [최고 레벨 마을](village_preview_max.png)
- [모든 건물 레벨 비교](village_levels.png)
- [서고 3레벨 확대](village_stage2_library_levels.png)
- [포탈 4종 비교](village_stage2_gates.png)

## 검수 출력 전문

```text
Village art check
  ok       tile_grass.png  32x32  colours 3  
  ok       tile_grass2.png  32x32  colours 5  
  ok       tile_flowers.png  32x32  colours 5  
  ok       tile_path.png  32x32  colours 6  
  ok       tile_plaza.png  32x32  colours 6  
  ok       plot_5x4.png  160x128  colours 22  
  ok       guild_1.png  160x128  colours 32  
  ok       guild_2.png  160x128  colours 32  
  ok       guild_3.png  160x128  colours 32  
  ok       guild_4.png  160x128  colours 32  
  ok       guild_5.png  160x128  colours 32  
  ok       plot_4x3.png  128x96  colours 22  
  ok       shop_1.png  128x96  colours 30  
  ok       shop_2.png  128x96  colours 28  
  ok       shop_3.png  128x96  colours 32  
  ok       plot_4x5.png  128x160  colours 22  
  ok       church_1.png  128x160  colours 26  
  ok       church_2.png  128x160  colours 26  
  ok       church_3.png  128x160  colours 29  
  ok       training_1.png  160x128  colours 32  
  ok       training_2.png  160x128  colours 32  
  ok       training_3.png  160x128  colours 31  
  ok       storage_1.png  128x96  colours 27  
  ok       storage_2.png  128x96  colours 29  
  ok       storage_3.png  128x96  colours 28  
  ok       plot_4x4.png  128x128  colours 22  
  ok       library_1.png  128x128  colours 24  
  ok       library_2.png  128x128  colours 29  
  ok       library_3.png  128x128  colours 30  
  ok       plot_3x3.png  96x96  colours 22  
  ok       memorial_1.png  96x96  colours 21  
  ok       altar_1.png  96x96  colours 26  
  ok       altar_2.png  96x96  colours 26  
  ok       altar_3.png  96x96  colours 29  
  ok       merchant_1.png  96x64  colours 27  
  ok       board_1.png  64x64  colours 24  
  ok       board_2.png  64x64  colours 24  
  ok       board_3.png  64x64  colours 28  
  ok       gate_dungeon.png  64x64  colours 28  
  ok       gate_boss.png  64x64  colours 29  
  ok       gate_tournament.png  64x64  colours 29  
  ok       gate_wave.png  64x64  colours 28  
  ok       interior_altar.png  480x270  colours 2001  
  ok       interior_board.png  480x270  colours 139  
  ok       interior_church.png  480x270  colours 3833  
  ok       interior_guild.png  480x270  colours 2437  
  ok       interior_library.png  480x270  colours 2005  
  ok       interior_memorial.png  480x270  colours 819  
  ok       interior_merchant.png  480x270  colours 1733  
  ok       interior_shop.png  480x270  colours 1731  
  ok       interior_storage.png  480x270  colours 1774  
  ok       interior_training.png  480x270  colours 1242  
  ok       door_left.png  120x135  colours 15  
  ok       door_right.png  120x135  colours 15  
  preview  Docs\art_review\village_preview_lv1.png
  preview  Docs\art_review\village_preview_max.png
  levels   Docs\art_review\village_levels.png
all present files pass the hard checks
```

## 최종 생성 프롬프트

### gate_boss

```text
Production pixel-art PNG for the same 2D RPG village. The attached approved BLUE dungeon portal is the EXACT common family reference. Create ONE 64x64 logical pixel sprite enlarged with nearest-neighbor square pixels. Reuse its rough warm gray-brown STONE ARCH frame, 3/4 top-down angle and shallow stone steps. Dark plum1px contour, top-left light, solid 2-3-step stone shadows, about32 colors including glowing portal colors. Crisp solid pixel clusters, no gradients, soft glow or blur. True transparent background, all empty pixels alpha0. Sprite fits fully within canvas with2 logical pixels margin. Portal swirl center above y=50 because bottom13px covered by nameplate. No text, no numbers, no runes, no watermark, no sparkle or characters. BOSS CHALLENGE portal. Intense RED spiral portal inside stone arch, deep maroon red to bright muted coral center. Obvious curved HORNS and small carved SKULL atop arch, cracks in stone. Skull centered high, horn tips fit inside canvas. Same identifiable stone block arch and small steps as reference, with boss ornaments added.
```

### gate_wave

```text
Production pixel-art PNG for the same 2D RPG village. The attached approved BLUE dungeon portal is the EXACT common family reference. Create ONE 64x64 logical pixel sprite enlarged with nearest-neighbor square pixels. Reuse its rough warm gray-brown STONE ARCH frame, 3/4 top-down angle and shallow stone steps. Dark plum1px contour, top-left light, solid 2-3-step stone shadows, about32 colors including glowing portal colors. Crisp solid pixel clusters, no gradients, soft glow or blur. True transparent background, all empty pixels alpha0. Sprite fits fully within canvas with2 logical pixels margin. Portal swirl center above y=50 because bottom13px covered by nameplate. No text, no numbers, no runes, no watermark, no sparkle or characters. DEFENSIVE WAVE GATE. Strong ORANGE beacon-like swirl inside same stone arch. Two small visible BRAZIERS with orange flames at left and right upper-side of entrance, dark oak PALISADE reinforcement timbers on outer sides, defensive frontier gate mood. Warm yellow-orange center and deep burnt-orange spiral bands. Same identifiable stone block arch and small steps as reference.
```

### gate_tournament

```text
Production pixel-art PNG for the same 2D RPG village. The attached approved BLUE dungeon portal is the EXACT common family reference. Create ONE 64x64 logical pixel sprite enlarged with nearest-neighbor square pixels. Reuse its rough warm gray-brown STONE ARCH frame, 3/4 top-down angle and shallow stone steps. Dark plum1px contour, top-left light, solid 2-3-step stone shadows, about32 colors including glowing portal colors. Crisp solid pixel clusters, no gradients, soft glow or blur. True transparent background, all empty pixels alpha0. Sprite fits fully within canvas with2 logical pixels margin. Portal swirl center above y=50 because bottom13px covered by nameplate. No text, no numbers, no runes, no watermark, no sparkle or characters. TOURNAMENT ARENA portal. GOLDEN amber swirl inside same stone arch, high crest of CROSSED SWORDS and a SHIELD, small muted ocher pennant flags at sides. CRITICAL badge clearance: upper-right28x28 logical pixel square x36..63,y0..27 MUST BE COMPLETELY TRANSPARENT, with NO stone, sword, flag or glow. Composition asymmetric to accommodate badge: arch and crest shift LEFT so arch upper half ends by x34, top-left crest fits x5..32,y3..20; arch lower half may extend to x56 below y28, right-side flag only below y30. Keep full top-right corner empty alpha0. Golden swirl stays left of center and above lower nameplate. Same stone materials as blue gate reference.
```

### shop

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. Each panel logical128x96, canvas aspect4:1. Consumables shop. Warm timber and stone walls, large muted BRICK RED and cream STRIPED fabric awning. Hanging sign high at upper-left showing a single oversized POTION BOTTLE silhouette, no lettering. Clear potion bottles and sacks on front counter. Left level1 one-story compact shop, small counter. Middle level2 same shop plus second-story storage room and stacked crates at sides. Right level3 same two-story shop plus wider awning, more counters and hanging warm lantern. Keep exact same shop architecture, yard dimensions and entrance position as upgrades add features. Practical frontier village, muted colors, no magical lights.
```

### storage

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. Each panel logical128x96, canvas aspect4:1. ARMS AND ARMOR DEPOT. Thick defensive rough stone building, broad dark slate roof, thick wooden entrance reinforced with iron bands. Prominent wall-mounted WEAPON RACK with visibly crossed SWORD and SPEAR and large steel blue-gray SHIELD mounted high on facade. Identification accent STEEL BLUE-GRAY. Left level1 sturdy stone single-story armory, basic weapons rack. Middle level2 same armory with second story, extra iron reinforcements and large shield emblem high on wall. Right level3 same two-story armory with exterior plate-armor mannequin beside front side, extra heavy iron shutters, more weapon racks. Same ground footprint, same main door position across all. Restrained warm window light. Make the equipment and martial purpose obvious.
```

### church

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. Each panel logical128x160, canvas aspect12:5, THREE TALL church sprites. A frontier healing chapel of warm off-white stone, blue-slate pitched roof, dominant BELL TOWER and round stained-glass window on upper front wall, simple GOLD religious emblem (plain symmetric cross is okay, no writing). Left level1 simple compact chapel with one bell tower and circular window. Middle level2 same chapel and footprint, TALLER bell tower capped with muted GOLD spire. Right level3 same tall tower and gold spire, added small side prayer room and tidy herb bed in side yard. Consistent main doorway location and ground baseline. Roof tops are broad visible planes in top-down view. Small warm windows, no magic light, no glowing aura. Tower fills most of panel height, main door 20 logical pixels.
```

### library

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. REDESIGN with VERY OBVIOUS UPGRADES readable at 128x128. Canvas horizontal THREE128x128 panels. On a common foundation, draw SAME skillbook library growing dramatically. Stage1 LEFT: SMALL SINGLE-STORY timber-and-stone book cottage with low teal gabled roof, small simple back turret, just TWO arched windows and a high hanging OPEN BOOK pictogram sign. Its roof peak only reaches mid-upper panel, leaving room above for future growth. Stage2 MIDDLE: Clearly TALL TWO-STORY stone library, EXTRA COMPLETE FLOOR of arched windows, much taller back stone tower crowned with LARGE TEAL OBSERVATORY DOME and telescope, same main entrance and foundation as first. Stage3 RIGHT: MAJOR EXTENSION, same two-story main building and tall dome, PLUS a very prominent TWO-STORY side library wing covering RIGHT THIRD of footprint, with separate teal gabled roof, huge arched bookshelf window full of colored books, stone balcony and exterior stair. Visually Stage1=small cottage, Stage2=tall observatory, Stage3=wide multi-wing library complex. Keep the foundation size constant, add mass upward and into previously empty right yard. Same open-book sign high at left across all. Muted teal roof is signature, warm gray-brown stone and oak matching guild reference, warm windows. Use oversized readable structures, no tiny-only upgrade differences. No numbers or text. TRUE fully transparent background, crisp solid sprite alpha with clean empty gutters.
```

### training

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. Each panel logical160x128, wide canvas aspect15:4. OPEN AIR MILITARY TRAINING YARD occupying whole plot with wooden palisade enclosure around muted compacted earth and sand. At BACK small practical barracks under slate pitched roof. Obvious STRAW TRAINING DUMMIES, large red-white round TARGETS above lower nameplate, side racks with swords and spears. Left level1 one small barracks, 1 dummy and 1 target. Middle level2 same yard and footprint, larger barracks, 2 dummies and 2 targets. Right level3 same expanded barracks and yard with watchtower at back right, small navy pennant and sandbags along side, 3 dummies. Leave middle ground readable. Dummies unoccupied straw props. Same posts at same corners and same ground baseline. NO magical glow.
```

### board

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. Each panel logical64x64, square sprite panels, canvas aspect3:1. WOODEN QUEST NOTICEBOARD freestanding on two thick oak posts in same stone-and-wood village. Large rectangular timber noticeboard surface carrying parchment notes shown only as plain short horizontal lines, blank paper, and small muted red sealing wax dots. Left level1 plain board on posts. Middle level2 SAME board with small slate pitched roof above. Right level3 SAME roofed board with hanging warm lantern at left and many overlapping parchment notes. Maintain board height and posts position, ground baseline, same board face through upgrades. Fill almost entire panel. Paper notes large readable 3+ logical pixels. No legible characters, no pseudo-writing strokes beyond simple horizontal lines. Small short ground shadow only.
```

### altar

```text
Use case stylized-concept. Production sprite sheet for the same 2D pixel-art mercenary RPG as the attached APPROVED guild. Match its 3/4 top-down camera, weathered warm gray-brown stone, brown oak, slate materials and clean low-resolution pixel clusters. SINGLE horizontal row of THREE evenly spaced evolution sprites left to right, equal panels, same footprint and same ground baseline. Each sprite entirely within its panel, transparent gutters, no overlapping sprites. Dark plum 1 logical pixel contours, upper-left daylight, 2-3 flat shade steps, about32 shared colors, no antialiasing or blur, no smooth gradients. Important all detail must read after nearest-neighbor reduction to small game sprites. Main entrance 18-22 logical pixels high. Fill panels well vertically using roof and courtyard. Keep important identifiers above bottom13 logical pixels and towards sides since nameplate overlays bottom center. No people, no writing, no letters, numbers, runes, labels, watermark or corner sparkles. Genuine transparent background. Each panel logical96x96, canvas3:1. SOUL ALTAR, one of the only magical buildings in village. Worn stone circular stepped platform seen from above with simple geometric concentric circle pattern made of interlocking plain shapes, NO script or runes. Floating PURPLE SOUL CRYSTAL above central stone pedestal, with flat stepped purple/turquoise light clusters. Left level1 small crystal and TWO short standing stone columns at sides. Middle level2 FOUR taller stone columns around same circular platform, visibly taller and larger crystal. Right level3 FOUR reinforced columns and very large suspended purple soul crystal with 3 floating distinct spirit shards around upper sides. Strong silhouette changes, retain same base and pedestal location. Crystal must sit in upper half, above nameplate. Circle markings geometry only, no text. Pixel lighting uses solid shade bands, no soft glow. Transparent background outside isolated structure.
```

### memorial

```text
ONE production sprite for 2D mercenary village pixel RPG. Match the attached approved guild's 3/4 top-down camera, warm weathered gray-brown stone and oak, crisp dark plum 1 logical pixel outline, chunky readable low-res pixel clusters, upper-left daylight, 2-3 flat shade steps, about32 colors. Transparent PNG background, hard edges, no antialiasing blur or smooth gradient. No people, no text, no letters, no digits, no runes, no watermark or corner star. Bottom13 logical pixels will be covered by UI, keep identifiers above it. Logical96x96 enlarged nearest neighbor. ONE quiet memorial. Large tapered GRAY STONE OBELISK in upper middle, on a ROUND layered stone dais seen from above, weathered base and minimal simple horizontal grooves. A few short candles and white/cream flower bouquets at side corners of base. No magical glow, no luminous crystal, no navy flags. Quiet desaturated neutral gray, modest warm wax candle dots only, restrained rather than grand. Fill canvas with obelisk top near upper2px and stone dais near bottom2px, 2px transparent margin. Obelisk plain undecorated faces with stone texture, no inscriptions.
```

### merchant

```text
ONE production sprite for 2D mercenary village pixel RPG. Match the attached approved guild's 3/4 top-down camera, warm weathered gray-brown stone and oak, crisp dark plum 1 logical pixel outline, chunky readable low-res pixel clusters, upper-left daylight, 2-3 flat shade steps, about32 colors. Transparent PNG background, hard edges, no antialiasing blur or smooth gradient. No people, no text, no letters, no digits, no runes, no watermark or corner star. Bottom13 logical pixels will be covered by UI, keep identifiers above it. Logical96x64 enlarged nearest neighbor, canvas aspect3:2. ONE traveling merchant COVERED HANDCART with distinctive muted BLUE AND WHITE STRIPED fabric canopy, large visible wooden wheels and cart handles, piled crates and tied sacks at sides, hanging warm lantern on upper cart frame. Small potion goods and rolled cloth visible within cart. Cart canopy occupies upper half and wheels ground on bottom edge, uses entire canvas with2 logical pixel margin. No permanent building, no stone enclosure, no ground plaque.
```
